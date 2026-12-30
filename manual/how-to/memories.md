# Use radio memories

There are two separate sets of memories, and it helps to keep them apart:

- **The radio's own memory channels** — the ones you see on the front panel. The radios YWC supports have **99** of them (channels 001–099). YWC only touches these when you press Import or Export ([Importing from the Radio](#importing-from-the-radio), [Exporting to the Radio](#exporting-to-the-radio)).
- **YWC's memories** — a list the app keeps on your PC in `memories.json`, independent of the radio. It holds up to **1,000** memories, each with a label and, if you want, the full receiver setup ([Memories Editor](#memories-editor)). Recall any of them at a click from the floating Mem panel (see [Memory Panel](#memory-panel)).

So a full import from the radio fills 99 of YWC's 1,000, and you can keep adding your own beside them. This section is about YWC's list.

## What the radio keeps, and what YWC keeps

**A memory saved in the radio holds only part of your setup. A memory saved in YWC holds much more.** This matters when you choose where to save, and when you export to the radio: everything in the second list below stays on your PC and never reaches the radio.

**The radio's own memory channel**, as the CAT commands YWC uses to read and write it see it, holds:

| Kept in the radio | Notes |
|---|---|
| Frequency | To the hertz |
| Mode | LSB, USB, CW-U, DATA-U, FM and so on |
| Clarifier offset, and RX and TX clarifier on or off | |
| CTCSS tone setting and repeater shift | For FM. YWC doesn't keep these: Import leaves them out, and Export writes tone off and simplex |
| Tag (the channel's name) | Not read or written on the FTDX3000 and FTDX1200, so YWC labels their channels CH001, CH002 and so on |

Saving with the radio's own **V►M** button stores the frequency, mode and "status", in Yaesu's words. The radio's manual doesn't say what "status" covers. Whatever else it keeps, the CAT commands can't read or write it, so YWC can't see it or copy it.

**A YWC memory** - saved with **Save to Mem**, the Memories editor or a memory bank - holds:

| Kept in YWC | |
|---|---|
| Label | Up to 12 characters, shown on the tile. It goes to the radio as the tag |
| Frequency, mode, clarifier offset, RX and TX clarifier | The same as the radio |
| Channel number (Ch) | Which radio channel it came from or goes back to |
| Antenna | 1, 2 or 3 |
| IF Width | The filter width |
| IF Shift | −1000 to +1000 Hz |
| Roofing filter | Not on the FTDX10 or FT-710 |
| Noise blanker | On or off, and its level |
| Noise reduction (DNR) | On or off |
| AGC | Off, Fast, Mid, Slow or Auto |
| Transmit power | In watts |
| Notes | Free text, up to 100 characters |
| Its place in the list | The order of the tiles |

Clicking a YWC memory sets the radio to all of these that you have filled in, and leaves the rest as they are ([Memories Editor](#memories-editor)). Memory banks keep every field too ([Memory Banks](#memory-banks)).

So:

- **Export to Radio** writes the label, frequency, mode and clarifier. The antenna, IF width and shift, roofing, NB, NR, AGC, power and notes stay in YWC.
- **Import from the radio** brings in the tag, frequency, mode and clarifier. The extra fields of an imported memory are empty until you fill them in, or until you save the same frequency again with **Save to Mem**.
- To keep a full setup - "20 m FT8 on antenna 2, 2.4 kHz filter, AGC Slow, 25 W" - save it in YWC, not in the radio.

## Memory Panel

The **Mem** button in the toolbar (bold black text) opens a floating memory panel showing all your saved memory channels as clickable tiles. Each tile shows the label, frequency, and mode. **Click a tile to QSY VFO A to that frequency** — and any of the memory's saved advanced settings (mode, AGC, NB, NR, power, IF Width, IF Shift, antenna, roofing filter) are sent to the radio at the same time. Fields that aren't set in the memory are left as-is on the radio.

![Floating memory panel with the Banks dropdown open — tile grid on the left, banks list on the right, plus the Import and Export buttons across the top](../pictures/Memories_Floating_Panel.png)

The panel is non-modal — it stays open while you use the rest of the app. Drag the title bar to reposition it anywhere on screen. Its position is remembered between sessions. Press **Esc** to close it.

**The toolbar at the top of the floating panel** carries:

- **Import (Replace)**, **Import (Add)**, **Export to Radio** and **Export to Radio (Add)**: the same as the buttons on the Memories page ([Importing from the Radio](#importing-from-the-radio), [Exporting to the Radio](#exporting-to-the-radio)). Buttons your radio can't use are hidden; the FTX-1, for example, has no Export.
- **Save VFO-A** and **Save VFO-B** (**Save MAIN** and **Save SUB** on a radio with two receivers): save that VFO as a new memory.
- **Save to Bank…**: saves the memories you have now as a bank. Type a name; if a bank already has that name you are asked before it is replaced.
- **New bank…** and **Edit bank…**: make or change a bank by ticking the channels to have in it. See [Making a bank by ticking channels](#making-a-bank-by-ticking-channels).
- **Scan**: tunes to each memory in your list and stops on the first with a signal; press it again (**Stop scan**) to stop. The list beside it sets the stop level. See [Scanning Your Memories](#scanning-your-memories).
- The **Banks** dropdown.

The messages after an Import or Export appear at the right of the toolbar, and wrap onto a second line when they are long.

![Floating memory panel toolbar — Import, Export to Radio, Save VFO, Save to Bank and the Banks dropdown](../pictures/Memories_Banks_Bar.png)

**Right-click any tile** to get a context menu with **Recall**, **Rename**, **Change Mode** and **Delete** — quick edits without having to open the full editor:

![Right-click context menu on a memory tile showing Recall, Rename, Change Mode and Delete options](../pictures/Memories_Tile_Closeup.png)

**Save to Mem button** — A **Save to Mem** button sits directly below the Filter Function Display on both the VFO A and VFO B panels. Click it to save the current VFO frequency, mode and all advanced settings as a new memory. A label input box appears — type a name (up to 12 characters) and press Enter or click Save. The new memory appears immediately in the floating panel.

![The Save to Mem button on a VFO panel, directly below the Filter Function Display and above the QMB row](../pictures/QMB_Button_Placement.png)

**Banks dropdown** — a **Banks** dropdown sits in the floating panel's toolbar alongside the Import and Export buttons. The first entry is always **📥 YWC Starter Bank (built-in)** — the bundled set of common watering-hole memories shipped with the app ([Memory Banks](#memory-banks)). Below that, any banks you've saved yourself appear ([Exporting to the Radio](#exporting-to-the-radio)). Select any entry and you are asked first, because loading a bank replaces the memories you have now with the bank's. Say yes and the tiles refresh. The dropdown resets to its placeholder after loading.

**Same controls everywhere.** The Memories window on the Radio page (`/radio`) and the memory panel in the Experimental UI have the same controls: Import and Export to the radio (on the Radio page, the **RADIO** card; each button needs two presses, the second one marked **SURE?**), saving each VFO, Save to Bank and loading a bank. The RTTY Contest page's **MEM** key only tunes to a memory and opens the editor.

For full memory management — editing labels and frequencies, reordering, importing from and exporting to the radio, and memory banks — see [Use radio memories](#).

## Memories Editor

Access the full memories editor from **Memories** in the navigation bar.

![The full Memories editor page — Memory Banks bar at the top, Radio Channels bar, ADIF import card, advanced-fields toggle, and the editable memory table](../pictures/Memories_Editor_Page.png)

The editor shows all your saved memories in a table. For each memory you can edit:

| Field | Description |
|-------|-------------|
| Ch | The radio memory channel (1-99) this memory came from or goes to. Filled in by Import; leave it blank and Export puts the memory in the first free channel |
| Label | Name shown on the memory tile (up to 12 characters) |
| Frequency (MHz) | Frequency in MHz, e.g. 14.074 or 145.2125. VHF and UHF work here too, up to 470 MHz *(new in v2.5.8-pre33; before that, one memory above 75 MHz stopped **Add Memory**, **Save** and the trash icon from working)* |
| Mode | Operating mode (LSB, USB, CW-U, DATA-U, FM, etc.) |
| Clarifier (Hz) | Clarifier offset in Hz |
| RX Clar | Whether the RX clarifier is enabled |
| TX Clar | Whether the TX clarifier is enabled |

**Advanced fields** — tick the **Show advanced fields** toggle at the top of the editor to reveal extra columns:

| Field | Description |
|-------|-------------|
| Ant | Antenna selector (1, 2, 3) |
| IF Width | The SH command code for the desired filter width |
| IF Shift | IF shift in Hz, range −1000 to +1000 |
| Roofing | Roofing filter code (e.g. 7 = 3 kHz on FTdx101). Ignored on FTdx10/FT-710 |
| NB | Noise blanker on/off |
| NB Lvl | Noise blanker level, 1–20 |
| NR | Digital noise reduction (Off / On) |
| AGC | AGC mode (Off / Fast / Mid / Slow / Auto) |
| Power | Transmit power in watts |
| Notes | Free-text notes, up to 100 characters |

**Each advanced field is applied on recall only if you have set a value.** Leave any field blank and the radio's current value for that setting is left alone. This means you can save a memory that only changes frequency and mode (the simple use case), or one that fully configures the radio (e.g. "20m FT8" with antenna 2, IF Width 8, DNR on, 50 W, AGC Auto).

> **Important:** Advanced fields are **kept by YWC only**, in `memories.json` on your PC. The radio's own memory channels can't hold them, so Export to Radio writes only the label, frequency, mode and clarifier. See [What the radio keeps, and what YWC keeps](#what-the-radio-keeps-and-what-ywc-keeps).

Click **Save** to save all changes. Click **Add Memory** to append a blank row. Click the **trash** icon on any row to delete that memory.

**Putting the list in order.** The order of the rows in the editor is the order everywhere else: the Mem panel tiles on the main page, and, for memories with no radio channel in the **Ch** column, the order they go to the radio ([Exporting to the Radio](#exporting-to-the-radio)). Two ways to change it:

- Click the **Ch**, **Label**, **Frequency** or **Mode** column heading to sort the whole list by that column; click it again to reverse the sort. Sorting by Mode keeps each mode's memories in frequency order.
- The three buttons at the right of each row move that memory **to the top**, **up one** or **down one**.

Either way the row numbers change as you go and the message above the table says what you did - and reminds you that the new order is only kept when you press **Save**. Reload without saving and the list goes back to how it was.

> **If Save gave you a blank page reading `HTTP ERROR 400`** on a version before the fix for [discussion #167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167): that was a limit in the web framework, not anything you did. The page sends every memory in one form, twenty fields per row, and the framework refused any form with more than 1,024 fields - which worked out at 52 memories, so anyone who had imported a reasonably full radio could not save a single label change. The limit now allows 1,000 memories. If you still see it on a current version, reload the page and press Save again: a page left open for a very long time can show the same error for a different reason, and a reload cures that one.

The **Pop Out** button opens the Memories page in a new browser tab — useful if you want to edit memories on a second monitor while the main control panel is open in the first.

**Save to Mem button** — When you click "Save to Mem" on a VFO panel, the app captures the **full live state** of that VFO at the moment you clicked it: frequency, mode, antenna, IF width and shift, roofing, NB/NR/AGC, and power. The memory is added with all advanced fields populated. Edit the label later from the Memories page.

## Importing from the Radio

The radio's built-in memory channels can be read into the app using the **Import** buttons at the top of the Memories page.

| Button | What it does |
|--------|-------------|
| **Import (Replace)** | Reads the radio's memory channels (001–099, and the PMS channels on radios that have them) and replaces ALL app memories with what is found. Your existing app memories are lost. |
| **Import (Add)** | Reads the radio's memory channels (001–099, and the PMS channels on radios that have them) and adds them to your existing app memories without deleting anything. A channel whose frequency and mode are already in your list is left out, so pressing it twice doesn't make a second copy. The message after the import says how many were left out. |

Import reads up to 117 channels and takes up to 30 seconds. A progress indicator is shown while it runs. Channels that are empty on the radio are skipped automatically. Each imported memory keeps its radio channel number in the **Ch** column, so exporting it again puts it back on the same channel ([issue #678](https://github.com/mm5agm/Yaesu_Web_Control/issues/678)). Before that fix the channel number was dropped, and an import followed by an export packed the memories together from channel 001 - on the FT-991A, which groups its channels in fixed ranges (01-19, 20-39 and so on, menu 034 MEM GROUP), that moved them into different groups. Once it has finished, reload the page to see the imported channels in the table; you can then edit their labels and save as normal (before the fix for [discussion #167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167), Save failed outright once the table held more than about fifty memories - see [Memories Editor](#memories-editor)).

> **Note:** Importing does not affect the radio — it only reads from it.

## Importing from ADIF

If you already keep a list of favourite frequencies in Log4OM (or any other logger that exports ADIF), you can bring them into YWC as memories without retyping. On the Memories page there is an **ADIF import** card with a single **Import from ADIF…** button.

![The ADIF import card on the Memories page](../pictures/Memories_ADIF_Import.png)

**What gets imported.** YWC reads every QSO record in the file and creates one memory per **unique combination** of frequency and mode. So if you've logged a thousand QSOs on 14.074 MHz FT8, you get just one memory called "14.074 DATA-U" — not a thousand duplicates.

**How modes are translated.** ADIF stores modes as a flat list (FT8, FT4, CW, SSB, RTTY, USB, LSB, AM, FM, etc.) but doesn't always specify upper/lower sideband for CW, RTTY or digital modes. YWC picks the convention most operators use:

| ADIF mode | YWC mode |
|---|---|
| USB / LSB / AM / FM | same |
| CW | CW-U |
| RTTY | RTTY-L |
| FT8 / FT4 / PSK / PSK31 / JT65 / JT9 / JS8 / MFSK / DATA / DIGITALVOICE | DATA-U |
| anything else | USB |

If a record has no frequency it's skipped silently — most loggers always include FREQ, but some legacy ADIF dumps don't.

**Duplicates are skipped.** Each new memory gets a label like `14.074 DATA-U` (frequency in MHz to three decimal places, then the mode). Before saving, YWC checks the existing memory list — if a memory with the same label already exists, the import skips it. This means **re-importing the same ADIF file is safe**: nothing is duplicated.

**Advanced fields are not imported.** ADIF doesn't carry IF Width, AGC, NB level, power, antenna selection, etc. Imported memories leave those fields empty, so recalling one of them tunes the radio and sets the mode but otherwise leaves the radio's current settings untouched. You can edit imported memories afterwards to add advanced fields if you want.

**Typical use case:** export your last six months of QSOs from Log4OM as ADIF, import here, get a memory bank of every frequency you've actually used recently — great as a starting point for a new contest list or as a personal "watering holes I care about" set.

## Exporting to the Radio

| Button | What it does |
|--------|-------------|
| **Export to Radio** | Writes each app memory to its own radio channel (the **Ch** column). Memories with no channel go into the channels your list doesn't use, lowest first. Whatever was in a channel that gets written is overwritten. |
| **Export to Radio (Add)** | Reads the radio to find its empty channels and writes only into those. A memory whose own channel is empty goes there; the rest fill the other empty channels, lowest first. Channels in use on the radio are not touched. A memory the radio already has, with the same frequency and mode, is not written again, so Import followed by Export to Radio (Add) doesn't make a second copy of every channel. The message after the export says how many were left out. |

> **Warning:** Export to Radio (Replace) overwrites every channel it writes to. Channels it doesn't write to are left as they were - it does not clear them. Import the radio first, or back it up, if there is anything on it you want to keep.

> **Close the radio's memory list first.** While the radio shows its memory channel list (opened with [V→M]), it refuses memory writes from YWC. Export then reports "The radio refused channels ...". Press [V→M] briefly to go back to the normal screen and export again. Tested on the FTdx101MP; other models may do the same. YWC can't tell from the radio whether the list is open, so it can't warn you first.

### PMS channels

On radios with programmable memory scan (PMS) channels, YWC numbers them 100 to 117 in the **Ch** column: 100 is P-1L, 101 is P-1U, and so on up to 117, which is P-9U. Import reads them, and Export writes a memory into one only when you put that channel number on it; memories without a channel never go there. The FT-991A, FTDX5000, FTDX3000, FTDX1200, FTdx101MP/D, FTdx10 and FT-710 have them. The FTX-1 isn't covered yet. PMS reading and writing has been tested on the FTdx101MP only.

> **Versions before the fix for [issue #678](https://github.com/mm5agm/Yaesu_Web_Control/issues/678):** Export to Radio (Add) checked each channel with the wrong command, so it could see channels in use as empty and overwrite them. Don't use it on those versions if the radio holds memories you want to keep.

The radio has 99 memory channels (plus the PMS channels, which only take memories that name them) and YWC can hold 1,000 memories, so if your list is longer than the radio, both Export buttons write what fits and report how many memories had no room. Memories with a channel number get their channel - with Export to Radio (Add), only if it is empty - and if two claim the same one, the higher one in the list wins and the other is treated as having none. Memories without one fill the rest in list order. To choose which go, give them channel numbers, or put them at the top of the list - sort by a column heading or use the row buttons ([Memories Editor](#memories-editor)) - and press **Save** before you export.

## Scanning Your Memories

**Scan** (on the Memories page and the Memory Panel toolbar) and **M▸SCAN** (on the new radio panel) scan your memory list in YWC. YWC tunes the radio to each memory in turn, listens for a second (or the time you choose), and stops on the first memory with a signal. Press the button again (**Stop scan**, or **M▸SCAN**) to stop. Scanning only receives; it never transmits.

On the new radio panel the settings are in the **MEMORIES** window, in a part of its own called **M▸SCAN**: **WHAT TO SCAN**, **WHEN TO STOP**, **LISTEN FOR** and **ON A SIGNAL**, with **START SCAN** above them. The **M▸SCAN** key on the main display starts and stops the same scan with the same settings, so once they are set you don't need the window open. The lists described below are the same ones *(new in v2.5.8-pre33; before that they were under the **SCAN** and **RESUME** keys)*.

- **The stop level.** The list beside the button sets how strong a signal must be to stop the scan, from **S1** to **S9+20**. YWC reads the S-meter, so the radio's squelch doesn't matter. Set it above the band noise: if the scan stops on noise, choose a higher level. Your [S-meter calibration](calibrate-meters.md#calibrating-the-s-meter-receive) is used, so the level matches the meter you see.
- **One loud reading isn't enough.** The signal has to reach the level on two readings in a row, so a burst of static doesn't stop the scan.
- **How long it listens.** The next list sets how long YWC listens on each memory: **half a second**, or **1, 2, 3** or **5** seconds *(new in v2.5.8-pre32; half a second is new in v2.5.8-pre33)*. It starts at 1 second. Half a second gets round a long list sooner, but may miss a signal. A longer time gives a signal that comes and goes more chance to stop the scan. The scan then takes longer to go round: 20 memories at 3 seconds take over a minute. You can change it while a scan is running. On the radio panel it is **LISTEN FOR**. It doesn't affect the radio's own scans.
- **Frequency and mode only.** Each step sets the frequency and the mode on the receiver you're using. It doesn't change the antenna, filter or clarifier. Click the memory where the scan stopped to recall it in full.
- **What happens on a signal.** The next list chooses it, for your list and for a bank *(new in v2.5.8-pre30)*. **Stop on a signal** ends the scan there, as before. **Go on after 5 s** stays five seconds, then moves on. **Go on when the signal has gone** stays until there has been no signal for about 3 seconds, so gaps in speech don't move it on. You can change it while a scan is running. On the radio panel it is **ON A SIGNAL**. It is separate from the radio's own **Scan resume** below.
- **To carry on**, press **Scan** again. The scan starts from the memory after the one where it stopped.
- **The scan stops by itself** if the radio transmits, if you tune the radio away from the memory, or if the radio disconnects. The message under the buttons says why it stopped.
- The scan uses your list in YWC, not the memory channels on the radio, and you need at least two memories with a frequency.

### Scanning a bank

The scan doesn't have to use the memories you have now: it can scan one of your saved [memory banks](#memory-banks) instead, without loading it. Your memories stay as they are. This is handy when your list runs from 80 m to 6 m and holds SSB, data and AM channels, but you only want to scan a few of them: make a bank for each set you scan, such as "Scan HF" and "Scan 6m".

1. Make the bank: press **New bank…**, tick the channels to scan, and save it. See [Making a bank by ticking channels](#making-a-bank-by-ticking-channels).
2. Choose it in the list beside **Scan**: **Scan my memory list**, or **Scan bank:** and the bank's name. Until you have saved a bank, the list says that none is saved yet. On the radio panel, the banks are in the **MEMORIES** window, in the **M▸SCAN** part, under **WHAT TO SCAN**.
3. Press **Scan** (**M▸SCAN** on the radio panel). The message says **Scanning bank** and the bank's name.

Everything else works as for the memory list: the stop level, two readings in a row, and carrying on from where it stopped. A bank holds copies of memories, so changing a memory in your list doesn't change its copy in the bank: add it to the bank again.

### Going to a memory by its number

*New in v2.5.8-pre39.* On the new radio panel you can go straight to a memory in the list that **M▸SCAN** is using. Press **ENT** in the box of the receiver you're using. The keypad opens on **CHANNEL** and names the list, for example "M▸SCAN is using bank Scan 6m. Type a place in it, 1 to 7." Type the number and press **ENTER**.

- **What the number counts.** It is the memory's place in your memory list, or in the bank being scanned, counting only memories that have a frequency. So 5 is the fifth one the scan visits.
- **The scan stops there.** Press **M▸SCAN** to carry on from the memory after it.
- **When it applies.** It works while the scan is running, and after it stops until you tune away or press **V/M**. After that, a number is one of [the radio's own channels](../reference/radio-panel.md#channel-on-the-ent-keypad) again.
- **Step through the list.** **◂M.CH** and **M.CH▸** go to the memory before or after the one you are on, and round again at the ends. The scan stops there. To step through the radio's own channels again, press **V/M**, or tune away. *New in v2.5.8-pre41: before that, these keys always went to the radio's own channels.*
- **See the number.** While the scan runs, and after it stops, the VFO box shows the place it is on, such as **SCAN 3**. It is the same number you can type *(new in v2.5.8-pre40)*.
- To type a frequency instead, press **FREQ** first.
- It works on the radios whose keypad has the **CHANNEL** key.

### The radio's own scans

On the FTdx101MP, FTdx101D, FTDX10, FT-710 and FT-991A the stop-level list also has the radio's own scans, under **The radio's own scan**. Choose one and press **Scan**. They are the same scans as on the radio's front panel:

- **Memory scan** scans the radio's memory channels (1 to 99). YWC puts the radio in memory mode first if it's on the VFO, and starts from channel 1 if it's on a PMS channel.
- **VFO scan up** and **VFO scan down** sweep the VFO up or down the band. YWC puts the radio on the VFO first if it's in memory mode.
- **PMS scan (P-1L to P-1U)** sweeps between the two frequencies stored in P-1L and P-1U. Both must be stored on the radio: if P-1U is empty the radio scans the ordinary memories instead, so YWC stops it and says so.

The **Scan resume** list beside it sets what the radio does when it finds a signal: **pause while the signal lasts**, or **go on after 5 s**. It is the radio's menu item MIC SCAN RESUME, so it changes the front-panel scan too, and it stays set.

- **The message under the buttons** shows the channel or frequency as the radio scans.
- **MIC SCAN is handled for you.** The radio refuses to scan at all, from the front panel or from YWC, while the menu item MIC SCAN is set to DISABLE. YWC reads it, turns it on for the scan, and puts it back when the scan ends.
- **The radio decides where to stop**, using its squelch and its own scan settings. In SSB and data modes it slows down on a signal rather than stopping.
- Press **Stop scan** to stop. If the radio transmits or disconnects, YWC stops the scan. If the radio stops by itself, the message says so. The radio stays where the scan stopped, in memory or VFO mode.
- Classic, Experimental and the new radio panel all have these scans. On the radio panel they are under the **RADIO SCAN** key, and what they do on a signal is at the bottom of the same list ([Radio Panel](../reference/radio-panel.md)).

## Memory Banks

Memory banks let you save the current memory list under a name and reload it later. This is useful if you use different sets of memories for different operating scenarios — for example a "Daily" bank for regular operating and a "Contest" bank with contest-specific frequencies.

The **Memory Banks** bar appears at the top of the Memories page.

**Saving a bank:**

1. Set up your memories as you want them (add, edit, import from radio, etc.) and click **Save** on the editor form.
2. Click **Save As…** in the Memory Banks bar.
3. Type a name for the bank (e.g. "Contest") and click OK.
4. If a bank with that name already exists, you are asked to confirm overwrite.

The bank is saved immediately. Your current working memories are unchanged.

**Loading a bank:**

1. Select a bank from the dropdown.
2. Click **Load**.
3. Confirm the prompt — the current memory list is replaced with the bank contents and the page reloads.

### Making a bank by ticking channels

This is the easy way to make a bank for scanning. It works in the **Memory Panel** (Classic and Experimental) and in the **MEMORIES** window of the radio panel.

1. Press **New bank…**.
2. Type a name for the bank.
3. Tick the channels to have in it. You can press anywhere on a line. **Tick all** and **Untick all** are there for long lists.
4. Press **Save**. If a bank already has that name, you are asked before it is replaced.

The bank is then in the list beside **Scan**.

To change a bank later, press **Edit bank…**. Its channels are at the top of the list, already ticked, with the rest of your memories below. Untick what you don't want, tick what you do, and press **Save**. On the radio panel, choose the bank under **BANK** first.

The same window also does these:

- **Rename the bank:** type a new name over the old one, then press **Save**. A name another bank already has is refused.
- **Put it in frequency order:** tick **Put the bank in frequency order**, then press **Save**. The scan follows the bank's order. Channels you add later go on the end, so tick it again after adding some. This one works for a new bank as well.
- **Delete the bank:** press **Delete bank**, then **Yes, delete it**. It can't be undone.

If a bank is being scanned when you rename or delete it, the scan stops. Start it again.

Neither one loads the bank or changes your memories.

### Adding one memory to a bank

You can copy a single memory into a bank without loading the bank:

- In the **Memory Panel**, right-click a memory, choose **Add to bank…**, and pick the bank.
- In the **MEMORIES** window of the radio panel, right-click a memory under **CHANNELS** (or press **CHANGE…**, then the memory), choose **Add to a bank…**, and pick the bank.
- **M.STORE** on the radio panel puts the receiver you're using into a bank in the same way.

The copy goes on the end of the bank. If it is the bank you have loaded, it is added to your memories as well.

### Taking one memory out of a bank

In the Memory Panel, open the **Banks…** list, choose **Show a bank's entries…**, and pick the bank. Its memories are listed without loading it; press **✕** beside one to take it out of the bank. If it is the bank you have loaded, the matching memory in your list goes too.

**Renaming a bank:**

1. Select the bank from the dropdown.
2. Click **Rename…**, type the new name and click OK.

**Deleting a bank:**

1. Select the bank from the dropdown.
2. Click **Delete** and confirm.

Deleting a bank does not affect your current working memories.

Banks are stored in `%APPDATA%\MM5AGM\Yaesu Web Control\memory-banks.json` and are not affected by importing from or exporting to the radio.

A bank holds every field of every memory, advanced fields included. Before the fix on 2026-09-20 loading a bank kept only label, frequency, mode and the clarifier settings, so the antenna, IF width and shift, roofing, NB, NR, AGC, power and notes captured by **Save to Mem** were quietly dropped every time a bank was loaded. A bank saved with an older version still has those fields in the file - they were saved, just not loaded - so loading it again with the current version brings them back.

## YWC Starter Bank

YWC ships with a built-in **starter bank** of common watering-hole memories — pre-populated, region-aware, and ready to load with one click. New users get a useful set of memories without having to type in every FT8 frequency by hand; experienced users can pick and choose which entries to keep.

![Floating Mem panel with the YWC Starter Bank loaded — every common watering-hole frequency for the current region in one bank](../pictures/Memories_Starter_Bank_Loaded.png)

**What's in it (typical entry counts vary slightly per region):**

- FT8 calling frequencies on every band from 160m to 6m (plus 4m in Region 1)
- FT4 calling frequencies for all bands where FT4 is active
- 60m channels — five fixed USA channels for Region 2, or the WRC-15 secondary allocation for Region 1
- SSB DX windows and general SSB calling — region-specific (Region 1 uses 14.195 for DX, Region 2 uses 14.230, etc.)
- CW DX windows on every band
- RTTY centres
- The NCDXF/IBP beacon sub-band on 10m
- 10m FM (29.600) and 6m SSB

Each entry has sensible defaults for AGC, NB, NR, and power — for example, FT8 entries set AGC to **Slow**, NB **off**, NR **off**, Power **25 W**. SSB entries use AGC **Mid** and 100 W; CW uses AGC **Fast**. Radio-specific fields (IF Width, IF Shift, Roofing filter, Antenna selection) are deliberately left blank so your existing per-band memory and your own preferences take effect.

**Loading the starter bank.** The starter bank appears as a permanent entry at the top of the **Banks** dropdown — labelled **📥 YWC Starter Bank (built-in)** — both on the main page (in the floating Mem panel) and on the full Memories editor page. Loading it works exactly like any other Memory Bank ([Exporting to the Radio](#exporting-to-the-radio)): selecting it loads the bank's contents into your working memory list, replacing whatever is there. The new entries then appear in the Mem panel as clickable tiles — click any tile to QSY VFO A to that frequency with all its saved settings, or use the Memories editor to change labels, edit fields, delete entries you don't want, etc.

On the **Memories editor page** a confirmation dialog appears before the load (same as for other banks). On the **floating Mem panel** the load happens immediately on dropdown change (also the same as for other banks).

**The built-in starter bank cannot be deleted** — its **Delete** button on the Memories editor is greyed out when the starter bank is selected. If you accidentally delete some of its entries from your working memories, just select the starter bank again from the dropdown and reload — your missing entries come back. (Any other customisations you've made since the previous load are replaced too, so save your work as a named bank with **Save As…** first if you want to preserve it.)

**Region awareness** — the starter bank entry shows the same name regardless of region, but the data loaded depends on the Band Plan in **Settings → [Radio Connection](../reference/settings.md#radio-connection)**. Setting it to Region 1 loads `starter-bank-region1.json` (40 entries including 4 m), Region 2 loads the Americas bank with the five USA 60m channels, and so on. To switch regions, change the Band Plan in Settings, click **Save Settings**, then return to the Memories page or Mem panel and reload the starter bank — you'll get the new region's data.

**Editing freely** — once a starter entry is in your memory list, it's just an ordinary memory. Edit the label, change the power, add notes, delete it — anything you can do with a Save-to-Mem memory you can do with a starter entry. The starter bank file itself is read-only and shipped with the app, so your edits never affect what other users see; you can always click **Add Missing** to restore the original entry if you change your mind.

**Where the files live** — the starter banks are in `wwwroot/data/starter-bank-*.json` inside the install folder. They're plain JSON; if you want to look at the source data or contribute corrections, the format is one object per entry with frequency in Hz, mode, and the same advanced-field set the in-app memories use.

**Splitting the starter bank into themed banks.** The full starter bank is a mixed bag — FT8, SSB, CW, RTTY, FM and beacons all in one list. If you'd rather have **separate banks per mode** so you can load just FT8 frequencies on a contest weekend, or just CW for a quiet evening, click **Create themed banks…** on the Memory Banks bar. YWC reads the current region's starter bank and writes the contents out as up to six named banks:

![Create themed banks confirmation dialog — names the six banks that will be created (FT8 / FT4 / CW / SSB / RTTY / FM) and confirms existing banks of the same name are left alone](../pictures/Memories_Create_Themed_Banks_Dialog.png)

| Bank | Contains |
|---|---|
| **FT8** | Every entry whose label includes "FT8" — typically 1.840 / 3.573 / 5.357 / 7.074 / 10.136 / 14.074 / 18.100 / 21.074 / 24.915 / 28.074 / 50.313 MHz, plus 70.154 MHz in Region 1 |
| **FT4** | Every "FT4" entry on the bands where FT4 is active |
| **CW** | Every entry whose mode is CW-U or CW-L (the band-edge CW DX windows, plus the 10m beacons sub-band) |
| **SSB** | Every USB/LSB entry that isn't already in FT8/FT4 (i.e. the voice SSB calling and DX windows) |
| **RTTY** | Every RTTY-L / RTTY-U entry |
| **FM** | Every FM entry (typically 10m FM at 29.600 MHz) |

Themes that come out empty for your region are quietly skipped. If any of the themed names clash with banks you've already created (e.g. you've hand-built your own "FT8" bank), YWC asks before overwriting them — say "no" and your custom bank is left alone.

Once created, these banks appear in the **Banks** dropdown just like any user-saved bank. Loading "FT8" replaces your working memories with the FT8 entries; loading "SSB" replaces them with the SSB entries; etc. You can edit, rename, or delete them like any other bank, and re-running **Create themed banks…** is safe — it won't touch anything that already exists unless you tell it to.
