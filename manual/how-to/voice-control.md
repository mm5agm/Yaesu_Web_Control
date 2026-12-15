# Control YWC by voice

> **Windows host only.** Voice Control uses Windows SAPI 5 (`System.Speech`) and is not available on the macOS and Linux hosts or in Docker. Voice *announcements* ([Voice Announcements](screen-readers.md#voice-announcements)) still work on every platform — they use the browser's text-to-speech.

> **Not the same as Voice Announcements ([Voice Announcements](screen-readers.md#voice-announcements)).** Voice *control* (this section) is **you speaking to the app** — a press-and-hold mic button that lets you issue spoken commands. Voice *announcements* ([Voice Announcements](screen-readers.md#voice-announcements)) is **the app speaking to you** — automatic spoken cues for band, mode, TX state, DX alerts, etc., useful as an accessibility feature. They are independent features with separate on/off switches. If you're looking for the toggle to silence YWC's automatic speech, you want [Voice Announcements](screen-readers.md#voice-announcements).

YWC includes hands-free voice control of common operating actions. **Each VFO has its own mic button**, on the main Index page next to that VFO's band/mode controls — press and hold VFO A's button to control VFO A, VFO B's button to control VFO B. On single-receiver radios (FTdx10, FT-710, FTDX3000) only VFO A's button appears, since there's no independent VFO B to target. Recognition happens entirely on your PC via Windows' built-in speech engine — your audio never leaves your computer. See [Why the built-in microphone, not Alexa](../explanation/voice-control-choices.md) for the reasoning behind this approach and the Alexa method that was considered and dropped.

Voice control is **off by default** — it has to be turned on in Settings before the mic buttons appear (see [Enabling voice control](#enabling-voice-control)).

> **You must teach Windows your voice before Voice Control will work well.** Windows' speech engine has to learn how you speak, and it learns by having you read sentences aloud in its training wizard. This takes about 15 minutes, so set the time aside. Without it, numbers in particular get misheard or ignored. It's step 6 in [Enabling voice control](#enabling-voice-control).

## What you can say

Every command below targets whichever VFO's mic button you're holding down — a command spoken into VFO B's button only ever touches VFO B, and vice versa. The phrases are the built-in English (UK) defaults; they're editable (see [Adding your own commands](#adding-your-own-commands)), so if your installation has custom phrases, "Settings → Voice Control → Voice Phrases" is the definitive list, not this table.

| Command family | Say | What happens |
| --- | --- | --- |
| Set frequency | "tune to fourteen point zero seven four megahertz", "set frequency to fourteen megahertz" | Held VFO tunes to that frequency. Whole MHz, one decimal, or three decimals; "megahertz" is optional |
| Change band | "forty metres", "go to twenty metres", "switch to eighty metres"; or the digit form "two zero metres", "eight zero metres" | Held VFO jumps to that band's default (usually FT8) frequency. The lead-in word ("go to" / "switch to") is optional. Bands: 160, 80, 60, 40, 30, 20, 17, 15, 12, 10, 6 and 4 metres, plus "two metres" and "seventy centimetres" on a radio that has them. "top band" also works for 160 m |
| Step up / down | "tune up" / "step up" / "nudge up"; "tune down" / "step down" / "nudge down" | Held VFO moves by that VFO's configured step size (see below; default 10 kHz) |
| Set step size | "set step to ten kilohertz", "step size one kilohertz", or just "ten kilohertz" | Changes the held VFO's step size: 1 Hz, 10 Hz, 100 Hz, 1 kHz, 10 kHz, or 100 kHz — the wheel also offers 1 MHz and 10 MHz, which have no voice phrase. The lead-in word is optional here too. Same value as the dropdown next to that VFO's mic button — either one updates the other, and it is the same step the spectrum mouse wheel uses ([Spectrum Display](../reference/spectrum.md#spectrum-display)) |
| Band up / down | "band up" / "band down" | Held VFO jumps to the next/previous ham band |
| Set mode | "mode U S B", "set mode L S B", "mode ritty", "mode data lower" (every mode in the mode list: C W, C W lower, F M narrow, A M, data upper, data F M and so on — spell mode letters out one at a time) | Held VFO switches to that mode |
| Swap VFOs | "swap V F O", "swap A and B" | VFO A and B contents swap (radio-wide, not VFO-specific) |
| Set attenuator | "set attenuator off", "attenuator six d b" (also twelve, eighteen dB) | Held VFO's attenuator changes |
| Set preamp | "set preamp off" / "i p o", "preamp one" (also two) | Held VFO's preamp changes |
| Set AGC | "set a g c fast" (also mid, slow, auto, off) | Held VFO's AGC speed changes |
| Set AF gain | "set a f gain fifty" (0–100 in the steps listed in the phrase editor, or "mute"/"maximum") | Held VFO's volume changes |
| IF filter width | "filter wider" / "filter narrower" | Held VFO's IF (roofing) filter bandwidth nudges one step |
| Transmit | "start transmitting" / "transmit on"; "stop transmitting" / "go to receive" | Radio keys up once you say "confirm" (see below) / drops back to receive straight away |
| Split | "split on" / "enable split"; "split off" / "simplex" | Split operation toggles |
| Antenna tuner | "tuner on" / "tuner off"; "tune antenna" | "tuner on"/"off" engages/bypasses the ATU; "tune antenna" starts the auto-tune cycle, and needs a clear match (see below). There's deliberately no bare "tune" — that would collide with the "tune up" / "tune down" step commands above |
| Status read-back | "what frequency", "what mode", "what band" | YWC speaks the held VFO's current value out loud — no CAT command is sent to the radio |
| Help | "help", "what can I say" | YWC speaks a short list of the available command categories |
| Macros | "noise reduction on/off", "noise blanker on/off", "copy a to b" / "copy b to a", "fine step up/down", "roofing three/six/twelve kilohertz" | Runs the matching one-shot CAT command. See the Macros group in the phrase editor for the full list and their exact CAT strings |

A few notes on phrasing:

- **Spell out mode letters.** Say "U S B" (three letters), not "USB" as a word — the speech engine handles letter-by-letter spelling much more reliably for short acronyms.
- **Fractional frequencies are spoken digit-by-digit** after "point". "Fourteen point zero seven four" parses as 14.074, not "fourteen point seventy-four". Say "zero", not "oh": "oh" was taken out in v2.5.7-pre2 because the speech engine confused it with "two".
- **"megahertz" is optional.** Both "set frequency to fourteen point zero seven four megahertz" and "tune to fourteen point zero seven four" work — say it or skip it.
- **MHz only — no kHz.** The grammar recognises frequencies in whole-or-decimal **megahertz** on HF, 6 m and 4 m, plus 144 to 148 MHz (2 m) and 430 to 450 MHz (70 cm) on radios that have them (*new in v2.5.7-pre2*). **Only whole MHz in or at the edge of an amateur band can be said**: 1, 2, 3, 4, 5, 7, 10, 14, 18, 21, 24, 28, 29, 50 to 54 and 70, plus 144 to 148 and 430 to 450 (*new in v2.5.7-pre2*). The speech engine mixes up "-teen" and "-ty" words (fifteen and fifty, thirteen and thirty), so the in-between MHz are left out: "tune to fifteen point two" isn't a command, and "fourteen" can't turn into "forty". For a frequency outside the ham bands, use the keyboard or the mouse. Whole megahertz can also be said digit by digit: "tune to one four point zero seven four" works as well as "tune to fourteen point zero seven four", and 2 m and 70 cm can be "one four four", "one forty four" or "one hundred and forty four". A voice pack saved by an older version gets the new words when YWC loads it; your own words are kept. It does **not** recognise kilohertz input. If you say something the grammar can't parse — e.g. "tune to thirty kilohertz" — the engine will fuzzy-match to the nearest valid phrase (perhaps "tune to three point eight") and act on that instead. **Listen to the spoken confirmation** that follows every command: it tells you exactly what got recognised, which is the safety net against misrecognition. For sub-MHz tuning (LF, MF, the 30 kHz lower limit on the FTdx101), use the mouse or the keyboard-driven frequency display instead — see [Frequency tuning by keyboard or buttons](screen-readers.md#frequency-tuning-by-keyboard-or-buttons).
- **Bands supported:** 160, 80, 60, 40, 30, 20, 17, 15, 12, 10, 6 and 4 metres, plus 2 m and 70 cm on a radio that tunes them (the FT-991A). On a radio without them, "two metres" does nothing. The default frequency picked for each band is roughly the FT8 / digital hangout — adjust with a follow-up "set frequency to …" or "tune up" / "tune down".
- **Band and step phrases work with or without the lead-in word.** "forty metres" is the same as "go to forty metres", and "ten kilohertz" is the same as "set step to ten kilohertz". Say whichever feels natural.
- **Digit-form band names for tricky mics/accents.** "twenty metres" and "eighty metres" share the same rhythm, so on a quiet microphone or with a strong accent the speech engine can confuse them. Every band therefore also accepts a **digit form** where the leading word is unmistakable — "two zero metres", "eight zero metres", "four zero metres", and so on. "two" and "eight" sound nothing alike, so these are recognised reliably when the natural form isn't. "top band" is also accepted for 160 m.
- **Scots variants** are accepted: "go tae forty metres" works the same as "go to forty metres".

**After every command, YWC speaks a short confirmation** through the PC's default audio output:

- *"Move to fourteen point zero seven four megahertz, successful"* — for SetFrequency.
- *"Move to 20 metres, successful"* — for SetBand.
- *"Mode U S B, successful"* — for SetMode.
- *"Swap V F O, successful"* — for SwapVFO.
- *"Tune up, successful"* / *"Tune down, successful"* — for nudge.
- *"Antenna tuning"* — for "tune antenna". This one is a plain acknowledgement rather than a "successful"/"unsuccessful" verdict, because the radio doesn't report whether the tune cycle found a match.
- If the command was rejected (e.g. frequency out of range), the suffix is *"unsuccessful"* instead.

This is a primary accessibility feature: a partially-sighted operator can drive the radio without watching the screen and hear exactly what happened to each command. The confirmation also doubles as the safety net for misrecognition — if you said "tune to fourteen" but heard *"Move to eighteen megahertz, successful"*, the spoken readback tells you the engine misheard and you can issue the command again. Confirmations don't name the VFO — you already know which one from which mic button you were holding. Disable in **Settings → Voice Control → Speak confirmation after each voice command** if you find it chatty.

## Enabling voice control

1. Open **Settings** in the YWC top navbar.
2. Scroll to the **Voice Control** section.
3. Tick **Enable voice control**, then click **Save Settings**. Every long section on the Settings page now has its own **Save Settings** button, so you can save in place without scrolling to the bottom — the one in the Voice Control section sits just above the Voice Phrases editor.
4. **Restart YWC.** The speech engine is loaded once at startup; the toggle takes effect on the next launch.
5. Confirm the **Windows speech recognition pack for your active language** is installed. Open Windows → Settings → Time &amp; Language → Speech and check the installed-languages list. The active language defaults to English (United Kingdom) — if it isn't listed, install it from there (most UK Windows installs already have it). The **Active language** dropdown in the Voice Control section lets you switch to any other installed language pack (see [More languages](#more-languages)).
6. **Teach Windows your voice. This is required, and takes about 15 minutes.** Windows' speech engine doesn't know your voice until you train it: the training wizard has you read sentences aloud and learns how you speak. Voice Control uses that engine, so without training it mishears words (fifteen as thirteen, for example) or isn't sure enough to act on them. Allow about 15 minutes to do it in one go. Use the microphone you'll use for Voice Control, in the room you'll use it in.

    - **Windows 11**: the wizard is still there, but Settings no longer links to it. Press **Win + R**, paste this line and press Enter:

     `C:\Windows\System32\Speech\SpeechUX\SpeechUXWiz.exe UserTraining`

     Or press **Win + R**, type `control /name Microsoft.SpeechRecognition` and press Enter, then click **Train your computer to better understand you**. If it asks you to set up the microphone first, do that.
    - **Windows 10, 8.1 and 7**: **Control Panel → Ease of Access → Speech Recognition → Train your computer to better understand you**.

   You can run it more than once; each run adds to what it has learned. A new microphone or a different room may need another run. When it's done, test your words on the **Voice Setup** page ([Voice Setup: test your words](#voice-setup-test-your-words)).

   **Mac and Linux**: Voice Control runs on the Windows host only, so there's nothing to train on a Mac. On a Mac or Linux host, Voice Control isn't available; it needs YWC running on a Windows PC.

**Choosing the microphone and speaker.** The Voice Control section also lets you pick which **microphone** the recogniser listens to and which **speaker** the spoken confirmations play through, each with a **Test** button. Leave them on the Windows defaults to follow your system settings — but if your default output is tied up by another program (WSJT-X, rig audio) you may never hear the confirmations, so it's worth picking your own speakers here. Picking a device in YWC does **not** change your Windows defaults.

Both lists are read once when the Settings page opens, so a microphone or headset plugged in *after* that won't be in them. Each list has a **Refresh** button beside it that re-scans without reloading the page — plug the device in, press Refresh, and it appears.

After restart, you should see a **mic button on the Index page beside each VFO panel** — VFO A's next to VFO A's band/mode controls, and (on dual-receiver radios) VFO B's next to VFO B's. If you don't see them, jump to [Troubleshooting](#troubleshooting).

The mic buttons are on every main view:

- **Classic** (the Index page): beside each VFO panel, as above.
- **Experimental UI**: inside the **VFO A** and **VFO B** panels.
- **Radio**: press the **VOICE** key under WINDOWS. The VOICE window has a mic for MAIN and, on dual-receiver radios, one for SUB, each with its step size, plus a **VOICE SETUP** link. The key only appears when voice control is on.

They all work the same way, and right-clicking any of them shows the command list.

## Using the mic buttons

Each mic button is a **press-and-hold** control — it doesn't latch. The two VFOs' buttons are independent, but only one can be listening at a time (there's a single speech engine underneath); holding one button while the other is already listening simply has no effect until you release the first.

1. **Press and hold** a VFO's mic button. The button has three clear states so you can always tell what it's doing: **amber** when it's armed (pointer over it, not yet listening), a **pulsing red, pressed-in** look while it's listening, and **green** for a moment when a command was recognised. The pressed-in shape change (not just the colour) is there to help if colour alone is hard to make out.
2. **Speak the command clearly** at a normal volume.
3. **Release** the button. The engine processes what it heard.
4. If the phrase matched the grammar, that VFO responds within a fraction of a second. The button returns to its idle colour.
5. Bold text under the button shows the **last phrase recognised** and which command it matched — useful for spotting misrecognitions ("set frequency to forty metres" instead of "go to forty metres", say).

If you change your mind mid-phrase, just release the button without speaking. Nothing is sent to the radio unless a full grammar match is found.

**Right-click a mic button** (on desktop) to pop up the full list of commands you can say, grouped by category. The list is generated live from your current phrase set, so it always matches what your installation actually responds to — including any phrases you've customised — and it's a quick on-screen reference without leaving the main page. The **Voice Setup** link at the top of the list opens the page where you test each word with your own voice ([Voice Setup: test your words](#voice-setup-test-your-words)). Close it with the red **✕** or the **Esc** key.

**Low-confidence matches are rejected.** If you say something the engine isn't sure about — a phrase outside the grammar, background noise during PTT, an ambient TV in the room — the recognition is dropped rather than fitted to the closest rule. This stops random audio from accidentally firing a "set mode" or "go to band" command that would change the radio's state without you intending it. The "Last heard" hint under the mic button shows what the engine almost picked up; the Diagnostics block on the Settings page logs it as "Low-confidence match".

**Commands that transmit have to be confirmed.** The recogniser always picks its closest phrase, so ordinary speech can be taken for a command: in testing, the word "transmission" matched "transmit on" with a high score. So "transmit on" and the other transmit phrases, "tune antenna", and any custom macro that keys the radio never act straight away. You hear *"Are you sure?"* and the voice status shows that it's waiting. Say **"confirm"** within 6 seconds and the command runs. You can keep holding the button or let go and press it again. If you say any other command, or say nothing, the radio stays on receive and the transmit command is dropped. The question doesn't contain the word "confirm", so that the app can't hear itself through your speakers and answer its own question.

The transmit command and "confirm" must each score 0.85 or better, where other commands need 0.5. Below that the radio stays on receive, and if spoken confirmations are on you hear *"Not transmitting, not heard clearly"*. A distant or low-quality microphone may rarely reach 0.85: if so, those commands will need repeating, or use the button on screen. Commands that stop transmitting aren't affected: "stop transmitting" needs only the normal score and no "confirm".

The Settings page → Voice Control section has a **Diagnostics** block that shows the current state of the engine, the last phrase heard, the last intent matched, and any error message. Open it in another browser tab if you want a live view of what voice control is doing.

## Troubleshooting

**No mic buttons on the Index page.**

- Did you tick "Enable voice control" in Settings *and* restart YWC? The toggle only takes effect on next launch.
- Only one mic button (VFO A's)? That's expected on single-receiver radios (FTdx10, FT-710, FTDX3000, FT-991A) — there's no independent VFO B to target.
- Open the Settings page → Voice Control → Diagnostics. If the **State** is anything other than `Idle`, there's an engine error — read the **Last error** line.
- If Diagnostics shows the active language's Windows speech pack isn't installed, install it (Windows → Settings → Time &amp; Language → Speech → Add a language) — see [Enabling voice control](#enabling-voice-control).

**Mic button is there but commands don't do anything.**

- Open the **Diagnostics page** (`http://localhost:8080/Diagnostics`), click the **Voice Control Log** button at the top, then click **Refresh**. This shows the recent voice events (start / stop / heard / rejected / dispatched) from today's log without you having to find or parse the raw log file. Click **Copy to clipboard** to grab them for a bug report.
- You should see `SAPI recogniser ready` shortly after YWC startup and a `Rejected (best alt: '…')` line for each unmatched press. The "best alt" is the engine's best guess at what you said — if it's wildly wrong, the mic itself may have a problem (try Windows Sound settings → Input → speak and see if the level meter responds).
- If the log shows `Rejected (best alt: '<your phrase>')` and your phrase looks correct, the grammar wording isn't matching what you said. Try one of the alternative phrasings listed in [What you can say](#what-you-can-say), or open a [GitHub discussion](https://github.com/mm5agm/Yaesu_Web_Control/discussions) and propose a new phrasing.
- The raw log file lives at `%APPDATA%\MM5AGM\Yaesu Web Control\logs\ywc-YYYYMMDD.log` if you ever need the unfiltered version (e.g. CAT command traffic, SDR worker status, etc.), but the Diagnostics page is the right tool for voice-specific issues.

**A lot of commands are misheard, or the "best alt" is close but wrong.**

- A **very quiet microphone** is the usual cause — the engine gets too little signal to be confident, so correct recognitions get dropped and marginal ones get mis-fitted. YWC now amplifies a weak mic automatically, but if recognition is still poor, move closer to the mic, or raise the input level in Windows → Sound settings → Input (and check any hardware `-10 dB / 0 dB` pad switch on the mic itself is set to `0 dB`).
- For the specific case of **"twenty metres" being heard as "eighty metres"** (or vice versa), use the digit forms **"two zero metres"** / **"eight zero metres"** instead — see [What you can say](#what-you-can-say). They can't be confused the way the natural words can.

**"Tune up" doesn't seem to do much.**

- Check you're watching the VFO panel whose mic button you actually pressed — each VFO steps independently, so "tune up" spoken into VFO B's button moves VFO B, not VFO A.
- Each VFO's step size is shown (and changeable) in the dropdown next to that VFO's mic button, default **10 kHz**. If it's set small (e.g. 1 Hz or 10 Hz) the movement can be easy to miss. Change it with the dropdown or by voice: "set step to ten kilohertz". This is the same per-VFO step the spectrum mouse wheel uses ([Spectrum Display](../reference/spectrum.md#spectrum-display)), so setting it here changes the wheel too.
- If you need bigger jumps use "set frequency to …" or "go to … metres" instead.

**Speech engine works for a while then stops responding.**

- Restart YWC. The engine is held alive across recognitions, and on rare Windows audio-stack hiccups it can lose its mic handle. Restart is the cleanest fix; if you see this often, report it on GitHub with the log.

## Privacy

- All speech recognition happens **locally on your PC** through the Windows SAPI 5 engine. No audio is uploaded to Anthropic, Microsoft, Amazon, or anyone else.
- Recognised phrases are written to YWC's log file (`ywc-YYYYMMDD.log`) so that misrecognitions can be diagnosed. If that's a concern, set the log retention / rotation in Settings, or simply disable voice control when not in use.
- Nothing leaves the PC except the standard CAT commands going to the radio over the serial port.

## Adding your own commands

The voice command grammar is **data, not code** — it lives at `%APPDATA%\MM5AGM\Yaesu Web Control\Grammars\<culture>\Commands.<culture>.json` and is edited live from **Settings → Voice Control → Voice Phrases**:

- **Voice Phrases editor.** Every command family from the [What you can say](#what-you-can-say) table is listed with its trigger phrases in an editable grid — add, remove, or reword phrases, one or more per row, comma-separated. **Save phrases** writes immediately and takes effect with no restart; **Validate** checks for empty/duplicate entries before you save. A phrase you say on its own (a trigger, a simple command or a custom command) must belong to one command only. A value word said after a trigger, such as **off** in "attenuator off", "preamp off" and "A G C off", can be used by several commands, so the editor doesn't flag it *(fixed in v2.5.6: earlier versions warned about "off" in the built-in set)*; **Reset to defaults** restores the built-in English (UK) set.
- **Test this pack.** A dry-run tester — speak a command and see what's recognised without sending anything to the radio, useful for checking a reworded phrase actually matches before trusting it live. A command that transmits shows **Say confirm** in the Trace and goes no further until you say "confirm", dry run or not.
- **Version history.** Every save (and every pack import) snapshots the previous version — up to the last 5 — so a bad edit or import can be undone from **Show version history**.
- **Export / import as a language pack.** **Export language pack** bundles the current phrases, a generated `.srgs` reference copy, and author/description metadata into `YWC-VoicePack-<culture>-vN.zip` — share it on the [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) group. **Preview import** lets you inspect another pack's contents before installing it.
- **Open user grammars folder** jumps straight to the `Grammars\` folder in Explorer if you'd rather hand-edit the JSON or inspect the generated `.srgs` file (a human-readable reference copy, not what the engine actually loads).
- **Advanced mode** (off by default) allows a Custom Command's CAT string to be anything, not just a recombination of prefixes the built-in Core Commands already send. Only enable it if you trust the source of any pack you import.

If there's a particular command or phrasing you'd like added to the *built-in* defaults (as opposed to your own local edit), please file it as a GitHub issue or discussion.

## More languages

Only **English (UK)** ships as the built-in default, but the language pack system itself is already multi-language. As of v2.4.1 an **English (US)** pack is also available — same commands and phrases as the UK default, with US spelling ("meters" instead of "metres"). Get it from `/voice-packs/YWC-VoicePack-en-US-v2.zip` on your running YWC instance and install it via **Preview import** below.

1. **The Windows speech pack for the target language must be installed** on the operator's PC (Windows → Settings → Time &amp; Language → Speech → Add a language). Microsoft ships full recognition packs for US English, French, German, Spanish, Italian, Japanese, Mandarin Chinese, Brazilian Portuguese and Australian English (the list shifts between Windows releases). Some languages only ship voice synthesis, not recognition — those can't be used for voice control regardless of what YWC does.
2. **A phrase pack for that culture.** The **Active language** dropdown in Settings → Voice Control lists every culture with an installed pack (a ✓ or ⚠ shows whether Windows also has a matching recogniser). Installing a new one means either importing a `YWC-VoicePack-<culture>-vN.zip` someone else has authored and shared (**Preview import** → **Install**), or hand-authoring `Commands.<culture>.json` and dropping it into `Grammars\<culture>\` via **Open user grammars folder** — the semantic keys (intent names, parameter vocab) stay identical to the English defaults, only the phrases change.
3. **Switching locale takes effect immediately** — no restart needed, unlike the initial enable toggle.

The **Voice Phrases editor** itself currently only edits the **en-GB** pack in place; editing an *installed non-English pack* through the same in-app grid isn't wired up yet — for now, translate by hand-editing that culture's JSON file directly, or ask a fluent speaker to export their pack after editing it locally. If you'd like a particular language prioritised for a built-in default, or want the editor to support editing other locales directly, please open a GitHub discussion or issue and mention it.

## Voice Setup: test your words

(*new in v2.5.7-pre2*)

**Voice Setup** shows every voice word as a big tile, so you can test each one with your own voice, your own mic and your own room. Open it from **Settings → Voice Control → Open Voice Setup**, from the link at the top of the voice command list (right-click a mic button), or go to `/voice-setup`. Voice control must be turned on, and the Windows speech pack for the active language installed ([Enabling voice control](#enabling-voice-control)). **Teach Windows your voice first** ([Enabling voice control](#enabling-voice-control), step 6): untrained, most number words fail.

**Nothing is sent to the radio from this page.** It only listens and shows what it heard, so it's safe to test any word.

**Testing a word**

1. Click (or tab to and press Space on) a tile. A big **Say "fourteen"** appears, with a beep.
2. Say the word. You get three tries in a row, each up to 8 seconds. After each one the screen shows **✓ Heard**, **✗ Not heard**, **~ Nearly**, or the word it heard instead.
3. The tile then shows the result:
    - **Green ✓ Works**: all three tries were heard, and none was heard as a different word.
    - **Red ✗ Not heard**: at least one try was missed, or heard as another word. If it heard another word, the tile shows it ("heard: forty").
    - **Orange ~ Nearly**: the speech engine's best guess was the right word, but it wasn't sure enough to act on it (the tile shows how sure, for example "nearly (35%)"). Live voice control would ignore a try like that. Say the word a little more clearly or closer to the mic, or train Windows to your voice (below).
    - **Orange, Not tested**: not tried yet with this mic and language.

   The three dots on a tile are the last three tries: green for heard, orange for nearly, red for missed.

Each try is heard against all the words in the group, not just the one on the tile. That's how a near miss shows up: if you say "fourteen" and it hears "forty", you know those two sound too alike for this mic.

**The groups**

- **Numbers**: the words every frequency is made of: the whole MHz you can say (only those in the ham bands your radio tunes, see [What you can say](#what-you-can-say): no 144 or 430 MHz words on a radio that stops at 4 m), the digit words after the point ("zero" to "nine"), the decimal word ("point"), "megahertz" and the start words ("tune to"). "Twenty one" has no tile of its own: once "twenty" and "one" work, it does too.
- **Whole frequencies**: a few full frequencies said in one go, such as "tune to fourteen point zero seven four megahertz". Words that work alone can still fail in a run. If one fails, check the red Numbers tiles first. 2 m and 70 cm examples appear only on radios that tune those bands.
- **Modes**: one tile per mode word, in the same order as the mode list on the main page. Each tile is headed with the mode as the list names it (**DATA-U**, **RTTY-L**, **D-FM-N**), with the word to say underneath, such as "data upper" or "ritty". A mode with two words has two tiles. PSK appears on most radios; the FT-991A has C4FM instead.
- **Bands**: the words for each band, and the start word. Bands your radio can't tune are left out: "two metres" and "seventy centimetres" show only on a radio with 2 m and 70 cm, such as the FT-991A.

The tiles come from the active voice pack, so if you change a phrase in the **Voice Phrases** editor, or switch language, the tiles change too.

**The bar under the tiles**

- **Back** and **Next** move between pages. **Page 2 of 4** says where you are.
- **Test this page** tests every tile on the page that isn't green, one after another, so a switch user doesn't need to pick each tile. When the whole page is green it tests them all again. **Stop testing** (or **Stop** on the big panel, or Esc) stops after the current try; a word stopped part-way isn't saved.
- **Grid size** sets the number of columns and rows, each 1 to 6. 3 × 3 suits a tablet across the room; 5 × 5 suits a big monitor. The word text grows and shrinks with the tiles, and the page tells you if it's getting too small to read. The size is saved with your settings.
- **Hear tries** plays back what the speech engine heard on a tile's last try. Tap **Back to testing** when done.
- **Not for me** is for words you'll never say. Tap it, then tap each tile you won't use, such as "one seven metres" if you always say "seventeen metres". The tile goes, and the word leaves your voice words, so the speech engine stops listening for it and can't mishear something else as it. Tap **Back to testing** when done. See **Words you won't say** below.
- **Undo** brings back the last tile you hid, and its words.
- **Show hidden (3)** brings back every hidden tile and its words (tap twice to confirm).
- **Clear results** wipes the results for this language and mic (tap twice to confirm). Your voice words are not changed.

**Words you won't say**

You only need to test the words you'll use. **Not for me** takes a word out of your voice words only where something else still says the same thing, so every mode, band and frequency can always be said:

- **Modes and Bands**: the word leaves your voice words, unless it's the only word for that mode or band, or the only start word. Then the tile is only hidden, and a message says why.
- **Numbers**: the digit words, "point" and "megahertz" are in every frequency, so those tiles are only hidden. Other number words leave the frequency names that use them, where the number keeps another name: hiding "hundred" takes out "one hundred and forty four" but keeps "one forty four".
- **Whole frequencies**: only hidden.

Hidden tiles are kept per language, in `%APPDATA%\MM5AGM\Yaesu Web Control\Voice\setup-hidden.json`. To bring a word back by hand, add it again in the **Voice Phrases** editor.

Results are kept per language and per microphone, in `%APPDATA%\MM5AGM\Yaesu Web Control\Voice\setup-progress.json`, so a new mic starts a fresh set. No recordings are kept.

**If a word keeps failing**, try it a little louder or closer to the mic, or try a quieter room. You can add other words for it in the **Voice Phrases** editor (for example "niner" for nine) and test those. A later version will suggest other words on the page itself.

**If words still come up ~ Nearly or Not heard**, run the Windows voice training again ([Enabling voice control](#enabling-voice-control), step 6). Each run adds to what it has learned. Then test the failed words again here.
