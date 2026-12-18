/**
 * bridge.js  -  ASVI Remote Attendance, LIVE bridge
 *
 * Dahua face terminal  --(HTTP push, port 5679)-->  this program  -->  NUTECH_EMPLOYEE_DB
 *
 * A tap is saved only when the person used card + face (face matched).
 * The person is found by card number (Dahua CardNo = office RFID_Code).
 * Saving copies the office kiosk exactly:
 *   CHECK_TIMEIN -> no record today  -> REGISTER_EMPLOYEE_ATTENDANCE_IN  (time in)
 *                -> already timed in -> REGISTER_EMPLOYEE_ATTENDACE_OUT  (time out, later taps move it)
 * The tap's own date/time from the device is used, so late uploads land on the right day.
 * If the database can't be reached, taps wait in queue.jsonl and are retried every minute.
 *
 * Settings: config.json (copy config.example.json).  Status page: http://localhost:5679/
 */
'use strict';
const http = require('http');
const zlib = require('zlib');
const fs = require('fs');
const path = require('path');

const DIR = __dirname;
const CONFIG_FILE = path.join(DIR, 'config.json');
const QUEUE_FILE = path.join(DIR, 'queue.jsonl');
const LOG_FILE = path.join(DIR, 'taps-log.csv');
const RAW_DIR = path.join(DIR, 'raw');

const DEFAULTS = {
  port: 5679,
  dryRun: true,
  db: { server: 'localhost', database: 'NUTECH_EMPLOYEE_DB', user: '', password: '', driver: '' },
  utcOffsetHours: 8,
  minGapSeconds: 60,
  approvedTimeIn: '08:00',
  approvedTimeOut: '17:00',
  dayType: 'REGULAR DAY',
  allowedDeviceIPs: [],
  statusPageLocalOnly: true,
  saveRawBodies: true,
  retrySeconds: 60,
};

function loadConfig() {
  let user = {};
  if (fs.existsSync(CONFIG_FILE)) user = JSON.parse(fs.readFileSync(CONFIG_FILE, 'utf8').replace(/^\uFEFF/, ''));
  return { ...DEFAULTS, ...user, db: { ...DEFAULTS.db, ...(user.db || {}) } };
}

/* ------------------------------------------------------------------ parsing (same as the test bridge) */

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
    Similarity: Number(d.Similarity ?? 0),
    Status: Number(d.Status ?? 1),
    ErrorCode: Number(d.ErrorCode ?? 0),
  };
}

function parseEvent(text) {
  const ascii = text.replace(/[^\x20-\x7E\n\r\t]/g, ' ');
  for (const t of [text, ascii]) { try { const e = pickEvent(JSON.parse(t)); if (e) return e; } catch (e) {} }
  for (const t of [text, ascii]) {
    for (const part of t.split(/--[^\r\n]+/)) {
      const s = part.indexOf('{'), e = part.lastIndexOf('}');
      if (s < 0 || e < 0) continue;
      try { const ev = pickEvent(JSON.parse(part.slice(s, e + 1))); if (ev) return ev; } catch (err) {}
    }
  }
  const kv = (k) => (ascii.match(new RegExp('(?:^|[\\s.&"])' + k + '"?\\s*[:=]\\s*"?([^"&\\r\\n,}]+)', 'i')) || [])[1];
  if (kv('UserID') || kv('CardNo')) {
    return { UserID: (kv('UserID') || '').trim(), CardNo: (kv('CardNo') || '').trim(), CardName: kv('CardName') || '',
      UTC: kv('UTC') || kv('RealUTC') || '', LocaleTime: kv('LocaleTime') || '',
      Similarity: Number(kv('Similarity') || 0), Status: Number(kv('Status') ?? 1), ErrorCode: Number(kv('ErrorCode') || 0) };
  }
  return null;
}

