# Several radios on one PC: design for YWC and IWC

Status: decided by Colin, 2026-12-27. This replaces the plan of the same day to let several
copies run together, which was judged too dangerous. Asked for in YWC Discussion #728.

## The rule

**One copy of YWC or IWC runs at a time, whichever radio it is for.** Each radio can have a
profile of its own, named as in WSJT-X:

    Yaesu_Web_Control.exe --rig-name=FT-991A
    Icom_Web_Control.exe  --rig-name=IC-7100

Starting a second copy of either app shows a red warning that the radio could be destroyed, and
asks which one to run. The new one starts only after the running one has gone.

## Profiles

| Thing | No name | With a name |
|---|---|---|
| Data folder | `MM5AGM\Icom Web Control` (unchanged) | `MM5AGM\Icom Web Control - IC-7100` |
| Recordings | `Icom Web Control Recordings` | `Icom Web Control - IC-7100 Recordings` |
| Tray and browser title | as before | `Icom Web Control (IC-7100)` |
| Backup file | as before | has the radio's name |

- Nothing is moved or renamed for people with one radio. A new profile starts fresh.
- Names: letters, digits, space, `-`, `_` and `.`, up to 40 characters. The name goes into a folder
  and a command line, so anything else is refused with a message, not quietly changed.
- `--rig-name=X`, `--rig-name X`, `--rigname` and `-r X` work, alongside the page names.
- Restart in Settings passes the name on, and `--wait-for` its process number, so the new copy
  waits for the old one instead of asking about it.
- YWC's SDR worker reads the data folder, so it is started with the name too.
- Every profile can use the same ports, since only one runs.

Code: `core/Services/RigName.cs`, `core/Services/DataFolders.cs`, each app's `AppFolder`. A test
fails if any file builds the data folder by hand.

## The one-copy check

`core/Services/TxSafety/OneCopy.cs` and `OneCopyStart.cs`; each app has `OneCopyWindow` (the red
window) and `CloseForAnotherCopyService`.

- The running copy holds three named locks: a shared one, and the ones older versions of each app
  take. So an older copy of either app is seen, and an older copy won't start beside a new one. The
  system frees them if the copy dies.
- `MM5AGM\Running copy.json` says which copy is running and where its pages are. A process is
  checked by name and start time, not only by number.
- To close it, the new copy writes `MM5AGM\Close <process>.request`. The running copy turns its
  transmitter off while the link is still up, tells its pages, and shuts down normally.
- If it hasn't gone in 15 seconds it is ended, and the user is told to check the radio.
- An older version, or one belonging to another Windows user, is never ended from here: the user
  is told to close it.
- Enter, Escape and the X all keep the running copy.
- If nobody can be asked (a service, a container), the new copy doesn't start.
- Simulated radios have a lock of their own, so a test copy can run beside a real one.

## The transmit rule stays, as a second line of defence

Built before this decision: no copy transmits while another has a radio connected. See
`ConnectedRadios.cs` and each app's `OneRadioTransmitService`.

- Each copy with a radio connected holds a file open in `MM5AGM\Radios connected`. Every command
  that keys the radio is checked against that folder just before it is sent; commands that stop
  transmitting are never refused. A radio already transmitting is turned off.
- If the folder can't be read or written, transmit is refused.

## What neither can stop

The manuals say so:

- a radio that no program is using is still on its aerial, and another's transmitter can destroy its
  receiver;
- the radio's own microphone, key, foot switch or TUNE button, or VOX or break-in already on;
- a program connected straight to a radio on its own COM port;
- a copy on another PC or in a container.

### The radio's own transmit inhibit

From the manuals in `docs/manuals`. **Decided 2026-12-28: IWC sets it on the IC-7300MK2 as it closes, if
ticked in Settings (off by default), and clears it when it next connects.** Tried on that radio and a
dummy load: the mic, TRANSMIT, TUNER and VOX all stayed in receive, and switching the radio off and on
cleared it. No other radio has been tried, so none is sent it. The FT-710 and FTX-1 have it as a menu
item, which a power cycle may not clear.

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

A program that sets it must also clear it, or the user is left with a radio that won't transmit.

## Not built: Radios on this PC

A Settings panel to add a radio, make its shortcut, and start fresh or copy the current settings.
Copying must leave out the COM port, network login and saved radio state. Adding a radio would show
the aerial warning in full. Until then the shortcut is made by hand, as the manuals describe.

## Testing

- Unit tests in core and both apps.
- Windows, simulated radios: keep, change over, start the same radio again, a bad name.
- **Not tested:** real radios, closing a copy while it is transmitting (Colin only, on a dummy
  load), an older version running, macOS and Linux.
