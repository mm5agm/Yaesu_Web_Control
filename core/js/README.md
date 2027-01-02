# Shared browser modules

Roughly half the duplicated code between IWC and YWC is browser code, which is
why this repository is a class library *and* a folder of ES modules rather than
two repositories.

## What's here

- `calibration/calibration-engine.js` — pure meter-calibration functions, no
  DOM, no side effects. Phase 2's first JS tenant, tested in
  `tests/js/calibration-engine.test.mjs`. The live tables sit on `globalThis`
  (`Symbol.for('rwc.calibration.tables')`), so every copy of the module on a
  page (pages import it with `?v=<version>`, `?v=1` or plain) uses the
  calibration whichever copy loaded it.
- `cw/cw-reader-panel.js` — the CW reader panel, which polls an HTTP endpoint
  and renders what comes back. It knows nothing about how the text was decoded.
- `cw/cw-memory-keys.js` — `CwMemoryKeys`: M1 to M5 in the CW Send panel. A
  key hands its text, with `{CALL}` filled in, to the panel's own `send()`.
  Tested in `tests/js/cw-memory-keys.test.mjs`.
- `cw/cw-station-list.js` — DEEP's list of every station in the passband, one
  button per station. It reports the line clicked and decides nothing. Tested in
  `tests/js/cw-all-stations.test.mjs`.
- `cw/cw-phasor.js` and `cw/cw-spectrum.js` — the two tuning aids under the
  panel's Tune switch: the phasor says whether you are on the tone, the spectrum
  says where the tone is. Both poll `/api/cw/...` and draw to a canvas.
- `cw/cw-tokens.js` — colours the decoded copy's QSO-shaped tokens without
  changing a character of it. Pure functions, tested in
  `tests/js/cw-tokens.test.mjs`; `docs/design/cw-decoder.md` §7.3 records the
  measurements behind it, including the suppression version that was rejected.
- `cw/paddle-firmware.js` and `cw/paddle-firmware-box.js` — install and update
  the paddle adapter's firmware (`firmware/paddle-adapter`) from the CW Paddle
  page: SysEx over Web MIDI for its version and a restart into download mode,
  then esptool-js over Web Serial, limited to Espressif's USB ID so a radio's
  COM port can never be chosen. The box is the page's half; the app serves
  `firmware/paddle-adapter/dist`. Tested in `tests/js/paddle-firmware.test.mjs`,
  which also fails when `dist/` does not match the firmware source.
- `controls/slider-wheel.js` — `attachSliderWheel`: the mouse wheel over a
  slider moves it a step (Shift: ten), sending input and change so the page's
  own handlers act. A wheel that is scrolling the page is left to the page, and
  transmit levels named in `focusOnly` (or marked `data-wheel-focus`) only take
  it once focused. Tested in `tests/js/slider-wheel.test.mjs`.
- `setup/radio-setup-check.js` — `mountRadioSetupCheck`: lists the radio's own
  menu settings the app and WSJT-X need, says which are wrong, and puts a "Set
  it for me" button on each. On the Settings page and the setup wizard's last
  page. The app's `/api/radio-setup` does the reading and setting and holds the
  values; the page only sends an item's name. Tested in
  `tests/js/radio-setup-check.test.mjs`.
- `vendor/esptool-js.js` — Espressif's esptool-js 0.7.1 bundle, unchanged but
  for a licence header (Apache-2.0, `vendor/LICENSE-esptool-js`). Loaded only
  when programming starts.
- `popout/popout.js` — opens a panel in a window of its own (for a second
  monitor), remembers the window's size and position, and keeps the main page
  and the pop-out in step over a `BroadcastChannel`: `PopoutHost` in the main
  page, `PopoutChild` in the pop-out page. The pop-out page itself is the
  app's. Tested in `tests/js/popout.test.mjs`.
- `popout/popout-mode-pause.js` — `startModePausedPopout`: a mode-specific
  pop-out (CW reader, RTTY tuner) pauses once the mode has settled outside its
  modes and resumes when it is back, where the main page's dialog would close.
  The app says which mode names belong. Tested in
  `tests/js/popout-mode-pause.test.mjs`.