/** Tap time as Philippine wall clock: { date: 'YYYY-MM-DD', time: 'HH:MM:SS', src } */
function tapTime(ev, offsetHours) {
  const m = ev.LocaleTime.match(/(\d{4}-\d{2}-\d{2})[T ](\d{2}:\d{2}:\d{2})/);
  if (m) return { date: m[1], time: m[2], src: 'LocaleTime' };
  if (ev.UTC && ev.UTC !== '0' && !isNaN(Number(ev.UTC))) {
    const s = new Date((Number(ev.UTC) + offsetHours * 3600) * 1000).toISOString();
    return { date: s.slice(0, 10), time: s.slice(11, 19), src: 'UTC+' + offsetHours };
  }
  const n = new Date(Date.now() + offsetHours * 3600 * 1000).toISOString();
  return { date: n.slice(0, 10), time: n.slice(11, 19), src: 'PC clock (device sent no time)' };
}

/* ------------------------------------------------------------------ card number matching */

const norm = (s) => String(s ?? '').toUpperCase().replace(/[\s:\-]/g, '').replace(/^0+(?=.)/, '');

function reverseBytes(hex) {
  const h = hex.length % 2 ? '0' + hex : hex;
  return h.match(/../g).reverse().join('');
}

/**
 * Other ways the same card is often written. Readers differ: decimal vs hex,
 * reversed byte order, or only the last 3 bytes (Wiegand 26, also as facility+card).
 * Returns [ [form, label], ... ] without the exact form.
 */
function cardForms(cardNo) {
  const s = String(cardNo ?? '').toUpperCase().replace(/[\s:\-]/g, '');
  const out = new Map();
  const add = (v, label) => { const n = norm(v); if (n && !out.has(n)) out.set(n, label); };
  const fromValue = (v, tag) => {
    const hex = v.toString(16).toUpperCase();
    const rev = BigInt('0x' + reverseBytes(hex));
    add(v.toString(10), tag + ' as decimal');
    add(hex, tag + ' as hex');
    add(rev.toString(10), tag + ' reversed bytes, decimal');
    add(rev.toString(16), tag + ' reversed bytes, hex');
    for (const [w, wtag] of [[v, tag], [rev, tag + ' reversed']]) {
      const low = w & 0xFFFFFFn;
      add(low.toString(10), wtag + ', last 3 bytes, decimal');
      add(String((low >> 16n) & 0xFFn).padStart(3, '0') + String(low & 0xFFFFn).padStart(5, '0'), wtag + ', facility+card');
    }
  };
  if (!s || s.length > 20) return [];
  if (/^[0-9]+$/.test(s)) fromValue(BigInt(s), 'decimal');
  if (/^[0-9A-F]+$/.test(s)) fromValue(BigInt('0x' + s), 'hex');
  out.delete(norm(s));
  return [...out.entries()];
}

/**
 * Find the employee for a card. Exact match first; other forms only if there is no exact match.
 * employees: [{ Employee_ID, Name, RFID_Code }]
 * Returns { emp, how } or { error }.
 */
function matchCard(cardNo, employees) {
  const exact = employees.filter((e) => norm(e.RFID_Code) === norm(cardNo) && norm(cardNo));
  if (exact.length === 1) return { emp: exact[0], how: 'exact' };
  if (exact.length > 1) return { error: 'CARD ON 2+ PEOPLE: ' + exact.map((e) => e.Employee_ID).join(', ') };
  const byForm = new Map();
  for (const [form, label] of cardForms(cardNo)) {
    for (const e of employees) if (norm(e.RFID_Code) === form && !byForm.has(e.Employee_ID)) byForm.set(e.Employee_ID, { emp: e, how: label });
  }
  if (byForm.size === 1) return [...byForm.values()][0];
  if (byForm.size > 1) return { error: 'UNSURE: card fits ' + [...byForm.keys()].join(', ') };
  return { error: 'NOT FOUND: no active employee has this card' };
}

/* ------------------------------------------------------------------ database */

const ODBC_DRIVERS = ['ODBC Driver 18 for SQL Server', 'ODBC Driver 17 for SQL Server', 'SQL Server Native Client 11.0', 'SQL Server'];

class Db {
  constructor(cfg) { this.cfg = cfg; this.pool = null; this.sql = null; this.lastError = ''; this.employees = null; this.employeesAt = 0; }

