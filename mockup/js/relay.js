const KEY = 'little-heart-demo-v1';
const initial = () => ({ paired:false, serverOnline:true, codes:[], offset:0, sides:[0,1].map(() => ({online:true, message:null, lastReceived:null, avatar:'🐻', timer:0, outgoing:null})) });
let state;
try { state = JSON.parse(localStorage.getItem(KEY)) || initial(); } catch { state = initial(); }
const listeners = new Set();
const save = () => { localStorage.setItem(KEY, JSON.stringify(state)); listeners.forEach(fn => fn()); };
export const now = () => Date.now() + state.offset;
export const get = () => state;
export const subscribe = fn => listeners.add(fn);
function deliver(side, msg) { const target = state.sides[side]; target.message = {...msg, received:now()}; target.lastReceived = now(); state.sides[1-side].outgoing.status = 'delivered'; }
// Protocol: create-code, pair, send, presence, clear, settings, unlink, clock.
export function relay(type, data = {}) {
 const {side} = data; const me = state.sides[side];
 switch(type) {
 case 'create-code': { const code = 'LOVE-' + Array.from({length:4}, () => 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'[Math.floor(Math.random()*32)]).join(''); state.codes = state.codes.filter(c => c.side !== side); state.codes.push({code, side, expires:now()+600000, used:false}); save(); return code; }
 case 'pair': { const c = state.codes.find(x => x.code === data.code.trim().toUpperCase()); if (!c || c.used || c.expires <= now() || c.side === side || state.paired) return 'Code is wrong, expired, used, or belongs to you.'; c.used=true; state.paired=true; break; }
 case 'instant': state.paired=true; state.codes=[]; break;
 case 'send': { const msg={text:data.text, sent:now()}; me.outgoing={...msg,status:'waiting'}; if(state.serverOnline !== false && state.sides[1-side].online) deliver(1-side,msg); break; }
 case 'presence': me.online=!me.online; if(me.online && state.serverOnline !== false && state.sides[1-side].outgoing?.status === 'waiting') deliver(side,state.sides[1-side].outgoing); break;
 case 'server': state.serverOnline=state.serverOnline === false; if(state.serverOnline) state.sides.forEach((s,i)=>{if(s.online && state.sides[1-i].outgoing?.status==='waiting') deliver(i,state.sides[1-i].outgoing);}); break;
 case 'clear': me.message=null; break;
 case 'settings': me[data.key]=data.value; break;
 case 'unlink': state.paired=false; state.codes=[]; state.sides.forEach(s => {s.message=null;s.outgoing=null;s.lastReceived=null;}); break;
 case 'clock': state.offset+=86400000; break;
 case 'reset': state=initial(); break;
 }
 expire(); save();
}
export function expire() { let changed=false; state.sides.forEach(s => {if(s.message && s.timer && now()-s.message.received >= s.timer) {s.message=null;changed=true;}}); if(changed) save(); }
