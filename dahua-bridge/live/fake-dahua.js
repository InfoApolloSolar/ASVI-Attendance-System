/**
 * fake-dahua.js  -  pretends to be the Dahua face terminal, for testing without the device.
 * Sends a compressed (raw deflate) access event to the bridge, the way the Dahua does.
 *
 *   node fake-dahua.js <card> [face|cardonly|denied] ["YYYY-MM-DD HH:MM:SS"] [name]
 *   node fake-dahua.js 001002                         card + face, now
 *   node fake-dahua.js 001002 cardonly                card only (must be skipped)
 *   node fake-dahua.js 001002 face "2026-12-17 17:30:00"   late upload of yesterday's tap
 *
 * Bridge address: set BRIDGE=http://host:port (default http://localhost:5679)
 */
'use strict';
const http = require('http');
const zlib = require('zlib');

function send(card, kind = 'face', when = null, name = 'Test') {
  // Philippine wall-clock time -> real UTC seconds (the bridge adds 8 h back)
  const local = when ? Date.parse(when.replace(' ', 'T') + 'Z') : Date.now() + 8 * 3600 * 1000;
  const utc = Math.floor(local / 1000) - 8 * 3600;
  const event = {
    Code: 'AccessControl', Action: 'Pulse', Index: 0,
    Data: {
      UserID: 'D' + String(card).slice(-4), CardNo: String(card), CardName: name,
      UTC: utc, Method: kind === 'cardonly' ? 1 : 15, Type: 'Entry',
      Similarity: kind === 'face' ? 93 : 0,
      Status: kind === 'denied' ? 0 : 1, ErrorCode: kind === 'denied' ? 16 : 0,
    },
  };
  const body = zlib.deflateRawSync(Buffer.from(JSON.stringify(event)));
  const url = new URL(process.env.BRIDGE || 'http://localhost:5679');
  return new Promise((resolve, reject) => {
    const req = http.request({ host: url.hostname, port: url.port, path: '/NotificationInfo/TollgateInfo', method: 'POST',
      headers: { 'Content-Type': 'application/json', 'Content-Encoding': 'deflate', 'Content-Length': body.length } }, (res) => {
      res.resume(); res.on('end', () => resolve(res.statusCode));
    });
    req.on('error', reject);
    req.end(body);
  });
}

module.exports = { send };
if (require.main === module) {
  const [card, kind, when, name] = process.argv.slice(2);
  if (!card) { console.log('Usage: node fake-dahua.js <card> [face|cardonly|denied] ["YYYY-MM-DD HH:MM:SS"] [name]'); process.exit(1); }
  send(card, kind || 'face', when || null, name || 'Test')
    .then((code) => console.log(`sent card ${card} (${kind || 'face'}${when ? ', ' + when : ''}) -> bridge answered ${code}`))
    .catch((e) => { console.error('Bridge not reachable: ' + e.message + '. Is START_BRIDGE.bat running?'); process.exit(1); });
}
