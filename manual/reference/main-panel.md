# Classic page (main control panel)

The Classic page is YWC's home page, at `http://localhost:8080`. The pictures show an FTdx101MP with two SDRs; other radios show fewer controls.

**The top of the page.**

![The top of the Classic page with numbered callouts: the top bar, the meters, the power and mic gain row, the window keys, Remote Audio and the Radio Display](../pictures/Callouts_Classic_Top.png)

1. Page links: Experimental UI, Radio, RTTY Contest, FT8 Tiles, SSB Tiles, Settings and the rest ([Top Bar](#top-bar)).
2. User Manual, About and Close YWC.
3. Buttons that start WSJT-X, Log4OM and JTAlert ([Use other programs with YWC](../how-to/other-programs.md)).
4. UTC clock.
5. Memories ([Use radio memories](../how-to/memories.md)) and the S-meter history.
6. VFO B, swap, copy and split keys ([VFO Panels](#vfo-panels)).
7. Connection to the radio.
8. Radio power.
9. Meters ([Meters](#meters)).
10. Power, mic gain, speech processor, ATU and monitor ([Power, Mic Gain and Speech Processor](#power-mic-gain-and-speech-processor)).
11. Keys that open the VOX, CW, DX Spots, CW Reader and other windows ([Pop-out windows](#pop-out-windows)).
12. Remote Audio ([Set up Remote Audio](../how-to/remote-audio.md)).
13. Radio Display: the radio's own screen ([Set up the Radio Display](../how-to/radio-display.md)).
14. Radio scope controls.

**The spectrum and the VFOs.**

![The spectrum and the VFO panels of the Classic page with numbered callouts](../pictures/Callouts_Classic_VFOs.png)

1. Spectrum layout: stacked or side by side; VFO A, VFO B or both.
2. Span, RX, Hold and Live; the row below sets the range, speed, look, step and height ([Spectrum Display](spectrum.md#spectrum-display)).
3. Spectrum and waterfall: click to tune.
4. Band keys ([Band and Segment Selection](receive-transmit.md#band-and-segment-selection)).
5. Mode and antenna.
6. Filter display, Save to Mem and the QMB keys.
7. AGC, IPO, ATT, noise reduction, noise blanker and auto notch ([Receiver Controls](receive-transmit.md#receiver-controls)).
8. Manual notch and RF gain.
9. Segment, contour and APF.
10. Frequency (click a digit and turn the mouse wheel, [Frequency Display and Tuning](#frequency-display-and-tuning)), roofing filter and AF gain.
11. IF width, audio filter and IF shift ([IF Width, Audio Filter, IF Shift, and AF Gain](receive-transmit.md#if-width-audio-filter-if-shift-and-af-gain)).
12. Status line.
13. VFO B, the same again.
14. Clarifier.

**Sliders and the mouse wheel.** Every slider on this page moves one step for each notch of the mouse wheel while the mouse is over it, with **Shift** held ten steps, for finer adjustment than dragging. Scrolling the page past a slider doesn't change it: if the page was scrolling a moment before, the wheel keeps scrolling the page. The sliders that set a transmit level (Power, MIC Gain, PROC Level, Mon level, the VOX sliders and the remote audio TX gain) only take the wheel after you click or tab to them, so a stray wheel can't raise the power.

## Top Bar

The top bar contains navigation links, external application buttons, and the radio power button. The app name and current version number (e.g., **Yaesu Web Control v2.5.8**) are shown in the top-left corner.

**Update notification** — on startup the app silently checks the GitHub releases page for a newer version. If one is available, a small banner appears in the bottom-right corner listing what has changed, with a **Download** link that opens the releases page in your browser, and a **Dismiss** button. No banner appears if you are already on the newest version or if the internet is not available.

**What it offers you depends on which build you are running, and on nothing else.**

- **On a full release** — for example **v2.5.1** — the banner only ever tells you about another **full release**. Pre-releases are deliberately left out: if you want to try one you go and fetch it yourself from the [releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases), rather than being nudged towards a less-tested build while you're operating. There is no setting that changes this.
- **On a pre-release** — anything with a `-pre` in its name, such as **v2.5.2-pre6** — the banner also tells you about newer pre-releases, and marks them **Pre-release** so you can see what you are being offered. You chose to test, so leaving you on an old test build helps nobody; if you report something that three pre-releases ago fixed, neither of us finds out. When the finished version arrives you are offered that instead.

Either way the banner never offers you a nightly `unstable-` build, and dismissing it is remembered for that version.

**External app buttons** (WSJT-X, JTAlert, Log4OM, GridTracker, Fldigi) appear if they are enabled in Application Setup. The colour of each button indicates status:

| Colour | Meaning |
|--------|---------|
| Green | Application is running and connected |
| Yellow | Application is running but waiting for UDP data (WSJT-X only) |
| Red | Application is not running |

Click a button to launch the application. If it is already running, it is brought to the front.

The **WSJT-X** button also shows a red **TX** badge when WSJT-X is currently transmitting.

**Logger buttons** (N1MM Logger+, DXLab, HRD Logbook, N3FJP ACL) appear after them when ticked in [Application Setup](settings.md#logger-buttons). Green means the logger is running, red means it isn't, and grey means YWC can't find the program: click a grey one and YWC offers to open Application Setup.

**POWER button** (top right) turns the radio on or off. The button is green when the radio is on and red when it is off. If YWC can't open the radio's port, nothing is sent, the button stays red, and the log says why.

**UTC clock** — a yellow `HH:MM:SS Z` clock sits just left of the Buy Me a Coffee button. Amateur radio operates on UTC for logging, contests and beacon schedules, so the time is always visible regardless of your PC's local time zone.

> **Where the time comes from.** The clock reads your **PC's system clock**, converted to UTC. There is no separate network time source — YWC trusts whatever Windows says the time is. Hovering the clock gives a one-line reminder; **clicking it** opens a popover with a full explanation and step-by-step instructions for verifying Windows time-sync.
>
> **Why this matters beyond just the clock display.** The same PC time is also used for:
>
> - The **Age** and **Time UTC** columns in the DX Spots list ([DX Spots List](dx-spots.md#dx-spots-list))
> - The **15-minute spot age-out** ([Spectrum Display](spectrum.md#spectrum-display))
> - The **TX timeout warning** countdown ([Transmit Controls](receive-transmit.md#transmit-controls))
> - QSO timestamps in any external logger you're using (Log4OM, JTAlert)
>
> If the PC clock is wrong, all of those misbehave.
>
> **For users with constant internet**, Windows syncs against `time.windows.com` typically once a week or whenever the connection comes back. Your clock stays within a second of UTC without effort.
>
> **For users who operate offline a lot**, a typical PC clock drifts seconds-to-minutes per week. Fine for SSB casual logging, problematic for FT8 and contests. Re-sync whenever you reconnect to the internet (Windows Settings → Time & Language → Date & time → Sync now).

**Status line** — each VFO panel has its own compact one-line summary directly below the IF Width row, banner-coloured to match the panel (blue for VFO A, green for VFO B):

```
VFO A:  40m / USB / 7.100.000 / 100W
VFO B:  17m / USB / 18.110.000
```

The line shows the current band, mode and frequency, with transmit power appended on the VFO A line. When split mode is active the VFO A line ends with **SPLIT  RX** and the VFO B line ends with **TX**, making the transmit-vs-receive role obvious at a glance. The line updates live whenever any of these values change.

## Meters

A scrollable row of meters is displayed above the VFO panels. The leftmost slots are the S-meter(s) (and their optional history strips — see below). To the right of the S-meter(s) come the transmit-related meters, which depend on your radio model:

**FTdx101MP, FTdx101D** — two S-meters (VFO A / MAIN and VFO B / SUB, each an independent physical receiver chain) plus seven TX meters:

| Meter | What it shows |
|-------|--------------|
| S-meter A | Receive signal strength on VFO A / MAIN — always live |
| S-meter B | Receive signal strength on VFO B / SUB — always live |
| SWR | Standing wave ratio on the antenna — only active during transmit |
| Power | Output power in watts — only active during transmit |
| Compression | Speech compression in dB — only active during transmit |
| ALC | Automatic Level Control voltage — only active during transmit |
| Temp | PA temperature in °C |
| IDD | PA drain current in amps |
| VDD | PA supply voltage in volts. The dial is 40–55 V on the FTdx101MP and FTDX5000, whose 200 W finals run from 50 V, and 10–16 V on the FTdx101D, FTDX3000, FTdx10, FT-710 and FT-991A, which run from 13.8 V |

> **Why the radio's own front-panel meter is stuck on COMP/SWR while YWC is running.** On the FTdx101MP and FTdx101D, the radio's documented CAT command for reading SWR directly returns stale or wrong values, so YWC works around it by repeatedly telling the radio to display Compression and SWR on its own meter and reading both at once — about twice a second, for as long as YWC is connected. This is what YWC needs to show you an accurate SWR reading, but it also means you can't pick a different meter pair from the radio's own front panel while YWC is running; whatever you select gets overridden within half a second. This is expected behaviour, not a fault — there's no radio-side setting that avoids it.

**FTDX3000** — single S-meter (VFO A) plus the same seven TX meters — FTDX3000 is a single-receiver radio, so there is no VFO B S-meter.

**FTdx10, FT-710** — single S-meter (VFO A) plus SWR, Power, Compression, ALC, IDD and VDD. There is no Temp meter, because neither radio has a temperature reading over CAT. Their IDD and VDD scales are not yet calibrated against a real radio; if yours reads wrong, the Meter Calibration page can correct it.

**FT-991A** - single S-meter (VFO A) plus SWR, Power, Compression, ALC, IDD and VDD. There is no Temp meter, because the FT-991A has no temperature reading over CAT.

All meters update in real time — about five times a second at the default 200 ms **Meter Poll Interval** (Settings → Radio Connection). Not everything is read on every cycle: the S-meter(s) and transmit state are, while PA temperature, VDD and the antenna selection are read every two seconds, because they change slowly and reading them costs bus time the meters need. Meters that only apply to transmit automatically read zero when the radio is receiving. The S-meter(s) are always live.

> **Reading the SWR meter above 3:1.** The SWR dial is marked 1.0 to 3.0, so the
> needle stops climbing once the SWR passes 3:1 — a 3:1 match and a 10:1 match
> park it in exactly the same place. When that happens the readout under the dial
> turns amber, shows the true ratio, and adds a **▲** marker: for example
> **SWR 5.4:1 ▲** means the needle is against the stop and the real figure is
> 5.4:1. Trust the number, not the needle position, whenever the marker is showing.
> A screen reader announces the same reading as "5.4:1 - off scale".

The meter scales are calibrated to show meaningful units rather than raw ADC values. See [Calibrate the meters](../how-to/calibrate-meters.md) (Meter Calibration) if you want to adjust the calibration for your specific radio. Both S-meter gauges share the same calibration table — there's no separate MAIN/SUB calibration.

**S-meter history strip.** A small 30-second strip-chart can be shown to the left of each S-meter gauge in the top meter row (one per VFO on dual-receiver radios). Click the **S-hist** button in the top toolbar to toggle both on or off together (off by default; the choice is remembered between sessions). Each strip shows three things at once:

- **Green line** — the actual S-meter trace over the last 30 seconds. Lets you see QSB fading patterns and brief interference spikes that the analog needle barely registered.
- **Yellow dashed line** — the peak hold for the window, useful for noting a station's actual peak signal during an over without staring at the needle.
- **Red dashed line** — the noise-floor reference (the 10th-percentile reading in the window). When the line jumps up suddenly, a noise source has switched on — often a useful diagnostic when QRM appears.

The vertical axis is calibrated in S-units (S1, S5, S9, S9+30, S9+60) using the same calibration table as the analog gauge. The horizontal axis runs from **-30s** on the left to **now** on the right. The strip is purely a visual aid — none of the information is sent to the radio.

**Hiding the meters.** The **Hide meters** button at the end of the toolbar under the meters folds the gauges away, so the space goes to the spectrum and VFO panels. Only the gauges go: the Power, MIC Gain and PROC controls and the toolbar itself move up and stay, and the button becomes **Show meters** to bring them back. The meters keep reading while they are hidden, so they are current the moment they come back. The choice is remembered by the browser, so each PC or tablet keeps its own.

## Power, Mic Gain and Speech Processor

**Power slider** — Sets the transmit power from 5 W to 200 W (FTdx101MP, FTDX5000MP and FTDX5000D) or 5 W to 100 W (FTdx101D, FTDX3000, FTdx10, FT-710 and FT-991A). Drag the slider to set the desired power level. The current value is shown to the right of the slider. The Power meter beside it is scaled to the same figure, so full output always reads at the top of the dial whatever the radio.

The radio is the source of truth for RF Power. On connect, YWC reads the radio's current Power setting via the `PC;` CAT command and reflects whatever the radio reports — so if you change Power on the radio's front panel while YWC is closed, the new value appears in YWC when you reopen it. (Earlier versions overwrote the radio's setting with YWC's last-saved value on connect; that was incorrect and is fixed in v2.3.7.)

The slider snaps to 5 W steps for ease of dragging, but the numerical label shows the radio's **exact** value. If the radio is set to an odd value like 73 W or 91 W via the front-panel knob, the label reads `73 W` or `91 W` even though the slider visually sits at the nearest 5 W mark. Moving the slider yourself sends the chosen 5 W step to the radio, overwriting the odd value.

**MIC Gain / Data Out Gain slider** — Sets the microphone gain (0–100). When the radio is in a data mode (DATA-U, DATA-L, PSK, RTTY, or DATA-FM), the label changes to **Data Out Gain** automatically.

**PROC button** — Toggles the speech processor on and off. The button is amber when the processor is active and grey when off. The speech processor increases the average power of your transmitted audio, which can improve readability at the other end — particularly useful for SSB DX and pile-ups.

**PROC Level slider** — Sets the speech processor compression level (0–100). A typical starting point is around 50. Higher values increase average power further but can make the audio sound over-processed and harder to copy. Monitor the compression meter while speaking and aim for 6–10 dB of compression. Both the PROC on/off state and the level are saved and restored when the app restarts.

## VFO Panels

There are two VFO panels side by side:

- **VFO A** (blue border) — the main receiver, present on all supported radios.
- **VFO B** (green border) — on the FTdx101MP and FTdx101D this is a fully independent sub-receiver. On single-receiver radios (**FTdx10, FT-710, FTDX3000, FT-991A**) there is only one physical receiver chain inside the radio, so VFO B is a frequency / mode memory slot through which the single receiver is steered.

Both VFO panels stay full colour and fully editable on every supported radio — including single-receiver models (FTdx10, FT-710, FTDX3000, FT-991A). On those radios the toolbar **RX** / **TX** selectors show which VFO is receiving and transmitting; you can still set the other VFO's frequency, mode, and controls without swapping first. On **dual-receiver radios** (FTdx101MP / FTdx101D) an amber ring marks which band (MAIN / SUB) the main tuning knob currently controls.

**S-meter location — not in the VFO panels.** From v2.3.9 the S-meter(s) and their 30-second history strips live in the **top meter row** (just below the toolbar), not inside the VFO A / VFO B panels.

On **dual-receiver radios** (FTdx101MP / FTdx101D) there are **two** S-meter gauges side by side — VFO A / MAIN first, then VFO B / SUB — each with its own history strip, since MAIN and SUB are independent physical receiver chains with their own calibrated S-meter (`SM0;` and `SM1;` respectively). On **single-receiver radios** (FTdx10 / FT-710 / FTDX3000 / FT-991A) there is only **one** S-meter gauge, since there's only one physical receiver.

**Antenna selector visibility:** the per-VFO antenna dropdown is hidden on radios with a single antenna jack (**FTdx10, FT-991A**) since there is nothing to select between. Radios with multiple antenna jacks (FTdx101MP, FTdx101D, FT-710, FTDX3000) keep the selector.

Both panels have identical controls — changing a control on either panel writes to the radio.

**VFO-B toggle** — the **VFO-B** button in the toolbar shows or hides the VFO B panel. The last state is remembered across sessions.

**Clarifier strip** — the strip under the VFO panels holds the clarifier (RIT/XIT): which VFO it applies to, OFF / RX / TX / RX+TX, and the offset. Its **Hide** button at the right-hand end folds the controls away and leaves only the word **Clarifier** and a **Show** button. Hiding it changes nothing on the radio, and the choice is remembered by the browser.

**A↔B Swap** — the **A↔B** button in the toolbar swaps the frequencies and modes between VFO A and VFO B in one click. Available on all supported radios.

**B→A Copy** — the **B→A** button copies VFO B's frequency and mode into VFO A. **VFO B is left unchanged.** This is the right control to use when you want to transmit on VFO B's settings without enabling split — after the copy, VFO A holds the same frequency and mode as VFO B and the radio transmits normally on VFO A. Different from swap (which exchanges both VFOs), and different from split (which leaves the VFOs alone but uses VFO B as the TX frequency only while in RX/TX mode).

**A→B Copy** — the **A→B** button is the mirror operation: copies VFO A's frequency and mode into VFO B with VFO A left unchanged. Useful for seeding VFO B from your current operating frequency before nudging one of the two (e.g. to set up split manually).

**Split** — enables split operation: VFO A is the receive frequency, VFO B is the transmit frequency. The button turns red and shows **Split ON** when active. Pressing it again turns split off. **No frequencies are changed** — whatever VFO B is currently set to becomes the TX frequency. Use this button whenever you want to transmit on a different frequency from your receive frequency, including cross-band split (e.g. listening on 20m, transmitting on 6m) or any arbitrary TX offset.

**+5k (Quick Split)** — a DX pile-up convenience button. It always sets VFO B to **VFO A + 5 kHz** and enables split in one click. Use this when a DX station says "listening 5 up". It is not a general-purpose split button — it will overwrite whatever VFO B was set to. For any split scenario other than +5 kHz, set VFO B to the desired TX frequency first and then press **Split**.

> **Example — cross-band split (6m TX, 20m RX):**
> 1. Tune VFO A to your 20m listening frequency
> 2. Tune VFO B to your 6m transmit frequency
> 3. Press **Split** — you are now receiving on 20m and transmitting on 6m
> 4. Do **not** press +5k, as that would move VFO B back to 20m + 5 kHz

**RX / TX VFO selectors (single-receiver radios only).** On the single-receiver radios (**FTdx10, FT-710, FTDX3000, FT-991A**) a pair of small selectors — **RX [A│B]** and **TX [A│B]** — sits next to the Split and +5k buttons. They let you choose the receive VFO and the transmit VFO **independently**, instead of being limited to the fixed "VFO A receives, VFO B transmits" that the Split button gives. There is no separate split toggle here — **split is derived automatically: you are in split whenever the RX and TX VFOs are different.** That makes all four combinations available directly:

| RX | TX | Result |
|----|----|--------|
| A | A | Normal — receive and transmit on VFO A |
| A | B | Standard split (the same as the Split button) |
| B | A | Reverse split — receive on B, transmit on A |
| B | B | Normal — receive and transmit on VFO B |

**On the FT-991A, RX B is greyed out.** The FT-991A has no CAT command to move its receiver to VFO B, so only the two rows with RX on A are available from YWC. To listen on VFO B's frequency, press **A↔B** in YWC to swap the two frequencies, or press **A/B** on the radio. TX A and TX B both work.

The currently selected **RX** button is filled **green** (receiving); the selected **TX** button is filled **red** (transmitting) — the same colour convention as the radio's front panel. Unselected buttons stay outlined. The selectors follow the radio live, so if you change the receive or transmit VFO at the rig the buttons update to match.

These selectors are **not shown on the dual-receiver FtdX101MP / FtdX101D**, where VFO A and VFO B are two independent physical receivers. On those radios you choose the operating (receive) band by clicking a VFO panel's header, and the transmit VFO follows the **Split** button — see [VFO Panels](#vfo-panels) above and [Transmit Controls](receive-transmit.md#transmit-controls).

## Frequency Display and Tuning

The frequency display shows the current VFO frequency in MHz to 1 Hz resolution (e.g., **14.074.000**).

**Digit tuning with the mouse wheel:**

1. Click on any digit in the frequency display. The selected digit is highlighted.
2. Roll the mouse wheel up to increase that digit, or down to decrease it.
3. Carry-over is automatic — for example, scrolling 9 → 0 on the kHz digit also increments the 10 kHz digit.
4. The radio tunes **live as you scroll** — the frequency is sent several times a second so the rig tracks the display in real time, and the final position is always sent when you stop.
5. Click anywhere outside the frequency display to deselect.

**Clicking a digit also sets the spectrum wheel step.** Whichever digit you select becomes the step the mouse wheel uses over that VFO's spectrum panel — click the 10 Hz digit and the spectrum tunes in 10 Hz. The step is latched when you click, so it survives deselecting. See [Spectrum Display](spectrum.md#spectrum-display) for the other three ways to set it.

**▲ / ▼ step buttons** — small up/down buttons appear below the frequency display (always on a tablet or phone, and on any device when *Show frequency arrow buttons* is enabled in Settings for accessibility). Tap a digit to select it, then press **▲** / **▼** to step it. **Press and hold to repeat**, and the radio tunes live as it steps — it now tracks each step in real time rather than only jumping to the final value when you release.

---

**On-screen frequency keyboard:**

A numeric entry button (**⑁**) appears to the right of the **MHz** label on each VFO panel. Click or tap it to open a floating on-screen number pad for typing in a frequency directly.

The keyboard pre-fills with the current VFO frequency when it opens. The display shows the frequency as **XX.YYYYYY MHz** with the current digit position highlighted in blue.

You can enter digits by clicking the on-screen buttons **or by typing on your physical keyboard** — whichever is more convenient.

| Key | Action |
|-----|--------|
| **0–9** | Enter a digit at the cursor position and advance the cursor one place to the right |
| **.** | Decimal point: the digits typed so far are the megahertz, and the rest is zeroed. Type **3 . 6 3** for 3.630 MHz, or **1 4 . 0 7 4** for 14.074 MHz |
| **000** | Zero the last three digits (the hertz) |
| **◀ / ▶** | Move the cursor left or right without changing any digit |
| **⌫** | Zero the digit at the cursor and move the cursor left |
| **CLR** | Reset all digits to zero |
| **↵ Enter** | Validate and send the frequency to the radio, then close the keyboard |
| **✕** (title bar) | Close the keyboard without changing the frequency |
| **Esc** | Close the keyboard without changing the frequency |

The same actions are available from the physical keyboard: digit keys type digits; **.** or **,** is the decimal point; **← →** move the cursor; **Backspace** zeros the current digit; **Delete** clears all digits; **Enter** sends the frequency; **Esc** closes the keyboard.

If you enter a frequency outside the radio's range (0.030–75.000 MHz) an error message appears and the frequency is not sent.

**Moving and resizing the keyboard:** Drag the title bar to move the keyboard anywhere on screen (touch drag is also supported on tablets). Drag the bottom-right corner to resize it. The position and size are saved automatically and restored the next time you open the keyboard.

All keys have accessible labels for screen readers.

## Pop-out windows

A panel on the main page can be dragged around and resized, but it can't leave the browser window it's in. The CW Reader, CW Send and the RTTY Tuner open across the top of the window the first time, and after that where you last dragged them. If that place is now off the window, because you have changed the browser's zoom or moved to a smaller screen, the panel is brought back into view when it opens. To put one on a second monitor, open it in a window of its own. At the moment the **CW Reader** ([CW Reader](cw-reader.md)), **CW Send** ([CW Send](cw-send.md)), the **RTTY Tuner** ([RTTY tuner and reader](rtty.md)), each VFO's **Audio Filter** ([Audio Filter popout](receive-transmit.md#audio-filter-popout)) and the **DX Spots** list ([DX Spots List](dx-spots.md#dx-spots-list)) can do this. Radio Display ([Set up the Radio Display](../how-to/radio-display.md)) and Remote Audio already open their own windows in the same way.

- **To pop a panel out**, press the **↗** button in its title bar. The panel closes in the main page and opens in its own window. Its button on the main page changes to show that it's popped out, for example **CW Read (pop-out)**, and pressing that button brings the window to the front instead of opening a second copy.
- **To put it back**, press **Reattach** in the pop-out window. The window closes and the panel opens in the main page again. The CW Reader, CW Send and the RTTY Tuner come back at the size you left the window, as far as the main window has room. Closing the window with **×** also works, but leaves the panel closed.
- **To resize a pop-out**, drag the window's edges or corners, as with any window. The grip in the bottom-right corner that the panel has on the main page isn't there in a pop-out window, because the window does the resizing itself.
- **Size and position are remembered.** The next time you pop the panel out, YWC asks the browser for the same size and place, whatever the browser's zoom is set to. The first time, the CW Reader opens at a quarter of the screen (half its width by half its height), so it is a useful size on a large monitor as well as a small one.
- **Second monitor.** The first time, the window opens on the same monitor as the main page, so drag it across. Chrome and Edge only let a page put a window on a *different* monitor if you give it permission to place windows, so on a computer with more than one monitor the pop-out window shows a bar asking for it. Press **Allow**, then **Allow** again when the browser asks, and the window should reopen on the monitor you left it on. Press **Not now** and the bar doesn't come back; the window then reopens on the main page's monitor and you drag it across each time. Firefox doesn't ask, and places the window itself.
- **It goes behind the main page.** On the same monitor, clicking or scrolling the main page brings the main page to the front and covers the pop-out window, as with any two windows. A browser can't keep a window on top, so the pop-out is at its best on a second monitor. Press the panel's button on the main page, for example **CW Read (pop-out)**, to bring it back to the front, or use **Alt+Tab**.
- **A blocked pop-up.** If your browser blocks the window, YWC says so. Allow pop-ups for YWC's address (usually `http://localhost:8080`) and press **↗** again.
- **Reloading the main page** while a panel is popped out is fine. The main page still knows the window is open.
- **Pop-out windows belong to this computer.** A tablet or a second PC using YWC at the same time keeps its own panels and doesn't see your pop-out.

## Experimental UI

**Experimental UI** in the top bar opens a second way of working the radio, at `http://localhost:8080/flexui`. It was written by Fabio Valente (CS7CDC). The Classic page described in the rest of [Classic page (main control panel)](#) is unchanged; you can go back to it with **Classic Home** in the Experimental UI's top bar, and both can be open in different tabs at once.

The Experimental UI is a dark workspace made of panels: **VFO A**, **VFO B**, **VFO Actions**, **Buttons**, **Levels**, **Linear Meters**, **Clarifier**, **Spectrum A**, **Spectrum B**, **Radio Display**, **Radio Scope** and **Remote Audio**. They control the radio exactly as the Classic page does; what is different is how they are laid out.

![The Experimental UI with numbered callouts: the toolbar along the top and the panels below it](../pictures/Callouts_Experimental.png)

1. Page links: Classic Home, Radio, Settings, the manual and the rest.
2. Apps and Memories.
3. Layouts: the name of the one in use, **Save current as…** and **Manage layouts…**.
4. **Panels**: show or hide each panel.
5. **Size** of the text and controls.
6. **Reset layout**.
7. Connection to the radio and radio power.
8. Linear Meters: SWR, power, compression, ALC, temperature, current and voltage.
9. Levels: power, mic gain, processor, monitor and the TX VFO.
10. VFO Actions: swap, copy, split and +5k.
11. Buttons: ATU, VOX, and the keys that open the CW, DX Spots, Voice and other windows.
12. Remote Audio.
13. Clarifier.
14. Spectrum A: click to tune.
15. Spectrum B.
16. VFO A: frequency, S-meter, gains, band, mode, filters and receive settings.
17. VFO B, the same again.
18. Radio Display and Radio Scope, as tabs behind VFO B.
19. Panel buttons: pop the panel out into a window of its own, or fill the page with it.

- **Arranging panels.** Drag a panel by its tab to move it. Drop it on the edge of another panel to dock it beside it, or in the middle to put the two together as tabs. Drag the dividers between panels to resize them.
- **Popping a panel out.** The **Popout selected tab** button at the right of a panel's tab bar moves the panel into a window of its own, which you can put on another screen. It works there just as it did in the main page, and resizing the window resizes the panel. Close the window to bring the panel back into the main page. It comes back as a tab, but not always in the place it left; **Reset Layout** puts every panel back in its usual place.
- **Spectrum Look.** Spectrum A and Spectrum B have **Look** beside Smooth, as on the Classic page: **Classic** or **Sharp**.
- **Showing and hiding panels.** The **Panels** menu in the toolbar shows or hides each one, so a panel you have closed can be brought back.
- **UI size.** The **Size** box (Extra small to Large) changes the size of the text and controls without moving the panels.
- **Layouts.** The layouts menu in the toolbar, which shows the name of the layout in use, holds named arrangements. **Save current as…** saves what is on screen under a name, and **Manage layouts…** renames or deletes them. Layouts are saved in YWC itself, not in the browser, so another browser or PC using the same YWC sees the same list. Once a named layout is chosen, changes to it are saved as you make them. **Default** is the built-in arrangement and is never overwritten: changes made to it are kept by this browser only, until you save them under a name.
- **Reset layout** puts the panels back where the Default arrangement has them.
- **Active VFO.** On the FTdx101MP and FTdx101D, click a VFO's tab (**VFO A** or **VFO B**) to make that VFO the active (MAIN/SUB) band, as clicking the VFO's heading does on the Classic page. The active VFO's tab is marked with a dot.
- **RX and TX.** On the single-receiver radios (FTdx10, FT-710, FTDX3000, FT-991A), the **RX A/B** and **TX A/B** buttons in the toolbar choose the receive and transmit VFOs separately; split is on whenever they are different. The FTdx101MP and FTdx101D don't show them: there, **Split** in the **VFO Actions** panel moves transmit to VFO B, as on the Classic page. On the FT-991A, **RX B** is greyed out because the radio can't choose its receive VFO over CAT; use Swap A/B instead.

It is called experimental for a reason. It is a separate copy of the page's code, so a fix made to the Classic page doesn't reach it automatically and the two can behave a little differently. If something works on the Classic page and not here, please report it and say which page you were on.
