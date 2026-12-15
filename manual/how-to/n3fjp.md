# Use N3FJP Amateur Contact Log

*New in v2.5.7-pre15, for testing. Off unless you turn it on.*

N3FJP's Amateur Contact Log (ACL) talks to a radio only through a COM port, which Yaesu Web Control already has. But ACL also has a TCP API, and a program connected to it can tell ACL the radio's frequency and mode as if ACL had read them itself. Yaesu Web Control does that. ACL then shows the radio's frequency, band and mode, and a DX spot you click in ACL tunes the radio. N3FJP's contest loggers have the same API, so they should work the same way.

**In N3FJP:** open **Settings, Application Program Interface** and tick **TCP API Enabled** (top half of the form). Its port is **1100** unless you change it. Leave ACL's own rig interface off: it would try to open the radio's COM port.

**In Yaesu Web Control:** open **Settings**, then **N3FJP Amateur Contact Log**. Tick **Connect to N3FJP** and click **Save Settings**. The address is `127.0.0.1` (ACL on this PC) and the port 1100. You can also tick it in the setup wizard, on the **A logging program** page. Start the two in either order: while ACL is closed, Yaesu Web Control tries again every few seconds, and the Settings section shows whether it's connected.

**What goes each way:**

- To ACL: VFO A's frequency and mode, at once when either changes, and again every 10 seconds. Modes go as ACL names them: USB, LSB, CW, AM, FM, RTTY, and DIG for the DATA modes and PSK.
- From ACL: a frequency, when you click a spot or type a frequency. Yaesu Web Control tunes VFO A there. The mode isn't changed.
- To ACL's log: each QSO you log in WSJT-X *(new in v2.5.7-pre18)*. WSJT-X sends its logged QSOs to YWC over UDP (the Reporting tab settings in [WSJT-X](wsjt-x.md#wsjt-x)), and YWC adds each one to ACL's log, which shows it in the recent contacts. On by default: untick **Send WSJT-X QSOs to N3FJP** if JTAlert, GridTracker or another program already logs them, or each QSO goes in twice. The log says "sent the WSJT-X QSO with ..." for each one.

That's all. Nothing from ACL can transmit or change any other setting. Everything else ACL sends is written to the log, once of each kind, so if something you expect doesn't work, send the log.

**Notes:**

- **ACL on another PC:** put that PC's address in **N3FJP's address**. ACL is the server here, so nothing needs opening on this PC.
- WSJT-X can keep using the rigctld port ([WSJT-X](wsjt-x.md#wsjt-x)) at the same time.
