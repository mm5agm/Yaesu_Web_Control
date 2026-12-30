# Receive and transmit controls

## Receiver Controls

Each VFO panel has a row of dropdowns for the main receiver settings. All are two-way — if you change a setting on the radio's front panel, the dropdown updates automatically.

**Mode** — Select the operating mode:
LSB, USB, CW-U, CW-L, FM, FM-N, AM, AM-N, RTTY-L, RTTY-U, DATA-L, DATA-U, DATA-FM, DATA-FM-N, PSK

**Antenna** — Select the antenna connector: ANT 1, ANT 2, ANT 3.

Your antenna choice is **remembered per band per VFO**. Set Ant 1 on 20 m and Ant 2 on 6 m once, and switching between those bands later automatically restores the right antenna without you having to click again. VFO A and VFO B have independent memories — useful on FTdx101MP/D where Main and Sub can listen on different antennas at the same time, and on single-receiver radios where you might want different defaults depending on whether you're using VFO B as a scratch slot.

Existing installs auto-populate empty slots on the next startup with whatever the radio currently has, so you don't need to manually click through every band to seed it.

**Roofing Filter** — Select the roofing filter bandwidth: 12 kHz, 3 kHz, 1.2 kHz, 600 Hz, 300 Hz

Selecting a narrower roofing filter can change the IF Width as well. If IF Width is at 4.0 kHz and you drop the roofing filter from 12 kHz to 3 kHz, the radio itself pulls IF Width down to 3.0 kHz at that moment, and the IF Width dropdown and the Filter Function Display follow — the radio's own screen shows the same change. That is the radio's doing, not the app's: the app only sends the roofing filter command and reads the result back. It is a one-off adjustment, not a limit: you can widen IF Width again afterwards (3.5 kHz behind a 3 kHz roofing filter is allowed, and the roofing filter then does the real narrowing — see the Filter Function Display below), and going back to 12 kHz does not restore the width the narrower filter took away.

**Control column** (the two-column grid of dropdowns to the right):

| Control | Options |
|---------|---------|
| AGC | OFF, FAST, MID, SLOW, AUTO |
| IPO/AMP | IPO, AMP1, AMP2 |
| ATT | OFF, 6 dB, 12 dB, 18 dB |
| DNR | OFF, ON |
| NB | OFF, ON |
| NB Level | 1–20 (noise blanker depth; only relevant when NB is ON) |
| Auto Notch | OFF, ON |
| Man Notch | OFF, ON |
| Notch Hz | Slider 10–3200 Hz (only relevant when Man Notch is ON) |
| RF Gain | Slider 0–255. Controls the RF preamplifier gain. At 255 (maximum) sensitivity is highest; reducing RF Gain is useful when a strong nearby signal is causing overload that AGC and IPO cannot handle. |
| Squelch | Slider, shown in every mode *(new in v2.5.8-pre32; before that, only in the FM modes)*. It goes to 100 on the FTdx101, FTdx10, FT-710 and FT-991A, and to 255 on the FTDX3000, FTDX1200, FTDX5000 and FTX-1. 0 = squelch fully open (hear everything); higher values cut off weaker signals. |
| RX (FTdx101MP and FTdx101D only) | Button in each receiver's heading. Switches that receiver on or mutes it, as the RX keys on the radio do. It does not transmit. A muted receiver shows an amber **MUTED** badge. *New in v2.5.8-pre39.* |

All of these settings are read from the radio when the app connects.

**Filter Function Display** — A compact display positioned alongside the band buttons, between the band button column and the receiver controls column. It draws the shape of the active DSP filter passband from the radio's current IF Width, IF Shift and notch/contour settings, labels the roofing filter, and fills the passband with the receiver's audio spectrum.

![The Filter Function Display in DATA-U at a 3 kHz IF Width on 20 m, with the FT8 stations filling the passband from edge to edge and the roofing filter named in the corner](../pictures/Filter_Function_Display.png)

It is drawn the way the radio draws its own: across a fixed audio span of 0–4 kHz, with the passband where it really sits, so a 600 Hz SSB filter is a narrow slot a third of the way across and a 3 kHz one nearly fills the box — put the two side by side and they match. The difference is that this one has frequency labels along the bottom edge, which the radio's does not. (Versions up to 2.5.2 zoomed the axis to fit the passband instead, so the trapezium always filled the panel whatever the width; that mode is still in the code should it ever be wanted back.) The span only stretches when a passband would run past it — AM at 9 kHz, or a wide CW filter about a low pitch.

