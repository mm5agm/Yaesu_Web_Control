# RTTY Contest

*New in v2.5.4, and still being tested.*

![The RTTY Contest screen on the German weather station DDK9: the spectrum over the waterfall with the two tones, the RTTY tuner docked at the side with a sharp cross at Mark 2448, Shift 450, 50 baud, reversed, and decoded text giving the callsign, the frequencies and a gale warning for the German Bight](../pictures/RTTY_DDK9_RTTY_Contest.png)

*The German weather station DDK9 on 10.1008 MHz. The decoded text is the station giving its callsign and frequencies, then a gale warning.*

**RTTY Contest** has only what a contest RTTY operator uses, on one screen: the frequency, the spectrum over the waterfall, and the RTTY tuner docked at the side. Pick it from **Views** on the Radio panel ([Radio panel](radio-panel.md)), or go to `http://localhost:8080/rtty-contest`. **VIEWS**, next to the RTTY CONTEST title, goes back to the other GUIs. **MENU**, beside it, has the same pages as the Radio panel's MENU (Settings, Application Setup, Memories, Labels, Meter Calibration, Diagnostics, the User Manual and About), each in a new tab, so the contest page keeps running behind it.

While it is open, its tuner keeps the radio in the mode chosen in **MODE** (below). CW Reader Mode can't switch the radio to CW while the page is open, so close it, or use another GUI, for CW.

**The top strip**

