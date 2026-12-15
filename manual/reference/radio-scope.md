# Radio Scope

**This is not the spectrum panel in [Spectrum Display](spectrum.md#spectrum-display).** The two are easy to confuse, so it is worth being clear about which is which:

| | [Spectrum Display](spectrum.md#spectrum-display) | [Radio Scope](#) |
|---|---|---|
| What you see | A spectrum YWC draws in the browser | The radio's own screen, unchanged |
| Where the data comes from | An SDR on the rear-panel IF output | The radio's internal scope |
| What the controls change | What YWC draws | What the **radio** displays |
| Extra hardware | SDR required | See [Set up the Radio Display](../how-to/radio-display.md) |

The **Radio Scope** card sits above the spectrum panels and is collapsed by default, because these controls reach into the radio rather than into the app. Click the header to expand it. It appears when Radio Display is **off** on radios that support CAT scope control — **FTdx101MP/D** and **FTdx10**. See [CAT scope controls](../how-to/radio-display.md#cat-scope-controls) when Radio Display is on (the same controls dock beside the video by default, or float when the column is hidden). On the **FTdx101MP/D** and **FTdx10**, the captured Radio Display picture itself is also clickable in MONO W/F (tune, and cycle the on-screen readouts and soft-buttons over CAT). The **FT-710** is not.

When you expand the card it reads the current settings from the radio, so it opens showing what the radio is actually doing rather than a set of defaults.

## The controls

![The Radio Scope controls on an FTdx101MP with numbered callouts: the status line at the top, then the Band, Span, Display, Speed, Level, Peak, Color and NB Col rows, and the MULTI and AUDIO groups at the bottom](../pictures/Callouts_Radio_Scope.png)

1. What the radio's scope is set to now: display, placement, span and speed.
2. **Band**: the MAIN or SUB scope.
3. **Span**.
4. **Display**: **W/F** or **3DSS**.
5. Placement: **Center**, **Cursor** or **Fix**.
6. **Size**: **L**, **N** or **S**.
7. **Speed**.
8. **Level**, with the level in dB beside it.
9. **Peak**: **LV1** to **LV5**.
10. **Marker**.
11. **Hold**.
12. **Color**: palette 1 to 11.
13. **NB Col** (FTdx101MP/D only).
14. **MULTI**: the AF-FFT and oscilloscope settings, and the ACC board's audio scope.
15. **AUDIO**: a waterfall of the radio's USB audio, with mode guesses.

Each one is described below.

**Band (MAIN / SUB)** — chooses which of the radio's two scopes you are looking at and adjusting. The radio always displays the scope of whichever band it is operating, so "show me the SUB scope" and "make SUB the operating band" are the same request — this button does both, exactly as clicking the VFO A or VFO B panel header does. The rest of the controls then follow the band automatically.

**Span** — 1k, 2k, 5k, 10k, 20k, 50k, 100k, 200k, 500k, 1M.

**Display** — **W/F** (waterfall) or **3DSS**, the radio's three-dimensional spectrum stream display.

**Placement** — **Center** keeps the scope centred on your operating frequency; **Cursor** moves the marker within a fixed window; **Fix** pins the window to the band regardless of where you tune.

**Size** — **L** / **N** / **S**. The size of the spectrum pane: **L** is the biggest spectrum and the smallest waterfall, **S** the other way about, and the marker strip stays inside the spectrum in all three (measured on the FTdx101MP and the FTdx10). Waterfall modes only; 3DSS has no size variants, so the buttons grey out when you select it rather than disappearing and reflowing the row. The FT-710 has **Expand** / **Normal** instead.

**Hold** — freezes the trace so you can study it. Click again to resume.

**Peak** — **LV1**–**LV5**. Peak hold on the radio's own scope: LV1 fades fastest, LV5 holds signal peaks longest.

**Marker** — shows or hides the frequency marker.

**Color** — palette **1**–**11** for the waterfall / 3DSS. On **FTdx101MP/D** only, **NB Col** is a second palette drawn across the roofing-filter passband (R.FIL), with Off / On.

**Level** — the scope reference level, −30 to +30 dB in 0.5 dB steps.

**MULTI** — collapsed by default. Expand it if you use the radio's MULTI layout (scope + oscilloscope + AF-FFT). There is no CAT command to turn MULTI on, so press it on the TFT first; then **AF-FFT** ATT (0 / 10 / 20 dB) and **OSC** ATT / timebase apply. YWC remembers whether you left the group open.

**Audio scope (FTdx101MP/D and FTdx10 with the ACC board)** — with the [ACC board](spectrum.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental) plugged into the PC that runs YWC, the MULTI group also shows the radio's own audio scope for **Main** and **Sub**: the AF-FFT from 0 to 4 kHz, and under it an audio waterfall made from the AF-FFT. The waterfall shows about 16 seconds, so a whole FT8 cycle fits: each station is a stripe, and the gaps between cycles are dark lines across it. Its colours follow the signals, so the noise stays dark. Tick **Oscilloscope in place of the waterfall** for the radio's oscilloscope instead; YWC remembers your choice. The line under them shows the attenuators and timebase. The radio has one setting of each for both receivers, so changing one changes both. The audio scope is taken before AF GAIN, so turning the volume down doesn't change it. YWC only reads the board while the group is open and on screen, and lets it go when you close it. The audio scope is there only when the ACC scope is the source for at least one spectrum (Settings → spectrum source): with an SDR on both, MULTI doesn't show it. Main and Sub appear once the board sends its first frames; if the board isn't plugged in or is lost, they hide again and the line says why. On an FTdx10, which has one receiver, there is only **Main** *(new in v2.5.6-pre16)*. Its line shows the attenuators and timebase too, which Eugene YO9VA found in the FTdx10's frames *(new in v2.5.6-pre17)*.

![The MULTI group with the ACC board's audio scope on FT8: Main on 14,074 kHz on the left and Sub on 18,100 kHz on the right, each AF-FFT above its audio waterfall, where the stations are stripes and the gaps between cycles are dark lines across](../pictures/acc-audio-scope.png)

**For the best audio scope, turn the AGC on and open the filter.** With the AGC off, the oscilloscope fills its box on a busy band and the AF-FFT shows less: on FT8, the tones stood 42–63 steps above the floor with the AGC off and 71–77 with it on. SLOW was best, by a little. The AF-FFT shows only what the receive filter lets through, so set the width to 4000 Hz to see the whole 0–4 kHz. The measurements are in [Getting the best picture](https://github.com/mm5agm/Yaesu_ACC_Spectrum/blob/main/docs/best-picture.md#5-for-the-audio-scope-turn-the-agc-on-and-open-the-filter).

> I've checked the audio scope on my FTdx101MP on receive, with test tones on Main and Sub. The radio sends it whatever its own screen shows: it came through with the radio's scope in MONO, with MULTI not showing.

**AUDIO (the radio's USB audio, with mode guesses)** *(new in v2.5.6-pre5, for testing)* — the **AUDIO** group under MULTI shows a waterfall of the radio's USB receive audio: the same audio WSJT-X decodes, from 0 to 4 kHz. It needs no ACC board, only the radio's **RX device** set in Settings > Remote Audio. A spectrum line sits above the waterfall, which shows about 17 seconds. The bins are 5.9 Hz wide, so FT8's tones and Piccolo's 20 Hz comb show as separate lines. Both use a fixed scale in dBFS, marked every 20 dB on the line, so you can see the level: with the aerial out, the radio's hiss sits low and dark, and a live band comes up higher. **REF** under the waterfall sets the top of the scale (−30 dB to start, the bottom 60 dB lower) in 5 dB steps: press **+** if it all looks too bright, **−** if it's too dim. Where signals sit depends on the radio's USB audio output level. Each browser remembers its REF *(new in v2.5.6-pre7)*. The waterfall shows only what gets through the radio's IF filter: at RTTY widths of 300–500 Hz you see that one slice and nothing else, so open **WIDTH** to 2.4 or 3 kHz to see the band. When the width is under 1 kHz the line under the waterfall says so *(new in v2.5.6-pre7)*. The [ACC scope](spectrum.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental) doesn't have this limit, because it looks at the band before the IF filter.

Over each signal is a label saying what mode it looks like, and the list under the waterfall gives each signal's frequencies and the reason for the guess. YWC looks at the last 32 seconds and updates the guesses every 2 seconds. The first guesses come after 16 seconds, once a whole FT8 cycle has been heard. It can name:

- **FT8** and **FT4**, by their bursts on the 15 s and 7.5 s clock. On a busy band the signals run together into one wide block, so YWC looks for the quiet at the end of each cycle instead: the block is labelled "many FT8 signals" when enough of it goes quiet in the last second of every 15 s cycle. Your PC clock or a station may be up to a second out.
- **RTTY**, by two tones 85, 170, 200, 425, 450 or 850 Hz apart
- **CW**, keyed, and **Carrier**, steady
- **PSK31**, **PSK63** and **PSK125**, by their width
- **Piccolo** (6 or 12 tones 20 Hz apart), **MFSK16** (16 tones 15.6 Hz apart), and **Olivia** or **Contestia** (tones 31.25 or 62.5 Hz apart)
- **Voice?**, for anything 300 Hz wide or more that's none of these
- **Multi-tone**, for evenly spaced tones that match none of the modes above, and **Unknown** for the rest

Nothing is labelled past the edge of the radio's receive filter, where the noise drops away.

**Every radio: the Audio Waterfall page** *(new in v2.5.6-pre5)* — the AUDIO group is only on the radios with a CAT scope, but the same waterfall is on a page of its own for every radio: click **Audio Waterfall** in the menu bar (or in the **MENU** on the Radio and RTTY Contest pages), or open `/audio-waterfall`. On the RTTY Contest page, **AUDIO** on the POP OUT bar opens it in a window of its own *(new in v2.5.6-pre6)*. On the Radio page, **AUDIO** beside **SCOPE** in the corner of the waterfall does the same *(new in v2.5.6-pre13)*. It needs only the radio's **RX device** set in Settings > Remote Audio.

**Click a signal to tune to it** *(new in v2.5.6-pre5)* — click a signal in the waterfall or the spectrum line and YWC moves the dial so the signal sits on the dashed orange line.

- In RTTY, DATA and SSB the orange line is the RTTY tuner's mark-space midpoint: 2210 Hz with the usual 2125 Hz mark and 170 Hz shift. Change the mark or shift in the RTTY tuner and the line follows.
- In CW it's your CW pitch, and the signal lands on it.
- A click on or within 25 Hz of a bracketed signal takes the middle of the bracket, so an RTTY pair lands centred on the line even if you click one of its tones.
- It works in LSB, USB, CW-L, CW-U, RTTY-L, RTTY-U, DATA-L and DATA-U. In other modes the status line says so in amber and the dial is left alone.
- It moves the VFO you're listening to: VFO A, or VFO B on a single-receiver radio when B is in use.
- **Moving the VFO moves your transmit frequency too**, unless you're working split. That's what you want for search and pounce, not when you're running a frequency.
- YWC never transmits from here, and it won't move the dial while the radio is transmitting.

A label with **?** is a guess. When WSJT-X has decoded something at a signal's frequency in the last 30 seconds, the label is green and has no **?**, because WSJT-X knows. The guesses come from measuring the signal, not from decoding it, so they can be wrong, especially on weak or fading signals and where two signals overlap. If the group says why it can't start, the reason is the same as the Remote Audio bar would give: usually no RX device set. YWC only listens while the group is open and on screen.

> On the air the guesses have only been tried on a busy 20 m FT8 band so far, where they read FT8. The other modes have only been tested with made-up signals.

## Two behaviours that look like bugs and are not

**The span button can change on its own when you switch display mode.** The radio stores a *separate span for each display mode*. I confirmed this over ten consecutive mode changes: W/F held 20 kHz and 3DSS held 1 MHz, each returning reliably. So the highlight moving is the radio reporting its own setting, and YWC deliberately does not "correct" it — re-sending the old span would overwrite a choice you made.

**Changes you make at the radio appear in the browser.** Turn the SPAN knob on the front panel and the highlighted button follows within a moment, with no need to collapse and reopen the card. The radio announces front-panel scope changes over CAT (`SS` is in the auto-information list on both FTdx101 and FTdx10) and YWC listens for them. It does not announce changes YWC itself made, which is correct — those are already repainted from the command's own read-back.

## What cannot be controlled from here

**Mono / Multi.** Yaesu exposes no CAT command for it on any supported model, so it stays a front-panel control. This is a limit of the radio, not of YWC. Expand the **MULTI** group in this card for AF-FFT and oscilloscope ATT / timebase once MULTI is already showing on the TFT.

**FT-710** has the scope command in its manual, but nobody has run the write probe on real hardware yet, so it stays switched off rather than shipped on the strength of a document. If you own one and would like to help confirm it, please say so on the [GitHub Issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).

## Per-radio differences

**FTdx101MP/D** — every setting in this card was measured on real hardware before it shipped. Two receivers: **MAIN / SUB** band selector, narrow-band colour (**NB Col**), and **Hold** (freeze the trace).

**FTdx10** — single receiver (no MAIN/SUB row, no **NB Col** — the CAT manual fixes those parameters at zero). **Hold** was confirmed on an FTdx10 — it freezes the TFT over CAT (`SS` P2=8), same as the '101. Front-panel scope changes follow the same CAT auto-information path as the 101.

**FT-710** — the command list genuinely stops one sub-command short (no scope **Hold**), and it names scope sizes **Expand / Normal** rather than L / N / S. The card stays hidden until someone has probed writes on that radio.

## Screen reader use

Every button and the level slider carry labels that screen readers announce, and all of them can be renamed through the Accessibility Labels editor ([Customising Screen Reader Labels](../how-to/screen-readers.md#customising-screen-reader-labels)) if the defaults do not suit you.
