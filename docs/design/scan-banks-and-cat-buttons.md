# Scan banks and CAT buttons

Asked for by Bruce VK2RT (email, 2026-12-22/23), agreed by Colin 2026-12-22.
He has stopped using Flrig and wants two things it gave him.

What Bruce agreed:

- **Scan banks:** at least two, and he chooses which one to scan.
- **CAT buttons:** a button only sends its CAT commands. He names each button.
  `20m:` band lines work as in the RTTY setup now. Anything that could transmit
  or write over memories is refused.
- **How many:** up to 24 buttons, like Flrig. On the Radio page, a row of about
  12 under Windows, with a pop-out for the rest. On RTTY Contest, a button next
  to MEM that opens the list.
- Flrig's shift-click second command was not promised at first. Added
  2026-12-24: `Second` on each button, sent by Shift+click, right-click or a
  long press (`POST .../send?second=true`), with the same checks as the first
  at save and at press. The CAT BUTTONS window also got ⇱ WINDOW.

## 1. Scan banks

### Plan: any saved bank can be scanned

YWC already has named memory banks (`MemoryBankService`, memory-banks.json).
I won't add a fixed "Scan" bank. The scan instead lets you choose **the memory
list or any saved bank**. Bruce makes banks such as "Scan HF" and "Scan 6m"
and copies memories into them. That gives him as many scan banks as he wants,
with no new kind of bank.

This differs from what Colin's email to Bruce described (one built-in bank
called Scan). It does what Bruce asked for, more simply.

### Changes (core, so IWC gets them too)

- `MemoryBankService.GetBank(name)` returns copies of one bank's entries, or
  null.
- `MemoryListScanner.Start(int thresholdRaw, string? bank = null)`. With
  `bank` null, `Scannable()` is the working list, as now. With a bank name it is
  `GetBank(bank)`, read again on each step so edits take effect. The bank is
  never loaded, and the working list isn't touched.
  - `ListScanStatus` gets `Bank`.
  - The resume point is kept per source (a bank id and the list id are
    different numbers).
  - "The scan needs at least two memories" names the bank.
- **Add to bank from any memory:** at present only M.STORE (VFO to bank) can
  add to a bank. Add:
  - `POST api/memory/{id}/to-bank/{bank}`, which uses `AddToBankAsync` (it
    already copies and gives a new id);
  - an "Add to bank…" item on each memory row's menu in `memories.js`.
- **Remove from a bank without loading it:** add `RemoveFromBankAsync(name, id)`
  and `DELETE api/memory/banks/{bank}/entries/{id}`. The bank picker on the
  Memories page gets "Show entries", a read-only list with ✕ on each row.
- **Picking the source:** `list-scan.js` adds a source choice (Memory list, then
  each bank name) to the scan menus: the SCAN key's long-press menu, the
  Memories window and the Memory page. The choice is kept in localStorage, as
  the S level is. `ScanRequest` gets `Bank`.

As Colin told Bruce: banks hold copies. Editing a memory in the main list
doesn't change its copy in a bank.

## 2. CAT buttons

### Settings

- New setting `CatButtons`: a list of up to 24 `{ Name, Commands }`, saved in
  appsettings.user.json like the other settings.
- New Settings card "CAT buttons" (Radio tab, its own Save, `PUT api/cat-buttons`,
  not part of the Settings form): 24 rows, each a name box and a commands
  textarea in the RTTY setup's format (`;`-separated, lines may start `20m:`).
  - Empty rows are not shown as buttons.
  - On save, each row is checked with `RttySetupCat.For`. Any refused command
    is named there and then, so a bad button can't be saved.
- **The RTTY setup box and CAT SET stay as they are.** They also hold the
  per-band width memory (`RttyTunerModeService`). Folding them into the buttons
  would risk Bruce's #250 behaviour for little gain. "Import Flrig buttons" is
  not planned.

### Sending

- `POST api/cat-buttons/{n}/send`:
  - the band is the radio's current band, worked out on the server from VFO A,
    so every page gets the same lines;
  - it uses `RttySetupCat.For(commands, band)`: all-band lines, then that
    band's;
  - it is refused whole if any command is refused, if the radio is
    transmitting, or if CAT is down;
  - commands are sent without waiting for a reply, then PC, FA, FB, MD, SH and
    IS are read back, as RTTY `SendSetup` does now. That read-back moves into
    a shared helper that both use.
- The blocklist stays `RttySetupCat.Refused` (TX MX VX KY KM PB LM AC AM BM MW
  MT QI PS). I checked Bruce's Flrig buttons: every command he uses passes it
  (VS NR MD EX RF PC ML SH LK SS FA).
- `GET api/cat-buttons` gives the names, and for each one whether it has a line
  for the current band. The current band's buttons are shown first or
  highlighted ("the one for the band the radio is on is selected first").

### Where the buttons appear

- **Radio page (both layouts):** a "CAT buttons" window in the Windows list
  (declared in `radio-panel-yaesu-windows.js`). It shows the first 12, and
  "MORE…" shows all of them in the same window; a later button with a line for
  the current band shows anyway. The JS is a new core module `core/js/radio-panel/cat-buttons.js`.
  It only knows the two endpoints, so IWC can reuse it.
- **RTTY Contest:** a CAT button next to MEM that opens the same list as a
  pop-up.
- **Classic and Experimental:** not in the first build. Bruce asked for the
  Radio page and RTTY Contest. They can follow later if asked.

## 3. IWC

- Scan banks come with the core sync. Done in the same pre-release if the IWC
  Memories page has the same bank picker: check before branching.
- CI-V buttons need their own parser and blocklist: hex bytes, and refusing the
  transmit (0x1C 00), memory-write (0x08/0x09/0x1A 00) and power-off commands.
  This is a later stage, once Bruce has tried the YWC version, unless Colin
  wants both together.

## 4. Tests

- Core: scan a bank without loading it, edits to a bank during a scan, resume
  per source, add to and remove from a bank, `GetBank` returning copies.
- YWC: the CAT button send is refused for TX/MW, during transmit and with CAT
  down; band lines choose the radio's band; settings validation; Bruce's Flrig
  commands all pass.
- JS: the source choice in list-scan, and button ordering by band.
- Not testable here: a real FTdx101D with Bruce's commands. On Colin's FTdx101MP
  only receive-side commands get tried (no PC changes over 25 W, no TX).

## 5. Order of work

1. Branch `feature/scan-banks` off develop: the core scan and bank changes,
   then a PR.
2. Branch `feature/cat-buttons`: settings, endpoint and the two UIs, then a PR.
3. Core sync to IWC (scan banks).
4. One pre-release carrying these and #698 (FT-710 span). Then tell Bruce and
   F1EZG.
