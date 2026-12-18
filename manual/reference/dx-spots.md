# DX spots and DX cluster

## DX Spots List

Click the **DX Spots** button on the toolbar to open a list of DX cluster spots filtered to the current band. This complements the spectrum overlay — and unlike the overlay, it works **whether or not you have an SDR connected**.

| Column | What it shows |
|---|---|
| Callsign | The spotted station. Watched callsigns (from [DX Watch Panel](#dx-watch-panel)) appear in **bright red**. |
| Freq kHz | Spot frequency in kHz |
| Mode | Mode parsed from the comment (FT8, CW, SSB, RTTY, etc.) or inferred from the frequency segment if not in the comment |
| Time UTC | Absolute time the spot was received, in `HH:MM` UTC |
| Age | Relative age — "<1m", "3m", "12m" |
| Spotter | The station that reported the spot |
| Comment | Free-text comment from the spotter |

**Click any row** to QSY VFO A to that spot's frequency **and switch mode**. If the spot says its mode (CW, SSB, FT8, RTTY and so on, in the mode column or the comment), that mode is used; SSB means LSB below 10 MHz (USB on 60 m) and USB above. Otherwise the mode comes from the band-plan segment the frequency falls into (FT8 → DATA-U, CW → CW-U, phone segments → USB or LSB as appropriate, etc.); in Region 2 that includes the US CW-only segments such as 7.100–7.125 MHz. This matches the click-to-tune behaviour on the spectrum panel — so clicking an FT8 spot from a phone segment flips the radio to DATA-U in one step rather than leaving you on the wrong mode. It also obeys the same **Settings → [Radio Connection](settings.md#radio-connection)** switch: with *Change mode automatically when tuning from the band plan* unticked, clicking a spot tunes without touching the mode ([Spectrum Display](spectrum.md#spectrum-display)).

**Click any column header** to sort by that column; click again to reverse the sort direction. The current sort is shown by a ▲ or ▼ next to the column name.

![DX Spots list filtered to the current band — the default view](../pictures/DX-Spots-Single-Band.png)

**All bands toggle** — by default the list filters to spots on your current band (so changing band changes what you see). Tick **All bands** in the title bar to see every spot in the buffer regardless of frequency — useful when chasing a rare DXpedition wherever it pops up.

![DX Spots list with the All bands toggle on — shows spots from every band](../pictures/DX-Spots-All-Bands.png)

**Watch-list filter** — the DX Spots list also honours the **Show only watched callsigns** toggle in the DX Watch popup ([DX Watch Panel](#dx-watch-panel)). When that toggle is ticked, the list hides every spot whose callsign doesn't match the watch list. The count at the top of the panel reflects the filtered view ("3 shown / 78 total"), so it's obvious how aggressively the list is being filtered. The two toggles — All bands and Show only watched — combine orthogonally: e.g. with both on, you'd see only your watched callsigns across every band in the cluster.

**Why this is useful alongside the spectrum overlay:**

- The spectrum overlay drops callsign labels on crowded bands ([Spectrum Display](spectrum.md#spectrum-display)). The list shows them all.
- The list shows comments, spotter info and exact time — the overlay only has room for the callsign.
- The list is fully accessible to screen readers; canvas-rendered text in the overlay is not.

**In a window of its own.** The **↗** button in the list's title bar opens it in a separate window, which can go on a second monitor ([Pop-out windows](main-panel.md#pop-out-windows)). The window starts with every spot the cluster already has and keeps up as new ones arrive, follows VFO A's band, and keeps the same sort, **All bands** and **Show only watched callsigns** choices. Clicking a row tunes VFO A just as it does in the main page. **Reattach** puts the list back.

- On phones and tablets, tapping a list row is easier than tapping a tiny spectrum label.

**Age-out** — spots older than the configured age (default 15 min, set in Settings → DX Cluster) are dropped automatically. The list re-renders every 30 seconds to remove stale rows even when no new spots arrive.

**Position and persistence** — drag the title bar to move the panel anywhere on screen. Panel position, size, sort column, sort direction, and the All bands setting are all saved per browser so the panel returns to where you left it next session.

**Empty state** — if you see "No spots on this band", either no spots are in the buffer yet (cluster just connected, give it a few seconds), or the DX cluster feature isn't configured at all (see [DX Cluster](#dx-cluster)). In that second case the empty panel also offers a **Set up the DX cluster** button: it opens a small box with the host, port and callsign fields on it, saves them, and connects within about fifteen seconds — so you don't have to leave the Home page and go hunting for [DX Cluster](#dx-cluster) to get your first spots.

## Reverse Beacon Network spots

The [Reverse Beacon Network](https://www.reversebeacon.net/) (RBN) is a few hundred automatic receivers round the world, run by volunteers, that report every station they hear calling CQ. YWC can show the CW and RTTY ones in the DX Spots list and on the spectrum. FT8 is not included.

It is off until you want it. In the **DX Spots** list, switch on **RBN spots**. YWC connects straight to the network, so you don't need a DX cluster set up. It logs in with your callsign, the same one the [DX cluster](#dx-cluster) uses; if you have not set one, type it in the box that appears.

![DX Spots list with RBN spots on: the filters are in the strip under the title, and each RBN spot is marked RBN](../pictures/DX-Spots-RBN.png)

There can be hundreds of RBN spots a minute, so use the filters to keep the ones you want:

| Filter | What it does |
|---|---|
| On the spectrum | Draws RBN spots on the spectrum as well as listing them. Switch it off to keep the spectrum clear. Remembered in each browser |
| Continent | Only one continent. Choose **where the station is**, or **where it was heard** to see what is being received there |
| WWA only | Only stations taking part in the [World Wide Award](https://hamaward.cloud/wwa): callsigns ending in WWA, and the ones in the award's own list of stations |
| Near me | Only stations heard by a receiver close to you, so you have a good chance of hearing them too. Set the distance in miles, and your grid square. If WSJT-X is running, YWC fills in the grid square from there. The strip says how many receivers are within the distance: if there are none, try a larger one |

A spot has to pass every filter you have set. The filters, and the RBN switch, are the same in every browser connected to YWC.

A station heard by many receivers is one line in the list, not one for each, and it is brought up to date about once a minute while it is still being heard. The **Spotter** column shows the receiver, marked **RBN**. RBN spots age off with the other spots, and your [watched callsigns](#dx-watch-panel) are picked out and alerted on as usual.

Where the DX cluster has spotted the same station on the same frequency, the spectrum shows it once.

If your DX cluster already sends you RBN spots because of `set/skimmer` in its [post-login commands](#dx-cluster), take that line out. These filters don't touch spots that come through the cluster. RBN spots are not passed on to N1MM Logger+.

To see which receivers hear **you**, use **RBN: heard me** on the [Spot Map](spot-map.md#spot-map-rbn). To see these stations on the map, use [**RBN stations**](spot-map.md#spot-map-rbn-stations) there. Each has its own switch.

**What goes over the internet:** your callsign, to log in to `telnet.reversebeacon.net`. With **Near me** on, YWC also reads the network's public list of receivers, and with **WWA only** on, the award's list of stations. Your grid square stays on your PC.

## DX Watch Panel

Click the **DX Watch** button on the toolbar to open the watched-callsign panel. This is where you tell the app which callsigns or callsign prefixes you want to be alerted on when they show up in the DX cluster feed.

Use it for chasing a particular DXpedition (`AA9YYY`), staying on top of a contest call (`AA9ZZZ/P`), or watching a whole prefix run (`VK*` for any Australian station).

![DX Watch panel — add and remove callsigns or prefixes to alert on](../pictures/DX-Watch.png)

**Adding a watched call:**

1. Type the callsign or prefix in the input field (e.g. `AA9ZZZ` or `VK*`).
2. Click **Add** or press Enter.
3. The entry appears in the list below.

**Removing a watched call:**

Click the red **×** to the right of any entry. The entry is removed immediately and the change is persisted.

**Wildcard matching:**

- Plain callsign — exact match, case-insensitive (`AA9ZZZ` matches only `AA9ZZZ`)
- Trailing `*` — prefix match (`AA9*` matches `AA9ZZZ`, `AA9YYY`, `AA9ZZZ/P`, etc.)

**Show only watched callsigns.** Below the input field is a toggle labelled **Show only watched callsigns**. When ticked, the spectrum overlay and the DX Spots list ([DX Spots List](#dx-spots-list)) hide every spot that doesn't match an entry in your watch list — useful on a busy band where dozens of yellow labels make the spectrum hard to read. The watched spots remain visible (still drawn in red on the spectrum), and toast/beep alerts still fire as normal. Untick to bring all spots back. The setting is remembered per browser.

**What happens when a watched call is spotted:**

- A small red **alert toast** appears with the callsign, frequency, spotter and any comment from the spot. The toast fades after about 8 seconds. **Click the toast to QSY VFO A directly to that frequency.**
- A short two-tone **beep** plays (only after you've interacted with the page — browsers block audio until the user has clicked something on the page first).
- On the spectrum panel, the watched callsign is drawn in **bright red** instead of the usual yellow, so you can see it at a glance.

![DX Alert toast — shown when a watched callsign appears in the cluster feed](../pictures/DX-Alert-PopUp.png)

**Moving the alert toast.** The toast appears in the bottom-right of the page by default, but you can **drag it anywhere on screen** by pressing and holding on it and moving the mouse. The new position is remembered between sessions, so the next alert appears in the same place. (Click without dragging still QSYs as normal — the app distinguishes the two by checking whether the pointer actually moved by more than a few pixels.)

The list of watched calls is saved across app restarts in your user settings file. You don't need to re-enter it after a reboot. Close the watch panel with the **×** button in its title bar; drag the title bar to reposition the panel anywhere on screen — the position is remembered between sessions.

## DX Cluster

Connect to a DX cluster server to overlay live DX spots on the SDR spectrum display. Spots appear as small yellow callsign labels at each spot's frequency on the spectrum panel; clicking a spot tunes VFO A exactly to that frequency. See [Spectrum Display](spectrum.md#spectrum-display) for how the overlay behaves on crowded bands.

There is **no default cluster server** — pick one you have access to. The connection is only made when you tick the **Enable** switch below.

This needs an **internet connection**, as do [RBN spots](#reverse-beacon-network-spots) and the update check. On a shack PC with no internet, leave the **Enable** switch off — if you switch it on anyway, nothing breaks: the status badge sits at *Disconnected* and YWC keeps retrying quietly in the background. Nothing else in the app is affected.

| Setting | Description |
|---------|-------------|
| Enable DX cluster connection | Master on/off. When off, no connection is made and no spots are received |
| Cluster host | Hostname or IP of the DX cluster, e.g. `dxspider.co.uk` |
| Port | TCP port. Most clusters use 7300, 23, or 8000 |
| Login callsign | Your amateur callsign — sent to the cluster when it prompts for login. Most clusters require a valid licensed call |
| Password | Only for clusters that ask for one after the callsign. Leave blank otherwise. It is sent in plain text, like every telnet cluster login, so don't reuse a password from anywhere else. **Test cluster connection** sends it too. Once saved, the box stays empty and shows **Saved**: leave it blank to keep the password, type a new one to replace it, or tick **Clear saved password**. It is kept in its own file, never in settings exports, backups or logs. |
| Spot age-off (minutes) | Spots older than this are removed automatically. Typical 15–30 minutes |
| Post-login commands | DXSpider commands to send after the callsign is accepted (one per line). See subsection below. |

**Common cluster servers** (the app does not endorse any particular one — these are starting points; cluster servers come and go, so if one stops responding try another):

- `dxspider.co.uk` port 7300 (DXSpider, UK — G6NHU-2 in Essex, RBN-fed, low latency from the UK)
- `ei7mre.ath.cx` port 7300 (DXSpider, Ireland)
- `cluster.f1led.fr` port 7300 (DXSpider, France)
- `dxfun.com` port 8000 (DXSpider, Spain)
- `ve7cc.net` port 23 (AR-Cluster, Canada — globally connected, higher latency but very stable)

**Post-login commands** — many DXSpider clusters ask you to set your location and other details once you've logged in. Rather than typing those commands into the cluster on every connect, list them in this textarea (one per line) and the app sends them automatically each time. Lines beginning with `#` are ignored, and a leading `/` is stripped (so you can paste DXSpider help syntax verbatim).

Common things to put in this textarea:

```
set/qra YOUR-GRID         # your Maidenhead grid square, e.g. AB12CD — improves your spot list
set/name YOUR-NAME        # your name as it appears to other users
set/skimmer               # RBN spots through the cluster, unfiltered; the RBN switch in the DX Spots list is better
set/filter ...            # whatever spot filters you prefer
```

Use your own callsign, grid square and name. The cluster uses these details to identify you.

The app uses a generous parser that accepts spot lines from AR-Cluster, CC-Cluster, and DXSpider format servers. The cluster connection sends the configured callsign 1.5 seconds after the TCP socket opens — this handles servers whose login prompt has no newline (which would otherwise cause our reader to hang silently).

**Test cluster connection** *(v2.2.2 and later)* — a yellow **Test cluster connection** button appears below the Post-login commands textarea. Click it and the app opens a TCP connection to the host/port/callsign you've typed into the form (**without** saving them first), sends your callsign, reads about ten seconds of output, then shows the full transcript in a popup so you can see exactly what the cluster said back. Use it to verify a new cluster before committing to it, to confirm a working cluster is still up after a network change, or to diagnose a connection problem.

![Successful Test cluster connection against dxspider.co.uk:7300 — the modal shows the full login transcript including the cluster's welcome banner, and the button below has turned solid green with the "Cluster connection successful" label](../pictures/Settings_Test_Cluster.png)

Outcomes:

- 🟢 **Green button + "Cluster connection successful"** — the cluster accepted the connection and sent data. Safe to Save Settings.
- 🟡 **Yellow button stays, red error in the popup** — connection failed. The popup's status line explains why: *host unreachable* (DNS or firewall), *connection refused* (host alive but nothing on that port), or *connected but no data within 10 seconds* (port answered but isn't speaking the cluster protocol — probably wrong port).

The button resets to yellow on every click, so retesting after editing the host gives a fresh visual cue rather than carrying over a stale result.

**Status badge on the spectrum panel** — top-right corner of the spectrum canvas shows the live cluster connection state:

- 🟢 green **DX: connected** — connected and receiving
- 🟡 amber **DX: connecting** — opening the TCP socket
- 🔴 red **DX: disconnected** — connection dropped or initial connect failed
- ⚫ grey **DX: off** — feature disabled or settings incomplete

If the badge stays red, hit `http://localhost:8080/api/dxcluster/status` in a browser — the `detail` field shows the underlying error message (e.g. "No such host is known").

**Diagnostic log** — every line received from the cluster is written to:

```
%APPDATA%\MM5AGM\Yaesu Web Control\dx-cluster.log
```

The file is rewritten on each new connection so it never grows large. Open it in any text editor to see the raw protocol exchange — useful for troubleshooting or just to watch what the cluster is sending. There is also an HTTP endpoint `http://localhost:8080/api/dxcluster/recent` that returns the last 100 lines as plain text in a browser.

If the connection drops, the app reconnects automatically after 15 seconds. Disabling the toggle in Settings stops reconnection attempts.

> **Note on registering to send spots:** Most clusters accept connections from any callsign for *receiving* spots, but require a one-off email registration before they accept spots you upload (the cluster will tell you the address). YWC only receives spots — it does not send any — so you can ignore that prompt.