  async connect() {
    if (this.pool && this.pool.connected) return this.pool;
    if (!this.sql) this.sql = require('mssql/msnodesqlv8');
    const c = this.cfg;
    const auth = c.user ? `Uid=${c.user};Pwd={${String(c.password).replace(/}/g, '}}')}};` : 'Trusted_Connection=yes;';
    const drivers = c.driver ? [c.driver] : ODBC_DRIVERS;
    let err;
    for (const d of drivers) {
      const extra = d.startsWith('ODBC Driver 18') ? 'Encrypt=no;' : '';
      try {
        const pool = new this.sql.ConnectionPool({
          connectionString: `Driver={${d}};Server=${c.server};Database=${c.database};${auth}${extra}`,
          pool: { max: 2 },
        });
        pool.on('error', () => {});
        await pool.connect();
        this.pool = pool; this.driver = d; this.lastError = '';
        return pool;
      } catch (e) { err = e; }
    }
    this.lastError = err ? err.message : 'no ODBC driver';
    throw err || new Error('no ODBC driver');
  }

  async activeEmployees() {
    if (this.employees && Date.now() - this.employeesAt < 60 * 1000) return this.employees;
    const pool = await this.connect();
    const r = await pool.request().query(
      "SELECT Employee_ID, Firstname, Lastname, RFID_Code FROM dbo.TBL_EMPLOYEE_INFORMATION " +
      "WHERE Employee_Status = 'ACTIVE' AND RFID_Code IS NOT NULL AND LTRIM(RTRIM(RFID_Code)) <> ''");
    this.employees = r.recordset.map((e) => ({ Employee_ID: e.Employee_ID, RFID_Code: e.RFID_Code, Name: `${e.Firstname || ''} ${e.Lastname || ''}`.trim() }));
    this.employeesAt = Date.now();
    return this.employees;
  }

  /** The saved row for that person and day, or null. Times as 'YYYY-MM-DD HH:MM:SS'. */
  async dayRecord(empId, date) {
    const pool = await this.connect();
    const r = await pool.request()
      .input('Employee_ID', this.sql.VarChar(100), empId)
      .input('Date', this.sql.VarChar(10), date)
      .query("SELECT TOP 1 CONVERT(varchar(19), Time_In_Date, 120) AS TimeIn, CONVERT(varchar(19), Time_Out_Date, 120) AS TimeOut " +
             "FROM dbo.TBL_EMPLOYEE_ATTENDANCE WHERE Employee_ID = @Employee_ID AND CONVERT(date, Time_In_Date) = CONVERT(date, @Date, 23)");
    return r.recordset[0] || null;
  }

  async checkTimeIn(empId, date) {
    const pool = await this.connect();
    const r = await pool.request()
      .input('Employee_ID', this.sql.VarChar(100), empId)
      .input('Date', this.sql.VarChar(10), date)
      .execute('CHECK_TIMEIN');
    return Number(r.recordset[0].HasRecord) === 1;
  }

  async timeIn(empId, stamp, app) {
    const pool = await this.connect();
    await pool.request()
      .input('Employee_ID', this.sql.VarChar(100), empId)
      .input('Time_In_Date', this.sql.VarChar(19), stamp)
      .input('Time_Out_Date', this.sql.VarChar(19), stamp)
      .input('Approved_Time_In', this.sql.VarChar(8), app.approvedTimeIn)
      .input('Approved_Time_Out', this.sql.VarChar(8), app.approvedTimeOut)
      .input('Day_Type', this.sql.VarChar(100), app.dayType)
      .execute('REGISTER_EMPLOYEE_ATTENDANCE_IN');
  }

  async timeOut(empId, stamp, date) {
    const pool = await this.connect();
    await pool.request()
      .input('Employee_ID', this.sql.VarChar(100), empId)
      .input('Time_Out_Date', this.sql.VarChar(19), stamp)
      .input('Date', this.sql.VarChar(10), date)
      .execute('REGISTER_EMPLOYEE_ATTENDACE_OUT'); // misspelled in the database: keep it
  }

  async close() { if (this.pool) { try { await this.pool.close(); } catch (e) {} this.pool = null; } }
}

/* ------------------------------------------------------------------ the bridge */

