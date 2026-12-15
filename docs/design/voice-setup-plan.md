# Voice Setup page: plan for YWC and IWC

**Status:** plan, 2026-11-27. Nothing built yet. The page layout and number words are updated by [voice-setup-tiles.md](voice-setup-tiles.md) (2026-12-01): a grid of word tiles, sized by the user.

**What it is:** a page that teaches the user, and the voice recogniser, which words work for them. It shows one command at a time. The user says it three times, and the page shows whether each try was heard. If a command keeps failing, the page offers other words for it, tests those, and keeps the ones that work. Progress is saved, so the user can stop and carry on another day.

**Who it's for:** anyone who uses voice control. It started with a tester who can't use the mouse or keyboard and works the radio from another room. It is just as useful for an able-bodied user whose accent or microphone doesn't suit the default words.

---

## 1. What we already have

Almost everything the page needs is already in both programs. The voice files are near-identical copies (see [shared-voice-core-plan.md](shared-voice-core-plan.md)).

| Need | Already there |
|---|---|
| Listen for one phrase and say how sure it was | `VoiceControlService.TryPhraseAsync(phrases, timeout)`. It swaps in a one-off grammar, listens once, gives back the text heard and the confidence, then puts the live grammar back. It is behind `POST /api/voice/try-phrase`, used by the Try it button in the phrase editor. |
| Pass/fail | `MinConfidence = 0.5`, the same as live listening. Transmit commands need `VoiceTransmitGate.MinConfidence`. |
| The list of commands and their words | `VoicePhrasesConfig`: `SimpleCommands`, the decomposed commands (`SetMode`, `SetBand`, `SetAgc` and so on), `SetFrequency` and `Macros`. Loaded by `VoicePhraseStore` per language. |
| Saving new words safely | `POST /api/voice/phrases` saves the pack. `VoicePhraseStore` snapshots the old pack first (the last 5 are kept), so Restore in Settings undoes any change. `VoicePhraseValidator` checks for clashes. |
| Choosing the mic and speaker | `VoiceInputDeviceName`, `VoiceOutputDeviceName`, `GET /api/voice/microphones`, `MicrophoneCapture`. |
| Spoken replies | `VoiceTtsService`. |
| Feeding SAPI from any audio stream | `SetInputToAudioStream(stream, MicFormat())` with 48 kHz, 16-bit mono. It's used for a chosen mic now and works for any stream. |
| Browser mic to the PC | Remote Audio: `core/js/audio/audio-capture.js` (getUserMedia) sends Opus or PCM16 frames over the audio WebSocket to `RadioAudioBridgeService`. HTTPS on port 8443. |
| Big, switch-friendly layout | The FT8 Tiles page. |

So the new work is mostly the page, a small progress store, a list of other words to suggest, and a little glue.

---

## 2. The page

Both programs get a **Voice Setup** page, opened from Settings → Voice and from the Voice menu. It has large tiles in the FT8 Tiles style. Every action is a big button that works with Tab, Space and Enter, so switch access and Grid 3 can drive it.

### Step 1: Check

- The Windows speech language for the active pack is installed. If not, link to Windows Settings → Time & language → Speech.
- Pick the microphone, using the same list as Settings → Voice. Phase 3 adds "This browser's microphone".
- A live level bar. "Say anything." Too quiet or clipping gets a plain note ("Move closer", "Turn the mic gain down in Windows").
- Optional: say a test sentence through the voice speaker so the user knows replies will be heard.

### Step 2: Commands, one at a time

- The commands are in groups, with the most used first:
  1. Start and stop: "start listening", "stop listening", "help".
  2. Bands.
  3. Modes.
  4. Frequency: a few sample frequencies, not every number.
  5. Tuning steps, AGC, ATT, preamp, AF gain.
  6. Transmit commands, the user's macros, everything else.
