# Voice QSO: SSB contacts by voice command

**Status:** investigated 2026-12-19. **Not going ahead.** Colin decided against it the same day; see "Decision" below. No code was written.

**Question:** could a severely disabled operator work an SSB QSO by voice? They would say "Call G4ABC", YWC would send a spoken call with the operator's callsign, and later overs and Stop would also be by voice. YWC would return to receive after each over.

## Decision (2026-12-19)

Not to be built, for two reasons:

- **Training.** Recognising phonetic callsigns reliably would take the operator a long time to train.
- **Speed.** QSOs are short. Read-back, then confirm, then the message plays: that is too slow for a real exchange.

**Preferred instead: message tiles.** Big tiles, each playing a recorded `.wav` through the PC Voice Keyer, for example:

- "Station details" (radio, aerial and so on);
- "Weather";
- "This is [own call] in [locator]".

The operator says the other station's callsign himself. Then he presses a tile for the fixed part. This reuses the PC Voice Keyer as it is: recording, levelling, the mode check, the MOD SOURCE route and restore, the unkey timer and Stop. It fits the SSB Tiles mock-up. As with all SSB Tiles work, no code until Colin says go.

To check before building tiles: if the operator speaks live through the radio's front mic, SSB MOD SOURCE must be MIC between messages. The keyer switches the source to the USB input only while a message plays, then puts back whatever it found. If the source is left at REAR/USB for Remote Audio, the front mic is off for SSB.

The rest of this note records the investigation, in case the idea returns.

---

## What already exists

| Need | Existing code | Notes |
|---|---|---|
| Key, play, unkey | `Services/VoiceKeyer/PcVoiceKeyerService.cs` | Sends TX1, then the audio, then TX0. It unkeys when the sound ends, on Stop, if the sound fails, at message length + 3 s, and when YWC closes. It refuses outside LSB/USB/AM/FM, refuses if already transmitting, and never plays to the Windows default device. |
| MOD SOURCE to USB while sending, put back after | `Services/VoiceKeyer/PcVoiceModRoute.cs` | The old values go to `mod-restore.json` first, so a crash doesn't lose them. The room mic stays off the air while a message plays. |
| Stricter gate for commands that transmit | `Services/Voice/VoiceTransmitGate.cs` | Needs 0.85 confidence. Stop commands are left out deliberately. |
| Say it, then "confirm" | `Services/Voice/VoiceTransmitConfirm.cs` | Holds a transmit command for 6 s until "confirm". |
| Speech synthesis | `Services/Voice/VoiceTtsService.cs` | Already renders speech to a wave stream before playing it. |
| Long-stop for stuck TX | `core/Services/TxSafety/TxWatchdog.cs` | Voice source: 10 minutes, or when the last browser closes. |
| Voice TX on/off | `Services/Voice/IntentDispatcher.cs` | `TxOn` / `TxOff` intents. |

## How it would have worked

1. The operator says "Call golf four alpha bravo charlie". A new phonetic-callsign rule in the grammar parses this to `G4ABC`.
2. A new `CallStation` intent is held by `VoiceTransmitConfirm`. YWC reads it back on the PC speakers only, never on air.
3. On "confirm", speech synthesis renders the call message to a temporary WAV, levelled like recorded messages.
4. The keyer plays the WAV through its normal path: the checks, the MOD route, TX1, the audio, TX0, then the settings restored.
5. "Stop" calls `PcVoiceKeyerService.StopAsync()`, with no confirm and no confidence gate.
6. Later overs ("send report", "send seventy three", "say again") would be fixed templates filled with the call held for the QSO.

**Ruled out:** free conversation through recognition and synthesis. System.Speech only knows a fixed list of phrases, and its free dictation is poor. Recognising the other station's call from received SSB audio was ruled out too.

## What was missing

1. A phonetic callsign grammar and parser.
2. A way to make synthesised speech into a message, plus a keyer entry point that plays a temporary file.
3. QSO state: the current call, the steps already sent, and the templates.
4. An own-callsign setting. None was found in `ApplicationSettings.cs` in a quick search.
5. One-press listening, for operators who can't hold a button.
6. Use of the browser's microphone for operators away from the shack PC (Voice Setup plan, Phase 3).
7. The keyer arming `TxWatchdog`. It has its own unkey timer, but no "last browser closed" rule.
8. A shorter time limit for voice-keyed TX.

## Safeguards that would have applied

- Every over needs the operator's confirm.
- Received audio never triggers a transmission.
- Read-back goes to the PC speakers only.
- Four ways back to receive:
  - when the sound ends;
  - the keyer's unkey timer;
  - `TxWatchdog`;
  - Stop, by voice or tile.
- If the CAT link drops while keyed, the radio's own TX time-out timer is the last defence. Which radios have one is still to be checked.
- Whether synthesised speech meets the licence conditions is still to be checked.

## Where code would go

- **Core:**
  - the callsign parser and speller;
  - QSO templates;
  - the transmit gate and confirm, which are duplicated in YWC and IWC today (see `shared-voice-core-plan.md`);
  - an interface for rendering speech to a WAV.
- **Each app:**
  - keying (YWC CAT, IWC CI-V);
  - `IntentDispatcher` entries;
  - the Windows synthesis implementation.

## Testing without RF

- **Unit tests:**
  - parser and templates;
  - confirm timing with a fake clock;
  - the keyer with a fake CAT client and fake audio, as in `PcVoiceKeyerServiceTests.cs`: TX1 then TX0, TX0 on Stop, on sound failure and on the timer.
- **Simulated radio:** `YWC_USE_STUB_RADIO=1`.
- **Text input:** System.Speech `EmulateRecognize`, to feed phrases as text.
- **Rehearse mode:** play the message to the PC speakers.
- **Real radio:** Colin only, into a dummy load at lowest power.