- **The frequency** of the receiver on screen. Click it to type a frequency: `14.08` and `14080` and `14080000` all mean 14.080 MHz. Enter tunes there and Esc leaves it as it was. Hold the mouse over a digit and turn the wheel to move that digit up or down, as on the Radio panel.
- **MODE** is a list of RTTY-L, RTTY-U, DATA-L and DATA-U: DATA-L for AFSK, where your RTTY software makes the tones. A pick is kept (it is the same setting as **RTTY mode** in Settings), the tuner holds the radio in it, and the band keys use it. A mode outside the four, CW say, shows as itself in amber, so you can see at a glance that the radio isn't in RTTY: open the list to pick one. Then the tuner's **MARK / SHIFT**, then **RX** or **TX**.
- **Meters:** S, and PO, SWR and ALC while transmitting. **METERS** hides or shows them.
- **Main / Sub** chooses which receiver's spectrum is on screen, where there are two SDRs. The strip follows it. **BANDS** (below) can hide SUB.
- **DX SPOTS** switches the spot tags on the spectrum on and off. A tag sits at the frequency the spot gave on the cluster.
- **SPOTS** opens the DX spots list in a window of its own, the same window as the DX Spots pop-out on Classic. It shows the band you are on, or all bands with **All bands** ticked, so you can check whether a station has been spotted while the tags are off. Click a spot there to tune to it. The key is lit while the window is open; click it then to bring the window to the front. *New in v2.5.5, as Bruce VK2RT asked.*
- **SPAN** is a list in the label at the top of the spectrum, beside the frequency, and sets the SDR's span. As well as the radio's own spans it has **15 kHz** between 10 and 20, and **30 kHz** and **40 kHz** to fill the jump from 20 to 50. They are on the Radio panel and in Settings too, but not on Classic's span buttons. The FTdx101's own scope has none of the three, so an ACC scope panel leaves them out of the list.
- **REFINE**, beside SPAN, appears when the spectrum is the FTdx101's own scope from its ACC socket. It is how much the radio's frames are averaged before they are drawn, from **RAW** to **5**; see **Refine** in [SDR Spectrum Display](spectrum.md#sdr-spectrum-display).
- **LAYOUT** saves and recalls named layouts (below).
- **The theme list**, beside LAYOUT, is this page's colour theme, the same themes as the Radio panel. Until you pick one here the page follows the Radio panel's theme; once you have, the two are separate. The page's windows follow it, and it is kept in this browser, not in a layout. *New in v2.5.4.*

**The band keys**

Under the strip is a row of band keys for MAIN, and on the FTdx101MP and FTdx101D one for SUB. A key tunes that receiver to the RTTY part of the band and puts it in the mode chosen in **MODE**. The spot comes from your band plan's RTTY segment where it has one. Where it doesn't, the keys use 1.838, 10.140, 18.105, 24.925 and 50.300 MHz. The band plan the other GUIs use is not changed. **60 m and 4 m** (and **2 m** and **70 cm** on the FT-991A) have no RTTY spot here: their keys go to the radio's own band memory, as the band keys on the other GUIs do, and then to that mode. The key for the band each receiver is on is lit, however you got there.

**BANDS**, in the scope row, opens a box with a tick for each band key on each row, and a **Show SUB** tick. Untick the bands you don't work and their keys go. Hiding SUB takes away its tab and its band row, and puts the page back on MAIN. The choices are kept in this browser; they are not part of a layout.

**MEM**, next to BANDS, opens a list of your memories, the same ones the Memories page keeps. Click one to tune the receiver on screen, MAIN or SUB, to it. The memory that receiver is on is lit. The list stays open while you work, so you can hop between your spots. **EDIT** opens the Memories page in a new tab, to add, change or delete them; the list catches up when you come back. **×**, Escape or MEM again closes it. With more memories than fit on the screen, the list scrolls, all 99 if you have them. *New in v2.5.4, as Bruce VK2RT asked.*

**A set of memories just for the contest.** MEM lists the memories you have loaded, so keep your contest spots in a bank of their own ([Memory Banks](../how-to/memories.md#memory-banks)). On the Memories page, save the memories you use every day as a bank first (say *Everyday*). Then make the list just your contest spots and save that as another (say *RTTY Contest*). Load *RTTY Contest* before the contest and *Everyday* after it. Loading a bank replaces the memories you have now, which is why the everyday ones are saved first.

**The scope row**

- **REF** moves the bottom of the trace up or down from the noise floor. **AUTO** lets the floor follow the noise; off, it stays where it is.
- **RANGE** is how many dB the trace covers. **FIT** sets it so the strongest signal of the last few seconds just fits, as does a double-click on the bar between the spectrum and the waterfall.
- **WF BRIGHT** brightens the waterfall, so weak signals show up more. **+** and **−** go in 6 dB steps from **OFF** to +60. The spectrum trace is not changed. It is kept for each receiver, as REF and RANGE are, and the waterfall windows follow it. It works like **Bright** in the Radio panel's SCOPE box, but is kept separately. *New in v2.5.5, as Bruce VK2RT asked.*
- **WF ON TOP** puts the waterfall above the spectrum.
- **CLASSIC** / **SHARP** shows the spectrum look and switches it. **SHARP** (lit, the default) draws the spectrum the way the audio waterfall does: a thin line with no smoothing and no shading, and the audio waterfall's colours spread over the same levels as the trace. **CLASSIC** is the filled trace; the faintest traces in the noise stand out a little better there, so try it when hunting weak DX. One setting for the page, both receivers.
- **FIXED** holds the spectrum still while the dial moves. Click a signal and only the passband and the dial line move, so the stations stay where you saw them. The spectrum moves on only when the passband goes past the edge of the screen, or you change the span or the band. Tuning past an edge turns the page: the next stretch of band comes up with the passband near the opposite edge, so tuning up the band carries on from left to right. A jump of more than a screen width, such as a band change or a typed frequency, centres the passband instead. With an SDR on the radio's IF the picture is filled to both edges. Off, the spectrum is centred as described under Tuning.
- **STEP** is how far one notch of the mouse wheel moves the dial over the spectrum, 1 Hz to 1 kHz.
- **TRACE** is how thick the spectrum's line is: 0.5, 0.8 (the start), 1.2 or 2.
- **BANDS** chooses the band keys and whether SUB shows (above).
- **MEM** lists your memories, to tune to one (above).
- **CAT**, next to MEM, drops down your own CAT buttons ([Make your own CAT buttons](../how-to/cat-buttons.md)). If you have made [banks](../how-to/cat-buttons.md#banks), **BANK** chooses which to show. **EDIT** in its title bar changes them, and **⇱ WINDOW** opens them in a browser window of their own. *New in v2.5.8.*
- **POP OUT** opens the spectrum, the waterfall, or both, in a window of their own.
- **AUDIO**, on the same bar, opens the Audio Waterfall ([Radio Scope](radio-scope.md)) in a window of its own: the radio's receive audio with a guess at each signal's mode. Click a signal there to tune it onto the orange line. The key lights while the window is open; click it again, or **CLOSE** in the window, to close it. Layouts remember it like the other windows. *New in v2.5.6-pre6.*

**Tuning**

Click a signal on the spectrum or on the waterfall to tune to it. The **arrows** at the left and right edges of the spectrum (of the waterfall, with WF ON TOP) move the dial down or up by one span, to look along the band a screen at a time. The page never changes the mode when you click, whatever the band plan says about that part of the band. In RTTY the dial goes where the tuner's Mark and Shift put the signal in the middle of the filter. With AFSK in DATA-L and the software on Mark 1415 / 170, a click puts the dial 1500 Hz above the signal, and the mark lands on 1415. In DATA-U a click puts the dial below the signal instead.

In **DATA-L** and **DATA-U** the spectrum is centred on the middle of the DATA passband, not on the dial, so the signal you are reading is in the middle of the screen at any span. The dial line is drawn where the dial is, off to one side (to the right in DATA-L), or not at all at a span too narrow to reach it. A fine line marks the middle of the orange band, the radio's DATA SHIFT from the dial: with the Mark at 1415 and the Shift at 170, as MMTTY has them, a signal is tuned in when its two traces sit either side of that line. It goes with the passband shading. In RTTY-L, RTTY-U and every other mode the spectrum is centred on the dial. *New in v2.5.4.*

**The tuner**

The RTTY tuner ([RTTY tuner and reader](rtty.md)) is docked at the right, as in Contest Mode ([Contest Mode: the tuner on its own](rtty.md#contest-mode-the-tuner-on-its-own)). The keys on its bar:

- **DECODE** puts the decoded text in the tuning dial's place, under the tuner, and starts the decoder. The key then reads **VFO WHEEL**: press it to put the dial back, which stops the decoder. The text box has its own **POP OUT** (see *The tuning dial* below for how the two windows behave).
- **RTTY TUNER** moves the tuner into a window of its own, the same window every GUI pops its tuner out to. It sits under the **POP OUT** keys for the spectrum and waterfall, and goes with them. While it is out, the key goes and a note keeps the tuner's place; **Reattach** in the window puts it back.
- **ON TOP** puts it in a small window that stays above other programs, such as your logger, where the browser allows it (Chrome and Edge do).

The docked tuner starts small, 300 px wide; its grabs make it bigger. Under it is a box with the three controls a contest operator reaches for most:

- **PWR**, 5 W to the radio's maximum.
- **WIDTH**, the radio's IF widths for the mode (greyed in AM and FM).
- **SHIFT**, IF shift from -1000 to +1000 Hz in 20 Hz steps. Double-click it to centre it.

WIDTH and SHIFT follow the receiver on screen. A slider writes to the radio when you let go of it, or a moment after the last notch of the mouse wheel over it.

**PWR is kept for each band.** Set it on a band and a band key puts it back the next time you go to that band. *New in v2.5.4.*

**WIDTH is kept for each band.** A width you set on MAIN in your RTTY mode (the one chosen with MODE) is kept for the band you set it on, and stays kept after YWC restarts. A band key puts it back each time you go to that band, and the tuner uses it instead of the width it would work out ([What the tuner changes on your radio](rtty.md#what-the-tuner-changes-on-your-radio)). Closing the tuner leaves it as you set it. On a band where you haven't set one, an SH command in your RTTY setup gives the width; with no SH there, the tuner works it out. **CAT SET** forgets the widths kept on every band. While a band key is changing band, WIDTH shows the width it ends on, not the ones the radio passes through on the way. *New in v2.5.4.*

**The tuning dial.** Under those controls is the Radio panel's tuning dial, made smaller, in a box headed **VFO WHEEL**. Both parts tune the receiver on screen: the outer ring in big steps and the inner knob in small ones. Turn the mouse wheel over a part, or drag it round. Pick each part's step in the lists beside the dial, **OUTER** (100 Hz to start with) and **INNER** (10 Hz). The steps are kept in this browser. Dragged fast it speeds up, and runs on when let go mid-spin, as the Radio panel's dial does ([Radio panel](radio-panel.md)). The box reaches down to the bottom of the window. *New in v2.5.4.*

**MONI**, under PWR in the box below the tuner, switches the radio's monitor on and off and sets its level, so you can keep your own transmit audio quieter than the receiver and never wonder which you are hearing. It doesn't transmit. Your choice is kept in this browser: MONI is on each time the page opens unless you turned it off, and the level you last set is put back. Both are also put back after your RTTY setup is sent, by a band key or CAT SET, so an ML command in the setup doesn't undo them. The radio has one monitor, for MAIN and SUB alike. It stays on the page while the tuner is in a window of its own, as PWR does. *New in v2.5.4, as Bruce VK2RT asked.*

The dial and the decoded text share that place, one at a time: **DECODE** on the tuner's bar shows the text, and **VFO WHEEL** shows the dial again. Each has its own **POP OUT**, so either can go to a window of its own, on another monitor if you like, and the other then has the place to itself. A window stays out whichever is showing on the page. While it is out, its box on the page has no POP OUT, just a note saying where it went: putting it back is done from the window. **DOCK** in the dial's window, or **Reattach** in the text's, puts it back on the page if its place is showing there; if the other one is showing, it just closes the window. The decoder runs while the text is showing, on the page or in its window. *New in v2.5.4, as Bruce VK2RT asked.*

**AUTO**, at the end of the WIDTH row, is lit while the tuner works the width out itself, and dark while a width you set is kept; hold the mouse over it to see which width and band. Press it to go back to the band's starting width on the band MAIN is on: the width kept for that band is forgotten and, if your RTTY setup in Settings has an SH command, that width goes back on straight away. With no SH in the setup, the tuner sizes the filter again straight away if it is open, and closing it puts back the width from before it opened. Setting WIDTH by hand while the tuner is open keeps a width again. AUTO is only for MAIN, because the tuner only sets MAIN. *New in v2.5.4.*

**Your RTTY setup**

If you keep a string of CAT commands that set the radio up for RTTY (filters, DNR, the scope, menu items), paste it into **RTTY setup** on the Settings page under **RTTY Tuner**. A **CAT SET** key then appears next to MENU on RTTY Contest, and sends it to the radio: the lines for every band, then the ones for the band on screen. It also forgets the widths kept on each band, so every band goes back to the setup's width. The key shows **SENT**, or **NOT SENT** with the reason when you hold the mouse over it. Empty the box and save, and the key goes when you come back to RTTY Contest. *New in v2.5.4.*

- Commands end with `;`, as in the radio's CAT manual. They can be on one line or several.
- A line that starts with a band and a colon is sent only on that band, after the lines with no band, which are sent on every band:

  ```
  NR00;MD08;SH0010;RF02;
  20m: FA014090000;
  40m: FA007040000;
  ```

- **Send it when a band key on RTTY Contest is pressed**, under the box, sends it after each band key, with that band's lines.
- **Nothing that can transmit or write over what you keep in the radio is sent.** TX, MX, VX, KY, KM, PB, LM, AC, AM, BM, MW, MT, QI and PS are refused. One of them anywhere refuses the whole setup, so the radio is never left half set up. Nothing is sent while you are transmitting.

**Starting on RTTY Contest**

YWC can open on RTTY Contest instead of the page it usually opens. Add `rtty-contest` to the end of the shortcut's **Target**:

```
"C:\Program Files\MM5AGM\Yaesu Web Control\Yaesu_Web_Control.exe" rtty-contest
```

The other names are `radio`, `classic`, `experimental` and `settings`. If YWC is already running, choose **Keep** in the red window and that page opens in a new tab. With a name given the page opens even when **Open browser automatically on startup** is off. *New in v2.5.4.*

**Sizes, windows and layouts**

Drag the right edge, the bottom edge or the bottom-right corner of the spectrum, or of the docked tuner, to size it. A box you haven't sized fills the room it has. Each part that pops out leaves the page, and comes back with **DOCK** (or **Reattach**) in its window, or when its window closes.

**LAYOUT** saves all of this by name, on the computer running YWC: the sizes, the choices above, which parts are in windows of their own, and where each window is. Recalling a layout puts every window back where it was, so each can go on its own monitor. If the browser blocks some of the windows, a bar says so with a key for each: one click opens one window.
