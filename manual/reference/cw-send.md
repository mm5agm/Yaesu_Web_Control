# CW Send

The **CW Send** button on the main control panel opens the other half of the CW Reader: a box you type into, and the radio keys what you typed. Read in one panel, answer in the other. It needs nothing beyond the CAT cable — no key, no keyer interface, no extra audio — and it works on every host YWC runs on.

![The CW Send panel part way through a long line — the character being keyed is highlighted, the tag on the right says which piece of the line is going out, and the speed slider and status line sit beneath the box](../pictures/CW-Send.png)

If you have never sent CW, start at [Practising without transmitting](#practising-without-transmitting) and [What to actually send](#what-to-actually-send). You can get everything wrong there with the radio on your bench and nobody else hearing a thing.

## Sending a line

Type into the box and press **Enter**. Nothing leaves the radio until you press Enter, so you can type ahead, correct yourself, and paste. Each line you send appears in the log above the box with the time, and a tag on the right that follows it through: **queued**, **sending part 2 of 3**, then **sent** — or **monitor only** if break-in was off (see below).

You can press Enter again while a line is still going out; the next line is queued and starts as soon as the first finishes, and the status line says how many are waiting.

The keyer takes **A–Z, 0–9, space, and `? / . ,`**. Anything else is dropped before sending, and lower case is sent as upper. A line with nothing sendable in it is refused with a message rather than silently keying nothing. The **Speed** slider sets the radio’s keyer speed (4–60 wpm) and is the same setting as the one on the CW Keyer panel. **Weight**, under it, is the radio's dot-to-dash ratio, the same as the Weight control on the CW Keyer panel. It appears on radios where YWC can read it ([CW Keyer Panel](receive-transmit.md#cw-keyer-panel)).

**The transmit VFO must be in CW** (CW-U or CW-L). In any other mode the radio accepts the text and keys nothing, not even the sidetone, so CW Send checks first. If VFO A is in DATA-U, say, a banner says *"VFO A is in DATA-U, so the radio won't play CW"* and nothing is sent. The **Switch VFO A to CW** button beside it puts that VFO into CW-U. The mode is changed only when you press it, never behind your back.

On the **FTDX3000, FTDX1200 and FT-991A**, CAT can only change the mode of the VFO the radio is receiving on. If you're working split and the transmit VFO is the other one, the button can't switch it. A line under the panel then says so, and you set that VFO's mode on the radio itself.

**Break-in decides whether it goes out**, exactly as it does for M1–M5 ([CW Keyer Panel](receive-transmit.md#cw-keyer-panel)). With Break-in **Semi** or **Full** the line is transmitted. With Break-in **Off** the radio plays it to the sidetone monitor and no RF leaves the set — a yellow banner across the top of the panel says so while that is the case, and each line is tagged **monitor only** rather than **sent**.

Set it with the **Break-in** list in the panel. It is the radio's own setting, the same one as on the CW Keyer panel, and changing it sends nothing. *New in v2.5.8-pre33.* **Full** is refused on a radio YWC can't set it on.

## M1 to M5

The five keys under the typing box are your saved messages, the same five as on the CW Keyer panel. A press sends the message exactly as if you had typed it and pressed Enter, so the mode check, the log, the queue and **Stop** all work the same. Each key shows the start of its text; hold the mouse over it to see all of it. `{CALL}` in a message is replaced by the callsign on the **Settings** page. A key is grey when its message is empty, or when it needs a callsign and none is set. *New in v2.5.8-pre46.*

With [All stations](cw-reader.md#all-stations) this is enough for a whole contact: click a station, press a key or type, and read the answer beside it. [Work CW from start to finish](../how-to/working-cw.md) goes through one.

## Practising without transmitting

That last paragraph is the beginner's whole first evening, so it deserves saying plainly:

**Set Break-in to Off, turn the radio's MONI level up, and everything you type is keyed to your own ears and nowhere else.** The yellow banner on the panel tells you that is the state you are in, and every line in the log is tagged **monitor only** rather than **sent**, so there is no way to be transmitting and think you are not.

That is worth an hour before you call anybody:

- Type a call — `CQ CQ DE MM5AGM MM5AGM K` — and listen to what it sounds like at 15 wpm, then at 22, then at 30. Pick the speed you can actually copy back at, not the one that sounds impressive; whoever answers will reply at roughly the speed you called at.
- Send your own callsign a dozen times until you know its rhythm. You will be hearing it in noise soon enough, and the one thing you must never miss is your own call.
- Leave **CW Read** ([CW Reader](cw-reader.md)) running alongside with its Tune display on, and you have a closed loop: type it, hear it, watch it decode.

When you are ready to be heard, set Break-in to **Semi** and the banner disappears. Nothing else changes.

## What to actually send

A CW contact is shorter and more formulaic than it looks from outside. Most of what goes past on a busy band is these two exchanges, and nothing else.

**Answering someone calling CQ.** Say you hear `CQ CQ DE AA9ZZZ AA9ZZZ K`:

| You type | What it means |
|---|---|
| `AA9ZZZ DE MM5AGM MM5AGM K` | Calling them, twice, so they can catch it through a fade. |
| `AA9ZZZ DE MM5AGM GM TNX FER CALL UR RST 599 599 NAME COLIN COLIN QTH SCOTLAND SCOTLAND HW? AA9ZZZ DE MM5AGM K` | The exchange: report, name, location. Important things go twice. `HW?` asks how you are copying. |
| `AA9ZZZ DE MM5AGM TNX FER QSO 73 ES GL AA9ZZZ DE MM5AGM SK` | The close. `ES` is "and", `GL` good luck, `SK` end of contact. |

**Calling CQ yourself:** `CQ CQ CQ DE MM5AGM MM5AGM MM5AGM K`, then listen. Someone answering sends their call; reply as in the second row above with their call in place of yours.

Substitute your own callsign, name and QTH throughout. Three points of etiquette that matter more than the exact words:

- **Send at a speed you can receive at.** The reply comes back at about the speed you called.
- **If they send `PSE QRS`, slow down.** `QRQ` means speed up. Both are polite requests, not complaints.
- **`?` on its own means "say again".** It is normal and nobody minds sending it or receiving it.

Anything you send more than occasionally belongs in a memory instead of your fingers. Put `CQ CQ DE {CALL}` in M1 and your `TU 73` in M2 ([CW Memory Messages (M1–M5)](settings.md#cw-memory-messages-m1m5)) and a whole QSO becomes two buttons and one typed line.

**Keep lines to a sentence or two.** Not style advice — [What the radio does when YWC sends CW](../explanation/cw-send-radio.md) explains why the radio makes long lines slightly worse than short ones, and [Stopping](#stopping) why a short line is easier to abandon.

## Stopping

**Stop** (or **Escape** with the cursor in the box) drops everything that has not started: queued lines are tagged **not sent**, and a line part way through is tagged **stopped after part 2 of 3**. The piece already playing has to finish, so what you hear after pressing Stop is the word or two already playing. The radio has no command to stop a memory playback, and I measured every candidate on the air before writing that ([CW Keyer Panel](receive-transmit.md#cw-keyer-panel)). That includes going to receive, switching break-in off, changing mode and back, and sending the same play command a second time, which is what stops it from the radio's front panel. This is why the line is sent in short pieces rather than as one long memory: the most you can ever be committed to is one piece.

**Escape** with nothing sending simply empties the box (as does the **Clear** button beside it) — handy after a paste that was never meant for the keyer. **Clear log** empties the sent-lines log.

## The panel

The panel is non-modal: it can stay open while you work the rest of the page, and the CW Reader can be open beside it. That pairing is the normal way to use it — read in one, answer in the other, with nothing to switch between. Drag the title bar to move it; drag the bottom-right corner to resize it, and the log grows to fill whatever height you give it. Both are remembered between sessions. Close it with **×**; a line already going out finishes on its own.

**In a window of its own.** The **↗** button in the title bar opens CW Send in a separate window, which can go on a second monitor beside the CW Reader's ([Pop-out windows](main-panel.md#pop-out-windows)). It works exactly as the panel does, and follows the radio's speed and break-in. A line is sent by whichever window you typed it in, so:

- **↗** is greyed out while a line from the main page is still going out, and **Reattach** is greyed out while a line from the window is. Wait for it to finish, or press **Stop**. Both pages are protecting M5: switching mid-line would leave the radio's keyer memory 5 holding a piece of the line instead of your own text.
- Closing the window with **×** while a line is going out makes the browser ask first, for the same reason.
- While the window is sending, the M1–M5 buttons on the main page are greyed out, as they are when the panel sends.

**What you send with a paddle** on the CW Paddle page ([Key CW with a paddle](../how-to/cw-paddle.md)) appears in the log too, on lines of its own tagged *paddle*, or *paddle, dry run* while no key line is chosen and nothing reaches the radio. *New in v2.5.4.*

## Troubleshooting

| Symptom | What to try |
|---|---|
| Nothing is sent, and a banner says *"VFO A is in DATA-U, so the radio won't play CW"* (or another mode) | The radio only plays its keyer memories in CW. Press **Switch VFO A to CW** on the banner, or change the mode yourself, and send again. |
| Lines are tagged **monitor only** and nothing is transmitted | Break-in is **Off**. Set **Break-in** to **Semi** or **Full** in the panel. The yellow banner on the panel says the same. If you meant to practise, that is the setting you want ([Practising without transmitting](#practising-without-transmitting)). |
| I can’t hear the sending | With break-in off the radio plays to the monitor, so turn the radio’s **MONI** level up. |
| “Radio is still sending – waiting for it to finish” | Something else is playing — an M button, or a piece from the previous line. It resumes on its own. |
| Words run into each other at the joins between pieces | The radio is keying for longer than CW Send expects. CW Send times each piece by the radio's CW WEIGHT, reads it at the start of each line, and works to 1:4.5 until it knows. Versions before 2.5.8-pre22 timed every piece at 1:3.0, so a heavier weight on the radio made the pieces overlap. If it still happens, please say which radio and weight on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions). |
| The gap between pieces is long | The wait between pieces is worked out from the keyer speed, so a slider that disagrees with the radio makes it wait too long. Nudge the **Speed** slider and it is written to the radio. |
| M5 has the wrong text after sending | The write-back failed, and the status line will have said so. The next line you send from CW Send puts M5 back again; or press **M5** on the CW Keyer panel, which rewrites the slot from YWC’s own text before playing it. |
| Characters missing from what was sent | Only A–Z, 0–9, space and `? / . ,` are keyed. The rest are dropped before the line is stored. |
| Nobody comes back to my CQ | Check you are actually transmitting — the banner and the **sent** tag both tell you. Then check the radio: power, antenna, and whether the ATU has tuned on that band. |
