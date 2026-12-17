/**
 * dahua-bridge-test.js  -  ASVI Remote Attendance, TEST MODE
 *
 * Receives Dahua attendance pushes (same job as dahua-proxy.js), decodes them,
 * and shows what WOULD be saved to the attendance database.
 * It never connects to SQL Server: nothing is written to the real records.
 *
 * Saves next to this file:
 *   taps-log.csv   one line per tap received (accepted or skipped, with the reason)
 *   raw\           the exact body of every push, to check the device's data format
 * Live view: open http://localhost:5679/ in a browser on this PC.
 */
const http = require('http');
const zlib = require('zlib');
const fs = require('fs');
const path = require('path');

const PORT = 5679;
const DIR = __dirname;
const RAW_DIR = path.join(DIR, 'raw');
const LOG = path.join(DIR, 'taps-log.csv');
const MIN_GAP_MS = 60 * 1000;          // taps under 1 minute after time in are ignored (same as old n8n flow)
fs.mkdirSync(RAW_DIR, { recursive: true });
if (!fs.existsSync(LOG)) fs.writeFileSync(LOG, 'received_at,tap_time,user_id,card_no,name,similarity,status,error_code,result,would_save\r\n');

const days = {};      // key "YYYY-MM-DD|person" -> { in: ms, out: ms }
const recent = [];    // last 200 taps for the live page

function decompress(buf) {
  let best = null;
  for (const fn of [zlib.inflateRawSync, zlib.inflateSync, zlib.gunzipSync, zlib.unzipSync]) {
    try { const r = fn(buf); if (r && r.length > 10 && (!best || r.length > best.length)) best = r; } catch (e) {}
  }
  return best || buf;
}

function pickEvent(obj) {
  const d = obj.Data || obj.data || obj;
  const id = String(d.UserID || d.userId || obj.UserID || '').trim();
  const card = String(d.CardNo || d.cardNo || '').trim();
  if (!id && !card) return null;
  return {
    UserID: id, CardNo: card,
    CardName: String(d.CardName || d.cardName || ''),
    UTC: String(d.UTC || d.RealUTC || d.utc || ''),
    LocaleTime: String(d.LocaleTime || d.localeTime || ''),
    Code: String(obj.Code || d.Code || ''),
    Method: String(d.Method ?? ''),
    Similarity: Number(d.Similarity ?? 0),
    Status: Number(d.Status ?? 1),
    ErrorCode: Number(d.ErrorCode ?? 0),
  };
}

function parseEvent(text) {
  const ascii = text.replace(/[^\x20-\x7E\n\r\t]/g, ' ');
  for (const t of [text, ascii]) { try { const e = pickEvent(JSON.parse(t)); if (e) return e; } catch (e) {} }
  // multipart or several JSON blocks: try each {...} block
  for (const t of [text, ascii]) {
    for (const part of t.split(/--[^\r\n]+/)) {
      const s = part.indexOf('{'), e = part.lastIndexOf('}');
      if (s < 0 || e < 0) continue;
      try { const ev = pickEvent(JSON.parse(part.slice(s, e + 1))); if (ev) return ev; } catch (err) {}
    }
  }
  // key=value text (some Dahua firmware)
  const kv = (k) => (ascii.match(new RegExp('(?:^|[\\s.&"])' + k + '"?\\s*[:=]\\s*"?([^"&\\r\\n,}]+)', 'i')) || [])[1];
  if (kv('UserID') || kv('CardNo')) {
    return { UserID: (kv('UserID') || '').trim(), CardNo: (kv('CardNo') || '').trim(), CardName: kv('CardName') || '',
      UTC: kv('UTC') || kv('RealUTC') || '', LocaleTime: kv('LocaleTime') || '', Code: kv('Code') || '', Method: kv('Method') || '',
      Similarity: Number(kv('Similarity') || 0), Status: Number(kv('Status') ?? 1), ErrorCode: Number(kv('ErrorCode') || 0) };
  }
  return null;
}

// Dahua UTC field = Philippine wall-clock seconds on most firmware; LocaleTime is the safest when present.
function tapTime(ev) {
  const m = ev.LocaleTime.match(/(\d{4}-\d{2}-\d{2})[T ](\d{2}:\d{2}:\d{2})/);
  if (m) return { date: m[1], time: m[2], src: 'LocaleTime' };
  if (ev.UTC && ev.UTC !== '0') {
    const d = new Date((Number(ev.UTC) + 8 * 3600) * 1000); // as the old n8n flow did
    if (!isNaN(d)) { const s = d.toISOString(); return { date: s.slice(0, 10), time: s.slice(11, 19), src: 'UTC+8' }; }
  }
  const n = new Date(Date.now() + 8 * 3600 * 1000).toISOString();
  return { date: n.slice(0, 10), time: n.slice(11, 19), src: 'PC clock (device sent no time)' };
}