The trapezium is the DSP filter — the IF Width setting — and it grows and shrinks with that setting alone, as on the radio. The roofing filter is a separate, earlier filter, and where it is narrower than the IF Width you see it in the bars instead: a 300 Hz roofing filter behind a 2.9 kHz IF Width draws as a narrow hump of band noise in the middle of a wide trapezium, with a much lower floor either side, which is exactly what the radio's own display shows. Earlier versions clamped the trapezium to the roofing width, which was reasonable while the bars were not real; now that they are, it hid that hump.

- The **red-bordered trapezoid** represents the active **DSP filter passband** (the IF Width setting). The sloped sides reflect the filter roll-off characteristic at the passband edges.
- **Green bars** inside the trapezoid are the spectrum of the receiver's audio — what the filter is actually passing, the same thing the radio's own filter display draws. YWC gets that audio from the radio's USB sound device: set **Radio RX device** under **Settings → Remote Audio** ([YWC host setup](../how-to/remote-audio.md#ywc-host-setup)) and the bars appear; remote audio itself does not need to be switched on, and nothing is played anywhere. The host analyses the audio and sends the result to every open main page about twelve times a second; the USB device is opened only while a main page is showing and released when the last one closes. If Remote Audio *is* playing in the browser, the bars come from that instead, with slightly less delay (not on the FTdx101 or FTX-1, where the host's picture keeps the two receivers apart). A switch on the same Settings card, **Show the radio's RX audio in the Filter Function Display**, turns the feed off if you would rather not have the device open. With no RX device set the trapezoid is drawn empty. Earlier versions filled it with a moving pattern that was not derived from any signal at all; that has been removed, because it looked exactly like received signal and it was described here as if it were.
- **VFO B's bars** appear on the FTdx101D and FTdx101MP, which send MAIN on the left channel of the USB audio and SUB on the right. Each display shows its own receiver, and one that is muted on the radio shows no bars. The FTX-1 works the same way from v2.5.8-pre11: an owner has checked it on a real FTX-1, and turning SUB's RF gain right down quietens only VFO B's display. On other radios only VFO A has bars, and VFO B's display shows the filter shape alone. If Windows gives YWC the sound device as mono, only VFO A has bars, whatever the radio.
- A **"Roof Nk" label** in the top-right corner shows the currently selected roofing filter (e.g. "Roof 3k", "Roof 12k", "Roof 600"). The trapezium does not change with it, so the label is how you see which roofing filter is in circuit — and, when it is narrower than the IF Width, the bars show its effect as described above.
- **Passband width** reflects the current IF Width setting.
- **Passband position** shifts left or right as the IF Shift slider is adjusted — the display updates live while dragging the slider. Where the passband sits in SSB was measured on my FTdx101MP with the audio feed above, one width at a time: widths of 850 Hz and below are centred on 1500 Hz, the IF centre (300 Hz is roughly 1350–1650 Hz), and the wider settings narrow in from the 3 kHz default with about a third taken off the low side and two-thirds off the high (2.4 kHz is roughly 300–2700 Hz). Earlier versions drew every SSB width starting at 300 Hz and growing upward, which put the trapezium in the wrong place at everything but 3 kHz — and, once the bars were real, put the signal outside it. In CW the passband is centred on your CW pitch for the narrow widths, measured the same way; once a width is too wide to sit centred on the pitch (from about 800 Hz with a 700 Hz pitch) its low edge stops at about 250 Hz and it grows upward from there, so a 3.5 kHz CW filter fills the display much as the radio's own draws it. Earlier versions centred every CW width on the pitch, which sent the wide ones off the left of the display.
- A **white downward arrow** appears on the top edge of the passband when the Contour filter is active, indicating the contour centre frequency. It moves as the contour frequency slider is adjusted.
- A **dark vertical bar** marks the Manual Notch frequency while Man Notch is on, and a **cyan wedge** marks the APF peak while APF is on (CW). Both sit at the frequency the radio is set to, so they move with the IF Shift slider along with the rest of the passband.
- The display updates automatically whenever any filter parameter changes, whether adjusted from the browser or from the radio's front panel.

## IF Width, Audio Filter, IF Shift, and AF Gain

**IF Width** — Sets the DSP filter bandwidth.

