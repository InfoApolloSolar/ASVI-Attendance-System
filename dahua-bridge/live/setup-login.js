/**
 * setup-login.js  -  one-time setup on the PC that has the database.
 * Creates the SQL login "dahua_bridge" that can ONLY:
 *   - run CHECK_TIMEIN, REGISTER_EMPLOYEE_ATTENDANCE_IN, REGISTER_EMPLOYEE_ATTENDACE_OUT
 *   - read Employee_ID, names, RFID_Code, Employee_Status (no pay, no IDs, no photos)
 *   - read Employee_ID, Time_In_Date, Time_Out_Date of attendance
 * It makes a random password and writes it into config.json (never shown, never uploaded).
 * Run it with an account that is SQL Server admin (normally the Windows user of that PC).
 *
 *   node setup-login.js "localhost\SQLEXPRESS"     (server name; default: localhost)
 */
'use strict';
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const sql = require('mssql/msnodesqlv8');

const server = process.argv[2] || 'localhost';
const database = 'NUTECH_EMPLOYEE_DB';
const CONFIG = path.join(__dirname, 'config.json');
const DRIVERS = ['ODBC Driver 18 for SQL Server', 'ODBC Driver 17 for SQL Server', 'SQL Server Native Client 11.0', 'SQL Server'];

(async () => {
  let pool, driver;
  for (const d of DRIVERS) {
    try {
      pool = await new sql.ConnectionPool({ connectionString: `Driver={${d}};Server=${server};Database=${database};Trusted_Connection=yes;${d.includes('18') ? 'Encrypt=no;' : ''}` }).connect();
      driver = d; break;
    } catch (e) { pool = null; }
  }
  if (!pool) throw new Error(`Can't open ${database} on ${server} with this Windows account.`);

  // letters + digits only: safe inside the SQL text below
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789';
  const password = Array.from(crypto.randomBytes(24), (b) => chars[b % chars.length]).join('') + 'a7Q';

  const batch = `
IF SUSER_ID('dahua_bridge') IS NULL
  CREATE LOGIN dahua_bridge WITH PASSWORD = '${password}', CHECK_POLICY = ON, DEFAULT_DATABASE = [${database}];
ELSE
  ALTER LOGIN dahua_bridge WITH PASSWORD = '${password}';
IF DATABASE_PRINCIPAL_ID('dahua_bridge') IS NULL CREATE USER dahua_bridge FOR LOGIN dahua_bridge;
IF DATABASE_PRINCIPAL_ID('dahua_bridge_role') IS NULL CREATE ROLE dahua_bridge_role;
GRANT EXECUTE ON dbo.CHECK_TIMEIN TO dahua_bridge_role;
GRANT EXECUTE ON dbo.REGISTER_EMPLOYEE_ATTENDANCE_IN TO dahua_bridge_role;
GRANT EXECUTE ON dbo.REGISTER_EMPLOYEE_ATTENDACE_OUT TO dahua_bridge_role;
GRANT SELECT ON dbo.TBL_EMPLOYEE_INFORMATION (Employee_ID, Firstname, Lastname, RFID_Code, Employee_Status) TO dahua_bridge_role;
GRANT SELECT ON dbo.TBL_EMPLOYEE_ATTENDANCE (Employee_ID, Time_In_Date, Time_Out_Date) TO dahua_bridge_role;
ALTER ROLE dahua_bridge_role ADD MEMBER dahua_bridge;`;
  await pool.request().batch(batch);
  await pool.close();

  const cfg = fs.existsSync(CONFIG) ? JSON.parse(fs.readFileSync(CONFIG, 'utf8'))
    : JSON.parse(fs.readFileSync(path.join(__dirname, 'config.example.json'), 'utf8'));
  cfg.db = { ...(cfg.db || {}), server, database, user: 'dahua_bridge', password, driver };
  fs.writeFileSync(CONFIG, JSON.stringify(cfg, null, 2));
  console.log(`Done. Login "dahua_bridge" is ready on ${server}, and config.json now uses it.`);
  console.log('Note: SQL Server must allow SQL logins ("SQL Server and Windows Authentication mode").');
})().catch((e) => { console.error('Setup failed: ' + e.message); process.exit(1); });
