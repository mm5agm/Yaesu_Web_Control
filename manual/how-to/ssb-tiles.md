# Use SSB Tiles

*New in v2.5.8-pre17, still being tested.*

**SSB Tiles** (`/ssb-tiles`) is a page of large tiles for listening round the voice part of a band with a switch, an eye-gaze tablet or Windows Voice Access instead of a mouse and the dial. Every tile is one click. Nothing needs holding down, typing or double-clicking. It was made for the same operator as [FT8 Tiles](ft8-tiles.md), in [#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332).

**Nothing on this page transmits.** There are no Tune or voice message tiles in this version.

## Opening it

- On the Classic page or the Experimental UI, click **Tiles** in the menu bar, then **SSB Tiles**.
- On the Radio panel or RTTY Contest, click **VIEWS**, then **Tiles**, then **SSB Tiles**.
- On a tablet, use the address in the **Network Access (Tablets/Phones)** line at the top of YWC's **Settings** page with `/ssb-tiles` on the end, for example `http://192.168.1.20:8080/ssb-tiles`.

## Scanning

The idea is that a scan keeps going on its own, and you click **Stop** when you hear someone. Because it takes a moment to reach Stop, Stop goes back a few seconds, to where the scan was when you heard them.

| Tile | What it does |
|---|---|
| **Scan: Down / Up** | Starts tuning down or up the band, and keeps going until you click **Stop**. It stops by itself at the end of the voice part of the band. If the radio is in a mode that isn't for voice (DATA-U, CW and so on), it first sets the usual sideband: LSB on 40 m and below, USB above. |
| **Stop** | Stops a scan or a fine glide. After a scan it goes back the number of seconds on the **Stop goes back** tile. After a fine glide it stays where it is. |
| **Fine: Down / Up** | Glides slowly, 100 Hz a second, to get the voice clear. Click **Stop** when it sounds right. |
| **Back 2 s** | After a scan, goes another 2 seconds further back each time you click it, in case Stop didn't go back far enough. It says so when it reaches where the scan started. |
| **Fast / Slow** | Scan speed: 2 kHz a second or 250 Hz a second. Click to change. The page remembers it. |
| **Resume** | Starts the last scan again in the same direction. |
| **Stop goes back** | How far Stop goes back: 0, 2, 4, 6, 8 or 10 seconds, the next one each click. Set it to about how long it takes you to reach Stop. The page remembers it. |
| **Spot 1** to **Spot 6** | Voice stations spotted on this band in the last 30 minutes. A click tunes to the station and sets the usual sideband. Spots need the DX cluster turned on in Settings. |
| **More spots** | Shows the next six spots when there are more. |
| **Band and mode** | Opens the band and mode tiles. |
| **Tiles pages** | Goes back to the **Tiles** list, which has **Main page** for YWC's Radio page. The Radio page then shows a big **◀ Back to SSB Tiles** button at the top left. |

A scan also stops by itself when the radio transmits, when somebody turns the dial or changes the frequency from another program, or when the page has been closed for 5 seconds. The status line says why.

## Band and mode

**Band and mode** shows a tile for each band from 160 m to 10 m (no 60 m) and the modes LSB, USB, CW, FM and AM. Choosing a band puts the radio on it with its usual sideband, at the start of the voice part if the radio wasn't already there. **Back to tuning** returns to the scan tiles.

## The top bar

The top bar shows the frequency, band and mode, which part of the band the radio is in (**CW**, **Data** or **Voice**), the S-meter and whether the radio is receiving or transmitting. Under it is a bar of the band with a red mark at the radio's frequency. The parts follow the band plan in **Settings** (UK or USA). They are simplified, a guide only.

**Close YWC**, at the top right, opens the page to close YWC, as on [FT8 Tiles](ft8-tiles.md).
