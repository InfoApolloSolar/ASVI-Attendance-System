ASVI DAHUA BRIDGE (LIVE) - Apollo Solar Ventures Inc.
=====================================================

WHAT IT DOES
  Staff tap CARD + FACE on the Dahua device.
  This program receives each tap and saves it into the office attendance
  system (NUTECH_EMPLOYEE_DB) as a normal time in / time out.
  - First good tap of the day = TIME IN. Later taps = TIME OUT (the last one counts).
  - A card-only tap (no face) is NOT saved.
  - The same tap again within 1 minute is ignored.
  - The person is found by CARD NUMBER: the card on the Dahua must be the same
    card that is saved in the office app (Employee > RFID).
  - The tap time comes from the device, so late uploads go to the right day.
  - If the database is off, taps wait in queue.jsonl and are saved later.

FILES
  START_BRIDGE.bat     double-click to run (keep the black window open)
  config.json          settings (made on first run; holds the DB password: never share it)
  setup-login.js       one-time: makes the safe database login "dahua_bridge"
  fake-dahua.js        fake Dahua device for testing without the real one
  taps-log.csv         every tap and what happened to it
  raw\                 exact data the device sent (to check its format)

STATUS PAGE
  On this PC open:  http://localhost:5679/
  Green = saved, red = card not found, grey = skipped.

-----------------------------------------------------
FIRST DAY WITH THE REAL DAHUA DEVICE (on this PC, same WiFi)
-----------------------------------------------------
1. Open config.json in Notepad. Check  "dryRun": true   (nothing is saved yet).
2. Double-click START_BRIDGE.bat. If Windows asks about the firewall,
   tick "Private networks" only and click Allow.
3. Find this PC's WiFi address: press Windows key, type  cmd , Enter, type
   ipconfig , Enter. Look for "IPv4 Address" under Wi-Fi (e.g. 192.168.8.25).
4. On the Dahua web page (open its IP in a browser, log in):
   Event / HTTP upload (name differs per model) -> turn ON,
   Server IP = the address from step 3, Port = 5679. Save.
5. Tap your card + face 2 or 3 times, then card only once.
6. Look at the status page:
   - Your row shows your Employee ID and name  -> card matching works.
     "Card matched by" says how (e.g. "exact" or "hex as decimal").
   - Tap time matches the clock -> time is right.
     (If it is 8 hours off, set "utcOffsetHours": 0 in config.json.)
   - "NOT FOUND": send Claude the taps-log.csv and the raw\ folder.
7. All good? In config.json set  "dryRun": false , close the black window,
   start START_BRIDGE.bat again. Now taps are saved for real.

-----------------------------------------------------
TEST WITHOUT THE DEVICE
-----------------------------------------------------
With the bridge running, in a command window in this folder:
  node fake-dahua.js 001002                        card + face now
  node fake-dahua.js 001002 cardonly               card only (skipped)
  node fake-dahua.js 001002 face "2026-12-18 17:05:00"   tap at a set time

-----------------------------------------------------
OFFICE PC (later)
-----------------------------------------------------
1. Install Node.js LTS from https://nodejs.org
2. Copy this folder (without config.json, taps-log.csv, raw\, queue.jsonl).
3. Command window in the folder:  npm install --omit=dev
   then:  node setup-login.js localhost
   (makes the safe login and writes config.json; SQL Server must allow SQL logins)
4. Follow "FIRST DAY" above. Later it will be set to start by itself with Windows.
