# CLAUDE.md — ASVI Remote Attendance Monitoring

Handoff notes from the claude.ai session of 17 Dec 2026. Read this first; it is the project's memory.

## The person and the goal
- Owner: Bernard P. Jocson (Apollo Solar Ventures Inc. / NUTECH). Businessman, not a programmer: explain in plain words, give click-by-click steps, keep answers short and visual.
- Company name in outputs: **Apollo Solar Ventures Inc.** (short: **ASVI**).
- Goal: staff working at project sites tap **RFID card + face** on a **Dahua face terminal**, and the tap is saved into the **existing office attendance system** as a normal time in / time out. They then don't need to come to the office.
- Decided: drop the old Flutter app, Airtable and ngrok. Keep the existing office system. n8n is now **n8n Cloud** (not local).

## Existing system (reverse-engineered with REA + source code)
Two VB.NET WinForms programs, .NET 4.0, Visual Studio 2010 project (ToolsVersion 4.0, VB language version 10: no string interpolation, no `?.`, no NameOf).
- **Employee Management System** (admin/office app, "the dashboard"): employees, departments, positions, payroll, holidays, overtime requests, reports (Crystal Reports), system log. Desktop shortcut "nutechprotectttt" → `C:\Users\Admin\Desktop\Nutech Systems\Employee Management System\bin\Debug\Employee Management System.exe`.
- **Attendance Monitoring System** (tapping kiosk): RFID card + DigitalPersona fingerprint (DPFP SDK).
- UI library: Guna.UI2 (old reference HintPath points to a Downloads folder; the DLL is in bin\Debug).
- Full original source + compiled .exe: Google Drive (info@apollosolarventures.com), folder "ASVI REMOTE ATTENDANCE MONITORING / Nutech Systems". Not in this repo on purpose.
- REA (npm `rea-agents`) check: every stored procedure in the running .exe matches the source.

## Database
- SQL Server, database **NUTECH_EMPLOYEE_DB**, on `localhost` of the PC that runs the office app (`bin\Debug\server_config.ini`). Windows login works on that PC.
- Every DB call is a **stored procedure** (52 total). Full schema + procedure code: `database/NUTECH_DB_SCHEMA_2026-12-17.txt`.
- Key tables (row counts on 17 Dec 2026):
  - `TBL_EMPLOYEE_ATTENDANCE` (11,698): Employee_ID, Time_In_Date, Time_Out_Date (datetime), Day_Type, Approved_Time_In, Approved_Time_Out (time). One row per person per day. No primary key; the day is matched on Time_In_Date.
  - `TBL_EMPLOYEE_INFORMATION` (131): key Employee_ID; names, Position, Department, RFID_Code, Employee_Status ('ACTIVE'), pay fields.
  - `TBL_EMPLOYEE_AUTHENTICATION` (125): fingerprint per Employee_ID. **6 employees have none.**
  - Others: DEPARTMENT (3), POSITION_INFORMATION (27), HOLIDAY_INFORMATION, HOLIDAY_COMPUTATION, DEDUCTION_INFORMATION, EMPLOYEE_LIABILITY, OVERTIME_REQUEST, APPROVED_OVERTIME, ADMINISTRATOR_ACCOUNT, SYSTEM_LOGS.

## How a tap is saved today (kiosk logic — the bridge must copy this)
1. Card → `RETRIEVE_EMPLOYEEINFO_BY_ID(@RFID_Code)` → Employee_ID + fingerprint. **This INNER JOINs the fingerprint table, so the 6 people without a fingerprint are not found.** The bridge must instead look up `TBL_EMPLOYEE_INFORMATION` by RFID_Code (active staff), read-only.
2. `CHECK_TIMEIN(@Employee_ID, @Date DATE)` → HasRecord 1/0.
3. HasRecord 0 → `REGISTER_EMPLOYEE_ATTENDANCE_IN(@Employee_ID, @Time_In_Date, @Time_Out_Date = same, @Approved_Time_In '8:00', @Approved_Time_Out '17:00', @Day_Type 'REGULAR DAY')`.
4. HasRecord 1 → `REGISTER_EMPLOYEE_ATTENDACE_OUT(@Employee_ID, @Time_Out_Date, @Date)` (misspelled in the DB, keep it). **Every later tap overwrites time out; last tap wins.**
- Kiosk uses the PC clock. The bridge must use the **Dahua event's own time and date**, or late uploads land on the wrong day.

