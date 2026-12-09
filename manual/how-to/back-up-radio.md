# Back up and restore the radio

**Two different saves.** The Settings page has two ways to save, and they save different things:

| | Backup & Restore | Radio Menu |
|---|---|---|
| **What it saves** | YWC's own settings: COM port, band plan, memories, DX cluster, per-band memory and the rest | The radio's own menu settings: what you see when you press **FUNC** and touch **MENU** on the radio. Also the front panel settings (RF GAIN, AGC, IPO, NB, MIC GAIN, PROC, RF POWER and the rest) |
| **Where those settings live** | On this PC, in `%APPDATA%\MM5AGM\Yaesu Web Control` | Inside the radio |
| **Button** | **Export full backup** | **Save radio menu to file** |
| **File** | `ywc-backup-YYYYMMDD-HHMMSS.zip`, in `%APPDATA%\MM5AGM\Yaesu Web Control\Backups` | `YWC radio menu <model> <date> <time>.ini`, in `%APPDATA%\MM5AGM\Yaesu Web Control\Radio menus` |
| **Open it with** | Unzip it; the files inside are JSON | Notepad, or any text editor |
| **Putting it back** | **Import this one** or **Import from another file…**, then restart YWC | **Load this one** or **Load from another file…**, then tick what to send |
| **Changing one setting** | Change it on the Settings page | **Change radio settings…**, pick the new value, then send |
| **Does it change the radio?** | No | Saving reads the radio, and switches the mode to read the front panel settings, then puts it back. Loading changes only the items you tick |

Use **Backup & Restore** to move YWC to a new PC or undo a change to YWC's settings. Use **Radio Menu** to keep a record of how the radio itself is set up, for example before a factory reset or a firmware update, or to keep one file for contesting and another for everyday use. Neither save includes the other: the backup zip has no radio menu settings in it, and the radio menu file has none of YWC's settings.

## Backup & Restore

At the bottom of the Settings page (below the Save Settings button) are two buttons for exporting and importing your complete YWC user data as a **single zip file**. This rolls up everything you've customised across the app into one file:

