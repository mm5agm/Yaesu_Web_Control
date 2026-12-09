# QSO Recorder

*New in v2.5.7-pre5.*

The QSO Recorder records what the radio receives to .wav files on this PC. Open it from **QSO Recorder** in the Radio page menu (under **RECEIVE**), or **Recorder** in the Classic page's menu bar; it opens in a new window.

Type the other station's call in **Their call** if you like, and press **Record**. The page shows the time so far and the received audio level. Press **Stop** when the QSO is over.

- The level bar should sit in the middle, marked **good**. **quiet** or **no audio** means the radio's USB audio level is too low or the audio isn't reaching the PC; **clipping** means it is too loud. The radio's USB audio output level sets it, the same level WSJT-X uses.
- It records the radio's USB audio, so like the Audio Waterfall it needs the radio's **RX device** set in Settings > Remote Audio ([Remote Audio](settings.md#remote-audio)). If it isn't, the page says so when you press Record. The Audio Waterfall and WSJT-X can run while you record.
- It records only what you receive, never your own transmit audio.

Each file is named from when it started, the frequency, the mode and the call, for example `2026-12-03_143205Z_14.205MHz_USB_AA9ZZZ.wav`. A call with a slash is saved with a dash (EA8-AA9ZZZ), because file names can't hold a slash.

Your recordings are listed under the Record button, newest first. Play one in the page, **Download** it, or **Delete** it: click **Delete**, then click again within four seconds to make sure. The recording in progress can be played but not deleted.

**Notes:**

- The files are in **Music\Yaesu Web Control Recordings**, shown at the bottom of the page. They stay on this PC.
- A recording stops by itself after 2 hours, or if the disk fills.
- When the folder passes 5 GB, YWC deletes the oldest recordings when you start a new one. Move any you want to keep somewhere else.
- The files are mono, 48 kHz, 16-bit: about 5.5 MB a minute.
- Another page can fill in the call with `/recorder?call=AA9ZZZ`.