- For each command the tile shows the words in large type, then **Say it**. The page calls `TryPhraseAsync` with only that command's phrases and shows:
  - a tick or a cross;
  - what was heard;
  - how sure it was, as a bar rather than a number.
- Three tries. **Pass** means at least 2 of the 3 tries were above the threshold and none heard the wrong command. Transmit commands are measured against the higher transmit threshold.
- Buttons: **Again**, **Next**, **Skip**, **This one doesn't work for me**.
- **Nothing is sent to the radio on this page.** `TryPhraseAsync` only recognises, it never dispatches. So transmit commands can be practised safely. The page says so.

### Step 3: When a command fails

- The page offers other words for the same command. They come from:
  1. other words the pack already has for it (each is tested on its own, because the user may only have tried the first);
  2. a built-in list of suggestions per command, for example *band twenty* / *twenty metres* / *two zero metres* / *go to twenty*;
  3. **Type your own**: a box for a word or phrase. A helper can type it for the user.
- Each suggestion gets the same 3-try test. When one passes, **Use these words** adds it to the command in the active pack.
- Before adding, `VoicePhraseValidator` and a clash check against every other command's phrases are run. A phrase that sounds like another command is refused, with the reason. For example, *"forty"* and *"four tea"* could fire the wrong band.
- The original words are kept unless the user ticks **Stop listening for the old words**.
- Each change goes through the normal save, so the pack history snapshot is taken and Settings → Voice → Restore undoes it.

### Step 4: Summary

- A table showing each command and its result: works, works with new words, skipped, or doesn't work yet.
- **Test them all again**, and **Carry on later**.
- A note listing the commands that still fail, with a hint to try a better mic or a quieter room.

### Saving progress

- `%APPDATA%\MM5AGM\<program>\Voice\setup-progress.json`. It's kept per language and per microphone, because a new mic deserves a new run.
- It holds, for each command, the last result, the confidence of each try, any words adopted, and the date. It does not hold recordings.
- The page opens where the user left off. **Start again** clears progress but keeps the words already adopted.
- It's included in Backup & Restore.

---

## 3. Built so the input can change later

The page never cares where the audio comes from. It asks the voice service to listen, and the service listens on whatever input is set. That way, the route the tester ends up using is a small change, not a rebuild.

Possible routes, depending on the tester's answer:

| How they talk to it | What changes |
|---|---|
| A mic or headset on the shack PC (in the same room, or on a long cable or wireless headset) | Nothing. Pick it in Step 1. |
| The tablet's own mic, or a headset on the tablet, in the other room | **Browser mic as voice input** (Phase 3, below). |
| Dragon, Windows Voice Access or another dictation program typing text | **Text commands** (Phase 4, below). |
| A switch or Grid 3 only, no speech | Nothing here. That's the FT8 Tiles page. |

**Phase 3: browser mic as voice input.** Add a `BrowserMicStream` (a `Stream` filled from WebSocket frames, the same shape as `MicrophoneStream`). Remote Audio already decodes the browser's TX frames in `RadioAudioBridgeService.HandleTxAudio`. A second consumer gets the decoded PCM, and the voice service calls `SetInputToAudioStream(browserMicStream, MicFormat())`. The mic list gains **This browser's microphone (needs HTTPS)**. The voice audio must not key the radio. Only the voice consumer receives it while Remote Audio TX is off. The page needs HTTPS (port 8443 already exists), because browsers only give pages mic access over HTTPS or localhost.

**Phase 4: text commands.** `SpeechRecognitionEngine.EmulateRecognize(text)` runs text through the live grammar exactly as if it had been spoken, so every existing command and its safety checks still apply. Add `POST /api/voice/text` and a text box (or a hidden focused box that dictation can type into). Transmit commands still need the same confirm step.

---

## 4. Server changes (both programs)

New endpoints in `VoiceController`. The YWC and IWC copies are the same apart from namespace and folder:

