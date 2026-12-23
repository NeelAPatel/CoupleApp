import { createECDH, createHash, hkdfSync, createCipheriv } from 'node:crypto';
import { writeFileSync } from 'node:fs';

const emoji = Array.from('🐶🐱🐭🐰🐻🐼🐸🐵🐔🐧🦆🦉🐴🦄🐝🦋🐌🐢🐍🐙🐠🐳🐘🦒🌵🌲🌴🍁🍄🌻🌹🌙⭐🔥🌈⛄🍎🍌🍉🍇🍓🍒🍍🥕🌽🍕🍔🍩🎂🍭⚽🏀🎸🎺🎲🎯🚗🚲🚀⛵🏠🔑🎈🎁');
const hash = (...parts) => createHash('sha256').update(Buffer.concat(parts)).digest();
const privateA = Buffer.alloc(32); privateA[31] = 1;
const privateB = Buffer.alloc(32); privateB[31] = 2;
const a = createECDH('prime256v1'), b = createECDH('prime256v1');
a.setPrivateKey(privateA); b.setPrivateKey(privateB);
const pubA = a.getPublicKey(), pubB = b.getPublicKey();
const shared = a.computeSecret(pubB), salt = hash(pubA, pubB);
const key = Buffer.from(hkdfSync('sha256', shared, salt, Buffer.from('couple-msg-v1'), 32));
const check = hash(Buffer.from('couple-check-v1'), pubA, pubB);
const id = '01234567-89ab-4cde-8f01-23456789abcd';
const nonce = Buffer.from('000102030405060708090a0b', 'hex');
const plaintext = JSON.stringify({ text: 'Hello 👋', sentAt: 1700000000000 });
const aad = Buffer.concat([Buffer.from('couple-msg-v1'), pubA, Buffer.from(id)]);
const cipher = createCipheriv('aes-256-gcm', key, nonce); cipher.setAAD(aad);
const box = Buffer.concat([nonce, cipher.update(plaintext, 'utf8'), cipher.final(), cipher.getAuthTag()]);
const tampered = Buffer.from(box); tampered[tampered.length - 1] ^= 1;
const b64 = b => b.toString('base64');
const vectors = { emoji, privateA: b64(privateA), privateB: b64(privateB), pubA: b64(pubA), pubB: b64(pubB), commitment: b64(hash(pubA)), shared: b64(shared), salt: b64(salt), key: b64(key), check: b64(check), chosenEmoji: [...check.subarray(0, 4)].map(n => emoji[n & 63]), id, nonce: b64(nonce), aad: b64(aad), plaintext, box: b64(box), tamperedBox: b64(tampered), textLimits: [
  { text: '', valid: false }, { text: 'a', valid: true }, { text: 'a'.repeat(150), valid: true }, { text: 'a'.repeat(151), valid: false },
  { text: '👨‍👩‍👧‍👦'.repeat(150), valid: false }, { text: '🇺🇸'.repeat(150), valid: true },
  { text: '👨‍👩‍👧‍👦'.repeat(80), valid: true }, { text: 'a' + '\u0301'.repeat(1000), valid: false }
] };
writeFileSync(new URL('../../shared/testvectors.json', import.meta.url), JSON.stringify(vectors, null, 2) + '\n');