| File in the zip | What it contains |
|---|---|
| `appsettings.user.json` | Radio model, COM port, baud rate, band plan, SDR settings, DX cluster login and watch list, CW memory messages, external app paths, per-band Width/Shift/Mode/Antenna memory, RF Gain, Squelch, antenna selections |
| `memories.json` | Your radio memory channels (with all advanced fields) |
| `memory-banks.json` | Saved memory banks (named sets) |
| `calibration.user.json` | Meter calibration overrides (if you've adjusted any meter scales) |
| `labels.user.json` | Accessible-label customisations (if you've translated or renamed any controls) |

Plus a small `README.txt` recording when the backup was taken and which YWC version produced it.

**Live radio state** (current frequency, mode, etc.) is deliberately **not** backed up — that's transient state that resets to whatever the radio reports the next time you connect.

**Export full backup**

Click **Export full backup** to save a single file named `ywc-backup-YYYYMMDD-HHMMSS.zip` in `%APPDATA%\MM5AGM\Yaesu Web Control\Backups`. The page shows where it went. **Open that folder** opens it in Explorer on the PC that runs YWC, and **Download a copy** fetches the zip to the browser you are using, which helps when that is another PC. Copy it somewhere safe as well — OneDrive, a USB stick, or your shack laptop — because a backup on the same PC is lost with that PC. Re-export occasionally as your setup evolves.

**Saved backups and Import this one**

Under the buttons, **Saved backups** lists every zip in the `Backups` folder, newest first, with the date it was saved and its size. Press **Import this one** beside the one you want and confirm the replacement. YWC reads it straight from the folder, so you don't have to find the folder in a file picker.

**Import from another file…** is for a zip kept somewhere else, such as a USB stick or one copied from another PC. Pick the zip and confirm the replacement.

Either way, each replaced file is preserved as a `.bak` in `%APPDATA%\MM5AGM\Yaesu Web Control\` so you can recover if the import causes problems. If anything goes wrong mid-import, every file written so far is rolled back automatically.

**You must restart YWC after importing.** Most services (radio connection, DX cluster, SDR streaming, rigctld server) only read their files at startup, so changes only take full effect after a restart. The app displays a reminder when the import completes.

**Typical use cases:**

- **New PC** — install YWC, copy your exported zip across, import. You're up and running in under a minute with all bands, memories and DX watch list intact.
- **Before a Windows rebuild or major update** — export, then re-import after the rebuild.
- **Sharing setup with a friend** — export and email them the file. They get a working starting point (though they'll want to change the callsign and possibly the COM port).
- **Experimenting safely** — export before trying something risky; import the file to revert if it goes wrong.

The files inside the zip are plain JSON; you can extract and inspect or hand-edit them if needed. They live at `%APPDATA%\MM5AGM\Yaesu Web Control\` and are also accessible directly without going through the export.

## Radio Menu

**Change radio settings…**

The quickest way to change one of the radio's menu items is **Change radio settings…** in the **Radio Menu** section. YWC reads every item from the radio, a few seconds, and lists them, grouped as the radio's menu is, each with its value now:

- Pick a new value from the item's list. Every list holds only the settings the radio offers. **CONTEST NUMBER** has too many settings for a list, so type the number instead; if it is not one the radio takes, the Note column says so and nothing can be sent.
- **MY CALL** is a box to type in: up to 12 letters, numbers and symbols, except `;`.
- Type in **Find an item** to show only matching items, for example `MIC` or `AGC`. Tick **Show only what I have changed** to check your changes before sending.
- Each changed item is highlighted and its Note says what it was. **Undo my changes** puts them all back. Items marked **TX** change how or when the radio transmits.
- The CAT rate, time-out and RTS items are shown but cannot be changed here, because a wrong one would cut YWC off from the radio.

**Nothing is sent until you press Send my changes to the radio** and confirm the list. YWC sends each change, reads it back, and shows **Sent and read back** or what went wrong. Then it saves a new radio menu file (below), so you have a record of the radio after the change. **Read the radio again** refreshes the list, for example after changing something on the radio itself.

**Save radio menu to file**

Click **Save radio menu to file** in the **Radio Menu** section of the Settings page. YWC reads every item of the radio's menu, 150 to 300 items depending on the model, then the front panel settings (below), and writes the file. It takes about 15 seconds. Available for the FTdx101MP, FTdx101D, FTDX10, FT-710 and FT-991A. The FTDX10, FT-710 and FT-991A are new and need testers: if you have one, please try it and tell us on GitHub how it went. The FT-991A menu is numbered 001 to 153, so its file shows three-digit menu numbers.

The file goes in `%APPDATA%\MM5AGM\Yaesu Web Control\Radio menus`, with YWC's other files, on the PC that runs YWC. The page shows the full path after each save, and **Open that folder** opens it in Explorer. If you use YWC from a browser on another PC, pick the file under **Saved files** and click **Download a copy** to get it on that PC.

The file is grouped the way the radio's menu is. Each line shows the item and its value as the radio's screen shows it. After the `;` come the EX menu number and what the radio answered:

```ini
[CW SETTING > MODE CW]
CW WAVE SHAPE = 6 ms                     ; 020113 = 1  [TX]

[DISPLAY SETTING > DISPLAY]
MY CALL = MM5AGM                         ; 040101 = MM5AGM
MY CALL TIME = 1 s                       ; 040102 = 01
```

- **`[TX]`** marks items that change how or when the radio transmits. Load leaves these unticked.
- **`(no answer)`** means the radio did not reply for that item, usually because it does not apply to the radio's current setup.
- Save as many files as you like and rename them for how you use the radio, for example `YWC radio menu contest.ini`.

**Front panel settings.** Many settings are not in the radio's menu but on its knobs and buttons. YWC saves all of them except the volume (AF GAIN) and the frequency, for the main band. The radio keeps them in four ways, and YWC saves each the way the radio keeps it:

| Kept | Settings | Saved |
|---|---|---|
| Once for the radio | RF GAIN, SQUELCH, NB LEVEL, APF FREQ, KEY SPEED, KEY PITCH, BREAK-IN DELAY, VOX DELAY, ANTI VOX | once |
| Per band | IPO, ATT, NB, NR, NR LEVEL | for the band you are on |
| Per band and mode | AGC, NAR, WIDTH, DNF (not FM), NOTCH, NOTCH FREQ, CONTOUR, CONTOUR FREQ, APF (CW only) | for the band you are on, in each mode |
| Per mode | MIC GAIN (not CW or RTTY, which have no mic), AMC LEVEL, PROC, PROC LEVEL, MIC EQ, RF POWER, MONITOR, MONITOR LEVEL, VOX GAIN, BREAK-IN and KEYER (CW only) | in each mode |

WIDTH is saved as the radio's step number (0 to 23; 0 to 21 on the FT-991A, where 0 is the mode's default width), because what each step means depends on the mode. The modes are LSB, USB, CW-U, CW-L, AM, FM, DATA-L, DATA-U, RTTY-L, RTTY-U and PSK (no PSK on the FT-991A). The FT-710 saves the same front panel settings as the FTdx101. The FT-991A has no AMC LEVEL or ANTI VOX command, its ATT is OFF/ON, and its BREAK-IN DELAY, VOX DELAY and VOX GAIN are menu items, so they are saved with the menu instead. On the FT-991A, 2m and 70cm are bands of their own. To save the per-band settings for another band, go to that band and save again, to another file if you like. The settings go at the end of the file: those kept once or per band in `[Front panel]`, then one section per mode:

```ini
[Front panel]
RF GAIN = 255                            ; RG0 = 255
IPO (20m) = AMP 1                        ; PA0 = 1 @ 20m

[Front panel > USB]
AGC (20m) = SLOW                         ; GT0 = 3 @ 20m
MIC GAIN = 50                            ; MG = 050  [TX]
PROC = OFF                               ; PR0 = 0  [TX]
RF POWER = 100 W                         ; PC = 100  [TX]
```

To read them, YWC switches the main band through those modes, a few seconds, and then puts it back in the mode it was in. Nothing else changes. YWC never changes mode while the radio transmits: if you are transmitting, it does not start, and if transmit starts part way through, it stops and puts the mode back when the radio returns to receive. Don't transmit from WSJT-X or another program while it saves. Saving otherwise only reads the radio.

**Reminder to save.** When YWC starts and the radio is connected, a banner at the top of the page asks you to save if:

- there is no saved file for this radio yet;
- your newest file is 30 days old or more;
- a front panel setting is not what your newest file holds, in the mode and on the band you are on now, for example *Mic gain changed from 50 to 0 in USB* or *Preamp changed from AMP 1 to IPO on 20m* (the message spells each setting out in words, such as *Squelch* and *Automatic gain control*; the file keeps the radio's own names);
- your newest file was saved by an older YWC and has no front panel settings.

**Save now** saves straight away, exactly like the button above. **Not now** hides the banner until YWC starts again. For the 30-day and changed reminders it also waits a week; if there is no save at all, YWC asks again at the next start. The same line shows under **Save radio menu to file** whenever it applies. To check, YWC reads only the mode, the band and the settings there: it never changes mode or sets anything. Changes made in the radio's own menu are not checked, which is why the 30-day reminder is there.

**Asking when you close YWC.** If a front panel setting is not what your newest file holds, in the mode you are in or in any mode where you changed a setting while YWC was running, closing YWC asks first. The **Close YWC** page shows what changed and adds a green **Save and close** button: it saves, then closes. **Close YWC** closes without saving and **Cancel** keeps YWC running. The tray's **Exit Yaesu Web Control** asks the same: **Yes** saves then stops, **No** stops without saving, **Cancel** keeps YWC running. A setting you change and then change back is not a change. YWC can't ask when Windows shuts down, or when you close the console window or the browser tab, so close YWC from the tray or the Close YWC page if you want to be asked.

**Loading a file**

Pick a file from **Saved files** and click **Load this one**, or click **Load from another file…** to pick a file from anywhere else, such as one a friend emailed you. YWC reads the radio again and shows a table of what would change: the item, its value on the radio now, and its value in the file. **Nothing is sent at this point.**

- Items that would change have a tick box. Items marked **TX** start unticked; tick them only if you want them.
- Items already the same are hidden. Tick **Show items that are already the same** to see them.
- Items that cannot be loaded say why in the Note column, for example a value the radio does not offer.
- **232C RATE, 232C TIME OUT TIMER, CAT RATE, CAT TIME OUT TIMER and CAT RTS are never loaded.** A wrong one would cut YWC off from the radio. Change them on the radio if you need to.
- Front panel settings show with their mode and band, for example **MIC GAIN (USB)** or **AGC (USB, 20m)**. Those that change how the radio transmits are marked **TX** and start unticked; receive settings such as AGC and NB start ticked. A setting saved for another band is skipped, with a note. To compare them, YWC switches modes the same way as when saving and puts your mode back; it sets nothing until you send.
- A file saved by an older YWC has no front panel settings. It still loads the menu as before, and a note says to save a new file to include them.

Press **Send ticked items to the radio** and confirm. YWC sends each ticked item, reads it back, and shows **Sent and read back** or what went wrong. Ticked front panel settings are set one mode at a time, and then the radio goes back to the mode it was in.

**Editing the file.** You can change a value in Notepad before loading it. Change the text after `=`, as the radio's screen would show it, and leave the part after `;` alone. For example, to turn on the first band of the processor-on equaliser at 300 Hz:

```ini
P PRMTRC EQ1 FREQ = 300 Hz               ; 030312 = 00  [TX]
```

The value after `=` is what counts; the number after `;` is only used when you have not changed the value. Capitals, spaces and a leading `+` do not matter, and you can leave the unit off (`300` works as well as `300 Hz`). The value must be one the radio offers: `ON` is not, because this item's settings are OFF and 100 to 700 Hz. If you type something the radio does not offer, the Note column says so and lists what the item takes. MY CALL takes up to 12 letters, numbers and symbols, except `;`.

A file saved from an FTdx101MP can be loaded into an FTdx101D, and the other way round. YWC warns you, and any power setting above the D's 100 W is refused. An FTDX10 menu is different: the same menu number is a different item. So menu items in a file from an FTdx101 are never loaded into an FTDX10, or the other way round. The preview lists them as not loaded. Front panel settings that suit the radio still load, and any power above the FTDX10's 100 W is refused. The FT-710 and FT-991A menus are their own too, so menu items only load into the same model.
