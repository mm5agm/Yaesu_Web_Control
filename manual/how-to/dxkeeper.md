# Use DXLab DXKeeper

*(new in v2.5.7-pre19)*

DXLab's logger, DXKeeper, normally gets WSJT-X's QSOs through JTAlert or by listening to WSJT-X itself. YWC is the program listening to WSJT-X ([WSJT-X](wsjt-x.md#wsjt-x)), so YWC passes each QSO you log in WSJT-X on to DXKeeper. It uses DXKeeper's documented TCP port, the same way JTAlert and other programs log to it. DXKeeper fills in what WSJT-X doesn't send (country, zones, name) as it does for a QSO you type in its Capture window, and uploads it to LoTW, eQSL, Club Log or QRZ if DXKeeper is set to.

**In DXKeeper:** open **Configuration, Defaults** and look at the **Network Service** panel. DXKeeper listens on the base port + 1, so **52001** with the default base port 52000. Nothing needs turning on there.

**In Yaesu Web Control:** open **Settings**, then **DXLab DXKeeper**. Tick **Send WSJT-X QSOs to DXKeeper** and click **Save Settings**. The address is `127.0.0.1` (DXKeeper on this PC) and the port 52001; if you changed DXLab's base port, use that + 1. You can also tick it in the setup wizard, on the **A logging program** page.

Start the two in either order. If DXKeeper is closed when a QSO arrives, YWC keeps it (up to 50) and tries again every few seconds, and the Settings section says so. Each QSO logged writes "logged the WSJT-X QSO with ..." to the log.

## Band, mode and frequency: the Commander stand-in

*New in v2.5.7-pre32, for testing. Off unless you turn it on. Windows only.*

DXKeeper and SpotCollector take the radio's band, mode and frequency only from DXLab Commander, and a spot clicked in SpotCollector tunes the radio through Commander. Commander can't open the radio's COM port while YWC has it, so without it DXKeeper logs a QSO on whatever band and mode its Capture window last had (Rick W2JAZ found a 20 m CW QSO logged as 40 m). With the stand-in on, YWC answers DXLab as Commander would, through Windows DDE, the same way the real Commander talks to the other DXLab programs.

**Set it up:**

1. Close Commander. In the **DXLab Launcher**, untick Commander so it doesn't start with the others. YWC won't stand in while Commander is running, and Settings says so.
2. In YWC, open **Settings**, then **DXLab DXKeeper**, and tick **Stand in for DXLab Commander**. Click **Save Settings**.
3. Start DXKeeper and SpotCollector. They link up within about 10 seconds, whichever starts first, and the Settings section shows how many DXLab links are open.

**What it does:**

- DXKeeper's Capture window follows the radio's frequency, band and mode, so a QSO logs on the band and mode the radio is on. A WSJT-X QSO still comes over the TCP port above.
- **Let DXLab tune the radio** (on by default): a spot clicked in SpotCollector or DXView tunes the radio and sets its mode, through the same checks as YWC's own tuning. DXLab can never make the radio transmit through YWC; a transmit request is refused and logged.
- **Send a clicked spot's call to DXKeeper** (on by default): click a spot anywhere in YWC (the DX Spots list, a spectrum or waterfall, the CW Reader) and its call goes into DXKeeper's Capture window, which looks it up. Nothing is logged until you log it in DXKeeper.

Every DXLab link, request and command is written to YWC's log, starting "DXLab", so a log shows what DXLab asked for if something doesn't follow.

**Notes:**

- Untick it if JTAlert, GridTracker or another program already logs your WSJT-X QSOs to DXKeeper, or each QSO goes in twice.
- **DXKeeper on another PC:** put that PC's address in **DXKeeper's address**. DXKeeper is the server, so nothing needs opening on this PC.