## Old Dahua setup (being replaced)
- Dahua terminal at `192.168.8.120` behind an OpenWRT router with ZeroTier; pushed events to the office PC's ZeroTier IP `192.168.192.197:5679`.
- `dahua-bridge/original-proxy/dahua-proxy.js`: Node proxy on port 5679. Dahua sends **compressed (raw deflate) bodies** with Content-Encoding that n8n can't read; the proxy decompresses and forwards to local n8n on 5678.
- Old n8n workflow "Nutech Attendance Monitoring" (162 nodes; JSON in Drive): branch "Webhook - Dahua Attendance Event" → parse → keep only card+face (Status 1, ErrorCode 0, Similarity > 0) → Airtable DAILY ATTENDANCE (earliest tap = in, latest = out, taps < 60 s apart ignored). Dahua UserIDs there look like `EMP26N001` (app IDs, not SQL Employee_IDs). The rest of the workflow is the old app (registration, OTP, approvals) and is not needed.

## Recommended new flow (awaiting Bernard's confirmation)
Dahua at site → ZeroTier → **upgraded proxy = bridge on the office PC** → SQL Server (the 2 procedures above). n8n Cloud optional, for alerts/log only.
Why: n8n Cloud can't read Dahua's compressed body, needs https (many Dahua models push http only), and can't reach the office SQL Server. Never expose SQL Server to the internet.

