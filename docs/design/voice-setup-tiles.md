# Voice Setup tiles: plan for YWC and IWC

**Status:** plan, 2026-12-01. Phase 1 built in YWC 2026-12-01 (numbers, whole frequencies, modes and bands; grid size; Test this page; progress). Waiting for Colin's bench test.

**What it is:** a change to the Voice Setup page in [voice-setup-plan.md](voice-setup-plan.md). The 11-27 plan shows one command at a time. This plan shows a **grid of tiles**, one tile per word, coloured by how well that word works for the user. The user taps a tile, says the word three times, and the tile turns green or red. Numbers come first, then modes, bands and the other commands.

Everything in the 11-27 plan still applies unless this note says otherwise: the safety rules (§6), the progress file, the server endpoints, adopting other words with a clash check, and the later browser mic and text input.

---

## 1. What the tiles can and can't do

YWC and IWC use the Windows speech engine (SAPI, through `System.Speech`). Windows gives an app no way to feed the engine recordings of the user's voice. So a tile can't train the engine. What it can do:

1. **Test** each word for this user, this mic and this room, and show the result.
2. **Adapt** our word lists to what the engine actually hears from this user (§6).

That is option 1 from the 2026-12-01 discussion. Real training by example (saving the user's own recordings and matching against them) is parked. It might be added later for users whose speech the Windows engine can't handle.

---

## 2. The grid

- **The user picks the size.** Columns and rows, each from 1 to 6. Examples: 3 × 3 for Mike, 5 × 5 on a big monitor, 4 × 2 on a phone held sideways.
- New settings: `VoiceSetupGridColumns` and `VoiceSetupGridRows`, default 3 × 3. They're saved with the other settings and included in Backup & Restore.
- **Every cell is a word tile.** Navigation is not in the grid. A fixed bar below it has large **Back**, **Next** and **Page 2 of 4** buttons, and a **Grid size** button. A 3 × 3 grid therefore shows 9 words on each page.
- Tiles grow to fill the screen, so a 3 × 3 grid has big tiles and a 5 × 5 grid has smaller ones. The word text scales with the tile, with a minimum size. If the words would get too small, the page says so and suggests a smaller grid.
- Paging and scaling copy the FT8 Tiles page (`ft8-tiles-slots.js` `pageCount(perPage)`), moved to core so both pages share it.
- Every tile and button is a real button: Tab, Space and Enter work, so switch scanning, Grid 3 and Windows Voice Access ("click fourteen") can drive the page.

---

## 3. Tile states

Colour is never the only sign. Each tile shows a word and a symbol too, so a colour-blind user, or someone using a screen reader, gets the same information.

| State | Colour | Text on the tile | Meaning |
|---|---|---|---|
| Not done | Orange | "Not tested" | Never tested with this mic and language. |
| Keep going | Blue | … "Keep going" | 1 or 2 tries so far, all heard. Every try is saved as it happens, so the user can stop and come back (Colin 2026-12-01). Stop ends the try that's listening at once, and that try isn't saved. |
| Works | Green | ✓ "Works" | The last 3 tries all heard this word, and none heard a different word (Colin 2026-12-01). |
| Not heard | Red | ✗ "Not heard" | A try in the last 3 missed or heard a different word. It works again after 3 heard in a row. A tap offers "Try again" or "Other words" (§6). |
| Check again | Orange with a ! | ! "Check again" | Worked before, but recent live use suggests it no longer does (§5). |

Each tile also shows three small dots for the last three tries (green = heard, red = not heard, hollow = not tried yet), plus the word it heard instead if it got a wrong word: "heard: forty".

The screen reader label reads like this: "fourteen, works, 3 of 3 heard".

**Hear tries** (Colin, 2026-12-01). A bar button switches the tiles from testing to playback: a tap plays what the speech engine heard on that word's last try, so the user can tell a mic, noise or pronunciation problem apart. The clip is the engine's own audio for the try, matched or rejected. It's held in memory only (`VoiceSetupClipStore`, last clip per word, 100 at most), never written to disk, and gone after a restart. A try that heard nothing removes the word's clip. Clear results clears the clips too.

---

## 4. Testing a tile

1. The user taps a tile. It shows a large **Say "fourteen"** and a live mic level bar.
2. The page calls `POST /api/voice/setup/try` (from the 11-27 plan) three times in a row, with a short pause and a beep or spoken "again" between tries. Each try lasts up to 8 seconds.
3. Each try is tested against a grammar holding **all the words on that tile's page group**, not just the one word. That's how a near miss shows up ("fourteen" heard as "forty").
4. The tile shows the result. A **Test this page** button tests every orange or red tile on the page in turn, so a switch user doesn't have to select each one.

As in the 11-27 plan, `TryPhraseAsync` only recognises. **Nothing is ever sent to the radio from this page.**

---

## 5. Retraining

The user can retest at any time:

- **Tap a green tile.** It offers "Test again" and "Other words".
- **Test this page again** and **Test everything again**, on the bar.
- **A new mic or a new language** starts a fresh set of results, as in the 11-27 plan. Words already adopted are kept.

Automatic "Check again" (phase 2):

- When live listening rejects a recognition for low confidence, the voice service already logs the text it almost heard. Each word in that text gets one strike.
- A word with 3 strikes in 7 days turns its tile to **Check again**. A pass resets the strikes.
- The strikes go in the progress file. The Voice Setup page says how many words need checking, and so do the Settings → Voice section and the Diagnostics block, so the user knows to come back.

---

## 6. Adapting to the user

When a tile fails, the page can offer three fixes, in this order:

1. **Use what it heard.** If every try heard the same other word (the user says "fourteen" and the engine always hears "forty"), the page offers to accept that word as another way of saying fourteen. It's only offered if the clash check (11-27 plan, §4 `VoicePhraseClash`) finds that the heard word isn't already used for something else in the same place in a command. In the example, "forty" is already a band word and 40 is a whole-MHz value, so the offer is refused, with the reason given.
2. **Other words.** The suggestions and **Type your own** box from the 11-27 plan, Step 3. For example "oh" for zero, or "niner" for nine.
3. **A lower bar for this word (phase 2, maybe).** Today `MinConfidence` is 0.5 for every command. A word that is always heard correctly but at low confidence (say 0.40 to 0.49 on all three tries) could get its own bar, down to a floor of 0.40. This would never apply to transmit commands, never go below the floor, and only apply if no try heard a wrong word. It's a real risk (background noise firing a command), so it's left out of phase 1 and decided after bench tests.

Each adopted change goes through the normal pack save, so a snapshot is taken and Settings → Voice → Restore undoes it.

---

## 7. Page groups

### 7.1 Numbers (first)

**Tiles are words, not frequencies.** A frequency is spoken as words from a short list, so we test those words once each:

- Whole-MHz words, taken from the active pack's `SetFrequency.Mhz` phrases, split into single words: one to twenty, thirty, fifty, seventy, and so on. "Twenty one" doesn't need its own tile: once "twenty" and "one" work, so does "twenty one".
- The digit words in `FracDigits`: zero, oh, one to nine. Words already tested as whole-MHz words aren't repeated.
- The decimal word in `Point` (§7.2).
- The unit word in `Megahertz`.
- The start words in `SetFrequency.Triggers`: "tune to", "set frequency to".

For en-GB that's about 30 tiles: 4 pages at 3 × 3, 2 pages at 5 × 5.

The list comes from the pack, so it changes when the pack changes and every language gets its own list. Nothing is hard-coded per country or band.

**A last check: whole phrases.** Words that work alone can still fail in a run, so the numbers group ends with a short page of example frequencies, one tile each. The radio's own bands decide the examples (`RadioCapabilities`): for example "tune to fourteen point one two three megahertz", "tune to seven point zero seven four megahertz", and 2 m and 70 cm ones on radios that have them. This page is a test only. A failure points back to the red word tiles.

**A gap found while writing this.** The default `Mhz` list stops at 71. There's no 144 to 148 or 430 to 440, so a frequency can't be spoken on 2 m or 70 cm, which the FT-991A, FT-817, FT-847 and IC-9700 cover. That should be fixed in the pack whatever happens with the tiles. The pack needs entries such as "one four four" and "one hundred and forty four", one set for each radio's bands. It's a separate small PR.

### 7.2 The decimal word in other languages

Many countries write a comma, not a point: 14,123 in most of Europe and South America. People say the word for it: "Komma" (German), "virgule" (French), "coma" (Spanish), "virgola" (Italian). That word is already a pack item (`SetFrequency.Point`), so the tile shows whatever the active pack holds. Nothing in the tile code depends on the language.

The decimal word stays required. Without it, "twenty one two three" could mean 21.23 or 20.123.

### 7.3 Modes

The modes this radio has (from `RadioCapabilities`), using the words in `SetMode`, plus the "mode" start word. The FTdx101 has more modes than the IC-7300, so each radio gets the right tiles.

### 7.4 Bands

The bands this radio has, from `SetBand`.

### 7.5 Everything else

Each further group is one decomposed command or a few simple ones: span and step words (`SetNudgeStep`), AGC, ATT, preamp, AF gain, start and stop listening, help, then the user's macros. Transmit commands come last, tested against the higher transmit bar (`VoiceTransmitGate.MinConfidence`), which setup never lowers.

The group list is built by `VoiceSetupCatalog` (11-27 plan), so a new command added to the pack gets tiles without any page change.

---

## 8. Server and shared code changes

On top of the 11-27 plan:

- `VoiceSetupCatalog` returns **word tiles** for each group: for each tile, the word, the commands that use it, the grammar to test it against (the whole group), and whether it's a transmit word.
- `POST /api/voice/setup/try` takes `{group, word}` and returns heard text, confidence, pass, and the other word if one was heard.
- `POST /api/voice/setup/adopt` supports "use what it heard", with the same clash check.
- `VoiceSetupProgressStore` holds each tile's state, the last three tries, strikes, and the date. It's kept per language and per mic.
- `VoiceControlService` adds a strike to each word whenever live listening rejects a recognition for low confidence (phase 2).
- `core/js/voice-setup/voice-setup-grid.js` handles the grid size, paging and tile states. It's pure, so Node tests can cover it, like `voice-setup-state.js`.
- `core/js/tiles/tile-grid.js` holds the paging and scaling moved out of the FT8 Tiles page, used by both pages.

---

## 9. Tests

- **Grid.** Page count and tile placement for 1 × 1, 3 × 3, 5 × 5, 6 × 6 and 4 × 2 grids. Words are never split across a page in an odd order. The minimum-text-size warning appears when it should.
- **Catalog.** The number words come from the pack, without duplicates. Changing the pack changes the tiles. Each radio gets its own mode and band tiles.
- **Pass rule.** 3 of 3 heard and no wrong word means a pass. A wrong word on any try means a fail, even if the other two were heard.
- **Use what it heard.** It's offered when all three tries heard the same other word, and refused when that word clashes ("forty" for fourteen).
- **Strikes.** 3 in 7 days turns a tile to Check again. A pass resets the strikes.
- **No radio traffic.** No CAT or CI-V command is written while the page is open.
- **Bench.** Colin runs the numbers group at 3 × 3 and 5 × 5 on YWC (FTdx101MP) and IWC (IC-7300MK2). No transmitting.

---

## 10. Order of work

1. The 2 m and 70 cm `Mhz` entries in the pack (§7.1 gap). Small, separate PR, in both programs.
2. **Phase 1, YWC:** grid with user-chosen size, number tiles, tile states, testing, Test this page, progress. Then modes and bands. Pre-release.
3. **Phase 2, YWC:** use what it heard, other words, automatic Check again, and the remaining groups. Decide on per-word bars after bench tests. Pre-release, manual section, website block with a picture.
4. **Port to IWC**, using the shared core scripts.

Each phase is one PR to `develop` in each repo, with tests.

---

## 11. Questions answered (Colin, 2026-12-01)

- **Pass rule:** 3 of 3, not 2 of 3.
- **Grid limit:** capped at 6 × 6, with the minimum-size warning as well.
- **Whole MHz digit by digit:** yes, both forms ("one four four" and "one hundred and forty four"). Added to the pack in YWC #500 and IWC #205, with the 2 m and 70 cm entries.
- **Order:** the 2 m and 70 cm pack fix first, then phase 1.
- **Still open:** per-word confidence bars (§6, item 3). Decide after bench tests.

Phase 1 leaves the FT8 Tiles paging where it is (§2 and §8 suggested moving it to core). The Voice Setup page has its own small paging in `voice-setup-grid.js`, so Mike's FT8 Tiles page is not touched. Modes come from the pack, not from `RadioCapabilities`, because there is no per-radio mode list yet.
