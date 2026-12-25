import { SELF, env, runInDurableObject } from 'cloudflare:test';
import { describe, it, expect, vi } from 'vitest';
import vectors from '../../shared/testvectors.json';
import { Relay } from '../src/relay';
import { log } from '../src/logging';

type Message = Record<string, any>;
class Client {
  queue: Message[] = [];
  waiting: ((m: Message) => void)[] = [];
  constructor(public ws: WebSocket) { ws.accept(); ws.addEventListener('message', e => { if (e.data === 'pong') return; const m = JSON.parse(String(e.data)); const resolve = this.waiting.shift(); if (resolve) resolve(m); else this.queue.push(m); }); }
  send(m: Message) { this.ws.send(JSON.stringify(m)); }
  next(): Promise<Message> { const m = this.queue.shift(); return m ? Promise.resolve(m) : new Promise(resolve => this.waiting.push(resolve)); }
  close() { this.ws.close(1000, 'done'); }
}
async function connect() { const r = await SELF.fetch('https://relay/ws', { headers: { Upgrade: 'websocket' } }); expect(r.status).toBe(101); return new Client(r.webSocket!); }
const token = () => { const b = crypto.getRandomValues(new Uint8Array(32)); return btoa(String.fromCharCode(...b)); };
async function begin(a: Client, ta: string) { a.send({ type: 'pair.create', v: 1, token: ta, commitment: vectors.commitment }); return a.next(); }
async function join(b: Client, tb: string, code: string) { b.send({ type: 'pair.join', v: 1, token: tb, code, publicKey: vectors.pubB }); }
async function pair() {
  const a = await connect(), b = await connect(), ta = token(), tb = token(), code = await begin(a, ta);
  await join(b, tb, code.code); expect((await a.next()).type).toBe('pair.joined');
  a.send({ type: 'pair.reveal', publicKey: vectors.pubA }); expect((await b.next()).type).toBe('pair.revealed');
  a.send({ type: 'pair.confirm' }); b.send({ type: 'pair.confirm' }); expect((await a.next()).type).toBe('pair.done'); expect((await b.next()).type).toBe('pair.done');
  return { a, b, ta, tb };
}
const id = '01234567-89ab-4cde-8f01-23456789abcd';
const id2 = '11234567-89ab-4cde-8f01-23456789abcd';