## Status
- [done] `docs/system-map.html`: clickable map of screens → procedures → tables (also a claude.ai artifact).
- [done] `database/`: read-only export kit + 17 Dec export.
- [done] `dahua-bridge/test/`: TEST MODE bridge, no DB access. Receives on port 5679, decompresses, parses JSON/multipart/key=value, applies card+face and 1-minute rules, shows what it *would* save at http://localhost:5679/, writes `taps-log.csv` and raw bodies to `raw\`. Tested here with simulated taps only.
- [done, not yet built] `admin-app-update/`: Apollo rebrand + people filter. Bernard must copy over the project and Rebuild in Visual Studio (`BUILD_STEPS.txt`). Compile-checked as VB10 against stubs only.
  - Rebrand: title bar/taskbar/login text "APOLLO SOLAR VENTURES INC.", AssemblyInfo, version 1.1. Logo and icon load at runtime from `bin\Debug\Application_Images\company_logo.png` / `company_icon.ico` (no rebuild to change). The Apollo logo file has not been supplied yet.
  - Filter: "PEOPLE: ALL" button on Reports → `Form_ReportFilter` (department dropdown, search, tick people). Filters the DataTables by Employee_ID before Crystal Reports, for both Attendance and Payroll. No DB change.
  - Crystal .rpt headers could not be read; if a printout still says NUTECH, edit the .rpt header in Visual Studio.
  - 17 Dec (later): Apollo logo/icon made (`admin-app-update/Application_Images/`). The screens never said NUTECH in text; the brand was only the shortcut/folder names. App now **builds on this PC without Visual Studio**: `C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe "Employee Management System.sln" /t:Rebuild` on a copy of `Downloads\Nutech Systems\Employee Management System` with the package overlaid. Ready exe in `admin-app-update/READY_TO_COPY/` (git-ignored).
  - QA on this PC: SQL Server 2022 Express installed (`localhost\SQLEXPRESS`, mixed mode, SQL login `admin` = app's hardcoded password) with a TEST `NUTECH_EMPLOYEE_DB` built from the schema export + made-up staff `TEST-001..012`, app login `qa`/`qa123`. Test build's ini points to `localhost\SQLEXPRESS`. Passed: login, dashboard, Employee, Departments, Position, Holiday, System Log. Fixed: no-photo crash (Administrator.vb, Employee.vb, Form_EditEmployeeInformation.vb). Found: blank names when Middlename is NULL → optional `database/fix_blank_names.sql`. Not tested: Payroll/Reports (no Crystal runtime here; SAP download server gave 502). One procedure was renamed in the real DB (object COUNT_TOTAL_UNDERTIME_EMPLOYEE, text says ..._MINUTES).
  - Correction: admin passwords are stored as unsalted SHA1 (`HASHBYTES`), not plain text; still sent in plain text.
  - 17 Dec (later): Crystal runtime 13 SP26 (32-bit) installed here; reports tested. Printouts rebranded (`.rpt` in the package, edited via RAS API; outer frames ~1 px rounded). UI: 3 px rounded corners and ASVI palette (navy #082B51 buttons/headers, gold #F6B719 highlights, dark navy title bars, cream text on popup buttons), all applied at runtime from `Branding.vb` by matching the original colours. Login logo moved down. Bernard approved the look.
- [done, not yet installed] `kiosk-app-update/`: Attendance Monitoring System gets the Apollo logo + name above SCAN ID (`Form_Main.vb`, logo from `bin\Debug\Application_Images\company_logo.png`). Builds here with `/p:ReferencePath=` pointing at a folder holding the DPFP*.dll files (copied from the admin app's bin\Debug). No fingerprint reader on this PC, so only the screen and the card step were tested.
- [done, tested with a fake device] `dahua-bridge/live/`: LIVE bridge (Node + mssql/msnodesqlv8 over ODBC, so no TCP is needed).
  - Saves card+face taps only. Matches CardNo to RFID_Code: exact first, then hex, decimal, reversed-byte and Wiegand forms; the log says which form matched.
  - Uses the event's own time. CHECK_TIMEIN → IN/OUT.
  - Skips repeats under 60 s, taps older than the saved time out, and taps earlier than the saved time in.
  - When the DB is down, taps go to `queue.jsonl` and are retried every 60 s.
  - Status page on localhost:5679. `dryRun` flag, default true.
  - `setup-login.js` makes the SQL login `dahua_bridge`: EXECUTE on the 3 procedures plus column-level SELECT only. The password is random and kept only in the git-ignored config.json.
  - `fake-dahua.js` simulates taps.
  - 18 Dec: all cases passed on the TEST DB (TEST-004's RFID set to 0012345678 for the hex tests). No Dahua device yet.

## Next steps
1. Bernard: run the bridge test with the real Dahua device, upload `taps-log.csv` + `raw\` → check how Dahua reports CardNo and time vs `RFID_Code` in the DB.
2. Get the Dahua model (https push support?) and one RFID_Code sample.
3. Decide how people are matched: re-enroll Dahua users with SQL Employee_ID as UserID (simplest), or match by card number.
4. Build the live bridge (Node + `mssql`, Windows login or a new least-privilege SQL login): card+face only, event time, CHECK_TIMEIN → IN/OUT, duplicate guard, local queue so taps survive the PC being off; run as a Windows service. Turn on the Dahua's offline record re-upload.
5. Rebuild the admin app; add the logo.

## Security notes (raise with Bernard, don't print secrets)
- The SQL login and password are hardcoded in both programs' `SQLControl.vb` (not in this repo). Change the password and move it out of the code.
- Admin app passwords are sent and stored as plain text.
- The old setup guide (Google Doc) shows the Dahua admin password and app admin login in plain text; old n8n webhooks were exposed via ngrok without auth. Close ngrok; change those passwords once the new flow works.
- Repo `Papabearbpj/Nutech-Attendance-System-App` is **public**; suggest making it private.
- Never commit passwords, `.env`, the n8n workflow JSON or the setup guide to this repo.
