# Use FT8 Tiles

*In the menus for everyone from v2.5.7. Before that it had to be turned on in Application Setup.*

**FT8 Tiles** (`/ft8-tiles`) is a page of large tiles for working FT8 and FT4 with a switch, an eye-gaze tablet or Windows Voice Access instead of a mouse and keyboard. Every tile is one click. Nothing needs holding down, typing or double-clicking. It was made for an operator in [#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332).

The stations you can call come from WSJT-Z's decodes:

- **CQ**: stations calling CQ or QRZ.
- **Just finished**: stations that have just sent RR73, RRR or 73, so they've finished a QSO and are often happy to take another.
- **Calling you**: stations sending your callsign. These go first, with an orange border.

One click on a station's tile asks WSJT-Z to answer it, exactly as if you'd double-clicked that line in WSJT-Z. **If Enable Tx is on in WSJT-Z, it will transmit**, the same as a double-click would.

The page works best with **WSJT-Z** ([sq9fve/wsjt-z](https://github.com/sq9fve/wsjt-z)). Standard WSJT-X only answers CQ and QRZ stations this way and ignores clicks on **Just finished** stations, and it has no Auto Call.

## Opening it

- On the Classic page or the Experimental UI, click **Tiles** in the menu bar, then **FT8 Tiles**.
- On the Radio panel or RTTY Contest, click **VIEWS**, then **Tiles**, then **FT8 Tiles**.

The first time, YWC tells you that the tiles can make the radio transmit. Click **Use FT8 Tiles** to carry on, or **Tiles pages** to go back. It asks once, for every browser. Until somebody has said yes, YWC refuses the tiles' clicks from any browser, apart from **Stop transmit**.

## Setting up WSJT-Z

WSJT-Z is set up the same way as WSJT-X in [WSJT-X](wsjt-x.md#wsjt-x): **Rig** set to **Hamlib NET rigctl** on `localhost:4532`, so that WSJT-Z controls the radio through YWC. Then, on WSJT-Z's **Reporting** tab:

- **UDP Server** and **UDP Server port** the same as YWC's (`239.255.0.1` and `2237` unless you've changed them in YWC's Settings).
- Tick **Accept UDP requests**. Without it, WSJT-Z ignores every tile.
- Untick **Accepted UDP request restores window**, or WSJT-Z jumps in front of everything on the shack PC each time you click a tile.

In YWC, **Enable WSJT-X integration** must be on. It is unless you turned it off: click **Settings**, then the **Application Setup** tile on the **Overview** tab, and look under **WSJT-X UDP Settings**.

## Using the tiles

| Tile | What it does |
|---|---|
| **Call 1** to **Call 9** | Answers that station. Its tile gets a blue border while WSJT-Z is working it. |
| **Stop transmit** | Stops transmitting at once and turns Enable Tx off, like WSJT-Z's **Halt Tx** button. From v2.5.6-pre41 it also turns WSJT-Z's Auto CQ and Auto Call off, so nothing starts again next period. |
| **Auto Call on** | Turns on WSJT-Z's Auto Call. |
| **Call CQ** | Turns on WSJT-Z's Auto CQ at the start of the next period, so the first CQ goes out in full; until then the tile reads **CQ next period**. WSJT-Z calls CQ every other period until a station answers, then works it. Auto Call goes off. Click **Stop transmit** to end it. While CQ is going out the tile turns orange and reads **Calling CQ**, whatever started it. Call CQ needs WSJT-Z; WS and standard WSJT-X ignore it. From v2.5.6-pre41, in place of the old **Auto Call off** tile. From v2.5.6-pre51 it **stops by itself** after 6 CQs in a row that nobody answered, so it never calls all night if you nod off: the tile counts them (**Calling CQ 3 of 6**), lets the last CQ finish, then turns Auto CQ and Enable Tx off and reads **stopped after 6, no answer**. When a station answers, WSJT-Z works them as usual and the count starts again. Change the number in **Settings → Call CQ stops after**; 0 calls until you click **Stop transmit**. |
| **Next page** | Shows the next nine stations when there are more than nine. |
| **Change band** | Opens a page of band tiles. Choose a band to put the radio on its FT8 frequency (FT4 if WSJT-Z is in FT4), or **Back** to stay where you are. WSJT-Z follows the radio within a few seconds. |
| **Sort** | Puts the stations in a new order, once, and steps to the next order each time you click it: **as heard**, **by strength** (strongest first), **newest first** (most recently heard first) and **by callsign**. Stations calling you stay first in every order. The tile shows the order in use, and the page remembers it. From v2.5.6-pre38. |
| **Tiles pages** | Goes back to the **Tiles** list, which has **Main page** for YWC's Radio page. The Radio page then shows a big **◀ Back to FT8 Tiles** button at the top left. From v2.5.8-pre18; before that this tile was **Main page**. |

The bar at the top shows the frequency, band and mode, who WSJT-Z is working, and whether WSJT-Z is **Receiving**, **Waiting to transmit** (Enable Tx on, between transmissions) or **Transmitting** (red).

Under it, the status line says the same in words, with what WSJT-Z is sending, for example **Transmitting to AA9ZZZ · sending AA9ZZZ MM5AGM R-10** or **Not transmitting · last sent AA9ZZZ MM5AGM RR73**. On its right is the last QSO: **Last QSO: AA9ZZZ · logged ✓** once WSJT-Z logs it, or **not logged** if WSJT-Z moved on without logging it. The message text needs a WSJT-Z or WSJT-X recent enough to send it (WSJT-X 2.6 or later); with an older one the line still says whether it is transmitting. From v2.5.6-pre38.

The status line also shows your **transmit levels** (from v2.5.6-pre51): **ALC 4% · SWR 1.2:1** while you transmit, then **Last TX: ALC 4% good · SWR 1.2:1** for 10 minutes afterwards. These are the highest readings in each transmission, after the first second. For FT8 the ALC should sit at or near 0%. If it reaches the ALC limit of the TX alert (Settings, 50% unless you changed it), it turns red and says **too high: turn Pwr down in WSJT-Z**: pull WSJT-Z's **Pwr** slider down a step or two and watch the next transmission. SWR at or over the alert's SWR limit shows **high** in red. Your transmit audio level can be checked this way from any room, without the radio in front of you.

When WSJT-Z logs a QSO, a green banner under the top bar shows it for 30 seconds, for example **Logged ✓ AA9ZZZ · 14.075.512 · FT8 · sent -10 rcvd -12**. WSJT-Z's **Log QSO** window can't be clicked from the tiles, so to log without going to the shack PC, untick **Prompt me to log QSO** on WSJT-Z's Reporting tab. WSJT-Z then logs each QSO as soon as it ends, passes it on to your logger as usual, and the banner tells you it went in.

A station keeps its tile from one cycle to the next, so it's still there when you reach it. **Sort** moves the stations only when you click it; after that each keeps its new tile, and new stations take the empty tiles. A station that goes quiet fades after one cycle and its tile empties after two. A station that starts a QSO with someone else goes at once.

You can open the page on the tablet's own browser. Use the address in the **Network Access (Tablets/Phones)** line at the top of YWC's **Settings** page ([Settings](../reference/settings.md)), with `/ft8-tiles` on the end, for example `http://192.168.1.20:8080/ft8-tiles`. Go by the port that line shows: YWC uses 8080 unless another program has it, and then takes the next free port up to 8089, so a saved shortcut can stop working if that changes. A browser on the tablet works better than a remote-desktop view of the shack PC, because WSJT-Z can't cover it.

## Voice Access and switches

Every tile has a short fixed name, so **Windows Voice Access** can click it: say *"click Call 3"*, *"click Call CQ"*, *"click Stop transmit"*, *"click Change band"*, then *"click 20 m"*. The station tiles are always numbered 1 to 9 on every page, so the names stay one digit.

Switch-scanning and eye-gaze software see the tiles as ordinary buttons. A tile is clicked once on the press, so a dwell click or a single switch press is enough.

## Troubleshooting

| Symptom | What to try |
|---|---|
| The top bar says *WSJT-Z not connected* | WSJT-Z isn't sending to YWC. Check the UDP Server and port on WSJT-Z's Reporting tab against YWC's Settings, and that WSJT-X integration is on in YWC. |
| Stations show but clicking does nothing | Tick **Accept UDP requests** in WSJT-Z. |
| Clicking a **Just finished** station does nothing | That's standard WSJT-X. Use WSJT-Z. |
| *no longer in the list* | The station dropped off between seeing it and clicking. Pick another. |
| The QSO ends but no **Logged** banner appears | WSJT-Z is waiting in its **Log QSO** window. Click OK there, or untick **Prompt me to log QSO** on WSJT-Z's Reporting tab so it logs by itself. |
| **Change band** moves the radio, then it goes back | WSJT-Z isn't controlling the radio through YWC. Set its Rig to Hamlib NET rigctl, `localhost:4532` ([WSJT-X](wsjt-x.md#wsjt-x)). |