const csv = (v) => '"' + String(v ?? '').replace(/"/g, '""') + '"';

function handle(ev) {
  const when = tapTime(ev);
  const person = ev.UserID || ('card ' + ev.CardNo);
  let result, save = '';
  if (ev.Status !== 1 || ev.ErrorCode !== 0) result = 'SKIPPED: device denied access';
  else if (!(ev.Similarity > 0)) result = 'SKIPPED: card only, no face match';
  else {
    const key = when.date + '|' + person;
    const ms = Date.parse(when.date + 'T' + when.time + 'Z');
    const day = days[key];
    if (!day) {
      days[key] = { in: ms, out: ms };
      result = 'ACCEPTED';
      save = `TIME IN  -> REGISTER_EMPLOYEE_ATTENDANCE_IN (${person}, ${when.date} ${when.time}, out=same, 8:00-17:00, REGULAR DAY)`;
    } else if (ms - day.in < MIN_GAP_MS) {
      result = 'SKIPPED: repeat tap within 1 minute';
    } else {
      day.out = Math.max(day.out, ms);
      result = 'ACCEPTED';
      save = `TIME OUT -> REGISTER_EMPLOYEE_ATTENDACE_OUT (${person}, ${when.date} ${when.time}, day ${when.date})`;
    }
  }
  const row = { at: new Date().toLocaleString('en-PH'), tap: `${when.date} ${when.time}`, src: when.src, ...ev, person, result, save };
  recent.unshift(row); recent.length = Math.min(recent.length, 200);
  fs.appendFileSync(LOG, [row.at, row.tap, ev.UserID, ev.CardNo, ev.CardName, ev.Similarity, ev.Status, ev.ErrorCode, result, save].map(csv).join(',') + '\r\n');
  console.log(`[tap] ${row.tap} ${person} ${ev.CardName} | ${result}${save ? ' | ' + save : ''}`);
}

const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
function page() {
  const rows = recent.map((r) => `<tr class="${r.result.startsWith('ACC') ? 'ok' : 'sk'}"><td>${esc(r.tap)}</td><td>${esc(r.person)}</td><td>${esc(r.CardName)}</td><td>${esc(r.CardNo)}</td><td>${esc(r.Similarity)}</td><td>${esc(r.result)}</td><td>${esc(r.save)}</td></tr>`).join('');
  return `<!DOCTYPE html><html><head><meta charset="utf-8"><meta http-equiv="refresh" content="5"><title>Dahua test - ASVI</title>
<style>body{font:15px system-ui,sans-serif;margin:20px;color:#111}h1{font-size:22px;margin:0 0 4px}p{margin:0 0 14px;color:#555}
table{border-collapse:collapse;width:100%}th,td{padding:7px 9px;border-bottom:1px solid #ddd;text-align:left;font-size:14px}
th{background:#111;color:#fff}.ok td{background:#eaf7ee}.sk td{color:#888}</style></head><body>
<h1>Dahua tap test (TEST MODE: nothing is saved to the database)</h1>
<p>Listening on port ${PORT}. ${recent.length} taps so far. Page refreshes every 5 seconds. Full log: taps-log.csv</p>
<table><tr><th>Tap time</th><th>User ID</th><th>Name on device</th><th>Card no.</th><th>Face match</th><th>Result</th><th>Would save</th></tr>${rows || '<tr><td colspan="7">Waiting for the first tap...</td></tr>'}</table></body></html>`;
}

http.createServer((req, res) => {
  const chunks = [];
  req.on('data', (c) => chunks.push(c));
  req.on('end', () => {
    if (req.method === 'GET') { res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }); return res.end(page()); }
    const raw = Buffer.concat(chunks);
    const enc = req.headers['content-encoding'] || '';
    const body = enc && enc !== 'identity' ? decompress(raw) : raw;
    const stamp = new Date().toISOString().replace(/[:.]/g, '-');
    try {
      fs.writeFileSync(path.join(RAW_DIR, `${stamp}.txt`),
        `${req.method} ${req.url}\r\n${Object.entries(req.headers).map(([k, v]) => k + ': ' + v).join('\r\n')}\r\n\r\n` + body.toString('latin1'));
    } catch (e) {}
    const ev = parseEvent(body.toString('utf8'));
    if (ev) handle(ev);
    else console.log(`[push] ${req.method} ${req.url} ${body.length}b - not a tap (heartbeat or other event), kept in raw\\`);
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end('{"Result":true,"Message":"OK"}');
  });
}).listen(PORT, '0.0.0.0', () => {
  console.log('==============================================================');
  console.log(' ASVI Dahua bridge - TEST MODE (no database writes)');
  console.log(` Listening on port ${PORT}. Live view: http://localhost:${PORT}/`);
  console.log(' Tap a card + face on the Dahua device and watch this window.');
  console.log('==============================================================');
}).on('error', (e) => {
  console.error(e.code === 'EADDRINUSE'
    ? `Port ${PORT} is already in use - the old dahua-proxy may be running. Close it first (Task Manager > Node.js > End task).`
    : e.message);
});
