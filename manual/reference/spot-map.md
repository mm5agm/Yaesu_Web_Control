# Spot Map

*New in v2.5.6-pre41.*

The Spot Map shows who hears you, and who you hear, on a world map and in a list, live from [PSK Reporter](https://pskreporter.info). It is made for a second monitor. Open it from **Spot Map** in the Radio page menu (under **RECEIVE**), or in the Classic page's menu bar; it opens in a new window.

![The Spot Map: a world map with each country in its own colour and the night side shaded, stations coloured for CQ, in QSO and 73 sent, lines back to your location, the Choose a map box with a picture of each of the seven maps, a Best DX box, the Bands panel, and a list of callsigns with band, SNR, distance and UTC time](../pictures/Spot_Map.png)

**Your callsign and grid** come from WSJT-X (or WS, JTDX) over the UDP link in [9.1](../how-to/wsjt-x.md#wsjt-x), so there is nothing to set up. If WSJT-X isn't running, the page asks for them once and remembers them in that browser. **Change callsign** at the top changes them. If you start WSJT-X after opening the page, or change its callsign, the page follows within 15 seconds.

**Your program must send spots to PSK Reporter.** In WSJT-X that is **Settings, Reporting, Enable PSK Reporter Spotting**. Apart from your own decodes and [RBN](#spot-map-rbn) reports, the map can show only what PSK Reporter has been told.

**The map:**

- **Orange**: stations that heard you. **Blue**: stations you heard. **Yellow**: you. Stations you decoded can also take a colour for what they are doing (below). **Colours** at the top changes any of them.
- Each station shows once, at its latest spot.
- **Lines** (*new in v2.5.8-pre4*): on a busy band there can be hundreds of stations, so the page starts with **Lines** at the top set to **Newest**. Only new stations get a line from you and a big dot: those WSJT-X decoded in the last 45 seconds, and PSK Reporter's spots from the last 3 minutes, because they arrive later. Older ones stay as small dots with no line. Pick **All** for a line to every station. The page remembers your choice.
- **Zoom in to separate the stations** (*new in v2.5.8-pre4*): with **Newest**, the dots are small on the whole world and grow as you zoom in, so crowded places such as Europe spread out. Many positions come from 4-character grid squares, so stations in the same square still share one spot on the map. Click them in the list instead.
- **Short or long path** (*new in v2.5.7-pre1*): each line follows the great circle, the way a signal really travels, so on the flat map it curves. **Path** at the top draws them the **Short** way round the Earth (the start) or the **Long** way. PSK Reporter doesn't say which way a signal went, so pick the one you think it took. With **Long**, the tooltip also gives the long path distance; the list and Best DX stay short path.
- Hold the mouse over a dot for the callsign, band, mode, SNR and how long ago.
- **The grey line** (*new in v2.5.6-pre49*): the night side of the Earth is shaded, with a thin yellow line where the sun is rising or setting. Grey-line paths often open up along it. The ☀ marks where the sun is overhead. It moves with the time, and **Grey line** at the top hides or shows it.
- **States and provinces** (*new in v2.5.6-pre52*): zoom in and the borders of the US states, Canadian provinces, Australian states and the regions of Russia, Brazil, China, India, Indonesia and South Africa appear, with their abbreviations (TX, ON, NSW), then their full names as you zoom in further. **States** at the top hides or shows them.
- **Grid squares** (*new in v2.5.6-pre52*): **Grid** at the top shows the Maidenhead grid: fields (FN, IO) on the whole map, squares (FN31) as you zoom in, then subsquares (FN31pr) when zoomed right in. It starts off; the page remembers your choice.
- **One whole world** (*new in v2.5.6-pre50*): the map opens with exactly one world across the window, centred on you, and keeps it fitted when you resize the window or the right-hand side. On a very wide window, such as a wide second monitor, it zooms out a little so that everything from Svalbard down to Cape Horn fits top to bottom, so South Africa, Australia and South America are never cut off (*v2.5.6-pre52*). The map then repeats at the left and right edges, spots included. The mouse wheel and the **+** and **−** buttons zoom in small steps. Pan or zoom, and the page opens on that view next time. **World** at the top brings back the whole world.
- **No spots yet** (*new in v2.5.6-pre52*): while the page waits for the first spots, a notice on the map says so and why it can take a few minutes: stations that hear you send their spots to PSK Reporter in batches, usually every 5 minutes, and PSK Reporter allows one history query every 5 minutes, so **Heard me** loads first and **I heard** about 5 minutes later. If PSK Reporter has nothing for your callsign in the last 24 hours, the notice says that too, instead of leaving an empty world. Spots appear as soon as they arrive: **Heard me** when someone hears you transmit, **I heard** as soon as WSJT-X decodes a station whose grid is known (see **How quickly spots appear** below). PSK Reporter's history sometimes runs behind: it may know when you were last heard but send no spots. If it gives that time, the notice shows it. The **×** at the notice's top right (*new in v2.5.8-pre13*) closes it until you open the Spot Map again.

**Maps** (*new in v2.5.8-pre3*): **Maps** at the top opens a box with a picture of each map. Click one to use it. The box stays open so you can try them one after another; **Close**, or the **Esc** key, shuts it. The page remembers your map.

| Map | What it shows |
|---|---|
| **Countries** | each country in its own colour, with its name. The page starts with this one. YWC draws it, so it doesn't come from the internet |
| **Satellite** | photographs from space |
| **Dark** | the dark grey map the page always had before |
| **Terrain** | hills and natural colours |
| **Oceans** | the sea bed |
| **Atlas** | like a printed atlas |
| **Topographic** | a light, detailed map |

All but Countries are fetched over the internet from Esri as you look at them.

**Globe** (*new in v2.5.8-pre3*): **Globe** at the top shows the map you picked as a globe, and shows the flat map again when you click it a second time. The spots, grey line, lines and popups all work as they do on the flat map.

![The Spot Map as a globe: the Countries map on a round Earth with the night side shaded, lines rising from your location to each station, and the same lists on the right](../pictures/Spot_Map_Globe.png)

- **Turn it:** drag it, or use the arrow keys.
- **Zoom:** the mouse wheel, a pinch on a touch screen, or **+** and **−**.
- **World** brings the whole globe back, centred on you.
- Click a station in the list or in Best DX and the globe turns to it.
- The photograph maps look soft when you zoom right in. Use the flat map for close work.
- The globe needs a browser with WebGL 2, which current versions of Edge, Chrome, Firefox and Safari have. The page remembers whether you were using it.

**High SWR and ALC warnings** show at the foot of the map (*v2.5.8-pre3*), so they don't cover the buttons at the top.

**The list** (right-hand side): **Who**, **Band**, **SNR**, **Distance** and **Time UTC**, newest first. Click a column heading to sort by it, and again to reverse it. Click a row to go to that station on the map. **List** at the top hides or shows it.

**Best DX** (top of the right-hand side, *new in v2.5.6-pre49*): your furthest station each way, the one that heard you and the one you heard, with band, time and distance. It follows **Last** and a band picked in the band panel. Click one to go to it on the map. **Best DX** at the top hides or shows it. It needs your grid square, from WSJT-X or typed in.

**The band panel** (above the list, *new in v2.5.6-pre48*): how many stations heard you, and how many you heard, on each band, over the **Last** time you picked. The orange and blue bars make the busiest band easy to spot. A station heard on two bands counts on both, so the bands can add up to more than the totals at the top. Click a band to show only that band on the map, in the list and in the totals; click it again, or **All bands**, to see every band. **Bands** at the top hides or shows the panel.

Drag the bar between the map and the right-hand side to resize them.

**At the top:** the **UTC clock** (*new in v2.5.6-pre49*) shows the time from your PC's clock. **Show** picks both kinds, or only one. **Last** picks how far back (5 minutes to 24 hours). **Path** picks short or long path. **Lines** picks which stations get a line. **km**/**miles** sets the distance units. All of these are remembered.

**How quickly spots appear** (*new in v2.5.6-pre52*):

- **I heard: within seconds.** YWC gets every decode from WSJT-X (or WS, JTDX) over the UDP link, so a station you decode goes on the map a second or two after the end of the period, without waiting for PSK Reporter. The top bar counts them, for example "WSJT-X decodes: 12". YWC needs the station's grid square to place it on the map. A station sends its grid in its CQ ("CQ AA9ZZZ FN42") or in its first reply to someone ("AA9YYY AA9ZZZ FN42"), and YWC remembers it. A station heard only in the middle of a QSO ("AA9YYY AA9ZZZ -10") goes on straight away at an **approximate position**: the middle of its country, worked out from the callsign (JY9ZZZ goes in the middle of Jordan). It is drawn as a **hollow, dashed ring** with a dashed line, its tooltip says "approximate position (from the callsign)", and the list shows its distance with a **~** in front. As soon as its real grid is known, from a PSK Reporter spot (for example, if it also heard you) or when YWC hears its grid later, it moves there and turns into a normal dot. Approximate stations never count for **Best DX**, because the middle of a big country says little about how far the signal went. This works only when the callsign comes from WSJT-X, not when you typed one in.
- **Heard me: in bursts, every few minutes.** For most modes, only PSK Reporter knows who heard you. Each station that hears you sends its spots to PSK Reporter in a batch, usually every 5 minutes, and the live feed passes them on within seconds. So orange dots arrive in bursts, with quiet gaps of a minute or more. That's normal, and pskreporter.info and other sites have the same delay.
- **Why another site can look faster.** Some sites, such as HamSpots, also take your decodes straight from your PC (through JTAlert or their own uploader) and mark them separately: HamSpots shows them as **S** and PSK Reporter's spots as **P**. Their **P** spots are as late as YWC's.
- **Only the WSJT modes are instant.** The instant "I heard" comes from WSJT-X's decodes: FT8, FT4 and the other WSJT modes. CW, RTTY and PSK31 spots reach the map through PSK Reporter, from programs such as fldigi and CW skimmers that report to it, with the same batch delay. With **RBN: heard me** on, receivers that hear your own CW or RTTY CQ show without it. YWC's own CW and RTTY decoders don't add anything to the map, because a CW or RTTY signal doesn't say where the station is.
- With **Last** set to 5 minutes, the map thins out just before each burst. 15 minutes gives a steadier picture.

<a id="spot-map-rbn"></a>
**RBN: who hears your CW and RTTY** (*new in v2.5.8-pre12*): **RBN: heard me** at the top adds the [Reverse Beacon Network](https://www.reversebeacon.net/)'s automatic receivers that hear you. It is off until you click it. Call CQ on CW or RTTY, and each receiver that hears you shows on the map and in the list as a "Heard me" station, without PSK Reporter's wait. The signal figure is in dB, and the popup also gives your speed and says **Reverse Beacon Network**.

- The network reports stations that are **calling CQ**, so an ordinary contact may not show. FT8 is not included.
- It starts from when you switch it on. YWC keeps up to 24 hours of reports, until it is closed.
- A receiver with no locator in the network's list is placed roughly, from its callsign, and its distance has a **~** in front.
- YWC logs in to `telnet.reversebeacon.net` with the callsign the [DX cluster](dx-spots.md#dx-cluster) uses, or the map's callsign if you have not set one there. It also reads the network's public list of receivers.
- The button is the same in every browser connected to YWC. It is separate from **RBN spots** in the [DX Spots list](dx-spots.md#reverse-beacon-network-spots), and that list's filters don't change the map.

<a id="spot-map-rbn-stations"></a>
**RBN stations: who is calling CQ** (*new in v2.5.8-pre13*): **RBN stations** at the top shows the stations calling CQ on CW and RTTY that the Reverse Beacon Network hears, as small lavender dots with no line. It is off until you click it.

- Hold the mouse over a dot for its frequency, mode, speed, signal and which receiver heard it. **Click** it for a **Tune VFO A** button, which also sets the mode as a click in the DX Spots list does. Right-click opens the station in **Lookup**.
- These are stations a receiver somewhere hears. You may not hear them yourself. To keep to ones you are likely to hear, use the **Near me** filter.
- The filters (continent, **WWA only**, **Near me**) are the ones in the [DX Spots list](dx-spots.md#reverse-beacon-network-spots). Once **RBN stations** is on, they show there even with **RBN spots** off. The top of the map says which are in use.
- **Where the dots are is only a guess.** The network doesn't say where a station is, so it goes near the middle of its country, or of its US call area, from its callsign. Dots in one country are spread out a little so they don't cover each other.
- **Last** and the band picked in **Bands** apply to them too. So does the DX cluster's spot age in Settings. They are not in the list, the band counts or **Best DX**.
- The button is the same in every browser connected to YWC, and separate from **RBN spots** in the DX Spots list.

**What each station is doing** (*new in v2.5.6-pre52*): a station you decoded takes a colour for its last message, for 2 minutes after it. Then it goes back to blue.

| Colour | Shown as | Its last message |
|---|---|---|
| Yellow | **CQ** | CQ or QRZ: free to call |
| White | **Calling you** | your callsign is in it |
| Grey | **In QSO** | a QSO with someone else: wait for its 73 |
| Turquoise | **73 sent** | RR73, RRR or 73: free to call |

The list shows a short tag after the callsign (**CQ**, **You**, **QSO**, **73**), and the tooltip says who it is working, for example "In QSO with AA9ZZZ", so nothing depends on the colour alone. This needs WSJT-X (or WS, JTDX) connected over the UDP link; PSK Reporter doesn't say what a station was doing.

**Colours** (*new in v2.5.6-pre52*): click **Colours** at the top to change the colour of any kind of spot. Your colours are kept in that browser. **Standard colours** puts them back. All six colours are always listed. The four for what decoded stations are doing (calling CQ, calling you, in a QSO, sent 73) only show on the map when your callsign comes from WSJT-X; until then the box says so. The standard colours were picked to stay apart for people with red-green or blue-yellow colour blindness, as well as for normal sight.

**Calling a station** (*new in v2.5.6-pre52*): **double-click** a station you decoded, on the map or in the list, to call it straight away. A single click opens its popup with a **Call** button, which does the same. Either way, it does the same as double-clicking that station's last decode in WSJT-X's Band Activity: WSJT-X sets up the QSO and, if **Enable Tx** is on (or its settings turn it on), **starts transmitting** on the next period. If the station is **In QSO**, the button says "Call anyway": it's better manners to wait for its 73. A double-click calls an In QSO station too, so check its colour first. WSJT-X can answer only a decode still in its Band Activity window, and YWC won't send a call for a decode older than 30 minutes. If WSJT-X doesn't start calling, double-click the station in WSJT-X instead. Stations seen only through PSK Reporter have no Call button.

**Propagation and Lookup on the map** (*new in v2.5.7-pre6*): **Propagation** and **Lookup** at the top open those pages ([9.7](propagation.md), [9.8](callsign-lookup.md)) in a panel over the map, so they no longer need windows of their own. Drag a panel by its title to move it, and drag its bottom right corner to resize it. **Close** hides it. **Pop out** moves it to a window of its own, for another monitor; **Back to Spot Map** in that window puts it back in the panel. The page remembers which panels were open and where.

**Station details** (*new in v2.5.7-pre6*): **right-click** a station, on the map, in the list or in Best DX, and the **Lookup** panel opens with that station looked up: name, QTH, grid, distance and beam heading. If Lookup is popped out, its window looks the station up and comes to the front.

**Rotator setup** (*new in v2.5.7-pre6*): **Rotator setup** at the top opens the **Rotator** tab of Settings, to choose the rotator's COM port ([9.10](../how-to/rotator.md)). Once a rotator is set up, click a station for the **Turn rotator** buttons.

**Notes:**

- **History:** when the page opens it loads the last 24 hours. PSK Reporter allows one query about every 5 minutes, so "heard me" loads at once and "I heard" about 5½ minutes later.
- The page needs the internet for the spots, and for every map except Countries. It never touches the radio itself. The **Call** button asks WSJT-X to answer a station, and WSJT-X may then transmit.
- Data from PSK Reporter by Philip Gladstone. Live spots come from mqtt.pskreporter.info, run by Tom Fanning M0LTE.
