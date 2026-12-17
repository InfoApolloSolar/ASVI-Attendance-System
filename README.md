# ASVI Remote Attendance Monitoring

Apollo Solar Ventures Inc. — lets staff at project sites time in on a Dahua face terminal (RFID card + face), with the taps saved into the existing office attendance system (`NUTECH_EMPLOYEE_DB`, SQL Server).

## Folders

| Folder | What it is | Status |
|---|---|---|
| `admin-app-update/` | Changed and new source files for the office admin program (Employee Management System, VB.NET): Apollo rebrand + "choose people" filter on Reports. Copy over the project and rebuild — see `BUILD_STEPS.txt`. | Ready to build |
| `dahua-bridge/test/` | Test-mode bridge: receives Dahua taps on port 5679 and shows what it *would* save. Never connects to the database. | Ready to test |
| `dahua-bridge/original-proxy/` | The earlier `dahua-proxy.js` (decompresses Dahua pushes, forwards to n8n). Reference only. | Old setup |
| `database/` | Read-only schema export kit and the 17 Dec 2026 export: 13 tables, all stored procedures. | Reference |
| `docs/system-map.html` | Clickable map of screens, stored procedures and tables. Open in a browser. | Reference |

## How a tap is saved (existing system)

1. Card lookup → `Employee_ID`
2. `CHECK_TIMEIN(@Employee_ID, @Date)` → already timed in today?
3. No → `REGISTER_EMPLOYEE_ATTENDANCE_IN` (time in; time out set equal)
4. Yes → `REGISTER_EMPLOYEE_ATTENDACE_OUT` (time out overwritten; last tap wins)

Table: `TBL_EMPLOYEE_ATTENDANCE` (one row per person per day).

## Planned live flow

Dahua at site → ZeroTier → bridge on office PC (upgraded proxy) → SQL Server.
The database is never exposed to the internet. n8n Cloud optional, for alerts only.

## Not in this repo (on purpose)

- The full original program source and compiled `.exe` — kept in the ASVI Google Drive folder.
- `SQLControl.vb` — it contains the SQL Server login. Change that password, and move it out of the code, before this program is used more widely.
