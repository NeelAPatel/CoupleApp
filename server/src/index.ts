export { Relay } from './relay';
interface Env { RELAY: DurableObjectNamespace }
export default {
  fetch(request: Request, env: Env): Promise<Response> | Response {
    if (new URL(request.url).pathname !== '/ws') return new Response('Not found', { status: 404 });
    if (request.headers.get('Upgrade')?.toLowerCase() !== 'websocket') return new Response('Expected WebSocket', { status: 426 });
    return env.RELAY.get(env.RELAY.idFromName('relay')).fetch(request);
  }
};
