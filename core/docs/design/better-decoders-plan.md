# Moving CW and RTTY decoding to better decoders

A plan, 2027-01-01. Stages 1 and 2 (CW) are built. Stages 3 to 5 (RTTY) are on
hold until Colin says so. Colin's decisions: if someone has done it better and we may use it, use it and credit
them; and the operator picks the decoder with a key on the page (section 5).

| | Now | Move to | Licence |
|---|---|---|---|
| CW text | our `CwDecoderEngine` | DeepCW (`e04/deepcw-engine`) | MIT |
| RTTY text | our `RttyDemodulator` | the RTTY engine in WS 3.3.0 (`lib/rtty`) | GPL v3 or later, same as ours |

Both go in the shared core, so YWC and IWC get the same thing.

## 1. Why

Measured 2027-01-01 on the same audio (noise figures are in 2500 Hz):

| Test | Ours | Theirs |
|---|---|---|
| CW, W1AW text, -6 dB, characters right | 19-30% | 98-99% |
| CW, 15 dB fading, characters right | 12-30% | 64-72% |
| CW, NCDXF beacons off the air, callsigns | 16 | 20 |
| RTTY, made-up contest overs, -6 dB, callsigns right | 61% | 82% |
| RTTY, mark and space fading separately, callsigns right | 21-32% | 77-87% |

Ours is still better in two places: CW word spacing at 5-10 wpm (narrowed since,
see section 4), and CW on an empty or rough band, where DeepCW invents plausible
text. Colin compared the two on his own recordings and found DeepCW better on
every one he looked at.

**Not tested:** RTTY off the air (no recordings), either one live in our apps,
a Raspberry Pi, a crowded contest band.

## 2. Effect on the RTTY screens

"RTTY spectrum" here means the RTTY tuner (the crossed-ellipse figure) and the
spectrum on the RTTY Contest page. Neither is drawn by the decoder.

| Part | Code | Effect |
|---|---|---|
| Spectrum and waterfall, Refine, spans, levels, layouts, DX spot tags | radio scope, `contest-view.js` | none |
| Tuning cross | `RttyTuningScope`, `rtty-tuner.js` | none |
| Mark, Shift, Baud, From radio, mode hold | `RttyTunerService` | look the same; Shift and Baud also set the new engine |
| Auto | `RttySignalAnalyser` | none; still needed, because the new engine must be told shift and speed |
| Rev | tuner | still turns the figure's tones round; text no longer depends on it, as the engine reads both ways round |
| Decoded text box, Figures, Clear, Auto-scroll, pop-out | `rtty-reader.js` | same box, better text |
| "signal 0.82" under the text | `RttyReaderSnapshot.Activity` | becomes a signal-to-noise figure in dB |
| Send, macros, loggers | | none |

Two differences in behaviour:

- **Text from an off-tune station.** The engine finds stations itself. The box
  must show only the station nearest the mark setting, within a set distance
  (to be fixed on recordings), or the text will not match the cross.
- **About half a second later.** It holds characters 0.4 s to drop junk.

### New things it makes possible (stage 4, optional)

- A marker on the Contest spectrum for each RTTY station heard, with the last
  callsign decoded. Clicking it tunes that station onto the mark.
- A list of stations heard, one line each, in order of frequency.

Limit: it hears only what passes the radio's filter, up to about 3 kHz. With a
500 Hz filter that is one or two stations. It is not a whole-band skimmer. All
stations must also share one shift and one speed, which amateur RTTY does.

## 3. RTTY: how

**Translate the receive side to C# in the core** (recommended), rather than
ship their program.

- About 2,000 lines of C++ to work from. Transmit is left out.
- Their only outside library is FFTW. The core already has `FloatFft`.
- One copy runs on Windows, both Macs, Linux and the Pi with no extra files.
- Shipping `rttyskim` instead means building, signing and testing a separate
  program for five systems, and restarting it for every change of shift.

Details:

- The engine takes 12 kHz audio; ours is 48 kHz, so filter and keep 1 in 4.
- Keep our `Ita2Codec` tables. Theirs has US figures only, and we offer both.
- Keep `RttyTuningScope`, `RttySignalAnalyser`, `RttyMarkCentre`,
  `RttyIfWidth`, `RttyTunerLeases` and `RttyModulator`.
- Check 50 baud / 450 Hz and 75 baud. Their code accepts other settings but is
  tuned for 45.45 / 170. If utility stations come out worse, the old decoder
  stays for those.

**Proof the translation is right:** the same WAV files through `rttyskim.exe`
and through ours must give the same text, give or take the odd character.

## 4. CW: how

- Use the DeepCW model with Microsoft's ONNX Runtime (MIT).
- **Pin ONNX Runtime 1.23.2.** It has files for Windows, Linux, Pi (64-bit) and
  both Macs. Version 1.32.0 has none for Intel Macs, which we still build for.
- Adds roughly 30 MB on Windows (model 15, runtime 14) and up to 55 MB on a Mac,
  before compression.
- The core has no package dependencies on purpose. Put this in a small separate
  project beside it, `RadioWebControl.DeepCw`; the core keeps only an interface.
- Use the model files WS ships. WS's own notes say the newest ones from the
  DeepCW repository decoded worse.

