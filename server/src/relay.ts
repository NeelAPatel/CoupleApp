import { bytes, publicKey, randomCode, tokenHash, uuid, validPoint } from './validation';
import { log } from './logging';

type Attachment = { kind: 'idle' } | { kind: 'pair'; id: string; side: 'a' | 'b'; attached: number } | { kind: 'link'; token: string; hello?: number };
type Row = Record<string, string | number | null>;
interface Env { MAX_PAIRS: string; STALE_DAYS?: string }

export class Relay {
  private sql: SqlStorage;
  constructor(private state: DurableObjectState, private env: Env) {
    this.sql = state.storage.sql;
    this.sql.exec(`CREATE TABLE IF NOT EXISTS pairs (id TEXT PRIMARY KEY, code TEXT UNIQUE, expires INTEGER, a TEXT UNIQUE, b TEXT UNIQUE, commitment TEXT, pub_b TEXT, revealed INTEGER DEFAULT 0, confirm_a INTEGER DEFAULT 0, confirm_b INTEGER DEFAULT 0)`);
    this.sql.exec(`CREATE TABLE IF NOT EXISTS links (id TEXT PRIMARY KEY, a TEXT UNIQUE, b TEXT UNIQUE, support_id TEXT)`);
    for (const [table, column] of [['pairs', 'support_id'], ['links', 'support_id']]) {
      const columns = this.sql.exec(`PRAGMA table_info(${table})`).toArray() as Row[];
      if (!columns.some(c => c.name === column)) this.sql.exec(`ALTER TABLE ${table} ADD COLUMN ${column} TEXT`);
    }
    for (const column of ['seen_a', 'seen_b']) {
      const columns = this.sql.exec('PRAGMA table_info(links)').toArray() as Row[];
      if (!columns.some(c => c.name === column)) {
        this.sql.exec(`ALTER TABLE links ADD COLUMN ${column} INTEGER`);
        this.sql.exec(`UPDATE links SET ${column} = ? WHERE ${column} IS NULL`, Date.now());
      }
    }
    state.blockConcurrencyWhile(async () => { if (this.one('SELECT id FROM links LIMIT 1')) await this.schedule(); });
    this.sql.exec(`CREATE TABLE IF NOT EXISTS profiles (recipient TEXT PRIMARY KEY, box TEXT)`);
    this.sql.exec(`CREATE TABLE IF NOT EXISTS messages (recipient TEXT PRIMARY KEY, id TEXT, box TEXT)`);
    state.setWebSocketAutoResponse(new WebSocketRequestResponsePair('ping', 'pong'));
  }
  private async schedule() {
    const now = Date.now();
    let next = this.one('SELECT id FROM links LIMIT 1') ? now + 86400000 : Infinity;
    for (const row of this.sql.exec('SELECT id, expires FROM pairs').toArray() as Row[]) {
      next = Math.min(next, Number(row.expires));
      for (const ws of this.sockets()) {
        const a = this.att(ws);
        if (a.kind === 'pair' && a.id === row.id) next = Math.min(next, (this.state.getWebSocketAutoResponseTimestamp(ws)?.getTime() ?? a.attached ?? now) + 90000);
      }
    }
    const existing = await this.state.storage.getAlarm();
    if (Number.isFinite(next) && (existing === null || next < existing)) await this.state.storage.setAlarm(Math.max(now + 1, next));
  }
  async alarm() {
    this.expire();
    const now = Date.now();
    const stale: { ws: WebSocket; id: string }[] = [];
    for (const ws of this.sockets()) {
      const a = this.att(ws);
      if (a.kind !== 'pair' || !this.one('SELECT id FROM pairs WHERE id = ?', a.id)) continue;
      const ping = Math.max(this.state.getWebSocketAutoResponseTimestamp(ws)?.getTime() ?? 0, a.attached ?? now);
      if (ping <= now - 90000) stale.push({ ws, id: a.id });
    }
    for (const item of stale) { this.failPair(item.id, 'cancelled'); item.ws.close(4000, 'stale'); }
    await this.cleanupLinks();
    await this.schedule();
  }
  private async cleanupLinks() {
    const now = Date.now(), days = Number(this.env.STALE_DAYS);
    const cutoff = now - (Number.isFinite(days) && days > 0 ? days : 30) * 86400000;
    for (const link of this.sql.exec('SELECT * FROM links').toArray() as Row[]) {
      const live = (token: string) => {
        const ws = this.linkSocket(token);
        if (!ws || ws.readyState !== WebSocket.OPEN) return false;
        const timestamp = this.state.getWebSocketAutoResponseTimestamp(ws)?.getTime() ?? (this.att(ws) as { hello?: number }).hello ?? 0;
        return timestamp >= now - 600000;
      };
      const a = link.a as string, b = link.b as string;
      const liveA = live(a), liveB = live(b);
      if ((!liveA && Number(link.seen_a) <= cutoff) || (!liveB && Number(link.seen_b) <= cutoff)) {
        this.state.storage.transactionSync(() => { this.sql.exec('DELETE FROM messages WHERE recipient = ? OR recipient = ?', a, b); this.sql.exec('DELETE FROM profiles WHERE recipient = ? OR recipient = ?', a, b); this.sql.exec('DELETE FROM links WHERE id = ?', link.id as string); });
        for (const ws of this.sockets()) { const att = this.att(ws); if (att.kind === 'link' && (att.token === a || att.token === b)) { ws.serializeAttachment({ kind: 'idle' }); this.send(ws, { type: 'unlinked' }); } }
        log('unlink', { supportId: link.support_id as string | undefined, code: 'stale' });
      } else {
        if (liveA) this.sql.exec('UPDATE links SET seen_a = ? WHERE id = ?', now, link.id as string);
        if (liveB) this.sql.exec('UPDATE links SET seen_b = ? WHERE id = ?', now, link.id as string);
      }
    }
  }
  fetch(): Response {
    const pair = new WebSocketPair();
    this.state.acceptWebSocket(pair[1]);
    pair[1].serializeAttachment({ kind: 'idle' } satisfies Attachment);
    return new Response(null, { status: 101, webSocket: pair[0] });
  }
  private one(query: string, ...args: (string | number)[]): Row | undefined {
    return this.sql.exec(query, ...args).toArray()[0] as Row | undefined;
  }
  private send(ws: WebSocket, data: object) { try { ws.send(JSON.stringify(data)); } catch { /* closed */ } }
  private error(ws: WebSocket, code = 'bad_request') { const a = this.att(ws); log('error', { supportId: this.supportId(a), code }); this.send(ws, { type: 'error', code }); }
  private supportId(a: Attachment): string | undefined {
    if (a.kind === 'pair') return this.one('SELECT support_id FROM pairs WHERE id = ?', a.id)?.support_id as string | undefined;
    if (a.kind === 'link') return this.one('SELECT support_id FROM links WHERE a = ? OR b = ?', a.token, a.token)?.support_id as string | undefined;
    return undefined;
  }
  private sockets() { return this.state.getWebSockets(); }
  private att(ws: WebSocket): Attachment { return ws.deserializeAttachment() as Attachment; }
  private pairSocket(id: string, side: 'a' | 'b') {
    return this.sockets().find(s => { const a = this.att(s); return a.kind === 'pair' && a.id === id && a.side === side; });
  }
  private linkSocket(token: string, except?: WebSocket) {
    return this.sockets().find(s => { const a = this.att(s); return s !== except && a.kind === 'link' && a.token === token; });
  }
  private failPair(id: string, reason: 'cancelled' | 'expired', except?: WebSocket) {
    this.sql.exec('DELETE FROM pairs WHERE id = ?', id);
    for (const s of this.sockets()) { const a = this.att(s); if (a.kind === 'pair' && a.id === id) { s.serializeAttachment({ kind: 'idle' }); if (s !== except) this.send(s, { type: 'pair.failed', reason }); } }
  }
  private expire() {
    for (const row of this.sql.exec('SELECT id FROM pairs WHERE expires <= ?', Date.now()).toArray() as Row[]) this.failPair(row.id as string, 'expired');
  }
  private used(token: string) {
    return !!this.one('SELECT id FROM links WHERE a = ? OR b = ? UNION ALL SELECT id FROM pairs WHERE a = ? OR b = ? LIMIT 1', token, token, token, token);
  }
  private partner(link: Row, token: string) { return (link.a === token ? link.b : link.a) as string; }
  private connected(token: string) { return !!this.linkSocket(token); }
  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer) {
    this.expire();
    if (typeof data !== 'string' || new TextEncoder().encode(data).length > 8192) return this.error(ws);
    let m: Record<string, unknown>;
    try { m = JSON.parse(data); if (!m || typeof m !== 'object' || Array.isArray(m) || typeof m.type !== 'string') throw 0; } catch { return this.error(ws); }
    let a = this.att(ws);
    if (['pair.create', 'pair.join', 'hello'].includes(m.type as string) && m.v !== 1) return this.error(ws, 'update_needed');
    if (m.type === 'pair.create') {
      if (!bytes(m.token, 32) || !bytes(m.commitment, 32) || (a.kind !== 'idle' && !(a.kind === 'pair' && a.side === 'a'))) return this.error(ws);
      const hash = await tokenHash(m.token); a = this.att(ws);
      if (a.kind === 'pair' && a.side === 'a') this.failPair(a.id, 'cancelled', ws);
      else if (a.kind !== 'idle') return this.error(ws);
      this.expire();
      if (this.used(hash)) return this.error(ws);
      const count = this.one('SELECT (SELECT COUNT(*) FROM links) AS links, (SELECT COUNT(*) FROM pairs) AS pairs');
      const limit = Number(this.env.MAX_PAIRS);
      if (Number(count?.links) >= (Number.isSafeInteger(limit) && limit > 0 ? limit : 100) || Number(count?.pairs) >= (Number.isSafeInteger(limit) && limit > 0 ? limit : 100)) return this.error(ws, 'full');
      let code = randomCode(); while (this.one('SELECT id FROM pairs WHERE code = ? OR support_id = ? UNION ALL SELECT id FROM links WHERE support_id = ? LIMIT 1', code, code, code)) code = randomCode();
      const id = crypto.randomUUID(), expires = Date.now() + 600000;
      this.sql.exec('INSERT INTO pairs(id,code,expires,a,commitment,support_id) VALUES(?,?,?,?,?,?)', id, code, expires, hash, m.commitment, null);
      ws.serializeAttachment({ kind: 'pair', id, side: 'a', attached: Date.now() } satisfies Attachment);
      await this.schedule();
      return this.send(ws, { type: 'pair.code', code, expiresAt: expires });
    }
    if (m.type === 'pair.join') {
      if (a.kind !== 'idle' || !bytes(m.token, 32) || !publicKey(m.publicKey) || typeof m.code !== 'string') return this.error(ws);
      const code = m.code.replace(/[ -]/g, '').toUpperCase();
      if (!/^[ABCDEFGHJKMNPQRSTUVWXYZ23456789]{6}$/.test(code)) return this.error(ws, 'bad_code');
      const [hash, valid] = await Promise.all([tokenHash(m.token), validPoint(m.publicKey)]); this.expire();
      if (!valid) return this.error(ws);
      if (this.att(ws).kind !== 'idle') return this.error(ws);
      const row = this.one('SELECT * FROM pairs WHERE code = ? AND b IS NULL', code);
      if (!row) return this.error(ws, 'bad_code');
      if (this.used(hash)) return this.error(ws);
      const owner = this.pairSocket(row.id as string, 'a');
      if (!owner) { this.failPair(row.id as string, 'cancelled'); return this.error(ws, 'bad_code'); }
      this.sql.exec('UPDATE pairs SET b = ?, pub_b = ?, code = NULL, support_id = ? WHERE id = ?', hash, m.publicKey, code, row.id as string);
      ws.serializeAttachment({ kind: 'pair', id: row.id as string, side: 'b', attached: Date.now() } satisfies Attachment);
      return this.send(owner, { type: 'pair.joined', publicKey: m.publicKey });
    }
    if (m.type === 'hello') {
      if (a.kind !== 'idle' || !bytes(m.token, 32)) return this.error(ws);
      const hash = await tokenHash(m.token);
      if (this.att(ws).kind !== 'idle') return this.error(ws);
      const link = this.one('SELECT * FROM links WHERE a = ? OR b = ?', hash, hash);
      if (!link) {
        const pair = this.one('SELECT id FROM pairs WHERE a = ? OR b = ?', hash, hash);
        if (pair) this.failPair(pair.id as string, 'cancelled', ws);
        return this.send(ws, { type: 'unlinked' });
      }
      const old = this.linkSocket(hash); if (old) { old.serializeAttachment({ kind: 'idle' }); old.close(4000, 'replaced'); }
      this.sql.exec(link.a === hash ? 'UPDATE links SET seen_a = ? WHERE id = ?' : 'UPDATE links SET seen_b = ? WHERE id = ?', Date.now(), link.id as string);
      await this.schedule();
      ws.serializeAttachment({ kind: 'link', token: hash, hello: Date.now() } satisfies Attachment);
      const partner = this.partner(link, hash), other = this.linkSocket(partner);
      this.send(ws, { type: 'ready', profile: true, partnerOnline: !!other, ...(link.support_id ? { supportId: link.support_id } : {}) });
      log('connect', { supportId: link.support_id as string | undefined });
      if (other) this.send(other, { type: 'presence', partnerOnline: true });
      const profile = this.one('SELECT box FROM profiles WHERE recipient = ?', hash);
      if (profile) this.send(ws, { type: 'profile', box: profile.box });
      const held = this.one('SELECT id, box FROM messages WHERE recipient = ?', hash);
      if (held) this.send(ws, { type: 'message', id: held.id, box: held.box });
      return;
    }
    if (a.kind === 'pair') {
      const row = this.one('SELECT * FROM pairs WHERE id = ?', a.id);
      if (!row) return this.error(ws);
      if (m.type === 'pair.cancel') return this.failPair(a.id, 'cancelled', ws);
      if (m.type === 'pair.reveal' && a.side === 'a' && row.b && !row.revealed && publicKey(m.publicKey)) {
        if (!await validPoint(m.publicKey)) return this.error(ws);
        const digest = await crypto.subtle.digest('SHA-256', Uint8Array.from(atob(m.publicKey), c => c.charCodeAt(0)));
        if (btoa(String.fromCharCode(...new Uint8Array(digest))) !== row.commitment) return this.failPair(a.id, 'cancelled');
        if (!this.one('SELECT id FROM pairs WHERE id = ? AND expires > ?', a.id, Date.now())) return this.expire();
        this.sql.exec('UPDATE pairs SET revealed = 1 WHERE id = ?', a.id);
        const other = this.pairSocket(a.id, 'b'); if (other) this.send(other, { type: 'pair.revealed', publicKey: m.publicKey, commitment: row.commitment });
        return;
      }
      if (m.type === 'pair.confirm' && row.revealed) {
        this.sql.exec(a.side === 'a' ? 'UPDATE pairs SET confirm_a = 1 WHERE id = ?' : 'UPDATE pairs SET confirm_b = 1 WHERE id = ?', a.id);
        const current = this.one('SELECT * FROM pairs WHERE id = ?', a.id);
        if (current?.confirm_a && current.confirm_b) {
          const sa = this.pairSocket(a.id, 'a'), sb = this.pairSocket(a.id, 'b');
          if (!sa || !sb) return this.failPair(a.id, 'cancelled');
          const limit = Number(this.env.MAX_PAIRS);
          if (Number(this.one('SELECT COUNT(*) AS n FROM links')?.n) >= (Number.isSafeInteger(limit) && limit > 0 ? limit : 100)) return this.failPair(a.id, 'cancelled');
          this.state.storage.transactionSync(() => { this.sql.exec('DELETE FROM pairs WHERE id = ?', a.id); this.sql.exec('INSERT INTO links(id,a,b,support_id,seen_a,seen_b) VALUES(?,?,?,?,?,?)', a.id, current.a as string, current.b as string, current.support_id as string, Date.now(), Date.now()); });
          await this.schedule();
          sa.serializeAttachment({ kind: 'link', token: current.a, hello: Date.now() }); sb.serializeAttachment({ kind: 'link', token: current.b, hello: Date.now() });
          this.send(sa, { type: 'pair.done', profile: true, supportId: current.support_id }); this.send(sb, { type: 'pair.done', profile: true, supportId: current.support_id });
          log('pair.done', { supportId: current.support_id as string });
        }
        return;
      }
      return this.error(ws);
    }
    if (a.kind !== 'link') return this.error(ws);
    const link = this.one('SELECT * FROM links WHERE a = ? OR b = ?', a.token, a.token);
    if (!link) { ws.serializeAttachment({ kind: 'idle' }); return this.send(ws, { type: 'unlinked' }); }
    const partner = this.partner(link, a.token), other = this.linkSocket(partner);
    if (m.type === 'profile' && typeof m.box === 'string' && m.box.length <= 4096 && bytes(m.box) && atob(m.box).length >= 28) {
      this.sql.exec('INSERT INTO profiles(recipient,box) VALUES(?,?) ON CONFLICT(recipient) DO UPDATE SET box=excluded.box', partner, m.box);
      if (other) this.send(other, { type: 'profile', box: m.box });
      return;
    }
    if (m.type === 'send' && uuid(m.id) && typeof m.box === 'string' && m.box.length <= 4096 && bytes(m.box) && atob(m.box).length >= 28) {
      this.sql.exec('INSERT INTO messages(recipient,id,box) VALUES(?,?,?) ON CONFLICT(recipient) DO UPDATE SET id=excluded.id, box=excluded.box', partner, m.id, m.box);
      log('message.stored', { supportId: link.support_id as string | undefined, id: m.id });
      this.send(ws, { type: 'sent', id: m.id }); if (other) this.send(other, { type: 'message', id: m.id, box: m.box }); return;
    }
    if (m.type === 'ack' && uuid(m.id)) { const held = this.one('SELECT id FROM messages WHERE recipient = ? AND id = ?', a.token, m.id); this.sql.exec('DELETE FROM messages WHERE recipient = ? AND id = ?', a.token, m.id); if (held) log('message.delivered', { supportId: link.support_id as string | undefined, id: m.id }); return; }
    if (m.type === 'unlink') {
      this.state.storage.transactionSync(() => { this.sql.exec('DELETE FROM messages WHERE recipient = ? OR recipient = ?', a.token, partner); this.sql.exec('DELETE FROM profiles WHERE recipient = ? OR recipient = ?', a.token, partner); this.sql.exec('DELETE FROM links WHERE id = ?', link.id as string); });
      log('unlink', { supportId: link.support_id as string | undefined });
      ws.serializeAttachment({ kind: 'idle' }); this.send(ws, { type: 'unlinked' });
      if (other) { other.serializeAttachment({ kind: 'idle' }); this.send(other, { type: 'unlinked' }); } return;
    }
    return this.error(ws);
  }
  webSocketClose(ws: WebSocket) { this.disconnected(ws); }
  webSocketError(ws: WebSocket) { this.disconnected(ws); }
  private disconnected(ws: WebSocket) {
    const a = this.att(ws); ws.serializeAttachment({ kind: 'idle' });
    if (a.kind === 'pair') this.failPair(a.id, 'cancelled', ws);
    if (a.kind === 'link') { const link = this.one('SELECT * FROM links WHERE a = ? OR b = ?', a.token, a.token); log('disconnect', { supportId: link?.support_id as string | undefined }); if (link) { this.sql.exec(link.a === a.token ? 'UPDATE links SET seen_a = ? WHERE id = ?' : 'UPDATE links SET seen_b = ? WHERE id = ?', Date.now(), link.id as string); const other = this.linkSocket(this.partner(link, a.token), ws); if (other && !this.connected(a.token)) this.send(other, { type: 'presence', partnerOnline: false }); } }
  }
}