- `GET /api/voice/setup/commands`: the ordered groups. For each command: id, the words shown, every phrase, whether it's transmit, and its threshold. Built from the active `VoicePhrasesConfig`. Decomposed commands are expanded into a few practical examples.
- `POST /api/voice/setup/try` `{commandId, phrases[]}`: wraps `TryPhraseAsync` (8 s timeout). Returns heard text, confidence, pass, and **wrongCommand** if the text heard belongs to another command (tested with a grammar that includes the neighbours, so a near miss shows up).
- `GET /api/voice/setup/suggestions/{commandId}`: the built-in alternatives, filtered to those not already in the pack and not clashing.
- `POST /api/voice/setup/adopt` `{commandId, phrase, removeOld}`: validates, checks for clashes, saves the pack (with its snapshot), and reloads the grammar.
- `GET` and `POST /api/voice/setup/progress`.

New classes:

- `VoiceSetupCatalog`: builds the command list and groups from `VoicePhrasesConfig`.
- `VoiceSetupSuggestions`: the built-in alternative words per command, for en-GB first. Other languages fall back to Type your own.
- `VoiceSetupProgressStore`: reads and writes the progress JSON.
- `VoicePhraseClash`: is this phrase too close to another command? The first version uses exact and word-overlap checks. Later it could also use SAPI: run the new phrase through `EmulateRecognize` against the full grammar and see what fires.

No change to `IntentDispatcher`, so there's no radio-specific work. That's why the feature can go into both programs at once.

## 5. Shared page code

- The page script goes in **core**: `core/js/voice-setup/voice-setup-page.js` (the wizard steps), plus `voice-setup-state.js` (pure state: tries, pass rule, next command), which can be tested in Node.
- Each program has a thin Razor page, `Pages/VoiceSetup.cshtml`, with its own nav and branding, that loads the core script.
- This is a small first step towards [shared-voice-core-plan.md](shared-voice-core-plan.md) without moving the C# yet.

## 6. Safety

- The setup page never sends anything to the radio. `TryPhraseAsync` doesn't dispatch. Tests check that no CAT or CI-V command is written while the page runs.
- The transmit confidence threshold is never lowered by setup. A transmit command only passes setup if it clears the transmit threshold.
- Voice Advanced mode stays off and isn't saved, as decided on 2026-11-04. Setup can't add Custom Command CAT strings. It only adds words to existing commands.
- In Phase 3, browser mic audio for voice never goes to the radio's TX audio unless the user has started Remote Audio TX themselves.

## 7. Tests

- C#: catalog building, the pass rule, clash checks, adopting a phrase (pack saved, snapshot taken, grammar reloaded), and the progress store (round trip, per mic and per language, Start again keeps adopted words).
- JS (`Tests/js/*.test.mjs`): the wizard state machine. Pass and fail after 3 tries, skip, resume from saved progress, failing then picking an alternative.
- Bench: Colin runs through it on his own mic in YWC (FTdx101MP) and IWC (IC-7300MK2). No transmitting.

## 8. Order of work

1. **Phase 1, YWC:** catalog, try, progress, the page (Steps 1, 2 and 4) and tests. Pre-release.
2. **Phase 2, YWC:** failing commands, suggestions, Type your own, adopt with the clash check. Pre-release, manual section, website block with a picture.
3. **Port to IWC:** the C# copy plus the same core script. Pre-release.
4. **Phase 3 or 4, once the tester says how they will talk to it:** browser mic input, or text commands, or nothing more if a shack PC mic works. Either one also helps any remote user.

Each phase is one PR to `develop` in each repo, with tests.

## 9. Open questions

- Which mic the tester will use, and in which room. This decides Phase 3 or 4.
- Should a pass need 2 of 3 or 3 of 3? Start with 2 of 3 and see how it goes on the bench.
- Windows' own speech training (Control Panel → Speech Recognition → Train your computer) may improve SAPI for one user. It's still present on some Windows 11 builds. If it's on Colin's PC, the page could link to it in Step 1 as an optional extra.
