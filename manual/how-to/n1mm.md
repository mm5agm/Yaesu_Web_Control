# Use N1MM Logger+

*New in v2.5.6-pre21, for testing. Off unless you turn it on.*

N1MM Logger+ wants a CAT port of its own, and Yaesu Web Control already has the radio's COM port. So Yaesu Web Control offers N1MM a **TCP CAT port** instead: N1MM connects to it as if it were the radio, and Yaesu Web Control passes N1MM's commands to the radio and its answers back. No port splitter or virtual COM port is needed.

**In Yaesu Web Control:** open **Settings**, then **N1MM Logger+**. Tick **Turn on the CAT port for N1MM** and click **Save Settings**. The port is **4535** unless you change it. It starts within a few seconds, with no restart.

**In N1MM:** open **Config, Configure Ports, Mode Control, Winkey, etc.** On the **Hardware** tab, on the radio's line:

- **Port**: **TCP**.
- **Radio**: your radio's own model, for example **FTDX101D** for an FTdx101MP or D.
- **IP Addr:Port**: `127.0.0.1:4535`.

**What N1MM can do:** whatever it can do with the radio on its own COM port, transmit included (N1MM keys the radio by CAT, as with a splitter). Yaesu Web Control never sends N1MM's voice-memory or transmit commands itself. Two safety nets: if N1MM's connection drops while it has the radio keyed, or it holds transmit for over 3 minutes, Yaesu Web Control puts the radio back to receive, and keeps trying until the radio confirms it. *New in v2.5.8-pre37:* a network failure between the two computers counts as a dropped connection, and is noticed within about 10 seconds.

**Start Yaesu Web Control first**, then N1MM. N1MM connects to the CAT port when it starts, and Yaesu Web Control opens the port a few seconds after it starts, before the radio is even connected. If N1MM was already running, close it and start it again.

**CW macros:** N1MM keys CW itself on the radio's second (Standard) COM port, not through the CAT port. In Configure Ports give that port its own line with **CW/Other** ticked, and in its **Set** window choose the pin for CW (usually **RTS**, with **DTR** for PTT). Then set the radio's **PC KEYING** (in the radio's CW menu) to the same pin. If the macros key PTT but send no CW, PC KEYING is on the other pin.

**Click a call, and N1MM has it** *(new in v2.5.6-pre53)*: in a contest, N1MM users pick calls from the band map: a click puts the call in the call-frame above the callsign box, and a double-click puts it in the callsign box. Now a call you click in the CW Reader goes to N1MM's band map too, one key press from the callsign box. N1MM takes no callsign from other programs, but it does take spots, the way it takes them from CW Skimmer. So Yaesu Web Control can run a small spot feed for N1MM:

1. In Yaesu Web Control, **Settings**, **N1MM Logger+**, tick **Turn on the spot feed for N1MM** and click **Save Settings**. The port is **7373** unless you change it.
2. In N1MM, open the **Telnet** window and go to its **Clusters** tab. Click **Edit Favorites** and add `127.0.0.1:7373`, the host and port separated by a colon, as you would add `127.0.0.1:7300` for CW Skimmer. Put your callsign in **Logon with**. Choose `127.0.0.1:7373` from the list and click **Connect**. The Telnet window shows *Hello* with your call, and then the spots.
3. In the **CW Reader**, click a callsign. It goes to N1MM as a spot on the radio's frequency and mode, and the reader's status line says **Sent AA9ZZZ to N1MM**. It's in N1MM's band map, and as the radio is on its frequency, N1MM puts it in the call-frame just above the callsign box. Press the **space bar** to pull it into the callsign box. From there it's the same as any spot in the band map.

The calls are only clickable while the spot feed is on, and nothing is ever sent without your click. N1MM's Telnet window connects to one cluster at a time, so with **Pass on the DX cluster's spots too** ticked, the spots from the DX cluster in Settings ([DX Cluster](../reference/dx-spots.md#dx-cluster)) come through the feed as well. Untick it if you don't use YWC's DX cluster. The feed only sends text to N1MM: it never touches the radio. **Allow N1MM on another PC** opens the spot feed to the network too: in N1MM use this PC's address instead of `127.0.0.1`.

If a spot shows in N1MM's Telnet window greyed out, N1MM's own filters stopped it: check the **Filters** and **Bands/Modes** tabs of the Telnet window (for example **Show only spots that are in call history**, or a mode or spot origin filter).

**Notes:**

- **Auto information stays on.** Yaesu Web Control needs the radio's auto information to hear frequency changes, so N1MM's AI commands aren't passed on, and N1MM is told AI is off. N1MM polls, as it does by default.
- **Keying on the Standard port.** N1MM keys CW and FSK with DTR and RTS on the radio's second (Standard) COM port. Yaesu Web Control only opens that port while it is keying CW itself (the CW Send and CW Paddle pages), so otherwise N1MM can open it.
- **N1MM on another PC:** tick **Allow N1MM on another PC**, and in N1MM use this PC's address instead of `127.0.0.1`. Leave it off otherwise, since any PC on your network could then control the radio.
- **The five-byte CAT radios** (FT-847, FT-817, FT-818, FT-857, FT-897) don't get the port: their CAT isn't the text that N1MM sends to the newer radios.
- If N1MM sends something that isn't Yaesu CAT, the log says so once. Check that N1MM's Radio is your Yaesu model.