- `modes/mode-panel-guard.js` — `ModePanelGuard`: closes a panel only once the
  mode has held outside the panel's modes for a settle time, never on a blip.
  Tested in `tests/js/mode-panel-guard.test.mjs`.
- `guages/update-engine.js` and `guages/meter-panel.js` — `updateGaugeValue`
  (cancels a running canvas-gauges animation first, so a run of updates ends
  on the last value; tested in `tests/js/update-engine.test.mjs`) and
  `MeterPanel`, which builds the main page's meters through
  `gaugeFactory.js` and also feeds a `<key>Linear` bar where the page has one.
  The folder keeps its old spelling so the URLs don't change.
- `guages/gauge.js`, `guages/gaugeFactory.js` and `guages/gauge-faces.js` —
  the round meters (Yaesu faces; power and VDD scale to the options passed),
  the factory with Fabio's bar meters, and the per-app faces. IWC puts
  `data-gauge-faces="icom"` on `<html>` for its percent ALC, 0-30 dB
  compression, 100 W power and 13.8 V bands; caller options always win. No
  needle is animated (Firefox smear, IWC #2). Tested in
  `tests/js/gauge-faces.test.mjs`. YWC's Experimental UI keeps its own fork
  under `js/flexui`.
- `websocket/ws-update-pipeline.js` — the throttled update queue under the
  SDR spectrum pipeline.
- `ui/calibration-editor.js` — the Calibrations page's table dump.
- `ui/radio-menu-reminder.js` — the "Save your radio settings?" banner at
  start-up. Each app's `_Layout` gives its own saving text in
  `data-saving-text`; a page may set `window.radioMenuSavedText(data)` to word
  the saved message.
- `guages/smeter-history-panel.js` — the S-meter history strip on the Classic
  page and the Radio panel. Its labels come from the calibration engine, which
  keeps one set of tables for every copy of the module (tested in
  `tests/js/calibration-engine.test.mjs`).
- `ui/tuning-step.js` — the one tuning-step store per page (frequency
  digits, spectrum wheel, voice nudge step), kept on `window` as
  `ywcTuningStep` / `iwcTuningStep` for site.js. The app comes from
  `<html data-app="ywc|iwc">`, which both apps' layouts set; it picks the
  window names, the localStorage prefix and the server-rendered voice nudge
  values reconciled on load. Tested in `tests/js/tuning-step.test.mjs`.
- `ui/other-radios.js` — a classic script: the red RECEIVE ONLY warning while
  another copy of either app on this PC has a radio connected, asked from
  `/api/other-radios`. Also shows why, when the server refuses to transmit with
  a 409 carrying `X-Tx-Refused`. The rule itself is
  `Services/TxSafety/ConnectedRadios.cs`. Tested in
  `tests/js/other-radios.test.mjs`.
- `ui/voice-control.js` — a classic script: the VFO mic buttons (press to
  talk to /api/voice), their nudge-step dropdowns and the right-click command
  list. Binds by scanning, so Experimental panels mounted later and the Radio
  page's VOICE window are found too. Window names come from `<html data-app>`:
  `ywcVoiceEnabled` / `iwcVoiceEnabled`, `ywcVoice.scan()` / `iwcVoice.help()`.
  Tested in `tests/js/voice-control.test.mjs`.
- `ui/freq-keyboard.js` — the on-screen frequency keypad (digits, cursor,
  decimal point, 000, Enter). The radio's top frequency comes from YWC's
  `#vfoRow` `data-max-hz` or IWC's `window._radioMaxHz`; nine digits above
  99.999999 MHz. Tested in `tests/js/freq-keyboard.test.mjs`.
- `ui/quick-settings.js` — a classic script: the Quick settings list, opened
  by anything with `data-quick-settings`. The switches come from the app's
  `/api/quick-settings` (`core/Services/QuickSettings`).
- `ui/band-plan.js` — band edges and the band-plan mode lookup
  (`modeForHz`, `autoModeForHz`, `autoModeForSpot`). Auto mode change is
  off when `ywcAutoModeChangeOnTune` or `iwcAutoModeChangeOnTune` is false,
  or while anything is in `radioModeHolds` (the RTTY tuner holds the mode).
  Includes 23 cm for the IC-9700.
- `ui/sr-announce.js` — screen-reader speech for the Radio panel and the
  RTTY Contest page: hidden live regions (`liveRegion`, `announceInto`) and
  `createRadioAnnouncer`, which says frequency once the dial stops, mode,
  TX/RX (not in CW, as Classic), the selected receiver, split, out of band
  and warnings. The first value of each is never spoken. `describeVfo`
  labels a VFO box. Tested in `tests/js/sr-announce.test.mjs`.
- `ui/memories.js` — the Classic page's floating Memories panel. The page
  passes its names: `initMemoriesPanel({ appShort, appName })`. A 409 from
  a load or save shows the server's reason (for example port busy).
- `ui/bank-picker.js` — `pickBank({ bank })`: the tick-list that makes or
  changes a memory bank (`POST /api/memorybank/pick`), renames it, puts it in
  frequency order or deletes it, for the Memory Panel in
  both UIs and the radio panel's MEMORIES window. Tested in
  `tests/js/bank-picker.test.mjs`.
- `ui/memory-dialogs.js` — the prompt, choice, yes/no and menu dialogs those
  windows share. `guardDialogKeys` keeps key presses from the page's shortcuts
  while one is open, because either app can have Space set as the transmit key.
- `ui/a11y-labels.js` — applies the accessible labels in `/i18n/labels.json`
  to every `data-a11y-key` element. Keys split at the first dot only
  (`vfo.a.frequency` is section `vfo`, key `a.frequency`), the same rule as
  each app's Labels page.
- `ui/meter-formatters.js` — the meter gauges' text: numbers for the gauge
  overlays, units on freestanding labels, and an off-scale marker when SWR
  goes past the dial's 3:1 end (#128).
- `ui/cw-paddle-page.js` — the CW Paddle test page. The app names itself on
  the script tag (`data-app-short`, `data-app-name`, `data-no-port-text`).
- `cw/key-line-text.js` — that page's key-port list and status line, from the
  server's `CwKeyLineStatus`: YWC's CAT port is disabled, IWC's CI-V port is
  allowed, and the untested-platform note shows only when the server says so.
- `hub/hub-connection.js` — `window.rwcHubConnection(url)`: builds every
  `/radioHub` SignalR connection with the same timeouts and a retry policy that
  never gives up. A plain script, loaded straight after `signalr.min.js`, so
  classic scripts and modules can both use it. Its server half is each app's
  `Program.cs` hub timeouts; the header comment says how they must relate.
- `rotator/rotator-page.js`, `rotator/rotator-data.js` and `rotator/rotator-link.js` — the
  Rotator page (heading compass, Turn, Stop, short and long path to a callsign),
  its pure helpers (tested in `tests/js/rotator-data.test.mjs`), and the compass
  buttons it gives a DX spots panel through `setBeam`. All talk only to the app's
  `/api/rotator`, whose server half is core `Services/Rotator` (GS-232: C, M, S).
- `dx/spot-tuner.js` — click-to-tune for a window without `site.js`: the DX Spots
  pop-out and the Spot Map's RBN stations.
- `dx/dx-spots-panel.js` — `DxSpotsPanel`, the DX cluster spot list, for the
  main page's dialog and a pop-out window alike. It is fed `DxSpot` messages
  from the hub and tunes through `window.radioControl` / `window.setMode` on
  the main page, or a `tune` callback a pop-out passes in. The app also hands
  it `autoModeForHz` rather than the panel importing the app's band plan,
  which would load a second copy of that module.
- `audio/` — the remote-audio client: `audio-protocol.js` (frame constants and
  PCM helpers), `audio-capture.js`, `audio-playback.js` and `audio-session.js`.
  These speak the app's audio WebSocket and nothing else — no CAT, no CI-V, no
  radio anywhere in them.

  Each app keeps its own `wwwroot/js/audio/remote-audio-ui.js`, which is the
  UI layer over `createAudioSession` and does touch app-specific markup and
  settings. Same split as the calibration engine and its tables: the shared
  half knows the shape, the app half knows the specifics.
- `flex/` — the dockable workspace behind YWC's Experimental UI, written by
  Fabio Valente and moved here so IWC can have one too:
  `flex-workspace.js` (the FlexLayout dock, layout persistence, pop-outs,
  scale, the Panels and Layouts menus), `flex-popout-bridge.js` (makes a
  popped-out panel part of the page for lookups and listeners; a classic
  script, loaded first), `flex-shims.js` (the Bootstrap Modal/Tooltip/Dropdown
  shim the dock pages use instead of Bootstrap's JS) and
  `flex-layouts-admin.js` (the Manage layouts dialog). The app passes
  `initFlexWorkspace` a config naming its panels, layout file, storage prefix
  and API base; a panel's markup is either a `<template>` or a node the page
  pre-rendered into `#ywcFlexParking`. Each app keeps its own page, layout
  JSON, `popout.html` and vendored `lib/flexlayout/` (only `*.js` is copied
  from here). The C# half — `Services/Flex/FlexLayoutStore` and
  `Models/FlexLayout` — is in this repo too; the controller is each app's.
  The `ywc-flex-*` event/class names and the `window.ywcFlex*` globals are
  the shell's namespace in both apps and keep their original prefix on
  purpose: both apps' scripts and CSS use them.

The per-radio numbers it works on are **not** here: each app keeps its own
`wwwroot/js/calibration/calibration-tables.js`, which the engine imports as a
sibling. That is the whole reason the engine is shareable — it knows the shape
of a calibration table, never the values in one.

## Why these are copied, not compiled

`RadioWebControl.Core.csproj` explicitly excludes `js/**` from MSBuild. These
files are served to a browser, not linked into an assembly, so each application
copies the ones it uses into its own `wwwroot/js/` at build time.

**That means a wrong path here fails silently in a browser**, where a wrong C#
namespace fails loudly at compile time. It is the reason the migration order is
C# before JS: a mistake in the compiled half cannot reach a user.

## How each app consumes these (the copy)

Each app's `.csproj` has a `CopySharedCoreJs` target that copies
`core/js/**/*.js` into its own `wwwroot/js/` early in the build, before ASP.NET
resolves static web assets. The copied files are **generated output** — each app
git-ignores `wwwroot/js/calibration/calibration-engine.js` and its siblings, so
this folder is the single source of truth. Edit the file here; never edit a
`wwwroot` copy, because the next build overwrites it.

The default `wwwroot/**` content glob is evaluated *before* the copy runs, so on
a clean checkout the file does not exist yet when the glob is computed. The
target therefore also adds the freshly-copied files to `@(Content)` itself
(excluding any the glob already found on a later build), so the very first build
serves them correctly rather than 404-ing until the second build.

## Tests

`calibration-engine.js` is exercised by Node's built-in test runner (no npm
dependencies, matching the library's no-dependencies rule). From the core repo
root:

```
node --test tests/js/calibration-engine.test.mjs
```

The C# tenants are tested with xUnit under `tests/RadioWebControl.Core.Tests`
(`dotnet test`).

## Expected first tenants

From the shared-core plan, the JS files already identical or near-identical
across both applications:

- `calibration/calibration-engine.js` — pure functions, no DOM, no side effects.
  Differs between the two repos **only in its header comment**, and is the
  natural first test subject alongside `AdifParser`.
- `guages/meter-gauge.js`, `guages/update-engine.js`, `guages/smeter-history-panel.js`
  (the folder name is misspelt in both applications; leave it alone unless
  deliberately renaming, because it is referenced by path in every importer)
- `websocket/ws-connection.js`, `websocket/ws-update-pipeline.js`
- `ui/calibration-editor.js`, `ui/freq-keyboard.js`

Nothing that knows a frequency came from CI-V or from CAT.
