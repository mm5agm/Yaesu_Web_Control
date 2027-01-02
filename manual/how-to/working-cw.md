# Work CW from start to finish

Find a Morse station, read it, answer it and log it, with the keyboard and the mouse. YWC reads the Morse for you and the radio sends what you type, so you don't need a key.

> **New in v2.5.8-pre46.** Finding and clicking a station has been tried on a real Yaesu. The M1 to M5 keys in CW Send have only been tried with a simulated radio. Please tell us how it goes on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

## Set up once

1. **The radio's sound.** In **Settings → Remote Audio**, set **RX device** to the radio's USB codec ([Remote Audio](../reference/settings.md#remote-audio)).
2. **Your pitch.** Press **CW** to open the CW Keyer panel and set **Pitch** to 600 or 700 Hz. Leave it there from now on.
3. **Your callsign.** On the **Settings** page, enter it in **Login callsign** under DX Cluster. `{CALL}` in a message becomes this callsign.
4. **Your messages.** Fill in M1 to M5 on the Settings page ([CW Memory Messages](../reference/settings.md#cw-memory-messages-m1m5)). These are a good start:

| Key | Message |
|---|---|
| M1 | `CQ CQ DE {CALL} {CALL} K` |
| M2 | `{CALL}` |
| M3 | `UR 5NN 5NN` |
| M4 | `TU 73 DE {CALL}` |
| M5 | `AGN?` |

## 1. Find a station

1. Tune to a busy Morse part of the band, such as 7.020 or 14.020 MHz, and set the mode to **CW-U**.
2. Press **CW Read**, then **Start**.
3. Press **DEEP**, then **All stations**.

![The CW Reader listing six Morse stations, one on each line, with the frequency, strength, speed and newest text of each](../pictures/CW-All-Stations.png)

YWC opens the filter to about 3 kHz and gives each station a line: frequency, strength, speed and newest text. A station with a green dot is sending now. Wait a little, as a station appears only after YWC has read a callsign, a CQ or something else that looks like a contact.

Look for `CQ`. That station wants an answer.

## 2. Click it

Click the station's line. YWC tunes to it, narrows the filter so you read it on its own, and opens **CW Send** beside the text. Clicking never transmits.

![The CW Reader showing one station's text, with the CW Send panel beneath it: an answer typed ready to send, the M1 to M5 keys, and a yellow banner saying that break-in is off](../pictures/CW-Working.png)

**DEEP or FAST?** DEEP reads weak stations better, but its text is 2 to 3 seconds late. If the signal is fairly strong, press **FAST** now: its text keeps up with the sending, which helps in a contest or a quick exchange. The radio stays on the station. Use FAST for slow Morse too, below about 12 wpm.

## 3. Practise first

Set **Break-in** in CW Send to **Off**. A yellow banner says nothing is transmitted, and each line you send is marked **monitor only**. You hear it through the radio's monitor and nobody else does ([Practising without transmitting](../reference/cw-send.md#practising-without-transmitting)).

## 4. Answer

When you are ready to go on the air, check the antenna and power, make sure the frequency is right, and set **Break-in** to **Semi**. **From now on, pressing Enter or M1 to M5 transmits.**

1. Set **Speed** to about the speed of the other station.
2. Wait until they finish with `K`, and check the callsign. The reader can get one wrong, so look for the same call more than once.
3. Type your answer and press **Enter**. Say you heard `CQ CQ DE AA9ZZZ AA9ZZZ K`:

| Step | They send | You send |
|---|---|---|
| Call them | `CQ CQ DE AA9ZZZ AA9ZZZ K` | `AA9ZZZ DE MM5AGM MM5AGM K`, or just **M2** |
| Swap reports | `MM5AGM DE AA9ZZZ UR 579 579 NAME BOB BOB K` | `AA9ZZZ DE MM5AGM R TNX BOB UR 599 599 NAME COLIN COLIN K` |
| Say goodbye | `R TNX COLIN 73 DE AA9ZZZ SK` | **M4** |

Use your own callsign and name. If you missed something, **M5** asks for it again. You can type the next line while they are still sending, and press Enter when it is your turn.

**Stop** in CW Send drops everything that has not started. The piece already playing, a word or two, still finishes ([Stopping](../reference/cw-send.md#stopping)).

There is more about what to say in [What to actually send](../reference/cw-send.md#what-to-actually-send).

## 5. Log it

Press **Log QSO** in the CW Reader. The frequency, mode and time are filled in. Click the suggested callsign, report and name if they are right, or type them, then save ([Logging a QSO](../reference/cw-reader.md#logging-a-qso)). Log QSO is on the main page, not in the CW Reader's own window.

## 6. Find the next one

Press **Back to all stations**. The filter opens again and the radio goes back to where the list was. If you changed to **FAST**, press **DEEP** and **All stations** instead: the list starts again from the station you are on.

Press **Stop** in the CW Reader when you have finished. Your own filter comes back.

## If something goes wrong

- **The list stays empty:** the band may be quiet, or the sound may not be reaching YWC. Press **All stations** to close the list and read the status line under the text ([Troubleshooting](../reference/cw-reader.md#troubleshooting)).
- **The DEEP key is grey, or there is no All stations key:** All stations needs DEEP. The reason is written beside the key ([FAST and DEEP](../reference/cw-reader.md#fast-and-deep)).
- **Nothing is sent:** the transmit VFO must be in CW. A banner in CW Send says so, and has a button to change it.