describe('relay worker', () => {
  it('does not deliver a message to an unrelated pair', async () => {
    const first = await pair(), second = await pair();
    first.a.send({ type: 'send', id, box: vectors.box });
    expect((await first.a.next()).type).toBe('sent');
    expect((await first.b.next()).type).toBe('message');
    for (const client of [second.a, second.b]) {
      client.send({ type: 'unknown' });
      expect((await client.next()).code).toBe('bad_request');
    }
    first.a.send({ type: 'unlink' }); await first.a.next(); await first.b.next();
    second.a.send({ type: 'unlink' }); await second.a.next(); await second.b.next();
    for (const client of [first.a, first.b, second.a, second.b]) client.close();
  });
  it('deletes the held message when its recipient acknowledges it', async () => {
    const { a, b } = await pair();
    const messageId = '21234567-89ab-4cde-8f01-23456789abcd';
    a.send({ type: 'send', id: messageId, box: vectors.box });
    expect((await a.next()).type).toBe('sent');
    expect((await b.next()).id).toBe(messageId);
    b.send({ type: 'ack', id: messageId });
    b.send({ type: 'unknown' });
    expect((await b.next()).code).toBe('bad_request');
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: unknown, state: DurableObjectState) => {
      expect(state.storage.sql.exec('SELECT id FROM messages WHERE id = ?', messageId).toArray()).toHaveLength(0);
    });
    b.send({ type: 'unlink' }); await b.next(); await a.next();
    a.close(); b.close();
  });
  it('stores profiles separately, redelivers them and deletes them on unlink', async () => {
    const stranger = await connect(); stranger.send({ type: 'profile', box: vectors.profile.box }); expect((await stranger.next()).code).toBe('bad_request'); stranger.close();
    const { a, b, tb } = await pair(); b.close(); expect((await a.next()).partnerOnline).toBe(false);
    a.send({ type: 'send', id, box: vectors.box }); expect((await a.next()).type).toBe('sent');
    a.send({ type: 'profile', box: vectors.profile.box });
    const b2 = await connect(); b2.send({ type: 'hello', v: 1, token: tb }); expect((await b2.next()).profile).toBe(true); expect((await b2.next()).box).toBe(vectors.profile.box); expect((await b2.next()).id).toBe(id); await a.next();
    b2.close(); await a.next();
    const b3 = await connect(); b3.send({ type: 'hello', v: 1, token: tb }); await b3.next(); expect((await b3.next()).box).toBe(vectors.profile.box); expect((await b3.next()).id).toBe(id); await a.next();
    b3.send({ type: 'unlink' }); expect((await b3.next()).type).toBe('unlinked'); expect((await a.next()).type).toBe('unlinked');
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: unknown, state: DurableObjectState) => {
      expect(state.storage.sql.exec('SELECT * FROM profiles').toArray()).toHaveLength(0);
      expect(state.storage.sql.exec('SELECT * FROM messages WHERE id = ?', id).toArray()).toHaveLength(0);
    });
    a.close(); b3.close();
  });
  it('cancels a pending attempt when its token says hello', async () => {
    const a = await connect(), b = await connect(), c = await connect(), ta = token();
    const code = await begin(a, ta); await join(b, token(), code.code); await a.next();
    c.send({ type: 'hello', v: 1, token: ta });
    expect((await c.next()).type).toBe('unlinked');
    expect((await b.next()).reason).toBe('cancelled');
    a.close(); b.close(); c.close();
  });
  it('uses a six character support ID in pair.done and ready', async () => {
    const a = await connect(), b = await connect(), ta = token(), tb = token();
    const code = await begin(a, ta); expect(code.code).toMatch(/^[ABCDEFGHJKMNPQRSTUVWXYZ23456789]{6}$/);
    await join(b, tb, code.code); await a.next();
    a.send({ type: 'pair.reveal', publicKey: vectors.pubA }); await b.next();
    a.send({ type: 'pair.confirm' }); b.send({ type: 'pair.confirm' });
    const doneA = await a.next(), doneB = await b.next(); expect(doneA.supportId).toBe(code.code); expect(doneB.supportId).toBe(code.code); expect(doneA.profile).toBe(true); expect(doneB.profile).toBe(true);
    const c = await connect(); c.send({ type: 'hello', v: 1, token: ta }); expect((await c.next()).supportId).toBe(code.code);
    a.close(); b.close(); c.close();
  });
  it('upgrades an old schema and logs only fixed allowed fields', async () => {
    const ns = (env as any).RELAY; const stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (instance: unknown, state: DurableObjectState) => {
      state.storage.sql.exec('ALTER TABLE pairs DROP COLUMN support_id');
      state.storage.sql.exec('ALTER TABLE links DROP COLUMN support_id');
      new Relay(state, { MAX_PAIRS: '100' });
      for (const table of ['pairs', 'links']) expect(state.storage.sql.exec(`PRAGMA table_info(${table})`).toArray().some((r: any) => r.name === 'support_id')).toBe(true);
    });
    const spy = vi.spyOn(console, 'log').mockImplementation(() => {});
    log('error', { supportId: 'ABC234', code: 'bad_request', id: id, token: 'secret' } as any);
    expect(spy).toHaveBeenCalledWith({ event: 'error', supportId: 'ABC234', code: 'bad_request' });
    expect(Object.keys(spy.mock.calls[0][0] as object).sort()).toEqual(['code', 'event', 'supportId']); spy.mockRestore();
  });
  it('sweeps stale links, removes held messages and reschedules connected survivors', async () => {
    const { a, b } = await pair();
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, async (instance: Relay, state: DurableObjectState) => {
      const sql = state.storage.sql, old = Date.now() - 31 * 86400000;
      sql.exec('INSERT INTO links(id,a,b,seen_a,seen_b) VALUES(?,?,?,?,?)', 'one', 'a1', 'b1', old, Date.now());
      sql.exec('INSERT INTO links(id,a,b,seen_a,seen_b) VALUES(?,?,?,?,?)', 'both', 'a2', 'b2', old, old);
      sql.exec('INSERT INTO messages(recipient,id,box) VALUES(?,?,?)', 'a1', 'held', 'box');
      sql.exec('UPDATE links SET seen_a = ?, seen_b = ? WHERE id NOT IN (?,?)', old, old, 'one', 'both');
      await instance.alarm();
      expect(sql.exec('SELECT id FROM links').toArray()).toHaveLength(1);
      expect(sql.exec('SELECT * FROM messages').toArray()).toHaveLength(0);
      expect(await state.storage.getAlarm()).not.toBeNull();
    });
    a.close(); b.close();
  });
  it('initializes old link timestamps during schema upgrade', async () => {
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: unknown, state: DurableObjectState) => {
      const sql = state.storage.sql;
      sql.exec('INSERT INTO links(id,a,b) VALUES(?,?,?)', 'legacy', 'legacy-a', 'legacy-b');
      sql.exec('ALTER TABLE links DROP COLUMN seen_a'); sql.exec('ALTER TABLE links DROP COLUMN seen_b');
      const before = Date.now(); new Relay(state, { MAX_PAIRS: '100' });
      const row = sql.exec('SELECT seen_a, seen_b FROM links WHERE id = ?', 'legacy').toArray()[0] as any;
      expect(row.seen_a).toBeGreaterThanOrEqual(before); expect(row.seen_b).toBeGreaterThanOrEqual(before);
    });
  });
  it('routes only websocket upgrades', async () => { expect((await SELF.fetch('https://relay/no')).status).toBe(404); expect((await SELF.fetch('https://relay/ws')).status).toBe(426); });
  it('pairs, delivers online, redelivers offline, replaces held and acknowledges', async () => {
    const { a, b, tb } = await pair();
    a.send({ type: 'send', id, box: vectors.box }); expect((await a.next()).type).toBe('sent'); expect((await b.next()).id).toBe(id);
    b.close(); expect((await a.next()).partnerOnline).toBe(false);
    a.send({ type: 'send', id: id2, box: vectors.box }); expect((await a.next()).id).toBe(id2);
    const b2 = await connect(); b2.send({ type: 'hello', v: 1, token: tb }); expect((await b2.next()).type).toBe('ready'); expect((await b2.next()).id).toBe(id2); expect((await a.next()).partnerOnline).toBe(true);
    b2.close(); await a.next(); const b3 = await connect(); b3.send({ type: 'hello', v: 1, token: tb }); await b3.next(); expect((await b3.next()).id).toBe(id2); await a.next();
    b3.send({ type: 'ack', id: id2 }); b3.send({ type: 'unlink' }); expect((await b3.next()).type).toBe('unlinked'); expect((await a.next()).type).toBe('unlinked'); a.close(); b3.close();
  });
  it('rejects wrong, reused and refreshed codes and cancels attempts', async () => {
    const a = await connect(), b = await connect(), c = await connect(); const old = await begin(a, token()); const fresh = await begin(a, token());
    await join(b, token(), old.code); expect((await b.next()).code).toBe('bad_code');
    await join(b, token(), 'AAAAAAAA'); expect((await b.next()).code).toBe('bad_code');
    await join(b, token(), fresh.code); await a.next(); await join(c, token(), fresh.code); expect((await c.next()).code).toBe('bad_code');
    b.send({ type: 'pair.cancel' }); expect((await a.next()).reason).toBe('cancelled'); a.close(); b.close(); c.close();
  });
  it('expires attempts and cancels on disconnect', async () => {
    const a = await connect(), b = await connect(), code = await begin(a, token()); await join(b, token(), code.code); await a.next();
    a.close(); expect((await b.next()).reason).toBe('cancelled'); b.close();
    const c = await connect(), d = await connect(), expired = await begin(c, token());
    const ns = (env as any).RELAY; const stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: unknown, state: DurableObjectState) => { state.storage.sql.exec('UPDATE pairs SET expires = 0'); });
    await join(d, token(), expired.code); expect((await c.next()).reason).toBe('expired'); expect((await d.next()).code).toBe('bad_code'); c.close(); d.close();
  });
  it('replaces a session and denies unrelated clients, including after offline unlink', async () => {
    const { a, b, ta, tb } = await pair(); const stranger = await connect(); stranger.send({ type: 'hello', v: 1, token: token() }); expect((await stranger.next()).type).toBe('unlinked'); stranger.send({ type: 'unlink' }); expect((await stranger.next()).code).toBe('bad_request');
    const a2 = await connect(); const closed = new Promise<number>(resolve => a.ws.addEventListener('close', e => resolve(e.code))); a2.send({ type: 'hello', v: 1, token: ta }); expect((await a2.next()).type).toBe('ready'); expect(await closed).toBe(4000); await b.next();
    b.close(); await a2.next(); a2.send({ type: 'unlink' }); expect((await a2.next()).type).toBe('unlinked');
    const b2 = await connect(); b2.send({ type: 'hello', v: 1, token: tb }); expect((await b2.next()).type).toBe('unlinked'); a2.close(); b2.close(); stranger.close();
  });
  it.each(['a', 'b'] as const)('cancels silent side %s after join and after confirmation', async side => {
    for (const confirmed of [false, true]) {
      const a = await connect(), b = await connect(), code = await begin(a, token());
      await join(b, token(), code.code); await a.next();
      a.send({ type: 'pair.reveal', publicKey: vectors.pubA }); await b.next();
      if (confirmed) { a.send({ type: 'pair.confirm' }); a.send({ type: 'unknown' }); expect((await a.next()).code).toBe('bad_request'); }
      const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
      await runInDurableObject(stub, async (instance: Relay, state: DurableObjectState) => {
        for (const ws of state.getWebSockets()) { const att = ws.deserializeAttachment() as any; if (att?.kind === 'pair' && att.side === side) ws.serializeAttachment({ ...att, attached: Date.now() - 100000 }); }
        await instance.alarm(); expect(state.storage.sql.exec('SELECT * FROM pairs').toArray()).toHaveLength(0);
      });
      expect((await a.next()).reason).toBe('cancelled'); expect((await b.next()).reason).toBe('cancelled'); a.close(); b.close();
    }
  });
  it('cancels a silent creator alone', async () => {
    const a = await connect(); await begin(a, token());
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, async (instance: Relay, state: DurableObjectState) => {
      for (const ws of state.getWebSockets()) { const att = ws.deserializeAttachment() as any; if (att?.kind === 'pair') ws.serializeAttachment({ ...att, attached: Date.now() - 100000 }); }
      await instance.alarm(); expect(state.storage.sql.exec('SELECT * FROM pairs').toArray()).toHaveLength(0);
    });
    expect((await a.next()).reason).toBe('cancelled'); a.close();
  });
  it('still reports a code that ran out as expired, from the alarm', async () => {
    const a = await connect(); await begin(a, token());
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, async (instance: Relay, state: DurableObjectState) => { state.storage.sql.exec('UPDATE pairs SET expires = 0'); await instance.alarm(); });
    expect((await a.next()).reason).toBe('expired'); a.close();
  });
  it('keeps pairing sockets alive when they ping', async () => {
    const a = await connect(), b = await connect(), code = await begin(a, token()); await join(b, token(), code.code); await a.next();
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: Relay, state: DurableObjectState) => {
      for (const ws of state.getWebSockets()) { const att = ws.deserializeAttachment() as any; if (att?.kind === 'pair') ws.serializeAttachment({ ...att, attached: Date.now() - 100000 }); }
    });
    for (const client of [a, b]) {
      const pong = new Promise<void>(resolve => client.ws.addEventListener('message', e => { if (e.data === 'pong') resolve(); }, { once: true }));
      client.ws.send('ping'); await pong;
    }
    await runInDurableObject(stub, async (instance: Relay, state: DurableObjectState) => { await instance.alarm(); expect(state.storage.sql.exec('SELECT * FROM pairs').toArray()).toHaveLength(1); });
    a.send({ type: 'pair.cancel' }); expect((await b.next()).reason).toBe('cancelled'); a.close(); b.close();
  });
  it('limits unfinished attempts and rechecks link capacity at final confirmation', async () => {
    const ns = (env as any).RELAY, stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: Relay, state: DurableObjectState) => {
      const sql = state.storage.sql; sql.exec('DELETE FROM pairs'); sql.exec('DELETE FROM links');
      for (let i = 0; i < 100; i++) sql.exec('INSERT INTO pairs(id,code,expires,a) VALUES(?,?,?,?)', `pending${i}`, `code${i}`, Date.now() + 600000, `pending-a${i}`);
    });
    const refused = await connect(); expect((await begin(refused, token())).code).toBe('full'); refused.close();
    await runInDurableObject(stub, (_instance: Relay, state: DurableObjectState) => {
      const sql = state.storage.sql; sql.exec('DELETE FROM pairs');
      for (let i = 0; i < 99; i++) sql.exec('INSERT INTO links(id,a,b,seen_a,seen_b) VALUES(?,?,?,?,?)', `capacity${i}`, `capacity-a${i}`, `capacity-b${i}`, Date.now(), Date.now());
    });
    const a = await connect(), b = await connect(), code = await begin(a, token()); expect(code.type).toBe('pair.code');
    await join(b, token(), code.code); await a.next(); a.send({ type: 'pair.reveal', publicKey: vectors.pubA }); await b.next();
    a.send({ type: 'pair.confirm' }); a.send({ type: 'unknown' }); expect((await a.next()).code).toBe('bad_request');
    await runInDurableObject(stub, (_instance: Relay, state: DurableObjectState) => { state.storage.sql.exec('INSERT INTO links(id,a,b,seen_a,seen_b) VALUES(?,?,?,?,?)', 'last', 'last-a', 'last-b', Date.now(), Date.now()); });
    b.send({ type: 'pair.confirm' }); expect((await a.next()).reason).toBe('cancelled'); expect((await b.next()).reason).toBe('cancelled');
    await runInDurableObject(stub, (_instance: Relay, state: DurableObjectState) => { expect(state.storage.sql.exec('SELECT * FROM links').toArray()).toHaveLength(100); expect(state.storage.sql.exec('SELECT * FROM pairs').toArray()).toHaveLength(0); });
    a.close(); b.close();
  });
  it('enforces capacity and rejects malformed and oversized frames', async () => {
    const ns = (env as any).RELAY; const stub = ns.get(ns.idFromName('relay'));
    await runInDurableObject(stub, (_instance: unknown, state: DurableObjectState) => { state.storage.sql.exec('DELETE FROM links'); for (let i = 0; i < 100; i++) state.storage.sql.exec('INSERT INTO links(id,a,b) VALUES(?,?,?)', `limit${i}`, `limit-a${i}`, `limit-b${i}`); });
    const a = await connect(); expect((await begin(a, token())).code).toBe('full');
    a.send({ type: 'hello', v: 9, token: token() }); expect((await a.next()).code).toBe('update_needed');
    a.send({ type: 'hello', v: 1, token: 'bad' }); expect((await a.next()).code).toBe('bad_request');
    a.ws.send('x'.repeat(8193)); expect((await a.next()).code).toBe('bad_request'); a.close();
  });
});
