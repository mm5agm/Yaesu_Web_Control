# Spectrum display

## Spectrum Display

The spectrum display is only visible if an SDR device has been configured in Settings (**Windows host only** — see [SDR Spectrum Display](#sdr-spectrum-display)). It shows a real-time spectrum and scrolling waterfall of the band around the current VFO A frequency.

This panel is drawn by YWC from your SDR. It is not the radio's own scope, and nothing here changes what the radio is displaying. To drive the radio's screen instead — its span, waterfall or 3DSS, reference level — see [Radio Scope](radio-scope.md). That needs no SDR at all, though seeing the radio's screen in the browser rather than looking at the rig needs the Radio Display capture hardware ([Set up the Radio Display](../how-to/radio-display.md)).

**Span buttons** — Click **1k**, **2k**, **5k**, **10k**, **20k**, **50k**, **100k**, **200k**, **500k**, **1M**, **2M**, **5M** or **8M** to change the visible bandwidth. These are the FTdx101's own scope spans plus 2, 5 and 8 MHz, so the browser and the front panel speak the same language. The display recentres on the VFO. From **100k** down the change is instant — the SDR keeps running and only the slice it sends changes (see [SDR Spectrum Display](#sdr-spectrum-display) for how); from **200k** up the SDR is retuned, which pauses that panel for a few seconds. For CW, **20k** shows a whole sub-band with each station a few pixels wide and easy to click; **1k** and **2k** show one station as a broad hump, which is what the radio's own scope shows at those spans too — a keyed carrier is not a needle at 7.6 Hz per bin. The **RX** button on the panel opens the SDR's receiver settings (see [SDR Spectrum Display](#sdr-spectrum-display)).

**Passband** — tick the **Passband** box (beside the span buttons) to draw the receiver's IF passband as a shaded band on the trace, with the amber dial marker inside it. Its width and position follow the radio's IF Width and IF Shift, so it shows exactly which slice of the band you are listening to, and it moves as you change either control. On the FTdx101 the marker sits at the station's true frequency — see the note on where signals are drawn in [SDR Spectrum Display](#sdr-spectrum-display). In **DATA-L** and **DATA-U** the radio centres its filter on the **DATA SHIFT (SSB)** menu (FUNC → RADIO SETTING → MODE PSK/DATA, 1500 Hz by default) rather than on 1500 Hz, so on the FTdx101 YWC reads that menu from the radio each time a VFO goes into DATA-L or DATA-U, and the trace, the shaded passband and the Filter Function Display follow it. If you change DATA SHIFT while you are in a DATA mode, switch mode away and back to pick it up. The setting is remembered per VFO across browser reloads.

> **In RTTY-L and RTTY-U** the radio's RTTY filter sits on the two tones, not where an SSB filter would be, so the shaded band straddles the amber dial marker: the dial is the upper tone and the other is 170 Hz below it (at the default 170 Hz shift). A wide RTTY filter grows mostly away from the tones, the way the radio's own filter does. The filter display under the S-meter shows the same, centred on 2210 Hz audio (mark + half the shift) rather than 1500. This was measured on the FTdx101MP at the default **MARK 2125 / SHIFT 170** and **POLARITY RX NOR**; YWC reads your radio's MARK and SHIFT and follows them.

![Spectrum panel at a narrow span on the CW end of 20 m — the receiver's passband is shaded around the amber dial marker, and each CW station is a separate line](../pictures/Spectrum_Passband.png)

**Click to tune** — Click anywhere on the spectrum **or the waterfall** to tune VFO A to that frequency. A click on a signal trail in the waterfall QSYs to the frequency of that column, which is the natural way to chase an interesting signal you can see slowly drifting down the screen. **The mode also changes automatically** to match the segment of the band you clicked into — CW below the digital sub-band, DATA-U around the FT8/FT4/RTTY watering holes, USB/LSB in the phone segment, FM at the top of 10m and on 2m/4m. If you click somewhere outside the recognised amateur bands the mode is left as-is. **You can turn the automatic mode change off** in **Settings → [Radio Connection](settings.md#radio-connection)** (*Change mode automatically when tuning from the band plan*) — see the note below. In CW the click puts the station on your CW pitch, ready for the CW reader ([CW Reader](cw-reader.md)) — see the note on where signals are drawn in [SDR Spectrum Display](#sdr-spectrum-display).

> **Contest and off-band-plan operating — turning the mode change off.**
> The quickest way is **Follow the band plan** in [Quick settings](settings.md#quick-settings).
> The band plan is a convention, not a rule, and operators routinely work outside it:
> RTTY contests run well above 14.100, which the plan calls USB, and 40m SSB is used
> around 7.050, which the plan calls DATA-U. With the automatic change on, every click
> on the spectrum puts you back into the "right" mode, so selecting the mode you actually
> want only lasts until your next click.
>
> This is worth more than the annoyance it looks like. Your radio takes transmit audio
> from the **microphone** in SSB (`SSB MOD SOURCE` defaults to `MIC`) but from the
> **rear/USB port** in DATA (`DATA MOD SOURCE` defaults to `REAR`). So a mode change you
> did not ask for can quietly cut your data software out of the transmit path — and
> because receive audio is produced in every mode, you will not notice until you
> transmit and nothing goes out.
>
> Untick **Change mode automatically when tuning from the band plan** in
> **Settings → [Radio Connection](settings.md#radio-connection)** and YWC leaves the mode entirely to you. Clicking the spectrum,
> clicking a DX spot row, and stepping through spots from the keyboard then tune only.
> Tuning offsets still follow the mode the radio is *actually* in, so a click on a RTTY
> signal lands where that mode needs it. In the radio's own **RTTY-L** the dial sits on the
> signal's mark tone, just as it sits on the signal in CW, so click the middle of the two
> tones and the dial goes to mark, ready for the radio's RTTY decoder. In **DATA-L**, the
> usual mode for AFSK RTTY where your software makes the tones, the dial is the suppressed
> carrier, so a click puts it above the signal with the two tones where your RTTY
> software is listening. YWC takes those tones from the **Mark**, **Shift** and **Rev** in
> the RTTY Tuner ([Mark, Shift, Speed and Rev](rtty.md#mark-shift-speed-and-rev)): 2125 Hz and 2295 Hz unless you change
> them, which is the default in most RTTY software. If your software uses a different
> mark, 1415 Hz for example, which puts the pair in the middle of the SSB passband, open
> the tuner once and type it into **Mark**. Every click after that uses it, whether the
> tuner is open or not. The radio's RTTY MARK menu plays no part in DATA-L, since your
> software makes the tones.
>
> Choosing a named segment (CW, FT8, SSB, RTTY) from a VFO’s band dropdown still sets
> that segment’s mode either way. That is a choice you made by name, not a mode guessed
> from a frequency.

**Drag to tune** — Hold the left button on the spectrum or the waterfall and slide sideways. The signals follow the pointer, so dragging right tunes down and dragging left tunes up, and the station you grabbed stays under the pointer as the display recentres. A press that moves only a few pixels is still an ordinary click-to-tune. A drag never changes the mode, even with the automatic mode change on. The dial lands on a 10 Hz boundary.

**Mouse wheel to tune** — Scroll the mouse wheel over the spectrum to tune that panel's VFO up or down by one **tuning step**. The step starts at 1 kHz and is remembered per VFO across browser reloads. Four things set it, and they all set the same thing:

- **The Step box** on the spectrum's control bar, beside Smooth — anything from 1 Hz to 10 MHz.
- **Right-click on the spectrum** for the same list as a pop-up menu, with the current step ticked. Escape or a click elsewhere closes it, and the arrow keys, Home and End move through it.
- **Click a digit in the frequency display** — the digit you pick becomes the wheel step, so clicking the 100 Hz digit gives you a 100 Hz wheel. This is usually the quickest route, because you are already pointing at the digit you want to work in. Every digit works, including the leftmost one: the display shows eight digits, so the coarsest step you can click is 10 MHz.
- **The Voice Nudge Step Size** for that VFO, from its dropdown or by voice. The wheel and the voice nudge share one step per VFO, so changing either moves the other — except at the top of the range: voice has no phrase for 1 MHz or 10 MHz, so picking either of those for the wheel leaves the voice nudge step where it was.

Every change is announced to screen readers. 1 Hz is now offered everywhere, including the voice nudge — Bruce VK2RT asked for it in [discussion #168](https://github.com/mm5agm/Yaesu_Web_Control/discussions/168), because 1 kHz is far too coarse for chasing RTTY. I have measured the FTdx101MP honouring a 1 Hz step set over CAT exactly, on both receivers; I have not measured the other models. Note that AM and FM bottom out at 10 Hz on the radio's own dial on every model, so a 1 Hz wheel step may not be honoured in those modes.

**Frequency crosshair** — Move the mouse over the spectrum to see the exact RF frequency at the cursor position displayed above the waterfall.

**Panel height** — the whole spectrum panel can be made taller. There are two ways, and they set the same thing:

- **The Height box** on the control bar, beside Passband — **50%**, **75%**, **100%**, **150%**, **200%** or **300%**, where 100% is the normal height (280 pixels). This is the one to use if you just want it bigger without fiddling, and it is always on screen however tall the panel has become.
- **The grip along the bottom of the panel** — a full-width strip with a dotted marker in the middle. Drag it down for more, up for less. Anything between 40 and 1000 pixels is allowed, so you are not limited to the six presets — when you drag to a size that is not one of them the Height box shows that size as a percentage, such as **137%**. **Double-click the grip** to go straight back to the default height.
- **At the short end the frequency scale drops out.** Below about 80 pixels there is no room for both the labels and the trace, so the labels go and the trace keeps the space — which is the point of a short panel. The Height box does not go that low; dragging the grip does, and at the 40-pixel floor the whole card is about 135 pixels tall, most of which is the title bar and the control bar above the trace.

  The grip also takes the keyboard. Tab to it (or click it once) and use **up and down arrows** to change the height 10 pixels at a time, **Shift** with them for 50, **Page Up / Page Down** for 100, and **Home** / **End** for the smallest and largest sizes. When you reach it with Tab, an amber outline shows it has the keyboard. It works with a finger on a tablet too.

The height is remembered per VFO across browser reloads, and A and B are independent, so you can run a tall VFO A and a short VFO B if that suits how you operate. The split between the trace and the waterfall (below) is kept as a proportion, so both grow together when you make the panel taller. Bruce VK2RT asked for this in [discussion #171](https://github.com/mm5agm/Yaesu_Web_Control/discussions/171).

> A very tall panel is more work for your browser to draw, because the waterfall has to be redrawn in full on every frame and there is simply more of it. On a desktop PC you will not notice. On a Raspberry Pi, or any low-powered machine, come down a size or two if the waterfall starts to stutter.

**Hiding the spectrum** - the **Hide spectrum** button above the spectrum panels folds the spectrum and waterfall away, leaving only the button, which becomes **Show spectrum**, and a note of what each SDR is doing (for example "VFO A: Live"). The choice is remembered by the browser. The spectrum also folds by itself while no SDR is streaming (still connecting, disconnected, or a driver missing), so a dead panel doesn't take up the page, and it comes back by itself when the SDR starts sending. Press **Show spectrum** while it is folded that way to open the panel and read the reason on it; that isn't remembered. With no SDR configured at all, the spectrum section doesn't show.

**Hiding the VFO panels** - the **VFOs** button beside the title of each spectrum panel ("Spectrum - VFO A") hides both VFO panels (VFO A and VFO B) and shows them again, so the page can be just the spectrum, for example alongside RTTY Tune in a contest. The arrow on it points up while the panels show and down while they are hidden. Nothing on the radio changes, and keyboard shortcuts and voice control still work while the panels are hidden. The choice is remembered by the browser. If no spectrum is showing (no SDR configured, the SDR has stopped, or the spectrum is folded) the VFO panels always show, so they can never be left hidden with no button to bring them back.

**Resize spectrum vs waterfall** — Hover the horizontal boundary between the spectrum trace (top) and the waterfall (bottom); the cursor becomes a vertical-resize arrow. Drag up to give the spectrum more vertical room — useful when you're hunting weak signals close to the noise floor. Drag down to give the waterfall more history. The ratio is remembered per VFO across browser reloads, so the next time you open YWC the panel is back the way you left it. Two short grey grip-bars at the centre of the boundary mark the handle; they turn cyan while you're dragging.

**Automatic noise floor** — you no longer set a floor level by hand. YWC tracks your band noise continuously and pins it near the bottom of the panel automatically, so the trace stays framed the same way whether the band is quiet or busy and whichever SDR you use. As conditions change the floor re-tracks on its own; there is no floor slider to chase.

**Range slider** — Sets the vertical scale of the spectrum trace as **dB of headroom above the auto-tracked noise floor**, from 5 dB up to 160 dB (default 60). Drag it **left** for a smaller range to make peaks taller — a zoom into weak signals sitting just above the noise. Drag it **right** for a larger range to flatten the trace and keep strong signals from clipping off the top. Because the floor is pinned automatically, the Range slider only decides how much of the scale sits above it. Set independently per VFO and remembered across browser reloads.

**Bright slider** — Brightens the **waterfall**, lifting weak signals up its colour scale so faint trails stand out. It does not touch the spectrum trace above — the trace auto-ranges (see Range slider), so Bright works purely on waterfall brightness. At its **Off** end the waterfall sits at a genuinely dark baseline, with the colours keyed to the auto-tracked noise floor so only real signals show colour; slide it up to bring the weakest trails out as far as you want. (This replaced the old **Gain** slider — once the trace scaled itself automatically, Gain only ever changed waterfall brightness, so it became a proper brightness control.) Set independently per VFO and remembered across browser reloads.

**Speed slider** — Controls how fast the waterfall scrolls, from **Full** speed down to **1/128**. Drag it left to slow the waterfall down if signal trails are scrolling past faster than you can read them; the spectrum trace above it keeps updating live regardless of this setting. Set independently per VFO and remembered across browser reloads.

**Look** — beside Smooth. **Sharp** (the default) draws the spectrum the way the audio waterfall does: a sharp thin line with no smoothing and no shading, and a black, blue, yellow, red and white waterfall whose colours cover the same levels as the trace, so a signal's colour matches its height. Smooth is greyed out in Sharp. **Classic** is the smoothed trace with a shaded area under it. **When to use Classic:** Sharp shows each signal crisply, and strong and medium signals stand out far more. Classic smooths the noise and keeps it nearly black, so the very faintest traces stand out a little better there. If you're hunting a weak DX station that could be in the noise, try Classic. Its smoothed trace is also calmer for watching SSB. Set per VFO and remembered across browser reloads. The Radio panel has the same choice in its SCOPE panel ([Radio panel](radio-panel.md)).

**Smooth slider** — Averages neighbouring FFT bins together to flatten the noise floor's bin-to-bin grass, from **Off** up to 8 bins either side (default 2). Drag it right for a calmer, smoother-looking floor; drag it left for peaks that keep their full height. **If you are working CW, set this to Off.** A CW signal is a single carrier occupying roughly one FFT bin, so averaging it against its neighbours costs it real amplitude — at the old default of 6 (a 13-bin window, about 3.2 kHz at a 250 kHz span) a CW station could be plainly visible in the waterfall and have no peak at all in the trace above it. SSB is wide enough not to suffer this. Set independently per VFO and remembered across browser reloads.

**DX cluster spots** — If you have configured a DX cluster server in Settings (see [DX Cluster](dx-spots.md#dx-cluster)), incoming spots are overlaid as small yellow callsign labels along the top of the spectrum at each spot's frequency. Clicking on a spot (within a few pixels of its marker) tunes VFO A exactly to that frequency. Spots outside the current span are not drawn; spots older than the configured age (default 15 minutes) are removed automatically.

**How spots are filtered for display** — the spectrum panel shows any spot whose frequency falls inside the currently visible window (VFO A ± half the span). When you change band, VFO A moves and the spectrum recentres, so the visible spots change automatically to match the new band. There is no explicit band filter — just a "is this spot inside the visible window?" check. In practice this means you see only the current band, because amateur bands have large gaps between them. If you zoom out to a 2 MHz span you'd technically see a wider chunk, but adjacent bands rarely overlap that window.

The cluster feed itself is not band-filtered by YWC — spots arrive for every band the cluster carries. They are all kept client-side; only the ones inside the visible window get drawn. To reduce traffic at the source (for example, to receive only 20 m and 40 m spots), add a line like `set/filter band 20 or band 40` to **Settings → DX Cluster → Post-login commands**. That filter runs on the cluster server and cuts down on spots before they reach YWC.

On crowded bands (the lower end of 20m on a contest weekend, for example) labels are stacked across up to five rows to avoid overlap. If even five rows can't fit everything in a tight cluster of nearby frequencies, **the app drops the spots that don't fit rather than letting labels overlap and become illegible**. The dropped spots are still in the underlying spot list — they just aren't drawn. Zooming the spectrum to a narrower span (e.g. 250k or 500k) spreads spots out and reveals the ones that were hidden.

**Decluttering with the watch list** — if cluster traffic is making the spectrum unreadable, open the DX Watch popup ([DX Watch Panel](dx-spots.md#dx-watch-panel)) and tick **Show only watched callsigns**. Every yellow (non-watched) spot disappears from the spectrum and the DX Spots list, leaving only the red watched-list matches. Toast / beep / voice alerts still fire as normal on watched spots; the toggle only changes what's drawn. Untick to bring all spots back. Setting is remembered per browser.

**Band-plan markers** — small cyan tick marks at the bottom of the spectrum show the standard activity frequencies for the currently visible band: CW, FT8, RTTY, SSB DX window etc. The exact frequencies come from your selected IARU region ([Radio Connection](settings.md#radio-connection) Band Plan). The markers update automatically as you change band or zoom the spectrum; only segments whose frequency falls inside the visible window are drawn. Where two markers would overlap (e.g. FT8 at 14.074 and RTTY at 14.080 — only 6 kHz apart), the labels stack vertically so both remain readable. They're a quick orientation aid — especially helpful when visiting an unfamiliar band — and they don't interact with anything; nothing happens if you click them.

**Band-edge guard rails** — dashed red vertical lines drawn at the lower and upper edges of every amateur band that falls inside the visible window. They make it immediately obvious when you've tuned outside the amateur allocation (e.g. clicking 14.396 MHz on the spectrum lands you above the 20m upper edge at 14.350 — the red line is right there, telling you why no DX cluster spots are appearing and why the mode hasn't auto-changed). The edges use the worldwide amateur envelopes (the broadest limits across all regions), so a Region 1 operator may see a guard rail slightly beyond their own legal limit on a few bands — never the other way round.

A status badge in the spectrum panel shows the current SDR state: **No SDR**, **Connecting…**, **Live**, or **Disconnected**.

A second small badge in the **top-right corner of the spectrum canvas** shows the DX cluster connection state — green for *connected*, amber for *connecting*, red for *disconnected*, grey for *off*. See [DX Cluster](dx-spots.md#dx-cluster) for cluster setup and troubleshooting.

## SDR Spectrum Display

> **Windows host only.** The SDR spectrum settings and live display are part of the Windows product build. On macOS / Linux / Docker the Settings section is hidden and spectrum panels do not start — CAT control and the rest of the UI still work.

The spectrum display requires an SDR receiver. On the FTdx101MP, FTdx101D, and FTDX3000 the SDR is connected to the radio's 9 MHz IF output (rear panel RCA socket labelled **IF OUT**), giving a VFO-centred panoramic view of the band. The FTdx10 and FT-710 do not have an IF output — see the warning below.

> ## ⚠️ Safety — read before connecting an SDR
>
> SDR receivers have a very sensitive front end. **Even a small amount of TX RF can permanently damage or destroy them.** Treat the SDR like a precision RX-only instrument, not a piece of TX hardware.
>
> **If your radio has an IF output (FTdx101MP / FTdx101D / FTDX3000):**
> Connect the SDR only to the rear-panel **IF OUT** RCA socket. This is an internal low-level signal, safe to leave connected during TX. **Never** connect the SDR to an antenna port on a radio with IF out — you don't need to, and you'll regret it.
>
> **If your radio has no IF output (FTdx10 / FT-710):**
> The SDR must connect to an antenna port. Transmitting with the SDR's coax wired into your TX antenna **will damage the SDR**. You must do one of:
> - **Disconnect the SDR coax before every TX.** Crude but reliable. Easy to forget.
> - **Use a dedicated receive-only antenna**, physically separated from your TX antenna by as much distance as you can manage. Even a few metres of vertical separation helps; opposite ends of the garden is better.
> - **Fit a T/R relay or PIN-diode T/R switch** between your antenna and the SDR. The relay is keyed by the radio's PTT line so the SDR is automatically disconnected the moment you transmit. This is the standard professional solution; several ham-radio suppliers sell ready-built T/R switch units rated for the SDR's power-handling requirements.
>
> **Always remember:** an antenna physically close to your TX antenna can still couple enough RF into the SDR to damage it, even if it's not directly connected. The further apart, the safer.
>
> YWC also displays this warning on the Settings page whenever you have an SDR configured, and a more prominent danger banner if your selected radio is an FTdx10 or FT-710 (since those radios have no IF output).

**Spectrum view depends on connection point:**

- **IF output** (FTdx101 / FTDX3000) — VFO-centred panoramic view of the band you're tuned to, regardless of where on the band you tune. The **SDR centre frequency** settings tell YWC where each SDR is tuned. On the FTdx101 series the two IF OUT sockets are on different frequencies — MAIN is 9.005 MHz, SUB is 8.900 MHz — so the VFO A and VFO B SDRs need different values (see the table below). I measured this on my own FTdx101MP; before this split a single shared setting left the VFO B spectrum showing a slice of band 100 kHz above the SUB dial.
- **Antenna** (FTdx10 / FT-710) — not a usable band display. YWC tunes the SDR to the **SDR centre frequency** in Settings on every radio, and it stays there: it doesn't follow your VFO. With the default of 9,000,000 Hz you see whatever the antenna picks up around 9 MHz, labelled as if it were around your VFO, and with high and low reversed, because YWC expects a radio's IF output. For a spectrum on the FTdx10, use the radio's own scope from its [ACC socket](#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental); on the FT-710, use [its own scope over USB](#ft-710-the-radios-own-scope-no-sdr-needed-experimental).
- **IF adapter fitted inside a radio with no IF output** — set the **SDR centre frequency** to the frequency the adapter puts out. Its maker can tell you what that is. I haven't tested one.

**Where signals are drawn (FTdx101 series).** The IF OUT socket is not at the SDR's centre — MAIN is 9.005 MHz against a 9.000 MHz SDR — and the radio also slides its IF a little with the IF width, IF shift and CW pitch. Until September 2026 YWC ignored both, so every signal was drawn 5–7 kHz from where it really was, and clicking on a peak tuned you *near* it rather than *onto* it. The panel now corrects for both, using the filter settings it already knows, so a signal is drawn at its true frequency and a click lands on it. Two things follow from that:

- The **amber dial marker is a few kHz left of the canvas centre**, not on it. The centre of the canvas is where the SDR is looking; the dial is where the radio is tuned. That is correct, not a fault.
- In **CW**, clicking a peak puts the station on your CW pitch straight away, which is where the CW reader ([CW Reader](cw-reader.md)) is listening. I checked this with the decoder rather than by ear: a 40 m signal clicked on the spectrum came out at 738 Hz against a 700 Hz pitch.

I measured all of this on my own FTdx101MP. Other models are drawn dial-at-centre as before, because I have no measurements for them — on an FTDX3000 IF tap the offset is unknown.

**Supported hardware:**

- **SDRplay RSP1 and RSP series** — requires the [SDRplay API v3](https://www.sdrplay.com/downloads/) to be installed separately
- **RTL-SDR, Airspy, HackRF** — drivers are included in the app installer; no separate installation needed

**Setting up the SDR (FTdx101MP / FTdx101D / FTDX3000):**

1. Connect the SDR to the 9 MHz IF output using an RCA-to-SMA adapter and a short coax cable.
2. Go to Settings and click **Scan** in the SDR section.
3. Detected devices appear in the dropdown. Select your device.
4. Set the **SDR centre frequency** — `9000000` for the VFO A SDR on IF OUT (MAIN), and `8895000` for a VFO B SDR on IF OUT (SUB). Both sit 5 kHz below the actual IF so the SDR's centre notch stays off the dial.
5. **Sample Rate**: 2M (2,000,000 Hz) is recommended and gives a 2 MHz span. This is only the starting span — the buttons on each panel change it.
6. **FFT Size**: 1024 is recommended. This applies to the spans above 100 kHz; at the 5M and 8M spans a larger size such as 16384 gives finer bins.
7. Click **Save Settings**.

The spectrum panel appears on the main page when a device is saved. If you want to remove the spectrum display, click **Disable/Clear** in the SDR settings section.

| SDR Setting | Recommended Value |
|-------------|------------------|
| SDR centre frequency, VFO A | 9,000,000 Hz (FTdx101MP, FTdx101D, FTDX3000). With an IF adapter, the frequency the adapter puts out |
| SDR centre frequency, VFO B | 8,895,000 Hz (FTdx101MP, FTdx101D — IF OUT (SUB) is 8.900 MHz) |
| Sample Rate | 2,000,000 (2M) |
| FFT Size | 1024 |
| SDR frequency trim, VFO A / VFO B | 0 — unless a steady carrier sits beside the dial line at a 1 kHz span; see *SDR frequency trim* below |

### Dual SDR — one per VFO *(v2.3.0 and later)*

If you have two SDRs (typically two SDRplay RSPs) and a dual-receiver radio (FTdx101MP / FTdx101D), you can wire one SDR to the **IF OUT MAIN** RCA socket (VFO A) and the other to **IF OUT SUB** (VFO B). The Settings page then offers two device dropdowns — **VFO A SDR** and **VFO B SDR** — so YWC knows which physical device serves which VFO. Click **Scan** once; both dropdowns are populated from the same scan. Pick the SDR for each slot, save, and the main page will show two spectrum panels stacked vertically (one for each VFO).

If you only have one SDR, set it in the **VFO A SDR** slot and leave **VFO B SDR** as *(none)*. The main page will show only the VFO A panel exactly as in single-SDR setups before v2.3.0.

One SDR can only feed one VFO. If you pick the same source for both slots, both lists go red with *A and B can't use the same source*, a warning shows under them, and Settings won't save until you change one of them. On an FTdx101 with the ACC scope, choose **ACC scope, Main** for VFO A and **ACC scope, Sub** for VFO B (an FTdx10 has only ACC scope, Main, for VFO A). Saved that way, whichever VFO opened the SDR first kept it, and the other panel showed *SDR device unavailable*.

> **Note on SDRplay devices specifically:** the SDRplay API service only allows one device per host process. YWC works around this by launching a separate background process (`Yaesu_Sdr_Worker.exe`) for each SDR you configure — you'll see them in Task Manager when YWC is streaming. They start and stop automatically; no user action needed. See [docs/decisions/0001-dual-sdr-architecture.md](https://github.com/mm5agm/Yaesu_Web_Control/blob/main/docs/decisions/0001-dual-sdr-architecture.md) on GitHub if you're curious about the why.

> **If YWC can't find your SDRplay device:** YWC needs to be able to load `sdrplay_api.dll` from the SDRplay install folder. For a standard install at `C:\Program Files\SDRplay\API\x64\sdrplay_api.dll` this just works — YWC auto-detects the path on startup. If you installed SDRplay to a non-standard location and your Windows `PATH` doesn't include its `x64` folder, YWC may fail to find the DLL.
>
> A new **SDRplay install path** field on the Settings page (in the same SDR Spectrum Display section as the IF Frequency) lets you point YWC explicitly at your SDRplay API folder. Leave it blank for auto-detect — the field shows the auto-detected path in green below it (or an amber warning if nothing was found), with a one-click **Use this path** link to fill the field, and a **Browse…** button that opens a native Windows folder picker.
>
> The Browse… picker opens on the same PC running YWC; if you're operating from a tablet over the LAN, the picker can't appear on your screen and you'll be told to come to the YWC host PC (or type the path into the field manually).

When both VFOs have an SDR, the main control panel gains two small toggle groups above the spectrum panels:

- **VFO A / VFO B / Both** — quickly hide one panel without changing settings.
- **Stacked / Side by side** — choose whether the two panels stack vertically (taller, more vertical detail per panel) or sit side by side (each at half-width, both visible at once with less scrolling).

Both choices are remembered across page reloads via your browser's local storage. Click the spectrum on panel A to tune **VFO A**; click panel B to tune **VFO B** — each panel addresses its own receiver.

**Stacked layout** — each panel uses the full width of the page, with a deeper waterfall trail per VFO. Best for spotting weak signals or studying the noise floor on one band while keeping an eye on the other:

![Stacked dual-spectrum layout — VFO A on top streaming live, VFO B below frozen with a HOLD banner in the top-left corner (Hold button yellow, status badge yellow 'Hold'). Holds are per-VFO so one panel can be frozen for study while the other keeps streaming.](../pictures/Spectrum_Stacked.png)

**Side-by-side layout** — both spectra share the page width 50/50, giving you both bands on screen at once without scrolling. Better for working two bands simultaneously (e.g. SSB on VFO A, FT8 on VFO B):

![Side-by-side dual-spectrum layout — VFO A on the left streaming live, VFO B on the right frozen with a HOLD banner. Same independence as the stacked layout; only the geometry differs.](../pictures/Spectrum_Side_By_Side.png)

> **Both screenshots above show the Hold feature in action.** VFO A is streaming live with the green "Live" status badge; VFO B is frozen — its Hold button is filled yellow, its status badge says "Hold" in yellow, and a small `HOLD` banner sits in the top-left corner of the frozen canvas. Click the Hold button again to resume.

### Updating the band plan without a YWC release

From v2.3.0 the band plan data (activity-centre markers like CW / FT8 / SSB, plus the red band-edge guard rails) lives in a JSON file alongside YWC's install folder:

```
<YWC install folder>\wwwroot\bandplan.default.json
```

If a regulator (RSGB, FCC, JARL, etc.) tweaks a band plan and the change is important to you, download an updated copy of `bandplan.default.json` from the YWC GitHub release page and drop it in over the existing file. Restart YWC and the new values take effect — no need to wait for a full app release. The hardcoded JS defaults shipped inside the app are used as a fallback in case the JSON file is missing or corrupt, so a botched edit can't permanently break anything; just delete the file and YWC reverts to the built-in defaults.

### Hold — freeze the spectrum at the current frame

Each panel header has a **Hold** button. Click it to freeze that VFO's spectrum + waterfall at the last received frame. While held the panel ignores incoming SDR data, the header badge changes to a yellow **Hold** indicator, and a small `HOLD` banner appears in the top-left of the canvas. Click **Hold** again to resume live streaming.

Useful for studying a fleeting signal without it scrolling off the waterfall, or grabbing a screenshot of a particular moment. Each panel holds independently — you can hold VFO A while VFO B keeps streaming.

### Persistent cursor — bookmark a frequency

**Shift-click** anywhere on a spectrum panel to drop a persistent cyan cursor at that frequency. The cursor stays visible as you tune around with normal clicks, so you can mark a station you want to come back to. The frequency is shown in a small boxed label near the cursor.

To remove the cursor, **Shift-click on or near it** (within ~10 pixels). Each panel has its own cursor — VFO A and VFO B can each be marking different frequencies.

### Independent span per VFO

Each spectrum panel header has its own **1k / 2k / 5k / 10k / 20k / 50k / 100k / 200k / 500k / 1M / 2M / 5M / 8M** span buttons — the FTdx101's own scope list plus 2, 5 and 8 MHz. Set VFO A to **2M** for a wide overview of the calling band and VFO B to **20k** zoomed in on the QSO you're working — both at the same time, independently. A change on one panel never touches the other.

The Settings page Sample Rate dropdown still exists but now acts as a "reset both VFOs to this default" control. Use it to set a starting point; use the per-panel buttons to diverge from there. It only acts when you change it: saving Settings with it left alone keeps each VFO's own rate.

**How the narrow spans work.** An RSP cannot be run at 1 kHz, and it should not be: the narrower the hardware rate, the slower the display. So from **100k** down the SDR stays at a fixed 125 kHz and the worker runs a 16,384-point FFT (the default) — 7.6 Hz per bin — over it, then sends the browser only the bins under the span you asked for. Stepping between 1k and 100k is therefore instant: nothing is retuned, the trace never blanks, and the frame rate stays the same at every span. Above 100k the SDR is retuned to the tightest rate that covers the span (250 kHz for 200k and 6 MHz for 5M; 500k, 1M, 2M and 10M are the stream itself) and that VFO's panel pauses for a few seconds — see below.

**The window is cut around the dial, not around the SDR's centre.** On the FTdx101 the dial sits at the IF OUT frequency plus a slide the radio applies for the current mode, IF width, IF shift and CW pitch — 1.4 kHz for CW with a 3.5 kHz filter and a 700 Hz pitch. At a 1 kHz span, ignoring that would leave the dial off the screen entirely, so the worker centres its window on the slid frequency and moves it the moment you change the filter, shift or pitch. The FTdx10 and FT-710 have no measured slide and are cut around the IF OUT itself.

**At 1k and 2k a CW station is a hump, not a needle.** A keyed carrier has keying sidebands, and at 7.6 Hz per bin they spread across tens of pixels. The radio's own scope at its 1k span shows exactly the same shape. If you want to see individual stations as clickable lines, **20k** is the span for that.

### The 5 MHz and 8 MHz spans

**5M** and **8M** show a much wider stretch than the other spans. The SDRplay API has no low-IF setting this wide, so they always run in **zero-IF**: the tuner's own DC offset sits at the centre of the span. At 8M the edges of the span are the edges of the SDR's 8 MHz analogue filter, so levels there read low.

| Span | ADC rate | ADC resolution (RSP1A/1B) | IF | Analogue filter | IQ rate to the FFT |
|---|---|---|---|---|---|
| 1k - 100k | 2 MS/s | 14 bit | 450 kHz | 200 kHz | 125 kS/s |
| 200k | 2 MS/s | 14 bit | 450 kHz | 300 kHz | 250 kS/s |
| 500k | 2 MS/s | 14 bit | 450 kHz | 600 kHz | 500 kS/s |
| 1M | 8 MS/s | 12 bit | 2.048 MHz | 5 MHz | 1 MS/s |
| 2M | 8 MS/s | 12 bit | 2.048 MHz | 5 MHz | 2 MS/s |
| 5M | 6 MS/s | 14 bit | zero | 5 MHz | 6 MS/s |
| 8M | 8 MS/s | 12 bit | zero | 8 MHz | 8 MS/s |

The span is what is shown; the filter sets how much of it is received at full level.

### Receiver settings — the RX button

Each spectrum drawn from an SDR has an **RX** button, in every view. It opens a small panel for that SDR. An ACC scope or FT-710 scope panel has no RX button. **Gain**, **Correction** and **Device** appear for SDRplay receivers only; the **FFT** settings work with any SDR. The IF mode is chosen from the span (table above).

- **Gain** — **Mode**: **Guard** (the default) holds the gain and reduces it while the SDR reports an overload, then brings it back; **Fixed** never moves it; **AGC** hands the IF gain to the SDRplay API. **GR dB** is the IF gain reduction, 20 to 59 (default 40); in AGC it is where the AGC starts. **LNA state** is the front-end step, a number and not decibels (default 0); the highest state depends on the receiver and the frequency, and the slider stops there.
- **Correction (API)** — the SDRplay API's own **DC offset** and **IQ imbalance** correction, both on by default.
- **FFT (both SDRs)** — **Window** (Hann, the default; Hamming; Blackman-Harris, which keeps a strong carrier from lifting the floor around it) and **Average ms** (0 to 5000, default 100) apply at once. **Length >100k** is the same setting as **FFT Size** in Settings, and **Length ≤100k** is the FFT of the zoomed spans (default 16384, 7.6 Hz per bin; 65536 gives 1.9 Hz). Changing either length restarts the SDRs.
- **Device** — **Accepted** lines are settings the SDRplay API took without an error; **Reported** is what the API itself reports (gain reductions, overload); **Measured** is counted by YWC (the sample rate arriving and the blocks dropped).

A setting the SDRplay API refuses is not saved: the panel shows the error and goes back to the value in use.

### Spur suppression

Receivers and radios put a few lines of their own into the spectrum. **Settings → Spur suppression profiles (display only)** removes known ones. Each VFO has a list of **SDR** profiles and a list of **Radio** profiles; tick the ones that match your equipment. None is ticked by default. Only the picture changes: the raw samples are untouched.

Two profiles come with YWC:

- **RSP1B (`sdrplay-rsp1b`)** — the RSP1B's 72 MHz clock harmonic and its image at the 1M, 2M, 6M, 8M and 10M spans. Three tuning-dependent lines (`4fc - 208 MHz` in low-IF at the 1M and 2M spans, `3fc - 138 MHz` in low-IF at the 2M span, and `4fc - 208.2 MHz` in low-IF at the 500k span only) are offered when the SDR is tuned between 69.35 and 69.55 MHz, and one in zero-IF (`8fc - 464 MHz`, 2 MHz ADC) at the 1M and 2M spans between 66.24 and 66.36 MHz. Measured on an RSP1B; leave it off for other receivers.
- **FT-991A (`yaesu-ft991a`)** — for an FT-991A with the SDR on its 69.450 MHz IF: the FM second local oscillator (69.000 MHz, present in every mode), and the first local oscillator, which moves with the VFO and is on screen only when the VFO is below about half the span. The second of these is removed in USB, LSB, DATA-U, CW, AM, FM and C4FM. Its position follows the radio's mode, IF SHIFT and menu 064; the **IF OUT offsets** in Settings correct the display and do not move it.

**Your own profiles.** A profile is a small JSON file that lists lines: a fixed RF or baseband frequency, a mixing product `a × tuned frequency + b`, an I/Q image, or a radio's local oscillator, each with the span, IF, tuned range or mode it applies to. **Export** a built-in profile to get a template, edit it, and use **Import profile JSON**. YWC keeps them in `%APPDATA%\MM5AGM\Yaesu Web Control\spur-profiles` (one file per profile, at most 64 profiles of 64 KB). A file with an error is skipped and the reason is listed under the profiles, an unknown field counts as an error so that a misspelt name is reported instead of ignored, and a change takes effect at once, without a restart.

A line is removed only while it is there: where nothing stands out from the noise at the line, the picture is left alone, and on the longest FFTs, which search more bins, a line has to stand out further before it is taken out. A real signal exactly on one of these lines is removed with it. A strong line may be reduced rather than gone: on an FT-991A with an RSP1B, in DATA-U and LSB, the first-oscillator line fell by 35 to 41 dB and could still be seen. After you retune or change mode a line can show again for a moment while it is found.

### Free the SDR when the last browser closes

YWC normally keeps the SDR open for as long as YWC itself is running, whether or not a browser is showing the spectrum. That suits most stations, but it means no other SDR program can open the device while YWC is up. Tick **Free the SDR when the last browser closes** (Settings, SDR section; off by default) and YWC lets go of the SDR 3 seconds after the last browser tab or pop-out closes, then opens it again as soon as a browser comes back. The 3 seconds is there so that moving between YWC's own pages doesn't restart the SDR. The panel takes a few seconds to come back when you reopen the browser, just as it does at startup.

This is separate from **Automatically exit when no browser is connected**, which stops YWC altogether 30 seconds after the last browser closes.

### SDR frequency trim

At the wide spans an SDR whose crystal is a few ppm out draws every signal a pixel or so from where it belongs and you will never notice. At **1k** the same error is a fifth of the screen. My original RSP1 (VFO B) is 5 ppm out — a steady carrier sat 44 Hz above the dial line while the same carrier on the RSP1B (VFO A, which has a TCXO) sat on it.

To check yours: tune to a steady carrier — a broadcast station or a beacon — so it is on the dial and you hear it zero-beat, select **1k**, and see whether the peak sits under the amber line. If it does not, go to **Settings → SDR frequency trim (Hz)** and enter a value for that SDR: **a peak above the dial needs a negative trim, a peak below it a positive one**, roughly as many hertz as the peak is from the line. Save, let the SDR restart, and look again. Mine is −44 for VFO B and 0 for VFO A. The trim moves only where the SDR is tuned; nothing else in the display changes, so a trim that is wrong just moves the peak the other way and you correct it. Leave it at 0 unless you see the offset.

### Two SDRs at 1 MHz and above: use separate USB ports

At 1M and 2M the RSP1 runs its converter at 8 MHz and moves about 24 MB/s over USB; at 500k and below it is about 6 MB/s. Two RSPs at 1 MHz or above, plus the radio's own USB (CAT and the USB AUDIO CODEC that Remote Audio and the CW Reader listen to), all on **one** USB hub is more than a USB 2.0 link carries, and the first thing to suffer is the audio — it stutters. I measured this on 2026-09-12: two RSPs at 1M on a shared hub stuttered the radio's audio at 8–12 % CPU; the same two at 1M on separate ports on the PC were clean. The 5M and 8M spans run the converter at 6 and 8 MHz and send every sample over USB; two SDRs at those spans have not been tried. If the audio breaks up when you pick a wide span, that is the cause. Put each SDR on its own PC port, or at least keep the radio's USB cable off the hub the SDRs share.

### Why two SDRs — and why two RSP1Bs rather than one RSPduo

YWC's dual-SDR support is designed for two completely separate receivers — typically two SDRplay RSPs. If you have an FTdx101MP or FTdx101D, both the **MAIN** and **SUB** receivers have their own rear-panel IF OUT sockets — connect one SDR to each and YWC can show both VFOs at once.

You might assume an SDRplay **RSPduo** (two tuners in one box) would be the natural pick. In practice I run two separate **RSP1Bs**, and recommend that for new YWC dual-SDR setups, for three reasons:

1. **Bandwidth.** The RSPduo in dual-tuner mode is limited to roughly **2 MHz total** shared between its two tuners. Two separate RSP1Bs each give you the full chip bandwidth, up to the 10M span.
2. **Cost.** Two RSP1Bs at typical retail prices are only marginally more expensive than one RSPduo.
3. **Independence.** If one RSP misbehaves, YWC's worker for that side restarts independently. With an RSPduo a glitch can take both tuners out at once.

If you already own an RSPduo, you can still use it. It appears twice in the SDR device list — **Tuner 1** and **Tuner 2** — and you pick the entry matching the socket the IF cable is plugged into (Tuner 1 is the 50 Ω SMA socket; Tuner 2 is the other SMA socket, not the Hi-Z port). Set that entry as the VFO A SDR and leave the VFO B slot empty; the other tuner remains available for other software. The dual-tuner mode that lets one RSPduo serve both VFOs is not yet implemented.

### Why an SDRplay RSP, not a cheap RTL-SDR dongle?

RTL-SDR dongles are supported via the SoapySDR driver path and will function — but for a serious HF-watching setup an RSPplay RSP is a significant step up:

- **Bit depth.** RTL-SDR is 8-bit. The original SDRplay RSP1 is 12-bit, about 24 dB more dynamic range; the RSP1A, RSP1B and later are 14-bit, about 36 dB more. Either way, weak signals next to a strong neighbour are far easier to see.
- **HF coverage.** Most RTL-SDR dongles need a separate upconverter to receive HF. RSPs cover 1 kHz to 2 GHz natively.
- **Front-end filtering.** RSPs have selectable bandpass filters; dongles have essentially none. With a kilowatt-class transmitter on the next band, a dongle overloads long before an RSP does.
- **Clock stability.** The RSP1A, RSP1B and later use a TCXO; cheap dongles drift visibly during warm-up — the spectrum centred on a 9 MHz IF will appear to slide sideways for the first ten minutes after power-on. (The original RSP1 has a plain crystal — mine is 5 ppm out, which the *SDR frequency trim* setting above corrects.)

My full bench testing has been against the SDRplay path. RTL-SDR users are welcome to experiment and report back.

### Why is there a brief pause when I change the span?

Only spans of **200k and above** change the SDR's sample rate; from 100k down the SDR keeps running and the change is instant. When a span change does cross a rate (e.g. 100k → 200k, or 500k → 2M) that panel visibly freezes for about **three seconds** before resuming at the new bandwidth. The header badge says "Connecting…" during that window.

The delay is **hardware**, not software. Changing the sample rate means YWC asks the SDR worker process to close the device, reopen it at the new rate, and restart streaming. The SDRplay API takes roughly a second to release a device cleanly and another second or so to reinitialise it. Only the SDR whose span you changed restarts; the other panel carries on.

YWC keeps the previous spectrum frame visible during the pause rather than blanking out the canvas — the brief frozen image is intentional, not a glitch. It returns to live data as soon as the new sample rate is running.

### FT-710: the radio's own scope, no SDR needed *(experimental)*

The FT-710 has no IF output, but it can send its own spectrum scope to the computer over the same USB lead as CAT. YWC can show that scope in the spectrum panel, so you need no SDR, no splitter and no T/R switch, and nothing is at risk when you transmit.

> I don't own an FT-710. One owner has checked it on his radio on receive: signals land at their true frequency at every span, and the panel follows the span set on the radio. It has **not yet been checked while transmitting**. If you try it, please tell me in [Discussion #187](https://github.com/mm5agm/Yaesu_Web_Control/discussions/187).

**Setting it up (Windows only):**

1. On the radio, set menu item **SCU-LAN10** (EX 03-01-26) to **ON**. You don't need an SCU-LAN10 unit; this switch makes the radio's scope data appear on USB.
2. Install FTDI's **D2XX driver** from [ftdichip.com](https://ftdichip.com/drivers/d2xx-drivers/).
3. Download **LibFT4222** for Windows from [ftdichip.com](https://ftdichip.com/software-examples/ft4222h-software-examples/) and copy **LibFT4222-64.dll** into the Yaesu Web Control program folder. YWC can't include these two FTDI files because they are closed source. If either is missing, the spectrum panel tells you so.
4. In **Settings → SDR Spectrum Display**, with the radio model set to FT-710 and saved, press **Scan** under **SDR Devices** and choose **FT-710 internal scope** as the SDR for VFO A. Save.
5. On the radio, put the scope in a **CENTER** mode (3DSS CENTER, or waterfall CENTER). In CURSOR or FIX mode the panel shows a message instead of a waterfall, because YWC can't tell where those modes put the picture. YWC never changes the radio's scope mode itself.
6. On the radio, set **SCOPE CTR** to **CARRIER POINT** for now. On **FILTER**, RTTY, PSK and FM stay centred on the dial, but USB and LSB have not been confirmed on a radio yet.

**What's different from an SDR:**

- **The span is the radio's.** Change it on the radio, or with the panel's span buttons or list, which set the radio's own scope span over CAT. Either way the panel follows the radio within about a second. The radio's spans run from 1 kHz to 1 MHz; the SDR-only spans (15, 30 and 40 kHz, and 2 MHz and up) do nothing on this panel. The panel's header shows a span about 7% wider than the radio's (213.9 kHz at 200 kHz), because that is how much the radio's picture really covers.
- **The panel follows VFO A.**
- **The first connection can be slow.** Opening the radio's USB scope for the first time after power-on can take a while. If it hasn't opened after 20 seconds, YWC tries again.

### FTdx101: the radio's own scope from its ACC socket *(experimental)*

The FTdx101MP and FTdx101D send their own Main and Sub scope out of the rear **ACC** socket, and the FTdx10 sends its Main scope the same way *(the FTdx10 is new in v2.5.6-pre16, thanks to [Eugene YO9VA](https://github.com/Eugen68), who worked out its frames on his own radio)*. A small board I built, the **ACC board** (an ESP32-S3), passes that to the computer over USB. YWC can show it in the spectrum panels, so you don't need an SDR, a splitter or a T/R switch, and nothing is at risk when you transmit. The board, its wiring and its firmware are in [Yaesu_ACC_Spectrum](https://github.com/mm5agm/Yaesu_ACC_Spectrum).

> I've checked this on my FTdx101MP on receive: Main's signals land at their true frequency, and the span buttons change the radio's scope span. I haven't checked it while transmitting yet. I don't have an FTdx10: its frames are decoded from Eugene's captures, and YWC on an FTdx10 is waiting for someone to try it. Please say how it goes.

**Setting it up:**

1. Build and wire the ACC board as described in [Yaesu_ACC_Spectrum](https://github.com/mm5agm/Yaesu_ACC_Spectrum), and plug its socket marked **USB** into the PC that runs YWC. **ACC Spectrum Viewer**, from the same place, checks the wiring.
2. Close ACC Spectrum Viewer and ACC Firmware Flasher. Only one program can have the board at a time.
3. In **Settings → SDR Spectrum Display**, with the radio model set to FTdx101MP, FTdx101D or FTdx10 and saved, press **Scan** under **SDR Devices**. Then open the **VFO A SDR** list and choose **ACC scope, Main**, and on an FTdx101, in the **VFO B SDR** list choose **ACC scope, Sub**. The FTdx10 has one receiver, so it has no ACC scope, Sub: leave VFO B at (none) or give it an SDR. Save. Each spectrum then says where it comes from: **Spectrum — VFO A · ACC scope** on Classic and Experimental, **MAIN · ACC SCOPE** on the Radio panel, its pop-out spectrum and RTTY Contest.

YWC finds the board by itself. It only looks at the board's own kind of USB port (Espressif, USB ID 303A), so it never opens the radio's CAT ports.

**What's different from an SDR:**

- **The span is the radio's.** The span buttons set the radio's scope span over CAT, for that panel's receiver, as the Scope window does. If you change it on the radio, the panel follows at once. The radio has no 15 kHz, 30 kHz, 40 kHz or 2 MHz span, so the SPAN list on the Radio panel, its pop-out spectrum and RTTY Contest leaves them out, and any such button does nothing on this panel.
- **CENTER, CURSOR and FIX all work.** Each frame from the radio says where its picture sits.
- **One board feeds both panels.** YWC lets go of the board when no panel is using it.
- **The audio scope comes too.** The radio's AF-FFT for Main and Sub, with an audio waterfall or the oscilloscope under it, is in the **MULTI** group of the Radio Scope controls, while the ACC scope is the source for a spectrum and the board is sending. See [Radio Scope](radio-scope.md).
- **Refine.** Each frame from the radio is a separate snapshot, 25 a second, and its noise floor is rough. YWC draws a refined trace: each point averaged over the last few frames, so the floor settles into a thin line and weak signals stand up out of it. The **Refine** slider, beside Bright on a panel showing the ACC scope, sets how much, from **Raw** (the frames exactly as the radio sends them) to **5**. Higher is calmer but slower to follow a signal that comes and goes; the default, **3**, adds about a quarter of a second before a new signal reaches full height, and **5** about half a second. Tuning doesn't smear the trace, because the average moves with the dial; a new span or a big jump starts it again. Each panel has its own setting, and it is kept in YWC, so every view and browser sees the same trace. On the Radio panel, its pop-out spectrum and RTTY Contest the same setting is a **REFINE** list beside **SPAN**. An SDR's spectrum is averaged already, so Refine only appears on a panel showing the ACC scope.
  On 20 m FT8 I measured how far signals stand out of the floor's roughness: about 2½ times as far with Refine at 3 as raw.
- **Set the radio's scope Level.** The ACC scope sends the radio's own display, after its scope **Level**, so too low a Level sits the noise floor on the bottom of the radio's scale and weak signals there are lost. It looks just like a quiet band. When that happens the panel's label says **LEVEL too low**; raise Level on the radio, or in the Radio Scope panel ([Radio Scope](radio-scope.md)), until it goes. On an FTdx101MP, +23.5 kept the floor clear on every band from 160 m to 10 m, and +05 didn't on 160 m or 10 m. The radio keeps Level **for each band**, so set it on every band you use. If strong signals reach the top of the scale the label says **LEVEL too high**. The radio's PEAK and SPEED settings make no difference to the ACC scope.
- **If the panel says nothing is coming from the radio,** the board is connected but the radio isn't sending. Check that the radio is switched on, that ACC pins 11 and 12 are linked so it streams, and that ground (ACC pin 2) is connected. ACC Spectrum Viewer's wiring check shows which wire is missing.