The IF Width dropdown is **mode-aware**: the SH command code sent to the radio is the same in every mode, but the resulting bandwidth differs per mode. In SSB code 8 gives 1650 Hz; in CW the same code gives 400 Hz. The dropdown labels are rebuilt automatically when you change mode so they show the actual bandwidth the radio will use.

- **SSB modes** (LSB, USB) show the wide SSB widths — from 300 Hz up to around 3.2 kHz (4 kHz on FTdx10/FT-710).
- **CW, RTTY, PSK and DATA modes** (DATA-L, DATA-U) show the narrow widths — from 50 Hz up to 3 kHz or so. DATA uses this set because the radio does: in DATA, code 13 is 1.2 kHz, not the SSB set's 2.3 kHz. Earlier versions labelled DATA with the SSB widths, so picking "2.4 kHz" in DATA-U actually gave you 1.4 kHz. For FT8 and other wide data modes, pick **3.0 kHz** or wider.
- **AM and FM modes** hide the IF Width dropdown — the SH command does not apply in those modes (the radio uses fixed filters, or a separate narrow/wide mode toggle).

On the **FTDX5000, FTDX3000, FTDX1200 and FT-991A**, half of the widths need the radio's **NAR** (narrow) switch on and the other half need it off. You don't have to press it: YWC sets NAR to suit the width you pick, then reads the width back from the radio. CW, RTTY, PSK and DATA go down to 50 Hz on these radios.

If the radio refuses a width, the dropdown goes back to the one the radio is really using.

The first entry in the dropdown ("Default") is the radio's mode-dependent default, which varies by the selected roofing filter. The current width is read from the radio on connect; selecting a new value sends it immediately.

