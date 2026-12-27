# Several radios on one PC: plan for YWC and IWC

Status: plan agreed by Colin, 2026-12-27; changed the same day to one active radio at a time.
Stage 1 built. Asked for in YWC Discussion #728.

## The idea

Copy what WSJT-X does with `--rig-name=`. Start the program with a name and that
copy keeps everything of its own: settings, memories, logs. Start it with no name
and it is exactly what it is today.

    Yaesu_Web_Control.exe --rig-name=FT-991A
    Icom_Web_Control.exe  --rig-name=IC-7100

One copy of the program per radio, each with its own files and web address. **Only one
is active at a time** (Colin, 2026-12-27, for safety). Starting another radio closes the
connection to the first.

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

| Port | Today | Plan |
|---|---|---|
| Web page | 8080, already tries the next 9 if busy | A new radio is given its own free port when added, and keeps it, so bookmarks work |
| HTTPS | YWC 8443, IWC 8444; off if busy | Own port when added |
| rigctld (WSJT-X, loggers) | fixed at 4532 in both apps | Stays 4532 for every radio. Only the active copy opens it, so WSJT-X follows the active radio |
| Loggers' servers (HRD, N1MM) | settings, one default each | No change. Only the active copy opens them |
| Icom network (IWC) | one login per copy | Own address and login per radio |
| DXLab Commander | one per PC, by Windows design | The active copy has it |
| SDR worker (YWC) | picks a free port | No change expected; test two copies starting together |

"Free" must mean not in use now **and** not saved by another radio on this PC, including
radios of the other app.

## Safety: only one radio is active

Decided by Colin, 2026-12-27, replacing "several running, one can transmit". It covers every
copy of YWC **and** IWC running on the PC.

- **Active** means connected to its radio. A copy that is not active has no COM port or network
  link open and sends its radio nothing, so it can neither read nor key it.
- **One copy running:** as today.
- **Another copy starts:** it does not connect. It shows the aerial warning below, names the
  active radio, and offers **Switch to IC-7100**.
- **Switching:** the active copy is asked to let go. It refuses while its radio is transmitting.
  It stops anything it was sending, closes its link and says it has. Only then does the
  new copy connect.
- **It never switches by itself.** If the active copy closes, no other copy connects until someone
  presses its button.
- A copy that is not active shows one plain page: which radio is active, a link to it, and the
  switch button.

How: one lock file in the shared `MM5AGM` folder, held open by the active copy and released by
the system if that copy dies. If the lock can't be taken or read, the copy does not connect.
The check sits where each app opens its radio link, so nothing can get round it, including
reconnecting after a dropped cable.

**What it cannot stop**, and the manual must say so:

- a radio that is switched on but not active still has its receiver on its aerial;
- the radio's own microphone, key, foot switch, TUNE button, or VOX already on;
- a program connected straight to a radio on its own COM port;
- a YWC or IWC older than this feature, or one on another PC or in Docker.

**Several radios at once** will be considered only if users ask for it (Colin, 2026-12-27). It
would bring back the one-copy transmit rule, and still show the warning below.

## Other programs

Only the active copy has a radio, so only it starts or instructs other programs (WSJT-X, WS,
loggers) or runs its rigctld port, and it works as it does today. Colin's concern of 2026-12-27
still holds: WS or WSJT-X may have been started by hand and be set for the other radio. So
switching tells the user to check which radio their other programs are set for, and never
restarts or reconfigures them.

## Aerials: warn about one radio's transmitter reaching another's receiver

Transmit power getting into another radio can destroy its receiver. That can happen on a shared
aerial, and also between separate aerials close together. **One active radio does not prevent
it**: the other radio is still connected to its aerial. The app can't
detect it either.

The warning is large and is shown even though only one radio is active: when a radio is added,
and before every switch, which waits until it is answered:

> **WARNING: transmitting on one radio can destroy the receiver of another.**
> Power from one radio can get into the others through their aerials.
> YWC and IWC cannot detect or prevent this.
> - Never join two radios to one aerial with a plain T or splitter. Use a switch that
>   disconnects the radio not in use, or a proper transmit/receive changeover unit.
> - Separate aerials close together can also pass enough power to do damage.
> - If you are not sure, disconnect the aerial from the radio you are not using.
>
> [ My aerials are safe, switch ]  [ Stay on FT-991A ]

There is no "don't show again". The same words go in both manuals.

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
| 1 | One place that gives the data folder. Replace the folder built by hand in 21 files in IWC and 28 in YWC. No visible change | Large but mechanical; easy to check |
| 2 | `--rig-name`, one-copy-per-name check, close and restart, titles, tray, cookie, recordings | Works by hand-made shortcut |
| 3 | The one-active-radio rule and switching, aerial warning, port settings | **Needed before anyone outside gets it** |
| 4 | Radios on this PC panel, shortcuts, copy settings, installer | The easy way in |
| 5 | Manuals, website, release notes | |

Stages 1 to 3 go out together or not at all: stage 2 without 3 is the unsafe half.

A test in stage 1 should fail if any file builds the folder by hand again.

On a Mac the name works from the command line, with no shortcut made. In Docker, run one
container per radio with its own data folder and ports, as can be done now.

## Testing

- Unit tests: names, folders, ports, no-name unchanged, and that a copy without the lock never
  opens a radio link, on every path that opens one.
- Two copies on simulated radios: settings kept apart, restart, close one, sign in to both,
  switch, refuse to switch while transmitting, kill the active copy, one YWC with one IWC.
- An upgrade over an existing installation: same folder, same settings, nothing moved.
- Real radios, receive only: switch between an FTdx101 in YWC and an IC-7300MK2 in IWC,
  then between two names in one app.
- Transmit, by Colin only, each radio on its own dummy load: try to switch while transmitting; then
  switch and check the first radio can no longer be keyed from its old page or from WS.

## Decided by Colin, 2026-12-27

1. The option is `--rig-name`, the same as WSJT-X.
2. A new radio can start fresh or copy the current settings. Start fresh is the default.
3. Any number of radios can be set up; only one is active at any time. Several at once only if
   users ask, and with the warning.
4. No menu for switching radio inside one running copy, for now.
5. When a second copy starts, the first stays active until the user switches.
6. The aerial warning is always shown.