const csv = (v) => '"' + String(v ?? '').replace(/"/g, '""') + '"';
const isoStamp = (date, time) => `${date}T${time}`;          // unambiguous for SQL Server datetime
const ms = (s) => Date.parse(s.replace(' ', 'T') + 'Z');

class Bridge {
  constructor(cfg, db) {
    this.cfg = cfg; this.db = db;
    this.queue = []; this.busy = false; this.waitingSince = 0;
    this.recent = [];
    this.lastSeen = new Map();            // card|date -> ms of last accepted tap (quick repeat guard)
    if (!fs.existsSync(LOG_FILE)) fs.writeFileSync(LOG_FILE, 'received_at,tap_time,card_no,name_on_device,employee_id,employee_name,matched_by,similarity,result,saved\r\n');
    this.loadQueue();
  }

  loadQueue() {
    if (!fs.existsSync(QUEUE_FILE)) return;
    this.queue = fs.readFileSync(QUEUE_FILE, 'utf8').split(/\r?\n/).filter(Boolean).map((l) => { try { return JSON.parse(l); } catch (e) { return null; } }).filter(Boolean);
  }
  saveQueue() {
    if (this.queue.length) fs.writeFileSync(QUEUE_FILE, this.queue.map((t) => JSON.stringify(t)).join('\n') + '\n');
    else if (fs.existsSync(QUEUE_FILE)) fs.unlinkSync(QUEUE_FILE);
  }

  record(tap, emp, how, result, saved) {
    const row = { at: new Date().toLocaleString('en-PH'), tap: `${tap.date} ${tap.time}`, src: tap.src, card: tap.CardNo, devName: tap.CardName,
      empId: emp ? emp.Employee_ID : '', empName: emp ? emp.Name : '', how: how || '', sim: tap.Similarity, result, saved: saved || '' };
    this.recent.unshift(row); this.recent.length = Math.min(this.recent.length, 200);
    fs.appendFileSync(LOG_FILE, [row.at, row.tap, row.card, row.devName, row.empId, row.empName, row.how, row.sim, result, row.saved].map(csv).join(',') + '\r\n');
    console.log(`[tap] ${row.tap} card ${row.card} ${row.empId ? '= ' + row.empId + ' ' + row.empName + ' ' : ''}| ${result}${saved ? ' | ' + saved : ''}`);
  }

  /** A push from the device. Quick checks here; database work goes through the queue. */
  receive(ev) {
    const t = tapTime(ev, this.cfg.utcOffsetHours);
    const tap = { ...ev, date: t.date, time: t.time, src: t.src, receivedAt: Date.now() };
    if (ev.Status !== 1 || ev.ErrorCode !== 0) return this.record(tap, null, '', 'SKIPPED: device denied access');
    if (!(ev.Similarity > 0)) return this.record(tap, null, '', 'SKIPPED: card only, no face match');
    if (!ev.CardNo) return this.record(tap, null, '', 'SKIPPED: no card number in the event');
    const key = norm(ev.CardNo) + '|' + t.date;
    const tms = ms(`${t.date} ${t.time}`);
    const last = this.lastSeen.get(key);
    if (last !== undefined && Math.abs(tms - last) < this.cfg.minGapSeconds * 1000) return this.record(tap, null, '', 'SKIPPED: repeat tap within 1 minute');
    this.lastSeen.set(key, tms);
    this.queue.push(tap); this.saveQueue();
    this.work();
  }

  async work() {
    if (this.busy) return;
    this.busy = true;
    try {
      while (this.queue.length) {
        try {
          await this.save(this.queue[0]);
        } catch (e) {
          this.db.lastError = e.message;
          if (!this.waitingSince) {
            this.waitingSince = Date.now();
            console.log(`[db] can't save now (${e.message.split('\n')[0]}). ${this.queue.length} tap(s) wait in queue.jsonl; retry every ${this.cfg.retrySeconds}s.`);
          }
          await this.db.close();
          return;
        }
        this.queue.shift(); this.saveQueue();
        if (this.waitingSince) { console.log('[db] connected again, queue moving.'); this.waitingSince = 0; }
      }
    } finally { this.busy = false; }
  }

  /** Throws only when the database can't be used (the tap then stays in the queue). */
  async save(tap) {
    const employees = await this.db.activeEmployees();
    const m = matchCard(tap.CardNo, employees);
    if (m.error) return this.record(tap, null, '', m.error);
    const emp = m.emp, stamp = `${tap.date} ${tap.time}`, dry = this.cfg.dryRun ? 'DRY RUN (not saved): ' : '';
    const has = await this.db.checkTimeIn(emp.Employee_ID, tap.date);
    if (!has) {
      if (!this.cfg.dryRun) await this.db.timeIn(emp.Employee_ID, isoStamp(tap.date, tap.time), this.cfg);
      return this.record(tap, emp, m.how, dry + 'TIME IN', `REGISTER_EMPLOYEE_ATTENDANCE_IN ${emp.Employee_ID} ${stamp}`);
    }
    const day = await this.db.dayRecord(emp.Employee_ID, tap.date);
    const t = ms(stamp);
    if (day && t < ms(day.TimeIn)) return this.record(tap, emp, m.how, `SKIPPED: earlier than saved time in (${day.TimeIn.slice(11)}), left as is`);
    if (day && t - ms(day.TimeIn) < this.cfg.minGapSeconds * 1000) return this.record(tap, emp, m.how, 'SKIPPED: repeat tap within 1 minute of time in');
    if (day && day.TimeOut && t <= ms(day.TimeOut) && day.TimeOut !== day.TimeIn) return this.record(tap, emp, m.how, `SKIPPED: older than saved time out (${day.TimeOut.slice(11)})`);
    if (!this.cfg.dryRun) await this.db.timeOut(emp.Employee_ID, isoStamp(tap.date, tap.time), tap.date);
    return this.record(tap, emp, m.how, dry + 'TIME OUT', `REGISTER_EMPLOYEE_ATTENDACE_OUT ${emp.Employee_ID} ${stamp}`);
  }

  page() {
    const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const cls = (r) => /^TIME|^DRY/.test(r.result) ? 'ok' : /^NOT FOUND|^UNSURE|^CARD ON/.test(r.result) ? 'bad' : 'sk';
    const rows = this.recent.map((r) => `<tr class="${cls(r)}"><td>${esc(r.tap)}</td><td>${esc(r.card)}</td><td>${esc(r.devName)}</td><td>${esc(r.empId)}</td><td>${esc(r.empName)}</td><td>${esc(r.how)}</td><td>${esc(r.sim)}</td><td><b>${esc(r.result)}</b></td></tr>`).join('');
    const dbState = this.waitingSince ? `<span class="warn">NOT CONNECTED: ${esc(this.db.lastError.split('\n')[0])}</span>` : (this.db.pool ? 'connected' : 'not used yet');
    return `<!DOCTYPE html><html><head><meta charset="utf-8"><meta http-equiv="refresh" content="5"><title>Dahua bridge - ASVI</title>
<style>body{font:15px system-ui,sans-serif;margin:20px;color:#111}h1{font-size:22px;margin:0 0 6px;color:#082B51}p{margin:0 0 6px;color:#444}
table{border-collapse:collapse;width:100%;margin-top:12px}th,td{padding:7px 9px;border-bottom:1px solid #ddd;text-align:left;font-size:14px}
th{background:#082B51;color:#fff}.ok td{background:#eaf7ee}.bad td{background:#fdecec}.sk td{color:#888}.warn{color:#b00020;font-weight:bold}
.dry{background:#F6B719;color:#082B51;padding:2px 8px;border-radius:3px;font-weight:bold}</style></head><body>
<h1>Apollo Solar Ventures Inc. - Dahua bridge ${this.cfg.dryRun ? '<span class="dry">DRY RUN: nothing is saved</span>' : ''}</h1>
<p>Port ${this.cfg.port} &middot; Database <b>${esc(this.cfg.db.database)}</b> on ${esc(this.cfg.db.server)}: ${dbState}</p>
<p>Taps waiting to be saved: <b>${this.queue.length}</b> &middot; Page refreshes every 5 seconds &middot; Full log: taps-log.csv</p>
<table><tr><th>Tap time</th><th>Card no.</th><th>Name on device</th><th>Employee ID</th><th>Name in office system</th><th>Card matched by</th><th>Face</th><th>Result</th></tr>
${rows || '<tr><td colspan="8">Waiting for the first tap...</td></tr>'}</table></body></html>`;
  }
}

/* ------------------------------------------------------------------ HTTP */

function start() {
  const cfg = loadConfig();
  if (cfg.saveRawBodies) fs.mkdirSync(RAW_DIR, { recursive: true });
  const db = new Db(cfg.db);
  const bridge = new Bridge(cfg, db);
  const ipOf = (req) => String(req.socket.remoteAddress || '').replace(/^::ffff:/, '');
  const isLocal = (ip) => ip === '127.0.0.1' || ip === '::1';

  const server = http.createServer((req, res) => {
    const ip = ipOf(req);
    const chunks = []; let size = 0;
    req.on('data', (c) => { size += c.length; if (size <= 5 * 1024 * 1024) chunks.push(c); });
    req.on('end', () => {
      if (req.method === 'GET') {
        if (cfg.statusPageLocalOnly && !isLocal(ip)) { res.writeHead(403); return res.end('Status page: open it on this PC (http://localhost:' + cfg.port + '/)'); }
        res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }); return res.end(bridge.page());
      }
      if (cfg.allowedDeviceIPs.length && !cfg.allowedDeviceIPs.includes(ip) && !isLocal(ip)) {
        console.log(`[push] refused from ${ip} (not in allowedDeviceIPs)`);
        res.writeHead(403); return res.end();
      }
      const raw = Buffer.concat(chunks);
      const enc = req.headers['content-encoding'] || '';
      const body = enc && enc !== 'identity' ? decompress(raw) : raw;
      if (cfg.saveRawBodies) {
        try {
          fs.writeFileSync(path.join(RAW_DIR, new Date().toISOString().replace(/[:.]/g, '-') + '.txt'),
            `${req.method} ${req.url} from ${ip}\r\n${Object.entries(req.headers).map(([k, v]) => k + ': ' + v).join('\r\n')}\r\n\r\n` + body.toString('latin1'));
        } catch (e) {}
      }
      const ev = parseEvent(body.toString('utf8'));
      if (ev) bridge.receive(ev);
      else console.log(`[push] ${req.method} ${req.url} ${body.length}b from ${ip} - not a tap (heartbeat or other event)`);
      res.writeHead(200, { 'Content-Type': 'application/json' });
      res.end('{"Result":true,"Message":"OK"}');
    });
  });

  server.listen(cfg.port, '0.0.0.0', () => {
    console.log('==============================================================');
    console.log(' ASVI Dahua bridge - LIVE' + (cfg.dryRun ? '  (DRY RUN: nothing is saved)' : ''));
    console.log(` Database: ${cfg.db.database} on ${cfg.db.server} (${cfg.db.user ? 'SQL login ' + cfg.db.user : 'Windows login'})`);
    console.log(` Listening on port ${cfg.port}. Status page: http://localhost:${cfg.port}/`);
    if (bridge.queue.length) console.log(` ${bridge.queue.length} tap(s) from before are waiting in queue.jsonl.`);
    console.log(' Keep this window open. Close it to stop the bridge.');
    console.log('==============================================================');
    db.activeEmployees().then((e) => console.log(`[db] connected (${db.driver}). ${e.length} active staff with a card.`))
      .catch((e) => console.log(`[db] NOT connected: ${e.message.split('\n')[0]}`));
    bridge.work();
  }).on('error', (e) => {
    console.error(e.code === 'EADDRINUSE'
      ? `Port ${cfg.port} is already in use: the test bridge or the old dahua-proxy may be running. Close it first.`
      : e.message);
    process.exit(1);
  });

  setInterval(() => bridge.work(), cfg.retrySeconds * 1000).unref();
  return { server, bridge, db };
}

module.exports = { parseEvent, tapTime, cardForms, matchCard, norm, decompress };
if (require.main === module) start();
