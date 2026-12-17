# CLAUDE.md

Yaesu Web Control (YWC): a browser-based control and monitoring program for
Yaesu transceivers over CAT. A mature program with 100+ users. It is the
origin of Icom Web Control (IWC, `mm5agm/Icom_Web_Control`), a separate app:
YWC stays Yaesu-only, IWC stays Icom-only.

This file holds the rules for every session. Detail lives elsewhere; read it
**when the work calls for it**:

| Before you… | Read |
|---|---|
| change any code | [.claude/rules.md](.claude/rules.md) (non-negotiable) and [.claude/project-overview.md](.claude/project-overview.md) |
| work on a subsystem, a release, or Docker/macOS | that section of [.claude/reference.md](.claude/reference.md) |
| change anything in `core/` | [core/CLAUDE.md](core/CLAUDE.md) |

`rules.md` was written for the meter/calibration/WebSocket pipeline. It does
not mention audio, video, SDR, voice or CW; keep to the same spirit there:
single-purpose modules, no cross-layer leakage, no global state.

## Never transmit

Claude may change any receive or operating setting on the connected radio
while testing, through the running YWC (standing permission, 2026-10-22):
frequency, band, mode, VFO, split, filters, IF shift/width, AGC, NR/NB/notch,
IPO, attenuator, AF/RF/SQL, clarifier, scope, memory recall, and stored levels
such as RF power, mic gain and processor. Put back what you changed and say
what it was.

**Never transmit.** No exceptions, and not to "just check" something. That
rules out:

- `/api/cat/tx` (PTT), `/api/cat/atu/tune` (the tuner keys the radio),
  `/api/cat/cw/send`, `/api/cat/cw/messages`, anything that sends audio to the
  transmitter, and switching VOX on;
- raw CAT that keys the radio, by any route: `TX1;`/`TX2;`, `AC002;` (tune),
  `KY…;` (keyer), `PB…;` (voice playback);
- WSJT-X's or any other program's TX path through YWC.

Leave alone: `/api/cat/radiopower`, and writing or clearing memory channels or
keyer memories (`PUT cw/keyer/{slot}`); ask first. Choosing the TX VFO or split
is fine. If unsure whether something keys the radio, ask Colin.

## Working rules

- **Work on `develop`**, on a branch, through a PR. `main` only gets releases
  and documentation fixes. Never `git stash`.
- **Merge only with `./scripts/merge-pr.ps1 <number>`.** It refuses unless every
  check has passed; cancelled or still running is not passed. (`-CheckOnly` to
  look first.) A contributor's PR needs Colin's go, then `-ContributorApproved`.
- **Radio-agnostic code goes in `core/`, from the start.** `core/` is a git
  subtree of Radio_Web_Control_Core, shared with IWC. Ask the question before
  writing any new file. Test: would the logic be the same for an Icom? Then it
  is core.
  - `./scripts/core-sync.ps1 -Check` at the end of any session that touched
    `core/`; if work is owed, `-Push` **without asking** (standing permission,
    2026-08-26), then `-Pull` in IWC.
  - `core/js` is copied into `wwwroot/js` by the build. Edit the `core/` copy.
  - Moving a JS file *into* `core/js` can silently lose an open PR's work:
    check `gh pr list` first (it happened with PR #112).
  - `core/` targets `net10.0` only: nothing Windows-only, no ASP.NET.
- **Always YWC-only:** VC Tune and Remote Video / Radio Display.
- **Fixing a bug here? Check whether IWC has it too.**
- Protocol-level changes (CAT, meter scaling, SDR) need a check on a real
  radio. A passing build, unit test or stub radio is not that; say which it was.
- Pre-releases are batched: a serious fault, a user waiting on the fix, or
  several fixes together. Close an issue once its fix is in a build people can
  download, and say "reply here and I'll reopen it". Public text needs Colin's
  yes. (Serious or minor? See Issue triage in the reference.)

## Build, test, run

```powershell
dotnet build Yaesu_Web_Control.csproj                      # both targets
dotnet test Tests/YaesuWebControl.Tests/YaesuWebControl.Tests.csproj -c Release
dotnet test core/tests/RadioWebControl.Core.Tests/RadioWebControl.Core.Tests.csproj -c Release
node --test "tests/js/*.test.mjs"                          # run from core/
node Tests/ui/ywc-ui.mjs                                   # pages in headless Chrome, writes stubbed
./scripts/check-manual-links.ps1                           # after any doc edit
dotnet run --framework net10.0-windows --project Yaesu_Web_Control.csproj   # http://localhost:8080
```

- Two targets: `net10.0-windows` (the Windows product) and `net10.0` (macOS,
  Linux, Docker: no SDR, no Voice).
- `YWC_USE_STUB_RADIO=1` runs with a simulated radio and no COM port.
- New tests go in `Tests/YaesuWebControl.Tests`: CI runs that project by name,
  so a second project would never run. The core .NET tests do **not** run in
  this repo's CI; run them before pushing `core/`.

## Releasing

1. `./scripts/bump-version.ps1 -Version X.Y.Z`.
2. Write the `RELEASE_HISTORY.md` entry (pre-releases too) and bring `manual/`
   up to date (never the `USER_MANUAL.md` stub).
3. `./scripts/finish-release.ps1 -Version vX.Y.Z`. Not the raw git commands,
   and never `create-release.ps1`.

Each clone needs `git config core.hooksPath .githooks` once; it stops
unreleased code being pushed to `main`.

## Traps

- **Optional string settings:** `ModelState.Remove("Settings.X")` must come
  before `ModelState.IsValid` in `Settings.cshtml.cs`, or saving an empty value
  is silently blocked.
- **No radio seam here.** IWC has `IRadioController`; YWC's CAT strings are
  reachable from controllers, pages and `site.js`, which is why more is not shared.
- **Three different scopes:** the SDR/ACC spectrum panel, CAT Scope Control
  (`SS`, changes the radio's own screen) and Radio Display (video of that
  screen). Don't mix them up.
- **Frequencies are always Hz.** Dual receiver: FTdx101MP/D, FTDX5000MP/D, FTX-1.
- **Voice control is for partially-sighted operators.** Breaking it blocks a
  release.
- `wwwroot/js/guages/` is misspelt; leave it.
- **CW decoder changes** are scored across the whole local `bench/` corpus,
  before and after. Read each wav's `.txt` first, never invent its history, and
  never commit or publish the ARRL files.
