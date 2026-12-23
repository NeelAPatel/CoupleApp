const b64 = /^(?:[A-Za-z0-9+/]{4})*(?:[A-Za-z0-9+/]{2}==|[A-Za-z0-9+/]{3}=)?$/;
export function bytes(value: unknown, length?: number): value is string {
  if (typeof value !== 'string' || !b64.test(value)) return false;
  try {
    const decoded = atob(value);
    return btoa(decoded) === value && (length === undefined || decoded.length === length);
  } catch { return false; }
}
export function publicKey(value: unknown): value is string {
  return bytes(value, 65) && atob(value).charCodeAt(0) === 4;
}
export async function validPoint(value: string): Promise<boolean> {
  try {
    await crypto.subtle.importKey('raw', Uint8Array.from(atob(value), c => c.charCodeAt(0)), { name: 'ECDH', namedCurve: 'P-256' }, false, []);
    return true;
  } catch { return false; }
}
export function uuid(value: unknown): value is string {
  return typeof value === 'string' && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(value);
}
export async function tokenHash(token: string): Promise<string> {
  const raw = Uint8Array.from(atob(token), c => c.charCodeAt(0));
  const digest = await crypto.subtle.digest('SHA-256', raw);
  return Array.from(new Uint8Array(digest), n => n.toString(16).padStart(2, '0')).join('');
}
export function randomCode(): string {
  const alphabet = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
  let result = '';
  while (result.length < 8) {
    const values = crypto.getRandomValues(new Uint8Array(16));
    for (const n of values) if (n < 248 && result.length < 8) result += alphabet[n % alphabet.length];
  }
  return result;
}
