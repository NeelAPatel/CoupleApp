export type RelayEvent = 'pair.done' | 'connect' | 'disconnect' | 'message.stored' | 'message.delivered' | 'unlink' | 'error';
type Log = { event: RelayEvent; supportId?: string; id?: string; code?: string };

// Construct every record here so secrets or raw input cannot enter logs.
export function log(event: RelayEvent, fields: { supportId?: string; id?: string; code?: string } = {}) {
  const record: Log = { event };
  if (fields.supportId !== undefined) record.supportId = fields.supportId;
  if ((event === 'message.stored' || event === 'message.delivered') && fields.id !== undefined) record.id = fields.id;
  if (fields.code !== undefined) record.code = fields.code;
  console.log(record);
}
