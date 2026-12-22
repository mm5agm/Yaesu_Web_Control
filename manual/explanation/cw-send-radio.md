# What the radio does when YWC sends CW

There is no “send this text” command on any Yaesu. What the radio has is five keyer memories of up to 50 characters each, and a command that plays one of them whole. So CW Send cuts your line into pieces of a word or two (about 10 characters, split at word boundaries), writes each piece into **keyer memory 5**, plays it, waits for it to finish, and writes the next. A single word longer than that goes in one piece, up to the memory's 50 characters. When the last piece has gone, your own **M5** text is written back.

Three things follow from that, and all are worth knowing:

**The pieces join at word spaces.** Each piece is a separate memory write and playback, and the radio cannot be told to start the next one early. So every piece is timed from the keyer speed and the radio's CW WEIGHT (a heavier weight means longer dashes, so a longer piece), and the next one is written and started as the last ends. On my FTdx101MP the extra wait at each join is about a fifth of a second at 25 wpm, and by ear the joins sound like ordinary word spaces, with nothing clipped.

**Your M5 is borrowed.** While a line is going out, the radio’s keyer memory 5 holds a piece of it, not your message. It is read before the first piece and put back after the last, and the panel tells you if the write-back failed — check M5 in the CW Keyer panel if it ever does. The M1–M5 buttons are disabled while CW Send is busy, for the same reason a second message cannot be started on top of a first.

**The highlight follows the keying.** As a piece plays, the character being sent is lit in the log and the ones already gone turn white. The radio does not report where it is in the text, so the highlight is the standard Morse timing — a dot is one unit, a dash three (or whatever the radio's CW WEIGHT makes it: 3.5 at 1:3.5), three between letters, seven between words, and a unit is 1200 ÷ wpm milliseconds — run from the moment playback started. On my FTdx101MP it keeps pace with the sidetone across a full line, which is also how I know the radio’s own keyer runs to that timing. The log scrolls itself so the character under the key stays in view.
