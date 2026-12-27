# Several radios on one PC: plan for YWC and IWC

Status: agreed by Colin, 2026-12-27. The transmit rule and stage 1 are built; named copies are not.
Asked for in YWC Discussion #728.

## The idea

Copy what WSJT-X does with `--rig-name=`. Start the program with a name and that
copy keeps everything of its own: settings, memories, logs. Start it with no name
and it is exactly what it is today.

    Yaesu_Web_Control.exe --rig-name=FT-991A
    Icom_Web_Control.exe  --rig-name=IC-7100

One copy of the program per radio, each with its own files and web address. **Any number can be
connected and listening. None can transmit while more than one is connected** (Colin,
2026-12-27, for safety).

The other way, one copy driving several radios, is not proposed. Nearly every
service in both apps assumes one radio, so it would be a rewrite.

## What the user does

1. Settings > **Radios on this PC** > **Add a radio**. Type a name, for example IC-7100.
2. Choose **Start fresh** or **Copy this radio's settings**.
3. The app makes a desktop shortcut "Icom Web Control - IC-7100" and starts it.
4. The new copy opens at the setup wizard, to pick the radio and its COM port.

After that, one shortcut per radio. The same panel lists the radios, shows which are
running with a link to each, and can make a shortcut again. Anyone who prefers can
make the shortcut by hand, as with WSJT-X.

## Rules

| Thing | No name | With a name |
|---|---|---|
| Data folder | `MM5AGM\Icom Web Control` (unchanged) | `MM5AGM\Icom Web Control - IC-7100` |
| Recordings | `Icom Web Control Recordings` | `Icom Web Control - IC-7100 Recordings` |
| Tray and browser title | as now | has the radio's name |
| Starting it twice | "already running" box | the same box, for that name only |

- Nothing is moved or renamed for people with one radio.
- Names: letters, digits, space, `-`, `_` and `.`, up to 40 characters, not ending in a
  space or dot. Capitals make no difference. The name goes into a folder and a command
  line, so anything else is refused with a message, not quietly changed.
- `--rig-name=X`, `--rig-name X` and `-r X` all work, alongside the page names that
  already work (`radio`, `rtty-contest`).
- Removing a radio from the list deletes its shortcut only. Its folder is left, and the
  panel says where it is.

## Ports

Several copies are connected at once, so each needs its own port for everything it serves.

| Port | Today | Plan |
|---|---|---|
| Web page | 8080, already tries the next 9 if busy | A new radio is given its own free port when added, and keeps it, so bookmarks work |
| HTTPS | YWC 8443, IWC 8444; off if busy | Own port when added |
| rigctld (WSJT-X, loggers) | fixed at 4532 in both apps, so the first copy started has it. YWC keeps trying; IWC gives up until restarted | Must become a setting. No name keeps 4532; a new radio gets its own, shown on the panel to type into WSJT-X. IWC should keep trying, as YWC does |
| Loggers' servers (HRD, N1MM) | settings, one default each | Own port when added |
| Icom network (IWC) | one login per copy | Own address and login per radio |
| DXLab Commander | one per PC, by Windows design | One copy has it, chosen in Settings |
| SDR worker (YWC) | picks a free port | No change expected; test two copies starting together |

"Free" must mean not in use now **and** not saved by another radio on this PC, including
radios of the other app.

## Safety: none transmits while more than one is connected (built)

Decided by Colin, 2026-12-27, replacing "one active radio at a time". It covers every copy of
YWC **and** IWC run by the same user on the PC.

- Each copy with a radio connected holds a file of its own open in `MM5AGM\Radios connected`. The
  system lets go of it if the copy dies, so a crash doesn't block the others.
- Every command that keys the radio is checked against that folder just before it is sent.
  Commands that stop transmitting are never refused.
- A copy counts itself as connected before it looks, so if two ask at the same moment at least
  one sees the other.
- A radio already transmitting when another connects is turned off.
- Connected means the radio is answering. An open paddle key port also counts, because it can
  key the radio by itself. Disconnect closes it.
- If the folder can't be read or written, transmit is refused.
- Simulated radios have a folder of their own, so they never affect a real one.
- Every page shows a red warning with the names of the other radios. It can be made small but
  not switched off.

Shared code: `core/Services/TxSafety/ConnectedRadios.cs` and `core/js/ui/other-radios.js`. Each app
has a `OneRadioTransmitService`.

**What it cannot stop**, and the manuals say so:

- the radio's own microphone, key, foot switch or TUNE button, or VOX or break-in already on;
- a program connected straight to a radio on its own COM port;
- a YWC or IWC older than this feature, on another PC, in Docker, or run by another Windows user.

### The radio's own transmit inhibit

From the manuals in `docs/manuals`; nothing has been tried on a radio. Setting it as well would
cover the radio's own controls. **Not decided.**