Selecting a roofing filter narrower than the current IF Width makes the radio reduce the IF Width to match, and the dropdown updates to show the new value — see the Roofing Filter note in [Receiver Controls](#receiver-controls).

**Audio Filter button** — Opens the **Audio Filter** popout dialog for this VFO, where you can adjust the per-mode LCUT FREQ, LCUT SLOPE, HCUT FREQ and HCUT SLOPE. See [Audio Filter popout](#audio-filter-popout) for the full description. Replaces the IF Low Cut dropdown that was in this row in v2.3.9 and earlier — that control was sending a CAT command no current Yaesu HF radio actually supports, so it was a no-op. The new Audio Filter popout uses EX menu commands that the radio honours.

> **About the FTdx101 "4 kHz" firmware update** — Yaesu's 2023 firmware release notes mention *"Increased RX IF Band WIDTH up to 4000 Hz"* for SSB, CW, RTTY, PSK and DATA. This is **not** an extension of the IF Width dropdown's range. The FTdx101's IF DSP filter (SH command) still tops out at 3.2 kHz in SSB and 3.0 kHz in CW — the dropdown values in this app are correct and match the Yaesu CAT manual.
>
> What the firmware *did* extend is **HCUT** — the audio high-cut filter that shapes audio inside the IF passband. HCUT now goes up to 4000 Hz (was 3000 Hz). You can now adjust HCUT directly from YWC's **Audio Filter** popout ([Audio Filter popout](#audio-filter-popout)) — no need to dig through the radio's own touch-screen menu.

**IF Shift** — Shifts the passband centre ±1000 Hz in 20 Hz steps. Drag the slider or use the keyboard arrow keys. The current offset is shown next to the slider.

**Zero button** — Resets IF Shift to 0 Hz instantly.

IF Shift is persisted and restored on startup.

**AF Gain** — Sets the audio output level (0–255). Drag the slider and release to send the new value to the radio.

## Audio Filter popout

The **Audio Filter** button on each VFO panel (where the old "IF Low Cut" dropdown used to be) opens a popout dialog for adjusting the receive audio passband shape for the VFO's current mode.

Four controls in each dialog:

| Control | What it does |
|---|---|
| **LCUT FREQ** | Low-cut filter frequency. OFF, or 100 Hz – 1 kHz in 50 Hz steps. Sliders show Hz; tick **Off** to disable the filter entirely. |
| **LCUT SLOPE** | Toggle button: **6 dB/oct** (gentle) or **18 dB/oct** (steep). |
| **HCUT FREQ** | High-cut filter frequency. OFF, or 700 Hz – 4 kHz in 50 Hz steps. |
| **HCUT SLOPE** | Toggle button: **6 dB/oct** or **18 dB/oct**. |

**Per-mode storage.** The radio internally remembers a separate set of four values for each mode class — SSB, AM, FM, PSK/DATA, RTTY, CW. Switching mode automatically restores that mode's stored values; the dialog re-queries when the mode changes and the sliders jump to the new mode's settings. So you can have (for example) LCUT 200 Hz / HCUT 2.7 kHz for SSB and LCUT 500 Hz / HCUT 1 kHz for CW, and the radio swaps them in and out automatically as you change mode.

**FTdx101 dual-receiver — both VFOs at once.** On the FTdx101 family you can open both VFO A's and VFO B's Audio Filter dialogs simultaneously; each opens with one click of its own button and can be dragged anywhere on screen, with positions remembered independently. When both VFOs happen to be in the same mode class, the dialogs show a small note ("VFO B is also in SSB — these settings affect both VFOs") because the radio shares the values between the two receivers for the same mode.

**In a window of its own.** The **↗** button in the dialog's title bar opens that VFO's Audio Filter in a separate window, which can go on a second monitor ([Pop-out windows](main-panel.md#pop-out-windows)). VFO A and VFO B each have their own window. The window re-reads the radio when its VFO changes mode, just as the dialog does, and **Reattach** puts it back in the main page.

The radio doesn't tell YWC when you change these settings on its own menu, so the dialog and the window read them again whenever you click on them or come back to their window. A change made at the radio shows up as soon as you look at the panel again.

**Replaces the old IF Low Cut dropdown.** The dropdown that was there in v2.3.9 sent a CAT command (`SL`) that turned out not to exist on any of YWC's supported radios — so it was a phantom control that *looked* like it was doing something but never actually reached the radio. The Audio Filter popout uses the radio's `EX` (menu) command path, which all five supported radios honour, so the values you set actually take effect on the audio.

**Per-radio support.** Per-mode CAT availability varies:

- **FTdx101MP / D**, **FTdx10**, **FT-710** — full support for all four controls in every mode.
- **FTDX3000** — full support except RTTY LCUT SLOPE (the radio's CAT menu doesn't expose it; the corresponding control is greyed out).
- **FT-991A** — full support in SSB / AM / DATA / RTTY / CW. In FM mode the radio doesn't expose any of the four via CAT, so all controls are greyed out.
- **FTX-1** — not available yet, so all four controls are greyed out.

When a control is greyed out for the current mode + radio combination, the explanation is that the radio's CAT command set simply doesn't include that setting for that mode — you'd need to set it on the radio's front-panel menu instead (if it's adjustable there at all).

**How the writes are confirmed.** Each slider change reads the value back from the radio after writing, so the on-screen value reflects what the radio actually stored — not just what YWC sent. This catches the rare cases where the radio clamps or refuses a value.

## Band and Segment Selection

**Band buttons** — Click a band button (160m, 80m, 40m, etc.) to switch the VFO to that band. The VFO goes back to the frequency, mode, filter and antenna you had when you last left that band with a band button, on every radio. VFO A and VFO B each remember their own. The first time you use a band, it goes to a usual starting frequency, such as 14.074 MHz on 20 m. Pressing the button of the band you are on leaves the frequency alone; use the segment dropdown described further down to jump to the FT8, CW or SSB frequency. *(The frequency is remembered from v2.5.8-pre1; before that, a band button always went to the starting frequency.)* You can also navigate between band buttons with the keyboard: **Tab** moves focus into the band group, then the **left/right arrow keys** move between bands and activate the selected one immediately.

Available bands depend on your band plan setting:

| Band Plan | Bands |
|-----------|-------|
| IARU Region 1 (Europe, Africa, Middle East) | 160m, 80m, 60m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m, **4m** |
| IARU Region 2 (Americas) | 160m, 80m, 60m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m |
| IARU Region 3 (Asia-Pacific) | 160m, 80m, 60m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m |
| Japan (JARL) | 160m, 80m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m |

Region 1 is the only plan that includes the 4m (70 MHz) band. Japan has no 60m secondary allocation.

With **Radio Model** set to **FT-991A** or **FTX-1**, every plan also has **2m** and **70cm** buttons, and the 4m button is never shown, because neither radio has a 4 m band. On 2 m and 70 cm the power slider stops at 50 W, which is the radio's own maximum there.

**Segment dropdown** — After selecting a band, a dropdown appears above the frequency display showing common operating segments for that band. Select a segment to jump directly to its standard frequency and set the appropriate mode:

| Segment | Example (20m) | Mode set |
|---------|--------------|---------|
| CW | 14.025 MHz | CW-U |
| FT8 | 14.074 MHz | DATA-U |
| SSB | 14.150 MHz | USB |
| RTTY | 14.080 MHz | RTTY-L |

RTTY is RTTY-L on every band, including above 10 MHz. On the FTdx101 the dial sits on the upper tone in RTTY-U as well, so in RTTY-U the radio's own decoder reads normal amateur RTTY with mark and space swapped and prints rubbish.

On **2 m** and **70 cm** the segments are CW, FT8, SSB and FM, at your region's calling frequencies: in Region 1 SSB 144.300 / 432.200 and FM 145.500 / 433.500, in Region 2 SSB 144.200 / 432.100 and FM 146.520 / 446.000, in Region 3 (VK as the reference) SSB 144.100 / 432.100 and FM 146.500 / 439.000. Japan has CW and FM (145.00 / 433.00) only for now. If your country uses other spots, edit `bandplan.default.json` in the install folder. *(New in v2.5.6-pre15.)*

The last segment you used on each band is remembered, so when you return to a band the dropdown re-selects your previous segment.

**Auto-sync to current frequency** — the Segment dropdown also follows your actual tuning. When you change frequency by any means (clicking the spectrum, turning the radio's front-panel knob, typing on the on-screen frequency keyboard), the dropdown updates to show the segment that contains your new frequency. If you tune into a gap between segments (e.g. 14.150 — between FT8 at 14.074 and SSB at 14.225 on 20m), the dropdown shows the closest segment at or below your frequency. This keeps the dropdown's display honest — it always tells you where you actually are, not where you last clicked.

**Per-band IF and mode memory** — When you switch away from a band the app saves the current IF Width, IF Shift, and Mode for that band. When you return to the band those settings are automatically restored on the radio. This means, for example, you can have a 500 Hz CW filter on 40m and a 2.4 kHz SSB filter on 20m and the app will switch between them as you change bands. Settings are saved per-VFO (VFO A and VFO B are independent) and persist between sessions.

**60m — Region 1 and Region 3:** Shows FT8 (5.357 MHz) and USB (5.362 MHz) segments, covering the WRC-15 secondary allocation (5351.5–5366.5 kHz). Access to 60m varies by country within these regions.

**60m — Region 2 (Americas):** Shows the five FCC-designated channels (5.331, 5.347, 5.357, 5.372, 5.404 MHz).

**60m — Japan:** No 60m secondary allocation; the 60m band does not appear for the Japan plan.

**Quick Memory Bank (Store / Recall / V/M)** — on their own row below the band buttons, labelled **QMB**, are three Quick Memory Bank buttons. The QMB is the radio's own scratch memory stack, separate from the labelled memory channels in the Memory Panel ([Memory Panel](../how-to/memories.md#memory-panel)) — think of it as a quick "put this frequency somewhere I can jump back to" without naming or saving anything.

- **Store** writes the current VFO frequency and mode to the next QMB slot (the same as pressing and holding the front-panel **[QMB]** key).
- **Recall** steps into the QMB and moves to a stored slot; the radio's display shows **QMB**. Pressing Recall again steps to the next stored slot, exactly like short-pressing the front-panel **[QMB]** key.
- **V/M** leaves QMB mode and returns to normal VFO tuning (the front-panel **[V/M]** key).

![The QMB row on the main control panel — the three buttons Store, Recall and V/M sit on their own row labelled QMB, directly below the Filter Function Display and its Save to Mem button](../pictures/QMB_Button_Placement.png)

Recall is *modal* — once the radio is in QMB mode it stays there until you press **V/M**, so the V/M button is how you get back out without touching the rig. This matters most if you operate entirely from the browser. The radio sends no confirmation back over CAT for these three actions, so the radio's own display (showing **QMB** or not) is the thing to watch. The QMB buttons only appear for radio models that support it.

## Transmit Controls

**TX button** — Appears on whichever VFO is currently the transmit VFO. Click to start transmitting; click again to return to receive. The button turns red and the label changes to **TX** while transmitting. As a safety net, YWC turns transmit off by itself if the page that keyed it closes or loses its connection for 8 seconds, when the last browser closes, or after 10 minutes of transmitting. If the radio misses the command, YWC repeats it until the radio confirms it is receiving (new in v2.5.8-pre37). Click TX again to carry on.

**Radio POWER button** — Turns the radio on or off. The button shows green (on) or red (off).

**Connect button** — Manually connects or disconnects the CAT serial link to the radio. The button reflects the actual serial port state when the page loads:

- **Connected** (green) — the serial port is open and the radio is communicating
- **Disconnected** (red) — the serial port is closed or the radio is not responding

The button updates automatically — if the radio is powered off or stops responding, it switches to red/Disconnected within a few seconds without any action needed.

Pressing it to disconnect closes the COM port, so another program can open it while YWC is disconnected; press it again to reconnect. While the radio is transmitting, the link is left open, so the radio is never left keyed with nothing talking to it.

Click the button to toggle the connection. While connecting, it briefly shows "Connecting…". On reconnect the app re-reads all radio settings so the controls reflect the current radio state. Useful if the radio was powered on after the app started, or after a USB cable was unplugged and re-plugged.

**ATU button** — Controls the radio's automatic antenna tuner. The button matches the Yaesu front-panel TUNE button's behaviour: short tap and long press do different things.

- **Short tap** toggles the ATU between **ATU On** (green) and **ATU Off** (grey). On = the tuner network is engaged in the signal path; Off = bypassed.
- **Long press (≥500 ms)** starts the radio's auto-tune cycle. The button turns red and shows **Tuning…** while the radio searches for a low-SWR match — typically 2-7 seconds. When tuning completes the button returns to **ATU On** automatically. Tap the red button during a running tune to stop it early. **Because the tune cycle didn't complete, the ATU is left bypassed (Off)** — the radio doesn't retain partial tuning data, so to find a match you'd need to long-press again for a fresh cycle.

**Tune button** — Next to the ATU button is a separate **Tune** button that starts the same auto-tune cycle with a single plain click. I added it because the long-press gesture on the ATU button isn't reachable by keyboard, screen reader, or voice — this button is. It has its own label and `aria-label` so a screen reader announces it, it takes keyboard focus in the normal tab order, and it's driven by the "tune antenna" voice command (see [What you can say](../how-to/voice-control.md#what-you-can-say)). Click it and it turns red and reads **Stop** while a cycle runs; click the red **Stop** to cancel the cycle early, exactly as tapping the red ATU button does. Because the Yaesu `AC` command reports its tuning field as a fixed value, the radio never tells the app when a cycle has finished on its own — so the Stop state is timed on the app's side and clears itself shortly after a normal cycle would have completed.

On single-receiver radios (FTdx10, FT-710, FTDX3000) the radio firmware stores the ATU on/off state per VFO. Swapping the active VFO via the **A↔B** button updates YWC's ATU display to match whichever VFO is now active — even if the on/off settings differ between the two. The radio has only one physical tuner, but it remembers per-VFO which setting to apply.

Only applies to radios fitted with an internal or external ATU.

**Mon button** — Toggles the TX monitor (sidetone) on and off. The button is amber when the monitor is active and grey when off. Click to toggle.

**Mon level slider** — Sets the TX monitor volume (0–100). Controls how much of the transmitted audio you hear in the headphones during TX. Drag and release to apply. Both the on/off state and the level are read from the radio when the app connects.

**TX timeout warning** — If the radio has been transmitting continuously for longer than a configurable threshold (default **120 seconds**), a red banner appears across the top of the page reading *"TX has been ON for more than N seconds — check your microphone, keyer or VOX!"* and a tone beeps every three seconds until the warning is cleared. The warning triggers regardless of how TX was started (app button, hardware PTT, VOX, CAT) and automatically clears the moment the radio returns to receive.

Click **Dismiss** on the banner to silence it without stopping TX (useful for a long deliberate transmission). Click **Change timeout…** to set a different threshold (5–3600 seconds); the new value is remembered between sessions for that browser. The warning exists as a safety net against open mics, stuck PTTs and VOX false-triggers — it doesn't stop the transmission itself.

**VOX button** — Opens the **VOX Settings** panel. The button shows **VOX: On** (green) or **VOX: Off** (grey) based on the current VOX state.

**CW button** — Opens the **CW Keyer** panel. See [CW Keyer Panel](#cw-keyer-panel).

**FM Rep button** — Opens the **FM Repeater** panel. See [FM Repeater Panel](#fm-repeater-panel).

All three panels can be open at the same time and can be dragged anywhere on screen by their title bar.

![VOX, CW Keyer and FM Repeater panels open simultaneously](../pictures/Screen%20popups.png)

**MIC Gain** — Drag the slider to set the microphone gain (0–100). The value is sent to the radio as you release.

**PROC** — Speech processor toggle. Shows **Proc On** (green) or **Proc Off** (grey).

**PROC Level** — Speech processor level slider (0–100).

## VOX Panel

Click the **VOX** button to open the VOX pop-up panel.

| Control | Description |
|---------|-------------|
| VOX toggle | Enables or disables VOX. Shows **VOX: On** (green) or **VOX: Off** (grey) |
| Gain | VOX sensitivity (0–100). Higher values trigger TX more easily |
| Delay | VOX hang time (0–2500 ms). Time TX stays active after audio stops |
| Anti-VOX | Anti-VOX level (0–100). Suppresses the receiver audio from triggering VOX |

![VOX panel showing Gain, Delay and Anti-VOX sliders](../pictures/Vox-Control.png)

Close the panel by clicking the **×** button in its title bar. Drag the title bar to reposition the panel anywhere on screen. Its position is remembered between sessions.

## CW Keyer Panel

Click the **CW** button to open the CW Keyer pop-up panel.

| Control | Description |
|---------|-------------|
| Speed | Keyer speed in WPM (4–60) |
| ZIN | CW Auto Zero In. One click sends the Yaesu `ZI` command; the radio nudges the VFO so the received CW signal sits exactly at your configured CW pitch (set via the Pitch control). Much faster than chasing the signal with the VFO knob. Targets whichever VFO is currently active on dual-receiver radios. **Also available as a per-VFO ZIN button in each VFO panel's header** — handy for Search-and-Pounce operating when you don't want to open the popout for every signal. The per-VFO buttons target their specific VFO regardless of which is currently focused. |
| Break-in | **Off** (keyer only), **Semi** (semi break-in), or **Full** (QSK full break-in). **Full** is offered on the FTdx101MP/D and the FT-991A only for now. On the other models it's set in the radio's own menu (CW BK-IN TYPE), and YWC shows Semi whichever type the radio uses |
| Delay | Semi break-in delay, 30–3000 ms: how long the radio stays on transmit after the last element before it drops back to receive. The radio holds only certain steps (30, 50, 100, 150, 200, 250 ms, then every 100 ms), so the slider moves to the nearest one when you let go. Only relevant in Semi mode |
| Weight | The radio's CW WEIGHT menu: how long a dash is against a dot, from 1:2.5 to 1:4.5. 1:3.0 is textbook Morse; a higher figure gives longer dashes and heavier-sounding CW. Read from the radio on connect, and a change here is written to the radio's menu. Shown on the FTdx101MP/D, FTdx10, FT-710, FTX-1, FT-991A, FTDX3000, FTDX1200 and FTDX5000. CW Send times each piece by it ([CW Send](cw-send.md)). |
| Pitch | CW sidetone pitch frequency (300–1050 Hz in 10 Hz steps). Also sets the CW receive offset so the radio zero-beats at this tone. Read from the radio on connect. |
| M1–M5 buttons | Sends the corresponding memory message. See **Sending a memory message** below — there is more to it than it looks. |

**CW memory messages** are configured on the **Settings** page (see [CW Memory Messages (M1–M5)](settings.md#cw-memory-messages-m1m5)). Each message can be up to 50 characters, which is the radio’s own keyer-memory limit. Use `{CALL}` as a placeholder for your callsign and it is filled in when the message is sent.

### Sending a memory message

Click **M1**–**M5** and that message is sent. Four things about it are worth knowing before you use it on the air.

**Break-in decides whether it goes out.** With Break-in set to **Semi** or **Full**, the message is transmitted. With Break-in **Off**, the radio plays it to the monitor only and no RF leaves the set — which is exactly how Yaesu suggests you check what is in a memory. The status line under the buttons always tells you which of the two happened, in those words, so you are never guessing. If you cannot see the BK-IN indicator on the radio, that line is your confirmation.

**Turn the monitor up if you want to hear it.** Playing to the monitor is silent if the monitor level is down. The radio’s MONI control sets that.

**A message cannot be stopped once it has started.** This is the radio, not the app: the FTdx101 CAT command set has no command that stops a CW message playback, and I measured every candidate on the air before writing this — including the one that looked like it worked and did not. While a message is playing the other M buttons are disabled, and pressing the playing one tells you it has to finish. The practical answer is to keep messages short, and the status line tells you what you have let yourself in for: it works out the length from the message and the radio’s keyer speed and says “about 7 seconds” as it starts. A full 50-character message runs about half a minute at 20 wpm, and that is half a minute you cannot take back.

**YWC writes the message into the radio’s own keyer memory.** The five messages live in YWC’s settings on the PC; the radio holds five of its own. When you press M3, YWC reads the radio’s keyer memory 3, and if it does not already match, overwrites it with YWC’s M3 text before playing it. **So if you have programmed the radio’s keyer memories from the front panel, YWC will replace them with its own.** It only ever touches the slot whose button you pressed, and it does not write when the text already agrees — but if your front-panel memories matter to you, set YWC’s five to the same text.

![CW Keyer panel with Speed, Break-in, Delay, Pitch and M1–M5 memory buttons](../pictures/CW-Keyer.png)

Close the panel by clicking the **×** button in its title bar. Drag the title bar to reposition the panel anywhere on screen. Its position is remembered between sessions.

To read incoming Morse rather than send it, use the **CW Read** button on the main toolbar — see [CW Reader](cw-reader.md). To send from the keyboard rather than from five fixed memories, use **CW Send** — see [CW Send](cw-send.md). Be aware that CW Send borrows **M5** as its scratch memory while a line goes out and puts your text back afterwards.

**New to CW?** The controls above assume words — pitch, break-in, zero beat, APF — that are explained in [If CW is new to you](../explanation/machine-morse.md#if-cw-is-new-to-you), along with which ones you set once and then leave alone. Setting **Break-in** to **Off** here turns the whole CW side of YWC into a practice rig that transmits nothing at all; [Practising without transmitting](cw-send.md#practising-without-transmitting) is what to do with that.

## FM Repeater Panel

Click the **FM Rep** button to open the FM Repeater pop-up panel. These settings apply when using FM mode.

| Control | Description |
|---------|-------------|
| Shift | **None**, **Positive** (+), **Negative** (−), or **Split** |
| Offset | Repeater offset in kHz. Common values: 600 kHz (2m), 1600 kHz (70cm) |
| CTCSS Mode | **Off**, **Encoder**, **Decoder**, or **Encoder + Decoder** |
| CTCSS Tone | Select the required CTCSS sub-tone from the standard set (67.0 Hz – 254.1 Hz) |
| Apply button | Sends all FM repeater settings to the radio in one operation |

![FM Repeater panel showing Shift, Offset, CTCSS Mode and CTCSS Tone controls](../pictures/FM-Repeater.png)

Close the panel by clicking the **×** button in its title bar. Drag the title bar to reposition the panel anywhere on screen. Its position is remembered between sessions.

## VC Tune Preselector (FTdx101MP)

Some FTdx101MP units have an optional **VC Tune** preselector fitted to the MAIN and/or SUB receiver. The preselector improves strong-signal performance and selectivity on crowded bands. When supported, a **VC Tune** button and a row of controls appear in each VFO panel header.

**When VC Tune appears in YWC.** The controls are shown only when both of the following are true:

- The radio model is **FTdx101MP** (VC Tune is not fitted to any other supported model).
- The hardware revision reports a hardware ID that supports VT CAT commands. YWC checks this automatically on startup by reading the radio's `ID;` response.

**Hardware limitation — some FTdx101MP units do not support VT CAT.** Yaesu produced the FTdx101MP in more than one hardware revision. Not all revisions expose VC Tune over CAT. On units with hardware ID **0682**, all `VT VCT` CAT commands are rejected with a `?;?;` error, even on fully up-to-date firmware (MAIN V01-28 / DISPLAY V01-51 / DSP V01-20). On these units the VC Tune controls are **hidden entirely** — the physical preselector is unaffected and continues to work normally from the radio's front panel.

**VC Tune controls (when present):**

| Control | Description |
|---------|-------------|
| **VC Tune** button | Toggles the preselector on or off. Turns amber when the preselector is active. |
| **Default** | Sends the auto-tune command — the radio tunes the preselector capacitor to the current frequency automatically. |
| **−** / **+** | Steps the preselector capacitor down or up by the selected step size. |
| Step size | Dropdown 1–9. Controls how many capacitor steps each − / + click moves. |
| **Center** | Centers the preselector capacitor at its midpoint. |
| P5 reading | The raw preselector meter value reported by the radio after the last command. |

All changes are confirmed by reading the radio's state back after each command, so the displayed state always reflects what the radio actually has.

**If the VC Tune controls do not appear on your FTdx101MP,** your unit's hardware revision is likely not in the supported list. Check the radio firmware and hardware revision via the front-panel menu and raise a report on the [GitHub Issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues) if you believe your hardware should be able to support VT CAT.
