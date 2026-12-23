import { describe, it, expect } from 'vitest';
import { createECDH, createHash, hkdfSync, createDecipheriv } from 'node:crypto';
import vectors from '../../shared/testvectors.json';

describe('shared vectors', () => {
  it('recomputes the key agreement, check and authenticated message', () => {
    const from = (s: string) => Buffer.from(s, 'base64');
    const hash = (...parts: Buffer[]) => createHash('sha256').update(Buffer.concat(parts)).digest();
    const a = createECDH('prime256v1'), b = createECDH('prime256v1');
    a.setPrivateKey(from(vectors.privateA)); b.setPrivateKey(from(vectors.privateB));
    expect(a.getPublicKey()).toEqual(from(vectors.pubA)); expect(b.getPublicKey()).toEqual(from(vectors.pubB));
    expect(hash(a.getPublicKey())).toEqual(from(vectors.commitment));
    const shared = a.computeSecret(b.getPublicKey()); expect(shared).toEqual(b.computeSecret(a.getPublicKey())); expect(shared).toEqual(from(vectors.shared));
    const salt = hash(a.getPublicKey(), b.getPublicKey()); expect(salt).toEqual(from(vectors.salt));
    const key = Buffer.from(hkdfSync('sha256', shared, salt, Buffer.from('couple-msg-v1'), 32)); expect(key).toEqual(from(vectors.key));
    const check = hash(Buffer.from('couple-check-v1'), a.getPublicKey(), b.getPublicKey()); expect(check).toEqual(from(vectors.check));
    expect([...check.subarray(0, 4)].map(n => vectors.emoji[n & 63])).toEqual(vectors.chosenEmoji);
    expect(new Set(vectors.emoji).size).toBe(64); expect(vectors.emoji.every(e => [...e].length === 1)).toBe(true);
    const aad = Buffer.concat([Buffer.from('couple-msg-v1'), a.getPublicKey(), Buffer.from(vectors.id)]); expect(aad).toEqual(from(vectors.aad));
    const open = (encoded: string) => { const box = from(encoded); const decipher = createDecipheriv('aes-256-gcm', key, box.subarray(0, 12)); decipher.setAAD(aad); decipher.setAuthTag(box.subarray(-16)); return Buffer.concat([decipher.update(box.subarray(12, -16)), decipher.final()]).toString(); };
    expect(from(vectors.box).subarray(0, 12)).toEqual(from(vectors.nonce)); expect(open(vectors.box)).toBe(vectors.plaintext); expect(() => open(vectors.tamperedBox)).toThrow();
  });
  it('checks grapheme and byte limits', () => {
    const segmenter = new Intl.Segmenter('en', { granularity: 'grapheme' });
    for (const { text, valid } of vectors.textLimits) { const count = [...segmenter.segment(text)].length; expect(count >= 1 && count <= 150 && new TextEncoder().encode(text).length <= 2000).toBe(valid); }
  });
});