| Radio | What the manual gives |
|---|---|
| IC-7300, IC-7300MK2, IC-7610 | TX Inhibit, CI-V `16 66 00/01` |
| IC-705 | PTT Lock, "inhibits all transmissions", CI-V menu item 0044 |
| IC-9700, IC-7100 | PTT Lock, settable by CI-V; what it blocks isn't clearly stated |
| FT-710, FTX-1 | TX INHIBIT menu item, settable by CAT `EX`; `RI` shows it |
| FTdx101D/MP, FTdx10 | Only a TX INH pin on the rear LINEAR and TUNER sockets |
| FT-817, FT-818, FT-857, FT-897 | Only a TX INH pin on a rear socket |
| FTdx3000, FTdx5000, FT-847 | None found |
| FT-991A, FTdx1200 | No CAT command; only the CAT manuals are here |

The manuals don't say whether it survives switching off, or whether it blocks TUNE and VOX. A
program that sets it must also clear it, or the user is left with a radio that won't transmit.

## Other programs

The apps don't control other programs because several radios are running (Colin, 2026-12-27). WS
or WSJT-X may have been started by hand and be set for the other radio. A request to transmit that
comes through YWC or IWC is refused like any other. One that goes straight to a radio's COM port
isn't seen.

## Aerials: warn about one radio's transmitter reaching another's receiver

Transmit power getting into another radio can destroy its receiver. That can happen on a shared
aerial, and also between separate aerials close together. **The transmit rule does not prevent
it**: a radio that is disconnected from the app is still on its aerial. The app can't detect it
either.

The warning is in the red box shown while more than one radio is connected (built), and in both
manuals. When a radio is added (stage 3) it is shown in full, and waits until it is answered:

> **WARNING: transmitting on one radio can destroy the receiver of another.**
> Power from one radio can get into the others through their aerials.
> YWC and IWC cannot detect or prevent this.
> - Never join two radios to one aerial with a plain T or splitter. Use a switch that
>   disconnects the radio not in use, or a proper transmit/receive changeover unit.
> - Separate aerials close together can also pass enough power to do damage.
> - If you are not sure, disconnect the aerial from the radio you are not using.
>
> [ I have checked my aerials ]  [ Cancel ]

There is no "don't show again".

## Faults this would cause if missed

- **"Close the running copy" ends every copy.** It finds them by program name. It must end
  only the copy with the same name, by a process number saved in that copy's folder.
- **Restart in Settings** starts the program with no arguments, so the IC-7100 copy would
  come back as the no-name radio. It must pass the name on.
- **Sign-in cookie.** Browsers share cookies between ports on one address, so signing in to
  one copy would sign you out of the other. The cookie name needs the radio's name. No
  name keeps today's cookie.
- **Installer** closes all copies when upgrading. That is right, but it should say so. The
  uninstaller must not leave the extra shortcuts behind.
- **The SDR worker (YWC) is a separate program** and reads the spur profiles and SDRplay path from
  the data folder itself. It must be started with the radio's name too.
- **Copying settings** must leave out the ports, COM port, network login and saved radio state.
- **Browser-stored layout** is kept per web address and port, so each copy has its own. That
  is wanted, and is why the port must not move about.
- **Backup** files should carry the radio's name, and restoring into another radio should ask.

## Building it

Same order in both apps. The shared parts go in `core/`.

| Stage | What | Why separate |
|---|---|---|
| - | The transmit rule. **Built** | Needed now: one YWC and one IWC can already run together |
| 1 | One place that gives the data folder. **Built** | Large but mechanical; easy to check |
| 2 | `--rig-name`, one-copy-per-name check, close and restart, titles, tray, cookie, recordings, a port each | Works by hand-made shortcut |
| 3 | Radios on this PC panel, shortcuts, copy settings, installer | The easy way in |
| 4 | Manuals, website, release notes | |

A test fails if any file builds the data folder by hand again.

On a Mac the name works from the command line, with no shortcut made. In Docker, run one
container per radio with its own data folder and ports, as can be done now. Containers can't see
each other, so the transmit rule doesn't cover them.

## Testing

Done for the transmit rule: unit tests in both apps, and one YWC with one IWC on simulated radios
(both refuse; either can transmit again after the other disconnects or is killed).

Still to do:

- Real radios: an FTdx101 in YWC and an IC-7300MK2 in IWC, both receiving.
- Transmit, by Colin only, each radio on its own dummy load: try TX, TUNE, CW, voice and WSJT-X with both
  connected; connect the second while the first is transmitting; disconnect it and transmit.
- For named copies: names, folders, ports, no-name unchanged; settings kept apart, restart,
  close one, sign in to both; an upgrade over an existing installation moves nothing.

## Decided by Colin, 2026-12-27

1. The option is `--rig-name`, the same as WSJT-X.
2. A new radio can start fresh or copy the current settings. Start fresh is the default.
3. Any number of radios can be connected and listening. None can transmit while more than one is.
4. No menu for switching radio inside one running copy, for now.
5. Starting another copy doesn't disconnect the first.
6. The aerial warning is always shown.
