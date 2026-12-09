# Use DXLab DXKeeper

*(new in v2.5.7-pre19)*

DXLab's logger, DXKeeper, normally gets WSJT-X's QSOs through JTAlert or by listening to WSJT-X itself. YWC is the program listening to WSJT-X ([WSJT-X](wsjt-x.md#wsjt-x)), so YWC passes each QSO you log in WSJT-X on to DXKeeper. It uses DXKeeper's documented TCP port, the same way JTAlert and other programs log to it. DXKeeper fills in what WSJT-X doesn't send (country, zones, name) as it does for a QSO you type in its Capture window, and uploads it to LoTW, eQSL, Club Log or QRZ if DXKeeper is set to.

**In DXKeeper:** open **Configuration, Defaults** and look at the **Network Service** panel. DXKeeper listens on the base port + 1, so **52001** with the default base port 52000. Nothing needs turning on there.

**In Yaesu Web Control:** open **Settings**, then **DXLab DXKeeper**. Tick **Send WSJT-X QSOs to DXKeeper** and click **Save Settings**. The address is `127.0.0.1` (DXKeeper on this PC) and the port 52001; if you changed DXLab's base port, use that + 1. You can also tick it in the setup wizard, on the **A logging program** page.

Start the two in either order. If DXKeeper is closed when a QSO arrives, YWC keeps it (up to 50) and tries again every few seconds, and the Settings section says so. Each QSO logged writes "logged the WSJT-X QSO with ..." to the log.

**What this doesn't do:** DXKeeper and SpotCollector get the radio's frequency and mode from DXLab Commander, and a spot clicked in SpotCollector tunes the radio through Commander. YWC can't stand in for Commander yet, so those don't work with YWC holding the radio's COM port. Logging does.

**Notes:**

- Untick it if JTAlert, GridTracker or another program already logs your WSJT-X QSOs to DXKeeper, or each QSO goes in twice.
- **DXKeeper on another PC:** put that PC's address in **DXKeeper's address**. DXKeeper is the server, so nothing needs opening on this PC.
