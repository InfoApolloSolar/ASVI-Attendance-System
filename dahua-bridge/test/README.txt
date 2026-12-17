ASVI Dahua bridge - TEST MODE
Nothing in this folder connects to the attendance database.

1. Unzip this folder anywhere on the PC, e.g. C:\ASVI-Dahua-Test
2. If the old dahua-proxy is running on this PC, close it first.
3. Double-click START_TEST.bat. Allow Node.js through the Windows firewall if asked (Private networks).
4. Note this PC's IPv4 address shown in the window.
5. On the Dahua device web page: HTTP upload > Unlock Records > set the IP to this PC, port 5679.
6. Tap card + face. The browser page http://localhost:5679/ shows each tap and what WOULD be saved.
7. When done, zip taps-log.csv and the raw folder and upload them to the Drive folder.