**Our CW detector stays running beside it.** DeepCW gives text only. Ours still
provides speed in wpm, pitch, zero-in, Auto, the CW spectrum and the phasor.

Rules for which text is shown:

- The one the operator picked with the FAST / DEEP key (section 5). FAST, ours,
  is the normal choice.
- **Slow Morse: no automatic change to ours.** DeepCW reads slow letters as well
  as fast ones, but puts spaces inside words. `SlowSpacing` works out the speed
  and letter gap from the times of the last 20 letters and takes those out.
  Whole words right, clean audio, 2027-01-01:

  | | Ours | DeepCW | DeepCW, mended |
  |---|---|---|---|
  | ARRL 5 wpm | 97% | 16% | 92% |
  | ARRL 10 wpm | 100% | 64% | 66% |
  | Made up, 6 wpm | 98% | 49% | 81% |
  | Made up, 8 wpm | 98% | 70% | 94% |
  | Made up, 10 and 12 wpm | 100% | 87-92% | 100% |
  | Uneven sending, 8-12 wpm | 94-100% | 66-96% | 66-98% |
  | 13 wpm and up, steady | 99-100% | 100% | 100% |

  One uneven 16 wpm file lost a little (100 to 96%), and the ARRL 18 wpm file,
  which changes speed part way, gave 80% both ways and with ours. ARRL 10 wpm and letters sent
  at 18 wpm spaced for 6 (26%, ours 100%) are not mended: there DeepCW also
  leaves spaces out. In noise at 2 dB DeepCW kept more whole words than ours
  even before mending.
- If ONNX Runtime will not load, DEEP is greyed out and the page says why.
- **Junk guard** (built and measured 2027-01-01): print DeepCW text only while
  the model is sure enough of its own last six letters. The first idea, asking
  our detector whether a tone is there, was dropped: ours reports no signal on
  Morse that DeepCW still reads, so it would have hidden the weak signals this
  is for. Blank on hiss, speech, RTTY, FT8, carriers, static and two empty-band
  recordings. It does not stop wrong letters on a rough, crowded band.
- Text appears 2 to 3 seconds late. Say so on the page.
- The tone must lie between 400 and 1200 Hz. Shift it if the pitch is outside.
- Other DeepCW programs are AGPL. Copy nothing from them.

## 5. Choosing the decoder: a key on the page

Agreed with Colin 2027-01-01. Not in Settings.

- A **FAST / DEEP** key beside the decoded text, in the CW window and in the
  RTTY one, including their pop-outs. FAST is our decoder, DEEP is DeepCW or the
  WS RTTY engine.
- FAST is the normal choice. One click changes it, with no restart. The choice
  is remembered, separately for CW and RTTY.
- **Both decoders run while the window is open**, and the key only chooses which
  text is shown. Switching to DEEP therefore shows the last half minute or so at
  once, which may hold a call that FAST missed.
- A line in the text box marks each change of decoder.
- Speed, pitch, zero-in, the tuning cross and the spectrum do not change with it.
- The key's tooltip gives the delay: 2 to 3 seconds for CW, half a second for
  RTTY.

To settle while building:

- Processor use. DeepCW took about 4% of one PC core; a Pi has not been measured.
  If a Pi cannot run both, it runs only the chosen one, and switching starts with
  an empty box.
- Whether DEEP should become the normal choice for RTTY. It did better in every
  noise and fading test and the delay is small, but those signals were made up.
  Decide on real recordings.

## 6. Stages

Each stage is a separate PR, useful by itself, and can stop there.

1. **CW engine.** The DeepCW project, the bench scoring both decoders, the junk
   guard. No change on any page. **Built 2027-01-01** (`core/deepcw`,
   `tools/CwCompare`). Not done: a Pi.
2. **CW in both apps.** The FAST / DEEP key, with both decoders running. FAST
   stays the normal choice. **Built 2027-01-01.** IWC has it on Windows only, as
   its other builds have no CW audio.
3. **RTTY engine and reader.** The C# translation, checked against `rttyskim`,
   then into the Decode box with the same FAST / DEEP key.
4. **RTTY stations on the Contest spectrum.** Markers and list. Only if Colin
   wants it after using stage 3.
5. **Tidy up.** Both of our decoders stay, as FAST. Remove `RttyDemodulator` only
   if DEEP becomes the normal RTTY choice and nobody misses FAST.

CW goes first because it has been proved on signals off the air. RTTY needs real
recordings first: several minutes each of a contest, a weak station, a fading
station and DDK9.

Before each stage goes out: bench scores no worse than now on clean signals,
nothing printed from recorded empty band, a processor check on the Pi, and a
live test on the FTdx101MP and the IC-7300MK2.

## 7. Credits

In the source headers (original notices kept, changes marked and dated), a new
`THIRD-PARTY-NOTICES.md` shipped in every installer, the About page, the manual,
the features page and the release notes.

- **DeepCW:** e04, MIT licence.
- **ONNX Runtime:** Microsoft, MIT licence.
- **RTTY engine:** Christian Bayer WA4YA/DL4YA; Andreas Junge N6NU; parts adapted
  from fldigi by Dave Freese W1HKJ and the fldigi contributors. GPL v3 or later.
- **WS:** Uwe Risse DG2YCB and the WS team, where we found both working.

The licences allow this without asking. A note of thanks to the authors would be
courteous; Colin to decide.
