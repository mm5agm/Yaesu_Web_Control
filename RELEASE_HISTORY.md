# Yaesu Web Control - release history

Every version's notes are kept here, newest first, so the README stays short. The
installers are all still on the
[releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases).

This file exists because most of those release pages carry no notes of their own -
the older ones say only "see README.md", or nothing at all - so for most versions
this is the only copy. It is the operator-facing record, moved out of the README
unchanged, and it is not [CHANGELOG.md](CHANGELOG.md), which is a closed archive in
a different and much older format.

---

## 2027-01-02 - v2.5.8-pre46 (pre-release)

*Every Morse station in the passband on one list, a Listen key on the Controls page, and Quick settings. Everything in v2.5.8-pre45 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

- New: **every Morse station in the passband at once**. With **DEEP** chosen in the CW Reader, press **All stations**. YWC opens the filter to about 3 kHz and shows one line for each station: its frequency, strength, speed and newest text. Stations sending now are bright and quiet ones are dimmed. Lines with nothing that looks like a contact are left out. The list starts filling before you open it. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#all-stations).
- New: **click a station to tune to it**. YWC tunes to it with a narrow filter and opens CW Send beside the text. Clicking never transmits. **Back to all stations** opens the filter again and goes back to where you were.
- New: **M1 to M5 in CW Send**. Your saved messages, a click away while you type. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html).
- New: **a Listen key on the Controls page**. It plays the radio's sound on a tablet or phone, beside the tuning dial. It only listens and never uses the microphone. It needs Remote Audio and HTTPS turned on first, and if it can't start, the page says why. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/tablet-or-phone.html#the-controls-page).
- New: **Quick settings**. A list of the switches you may want to change while operating, each with an ON / OFF button, so you don't have to open Settings. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#quick-settings).
- New: **YWC says why the mode won't change**. While the RTTY tuner is open it holds the radio in RTTY. A box beside the mode buttons now tells you so. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html).
- New: **Remote Audio adjusts its own delay**. After a pause on the network it holds back a little more sound, so the next pause isn't heard, and the delay comes down again when the network is steady. The idea is from ShackCat by Martin Bradford. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html).
- New: **Tell us how it's going**. A page that gets a GitHub post ready with your YWC version, radio and computer filled in. Nothing is posted until you press the button on GitHub. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html#tell-us-how-its-going).
- Changed: **RF gain and squelch have a slider each** on the Radio page, as on Radio-S. An amber **RF** badge shows when the RF gain is below half, which makes the radio sound deaf. [Manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html).
- Changed: the CW Reader's **Follow** switch is now called **Scroll**. It works as before: it keeps the newest text in view.
- Fixed: the selected VFO's lamp on the Radio page stayed lit when the radio was not connected.

Clicking a station to tune to it was tested on a real Yaesu. Everything else was tested with simulated radios and automatic tests only. **Not tested yet:** sending M1 to M5 on a real radio, the Listen key on a real tablet or phone, Remote Audio on a network that really does pause, and the station list on macOS, Linux and the Raspberry Pi. Changes from v2.5.8-pre1 to pre45 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2027-01-01 - v2.5.8-pre45 (pre-release)

*A second Morse decoder in the CW Reader, chosen with a FAST / DEEP key above the text. Everything in v2.5.8-pre44 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

- New: a **FAST / DEEP** key in the CW Reader. **FAST** is the decoder you already have, unchanged, and is still the normal choice. **DEEP** is [DeepCW](https://github.com/e04/deepcw-engine) by e04, a neural network that reads much weaker signals and prints far fewer stray letters. Its text comes 2 to 3 seconds later. Both run together, so you can change over at any time without losing anything, and the choice is remembered in your browser. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#fast-and-deep).
- Below about 12 words per minute DEEP can put spaces inside words, and on a rough, crowded band it can print nonsense that looks like Morse. Use FAST if the text looks wrong.
- On Windows, DEEP needs the Microsoft Visual C++ Redistributable, a free download from Microsoft. If it is missing, the DEEP key is grey and says so, and FAST works as before. DEEP adds about 30 MB to the installed program.

Tested on Windows with an FTdx101MP, on several stations on 20 m CW at about 24 to 38 words per minute, and with recordings. **Not tested yet:** slow Morse off the air, DEEP on other radios, macOS, Linux and the Raspberry Pi. Changes from v2.5.8-pre1 to pre44 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2027-01-01 - v2.5.8-pre44 (pre-release)

*Two fixes: spots from Ham Radio Deluxe Logbook land on the right frequency, and spectrum panels no longer stay blank because of ports Windows has reserved. Everything in v2.5.8-pre43 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

- Fixed: a spot clicked in HRD Logbook could leave the radio off frequency, by 1.4 kHz on one FTDX10, when the spot also changed the mode. YWC now sets the frequency again after the mode. (Reported by a user.)
- Fixed: the SDR spectrum panels could stay blank for several minutes after YWC started. Windows sometimes reserves blocks of network ports for its own use, and YWC kept trying to use them. It now passes over them, for its own web page too.

Tested on Windows with a simulated radio and automatic tests only. **Not tested yet:** the spot fix with HRD Logbook itself and on a real radio, macOS and Linux. Changes from v2.5.8-pre1 to pre43 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-31 - v2.5.8-pre43 (pre-release)

*DNR on the Controls page, and named banks for your CAT buttons. Everything in v2.5.8-pre42 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Controls page**

- New: a **DNR** button, lit when digital noise reduction is on, and a slider for its level, 1 to 15, that moves one step at a time. Both follow the radio. They are not shown for the FT-817, FT-818, FT-847, FT-857 and FT-897. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/tablet-or-phone.html#the-controls-page).

**CAT buttons**

- New: named banks, such as SSB, WSJT-X and VarAC, so you see only the buttons you want at the time. A button can be in more than one bank. Make the banks in **Settings**, **Radio** tab, **CAT Buttons**, then choose one in the **BANK** list above the buttons. YWC never changes the bank for you. (Asked for by a user.)
- You can now have 34 CAT buttons, up from 24. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cat-buttons.html#banks).

DNR on the Controls page was tried from a tablet with an FTdx101MP. The button banks were tested on Windows with a simulated radio and automatic tests only. **Not tested yet:** the button banks on a real radio, DNR on the Controls page with other radios, macOS and Linux. Changes from v2.5.8-pre1 to pre42 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-31 - v2.5.8-pre42 (pre-release)

*Two new pages for a tablet, a phone or a second monitor: Controls, with a big tuning dial, and Gauges, with large meters. Everything in v2.5.8-pre41 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Controls page**

- New: a page made for fingers. It has a big tuning dial, **−**, **+** and **Lock** under it, and large controls for the tuning step, band, mode, volume, squelch, RF gain and filter width. It has no transmit controls. Open it on the tablet or phone by putting `/controls` on the end of the address. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/tablet-or-phone.html#the-controls-page).

**Gauges page**

- New: one to six large gauges, round or linear, with a dark or lit face. Tap a gauge to choose what it shows. Choose **Gauges** in the menu, or put `/gauges` on the end of the address on a tablet. It only shows readings and changes nothing on the radio.
- The power gauge also shows the power you have set, ALC shows the mic gain, and compression shows the processor level, or the AMC level on the FTdx101 while the processor is off.
- **Open in its own window** puts gauges on a second monitor, and **Full screen** hides everything else. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/tablet-or-phone.html#the-gauges-page).

**Other changes**

- Fixed: the bars in the audio filter display dropped when Remote Audio started, although the sound had not changed. (Reported by a user.)
- YWC now reads whether the speech processor is on when it starts, except on the FTDX5000.

Tested on Windows. Colin tried both new pages on a real radio and they worked well. The rest was tested with a simulated radio and automatic tests only. **Not tested yet:** the new pages on other radio models, on a phone and on a second monitor, the audio filter display on a real radio, macOS and Linux. Changes from v2.5.8-pre1 to pre41 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-30 - v2.5.8-pre41 (pre-release)

*Spots clicked in Ham Radio Deluxe Logbook tune the radio, and the M.CH keys step through the M▸SCAN list. Everything in v2.5.8-pre40 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Ham Radio Deluxe Logbook**

- Fixed: clicking a spot did not tune the radio. HRD Logbook version 6 sends a command for spots that YWC did not know. YWC now sets the frequency and the mode from it. (Reported by a user.)

**Radio and Radio-S pages**

- While you are using the **M▸SCAN** list, **◂M.CH** and **M.CH▸** go to the memory before or after the one you are on. Before, they jumped to the radio's own memory channels. **V/M** or tuning away puts them back on the radio's own channels. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#going-to-a-memory-by-its-number).

Tested on Windows with a simulated radio only. **Not tested yet:** either of these on a real radio, spots with HRD Logbook itself, macOS and Linux. Changes from v2.5.8-pre1 to pre40 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-30 - v2.5.8-pre40 (pre-release)

*The tuning step in a list, the place number while M▸SCAN runs, and a POWER button that doesn't say ON when nothing was sent. Everything in v2.5.8-pre39 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Radio and Radio-S pages**

- **STEP** opens a list of the tuning steps, with the one in use ticked. Before, each press went on to the next step, so you had to click through them all. **−** and **+** still tune one step a click.
- While **M▸SCAN** runs, and after it stops, the VFO box shows the memory's place in the list, such as **SCAN 3**. It is the same number you can type on the keypad with **CHANNEL** lit. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#going-to-a-memory-by-its-number).

**POWER button**

- Fixed: if YWC couldn't open the radio's port, the **POWER** button could turn green although nothing had been sent to the radio. It now stays red, and the log says why.

Tested on Windows with a simulated radio, and the POWER fix also with a port that doesn't exist. **Not tested yet:** any of these on a real radio, macOS and Linux. Changes from v2.5.8-pre1 to pre39 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-30 - v2.5.8-pre39 (pre-release)

*Radio-S, a new view with sliders instead of small knobs; on the FTdx101, receivers you can mute; and a warning when the squelch is up. Everything in v2.5.8-pre38 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**New view: Radio-S**

- **Radio-S** is under **VIEWS**. It is the Radio page with a slider in place of each small knob, for anyone who finds the two-part knobs awkward. The Radio page is still there.
- Drag a slider, use its **−** and **+** keys, the mouse wheel, or the arrow keys. Pressing on a track without dragging changes nothing.
- On the FT-817, FT-818, FT-847, FT-857 and FT-897 it is the same as Radio, because those radios don't have these settings over CAT. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html#radio-s-sliders-instead-of-small-knobs).

**Hearing the right receiver (FTdx101MP and FTdx101D)**

- **RX** switches each receiver on or mutes it, as the RX keys on the radio do. A muted receiver shows an amber **MUTED** badge. It is on the Radio, Radio-S, Classic and Experimental pages, and doesn't transmit.
- **Sound follows the selected VFO** is a new setting, off by default. Selecting the other VFO moves the controls but not the sound: you go on hearing both receivers. With the setting on, the receiver you select is switched on and the other is muted.

**Also**

- While the squelch is above zero, an amber **SQL** badge shows above the receiver controls on Radio and Radio-S. Weak signals and band noise are then silent, which can look like a fault. Radio-S also has a **SQUELCH** slider.
- While **M▸SCAN** is in use, a number typed on the Radio page's keypad with **CHANNEL** lit is now that memory's place in the list being scanned. Before, it went to the radio's own channel of that number. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#going-to-a-memory-by-its-number).

Tested on Windows with a simulated FTdx101MP, and tried briefly on a real FTdx101MP. **Not tested yet:** other radios, a number typed during M▸SCAN on a real radio, macOS and Linux. Changes from v2.5.8-pre1 to pre38 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-29 - v2.5.8-pre38 (pre-release)

*Type a memory channel's number to go to it, and keypads that say when a frequency isn't set. Everything in v2.5.8-pre37 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Go to a memory channel by its number**

- On the Radio page, the keypad that **ENT** opens now has **FREQ** and **CHANNEL** keys. With **CHANNEL** lit, type a number from 1 to 99 and press **ENTER**.
- If the radio is on a memory channel, the keypad opens on **CHANNEL** and the radio goes to the number you type. Otherwise the VFO is tuned to that channel. An empty channel isn't gone to: the keypad stays open and says it is empty.
- It works for both VFOs on the FTdx101MP, FTdx101D, FTDX10 and FT-710, and for VFO-A on the FT-991A, FTDX5000, FTDX3000 and FTDX1200. The FTX-1, FT-817, FT-818, FT-847, FT-857 and FT-897 don't have it. The manual has [the details](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html#channel-on-the-ent-keypad).

**Fixed**

- The keypads on the Radio, Classic and Experimental pages stay open and give the reason if the radio doesn't take the frequency. Before, they closed as if it had.
- The S-meter read too high just above S9, and the S-meter history labels were in the wrong places.
- YWC didn't notice when an FTDX5000, FTDX3000 or FTDX1200 was on a memory channel. This comes from those radios' CAT manuals.

Tested on Windows with a simulated FTdx101MP only. **Not tested yet:** any of these on a real radio, the keypad change on the Experimental page, macOS and Linux. Changes from v2.5.8-pre1 to pre37 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-29 - v2.5.8-pre37 (pre-release)

*A safety release: if another program or a web page has keyed the radio and its connection is lost, YWC now makes sure the radio stops transmitting. Everything in v2.5.8-pre36 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Stopping a transmission when a connection is lost**

- **WSJT-X, N1MM or another program on a different computer.** If it had the radio transmitting and the network failed, YWC didn't notice, and only the 3-minute cut-off would stop the transmission. YWC now notices in about 10 seconds and switches transmit off.
- **Transmit off is repeated until the radio confirms it.** Before, YWC sent it once, so if the radio missed it, the radio stayed in transmit. This covers a lost program, a web page that closes or loses its connection while transmitting, and the 3-minute cut-off. YWC stops repeating if something else keys the radio, or if the radio doesn't answer at all for about 10 seconds.
- A web page no longer shows that the radio is receiving until the radio has confirmed it.

**Also**

- Fixed: an error on a new install when several pages opened at once, before YWC had made its labels file.
- The manual and the Settings page now say correctly what the SDR centre frequency does: YWC tunes the SDR to that setting on every radio, and it doesn't follow the VFO. An SDR on an antenna therefore doesn't show the band around the dial. Only the wording changed.

Tested with simulated radios that miss the command or never obey it. Noticing a lost connection was timed on real connections between Windows and Linux, and took 5 to 12 seconds. **Not tested yet:** a real radio transmitting, an IF adapter, and macOS. Changes from v2.5.8-pre1 to pre36 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-28 - v2.5.8-pre36 (pre-release)

*Adding another radio is now a button in Settings, and the new radio can start with settings copied from one you have already set up. Everything in v2.5.8-pre35 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**More than one radio**

- **Add another radio from Settings (Windows).** Type a name under **Settings → Overview → Radios on this PC** and click **Add radio**. YWC puts a shortcut for it on the desktop. The panel also lists the radios you have set up.
- **Copy settings to the new radio.** The first time you start it, a page asks what to copy from a radio you have already set up, such as your callsign, DX spots, loggers and layout. Its port, sound devices, passwords and voice messages are never copied.
- **Changing from one copy to another is tidier.** **Keep** no longer opens a second page. **Close it and start** closes the old copy's page too, or the page says the app has closed.
- The steps are in the manual: [Use more than one radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/more-than-one-radio.html).

**S-meter history on the Radio page**

- Fixed: it stood still on a steady signal, and labelled its 60 seconds as 30. It also changes to the other receiver straight away when you select the other VFO.

Tested on Windows with simulated radios. **Not tested yet:** real radios, macOS and Linux. Changes from v2.5.8-pre1 to pre35 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-27 - v2.5.8-pre35 (pre-release)

*A change of plan for anyone with more than one radio: each radio can have its own settings, and only one copy of Yaesu Web Control or Icom Web Control runs at a time. Everything in v2.5.8-pre34 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Only one copy at a time**

- If Yaesu Web Control or Icom Web Control is already running and you start another, a red **DANGER** window warns you that two transmitters on at once could destroy a radio, and asks which one you want. **Keep** leaves the running one alone. **Close it and start** makes the running one stop transmitting and close before the new one starts.
- This replaces what pre34 allowed, which was a Yaesu and an Icom both connected and listening. I decided that was too dangerous. If two radios ever are connected together, neither will transmit, as in pre34.
- **If you have both programs, update both** (Icom Web Control v1.7.2-pre24). This version can't close an older one: it asks you to close it yourself.

**A profile for each radio**

- Start YWC with `--rig-name=` and a name, such as `--rig-name=FT-991A`, and that radio has its own settings, memories, logs and recordings. Put it in a desktop shortcut for each extra radio. (Asked for by a user.)
- Your first radio needs no name and nothing about it changes. A new profile starts with nothing set.
- The name shows in the browser tab, in the icon by the clock and in the names of backup files.
- The steps are in the manual: [Use more than one radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/more-than-one-radio.html).

**What it can't stop**

- Power from one radio can still damage another through their aerials, even when no program is using the second one. Disconnect the aerial from a radio you aren't using.
- It can't see YWC or IWC on another PC or in Docker, or another program connected straight to a radio.

Tested on Windows with simulated radios: changing between two YWC profiles, and between YWC and IWC. **Not tested yet:** real radios, changing over while transmitting, an older version already running, macOS and Linux. Changes from v2.5.8-pre1 to pre34 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-27 - v2.5.8-pre34 (pre-release)

*A safety change for anyone who runs Yaesu Web Control and Icom Web Control on the same PC: no radio can transmit while more than one is connected. Everything in v2.5.8-pre33 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**More than one radio**

- You can have a Yaesu connected in Yaesu Web Control and an Icom in Icom Web Control at the same time. Both can listen, but neither can transmit until the other is disconnected or its program is closed. Before, both could transmit, and power from one radio can destroy the receiver of another through their aerials.
- This covers TX, TUNE, switching VOX on, CW, the CW paddle, voice messages, and WSJT-X or a logger working through YWC. If one radio is already transmitting when the second connects, it is put back to receive.
- A red box on every page says **RECEIVE ONLY** and names the other radio.
- **Update both programs.** An older version of either one isn't seen, so nothing is refused.
- It can't stop the radio's own microphone, key, foot switch or TUNE button, VOX that is already on, a program with its own connection to the radio, or a radio on another PC or in Docker. It doesn't make a shared aerial safe either. Please read [Use more than one radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/more-than-one-radio.html) in the manual.
- With one radio connected, nothing changes.

This was tried with both programs side by side on simulated radios, and by automatic tests. The CW paddle part was tested in Icom Web Control only. **It has not been tried on real radios yet**, so don't rely on it to protect your radio. Changes from v2.5.8-pre1 to pre33 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-27 - v2.5.8-pre33 (pre-release)

*A check of the radio's menu settings for WSJT-X, renaming and sorting memory banks, and a fix for VHF and UHF memories. Everything in v2.5.8-pre32 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Radio Setup Check**

- **Settings → Radio → Radio Setup Check**, and the last page of the setup wizard, look at the few settings in the radio's own menus that WSJT-X needs: where data-mode sound comes from, and the filter width in the data mode. It is for the FTdx101MP, FTdx101D, FTdx10, FT-710 and FT-991A. On the FTDX3000 and FTDX1200 it checks the filter width only.
- Checking only reads. Each setting that is wrong has its own **Set it for me** button, and you can choose the filter width.
- The manual gave the wrong menu names for the FT-710 and FTdx10. They are corrected.

**Memory banks** (asked for by Bruce VK2RT)

- **Edit bank...** can now rename a bank, put it in frequency order, or delete it. The Memories page has a **Rename…** button too.

**Scanning**

- On the Radio page the scan settings have their own **M▸SCAN** part in the **MEMORIES** window: what to scan, when to stop, how long to listen and what to do on a signal. The **M▸SCAN** key starts and stops that scan, and **RADIO SCAN** has the radio's own scans.
- A scan can listen for half a second on each memory, to get round a long list sooner. It may miss a signal. It is still 1 second unless you change it.

**CW Send**

- A **Break-in** list in CW Send and its pop-out sets the radio to Off, Semi or Full. Changing it sends nothing.

**Settings**

- **See what you type in a password box.** Press **Show** beside it.

**Remote Audio**

- **Listen only**: tick it and the browser doesn't ask for a microphone. The **TX** button still works, but nothing you say goes out.
- The **AUDIO** key on the Radio page has headphones on it.

**Fix: the Memories page with VHF or UHF memories**

- One memory above 75 MHz stopped **Add Memory**, **Save** and the trash icon from working. Frequencies up to 470 MHz now work.
- The noise blanker, clarifier and power boxes accept every value YWC saves.

The filter part of the Radio Setup Check was tried on a real FTdx101MP. Everything else was checked in a browser on the simulated radio or by automatic tests, not on a real radio. Changes from v2.5.8-pre1 to pre32 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-26 - v2.5.8-pre32 (pre-release)

*The Squelch slider in every mode on the Classic page, and a choice of how long a scan listens. Everything in v2.5.8-pre31 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Classic and Experimental pages: Squelch in every mode**

- The Squelch slider used to show only in the FM modes. It now shows in every mode.
- Its range now matches the radio. It went up to 255 on every radio, but the CAT manuals of the FTdx101, FTdx10, FT-710 and FT-991A give 0 to 100, so more than half of the slider was out of range on those. The Radio page's SQUELCH buttons are corrected too. The FTDX3000, FTDX1200, FTDX5000 and FTX-1 still go to 255.

**Scanning: how long to listen on each memory**

- A scan of your memory list or a bank can listen for 1, 2, 3 or 5 seconds on each memory. It is in the lists beside **Scan**, and under the **SCAN** key on the Radio page. You can change it while a scan runs. It is 1 second unless you change it.

Checked in a browser on the simulated radio. Not yet tried on a real radio. Changes from v2.5.8-pre1 to pre31 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-26 - v2.5.8-pre31 (pre-release)

*Arrows on the Radio page spectrum, and the CAT buttons in their own window from RTTY Contest. Everything in v2.5.8-pre30 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Radio panel: ◀ ▶ on the spectrum** (asked for by Bruce VK2RT)

- The spectrum now has the same arrows at its left and right edges as RTTY Contest. Each press tunes that receiver down or up by one span. They are on the separate spectrum window too.

**RTTY Contest: the CAT buttons in their own window** (asked for by Bruce VK2RT)

- The **CAT** list has **⇱ WINDOW** in its title bar. It opens your CAT buttons in a window you can leave open and move to another screen. The CAT key stays lit while the window is open, and pressing it brings the window to the front.
- **REATTACH** in that window closes it and puts the list back on the page.
- **EDIT** has moved from below the buttons to the title bar.

Checked in a browser on the simulated radio. Not yet tried on a real radio. Changes from v2.5.8-pre1 to pre30 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-25 - v2.5.8-pre30 (pre-release)

*Scanning a bank: the bank and the stop level stay ticked together, and a scan can go on after a signal. Everything in v2.5.8-pre29 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Radio panel: the SCAN key** (reported by Bruce VK2RT)

- What to scan and when to stop are now ticked together. Tick your memory list or a bank, tick a level, then press **START** at the top of the list. Before, choosing a level dropped the bank and started a scan of your memory list.
- When a scan stops by itself, the key now says why: SIGNAL, TUNED (the radio was tuned away), TX, NO RADIO, FAILED or ENDED. Before, it only ever said SIGNAL.
- The key also lights for a scan started somewhere else in YWC, such as the MEMORIES window or another browser.

**A scan of your list or a bank can go on after a signal** (asked for by Bruce VK2RT)

- Choose **Stop on a signal**, **Go on after 5 s** or **Go on when the signal has gone**, under the **RESUME** key or in the list beside **Scan**. You can change it while a scan is running. It still stops on a signal unless you change it. Before, RESUME only set the radio's own scan.
- While the scan stays on a signal, the SCAN key stays lit and says **SIGNAL**.

Checked in a browser on the simulated radio. Not yet tried on a real radio. Changes from v2.5.8-pre1 to pre29 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md).

## 2026-12-24 - v2.5.8-pre29 (pre-release)

*Make a scan bank by ticking channels. Everything in v2.5.8-pre28 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Make a scan bank by ticking channels** (prompted by an Icom Web Control user's question)

- **New bank...** shows your memories as a list. Tick the channels to scan, give the bank a name, and save. **Edit bank...** changes one the same way. Neither one loads the bank or changes your memories.
- It's in the Memory Panel (Classic and Experimental) and in the MEMORIES window on the radio panel, and it works by touch.

**Radio panel: change memories in the MEMORIES window**

- Right-click a memory, or press **CHANGE...** and then the memory, to rename it, change its mode, add it to a bank or delete it.

**Fix: Space in a memory dialog can no longer transmit**

- If you had set Space (or another key) as the transmit key in Settings, pressing it on a button in the Memory Panel's Rename and Delete dialogs could key the radio. Keys pressed in these dialogs now stay in the dialog.

**Experimental page: scan a bank from its Memory Panel**

- The Memory Panel on the Experimental page had missed the **Scan bank** choice, **Add to bank...** and **Show a bank's entries...** added in v2.5.8-pre25. It now has everything the Classic one has.

Checked in a browser on the simulated radio, with simulated touch. On an FTdx101MP, a bank made by ticking three of six channels was scanned on receive, and the radio went to those three only. The menu in the MEMORIES window hasn't been tried on a real radio or a real touch screen.

## 2026-12-24 - v2.5.8-pre28 (pre-release)

*CAT buttons: second commands and a window of their own. Everything in v2.5.8-pre27 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**CAT buttons** (asked for by Bruce VK2RT)

- Each button can have **second commands**, sent by Shift+click, a right-click, or a long press on a touch screen. Set them in the last box of each row in **Settings > CAT Buttons**. A button that has them shows ⇧.
- Second commands follow the same rules as the first: anything that transmits, writes a memory or switches the radio off is refused.
- The CAT BUTTONS window on the Radio page can now be moved to a window of its own, for a second screen, with its **⇱ WINDOW** key. It picks up changes as soon as you save them in Settings.

**Scan banks: YWC says when you have no bank to scan** (asked for by Bruce VK2RT)

- Before you had saved a memory bank, the **Scan bank** choice was simply missing. It now shows, and says that no bank is saved yet and to save one first.

Checked in a browser on the simulated radio, with simulated touch for the long press. Not yet tried on a real radio or a real touch screen.

## 2026-12-24 - v2.5.8-pre27 (pre-release)

*Radio page layout fix. Everything in v2.5.8-pre26 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Radio page: the bottom rows no longer run under the knob strip** (reported by Bruce VK2RT)

- Since the scan keys were added, the band, mode and right-hand keys at the bottom of the page could run under the MAIN / SHARED / SUB knobs. The memory keys now sit four to a row, and the page grows to fit if it needs more room.
- Checked in a browser on the simulated radio, for five models at 1920 x 1080 and 1366 x 768. Not yet tried on a real radio.

## 2026-12-23 - v2.5.8-pre26 (pre-release)

*CW Paddle: key by DTR or RTS. Everything in v2.5.8-pre25 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**CW Paddle: choose DTR or RTS for the key line** (asked for by an FTDX101MP user)

- The CW Paddle page has a new **Signal** choice beside the key port: DTR or RTS. Set it to match the radio's PC KEYING setting. If DTR doesn't key your radio, try RTS.
- The CAT port is still refused as a key port, whichever signal you choose. The key port still starts on the dry run each time; only the signal choice is remembered.
- Tested with unit tests and on the simulated radio in dry run only. Not yet tried on a real radio.

## 2026-12-23 - v2.5.8-pre25 (pre-release)

*Scan banks, CAT buttons, and the FT-710 scope span. Everything in v2.5.8-pre24 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Scan banks** (asked for by Bruce VK2RT)

- Any saved memory bank can now be scanned without loading it, so your working memory list stays as it is. Choose it in **Scan bank:** beside Scan on the Memory Panel and the Memories window, or under **SCAN A BANK** on the radio panel's SCAN key.
- **Add to bank...** on each memory copies it into a bank (right-click in the Memories window does the same). **Show a bank's entries...** lists a bank, with a button to remove an entry.
- Each bank remembers where its scan got to.
- Tested on the simulated radio only. Not yet tried in a browser or on a real radio.

**CAT buttons** (asked for by Bruce VK2RT)

- Up to 24 named buttons, each sending your own CAT commands, like Flrig's. Set them up in **Settings > Radio > CAT Buttons**, which has its own Save button.
- Commands are written as in the RTTY setup: a line under **20m:** is sent only on 20 m. A button with a line for the band you're on is lit.
- Anything that could transmit or write a memory is refused, both when you save and when you press a button. Buttons do nothing while you're transmitting.
- On the radio page, a **CAT BUTTONS** window shows the first 12, and **MORE...** shows the rest. On the RTTY Contest page, a **CAT** key beside MEM opens the same list.
- Tested on the simulated radio only. Not yet tried in a browser or on a real radio.

**FT-710: the span list sets the radio's scope span** (reported by F1EZG)

- With the FT-710's own scope on the panel, choosing a span did nothing. It now sets the radio's span, and the list shows the span the radio is using.
- Tested with unit tests only. Not yet tried on a real FT-710.

## 2026-12-22 - v2.5.8-pre24 (pre-release)

*All the radio's own scans on every page, ◂M.CH and M.CH▸ on the radio panel, and more room for heavy CW weights. Everything in v2.5.8-pre23 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**The radio's own scans** (FTdx101MP/D, FTDX10, FT-710, FT-991A)

- The scan list now has every scan YWC can start on the radio: **Memory scan**, **VFO scan up**, **VFO scan down**, and **PMS scan (P-1L to P-1U)** on radios with PMS channels. They are on Classic, Experimental and both radio panel layouts, the same as in Icom Web Control.
- A **Scan resume** list beside it sets what the radio does on a signal: pause while the signal lasts, or go on after 5 seconds. It is the radio's menu item MIC SCAN RESUME, so it changes the front-panel scan too.
- PMS scan needs both P-1L and P-1U stored. If P-1U is empty the radio scans the ordinary memories instead, so YWC stops it and says so.
- A VFO scan that the radio was slow to confirm was reported as not started while the radio went on scanning. YWC now waits for the radio's answer, and stops the radio if the start really failed.
- Tested on a real FTdx101MP, on receive: VFO up and down, memory scan, resume, and the PMS check (only P-1L was stored). Not yet tried: a PMS scan with both edges stored, or the FTDX10, FT-710 and FT-991A.

**Radio panel: ◂M.CH and M.CH▸, SCAN and RESUME**

- **◂M.CH** and **M.CH▸** step the radio to the memory channel below or above. In memory mode they step the channel; on the VFO they put the radio in memory mode on the next channel, as the radio's own channel knob does.
- **SCAN** drops down a list: your memory list with a stop level, or one of the radio's own scans. Press it again to stop. **RESUME** sets scan resume.
- Tested on a real FTdx101MP.

**CW Send: more room for heavy weights** ([D#686](https://github.com/mm5agm/Yaesu_Web_Control/discussions/686))

- With a weight over 1:3, CW Send now leaves a little more time between pieces, so the end of one doesn't clip the next. Not yet tried on air.

## 2026-12-22 - v2.5.8-pre23 (pre-release)

*Scan your memories, Import (Add) skips memories you already have, and the FT-710 scope can be chosen again. Everything in v2.5.8-pre22 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Memory scan**

- A **Scan** button on the Memories page and the Memory Panel, and **SCAN** in the radio panel's Memories window, scan your memory list in YWC. YWC tunes the radio to each memory in turn, listens for about a second, and stops on the first memory with a signal. Press it again to stop. It only receives.
- The list beside the button sets the stop level, from **S1** to **S9+20**. YWC reads the S-meter, using your S-meter calibration, so the radio's squelch doesn't matter. Press Scan again to carry on from the next memory.
- The scan stops by itself if the radio transmits, if you tune away, or if the radio disconnects. The message under the buttons says why it stopped.
- Tested on a real FTdx101MP, on receive: it stepped through four memories, stopped on a signal, and stopped when the VFO was tuned away.

**The radio's own scan** (FTdx101MP/D, FTDX10, FT-710, FT-991A)

- On these radios the stop-level list also has **Radio's own scan**. It starts the radio's scan of its own memory channels (1 to 99). YWC puts the radio in memory mode first if it's on the VFO, and shows the channel and frequency as it scans.
- On the FTdx101MP the radio refuses to scan at all, from its front panel or from CAT, while menu **MIC SCAN** is set to DISABLE, although the manual says that setting only affects the microphone keys. YWC reads MIC SCAN, turns it on for the scan, and puts it back when the scan ends.
- The radio decides where to stop, using its squelch and its own scan settings. In SSB and data modes it slows down on a signal rather than stopping.
- Tested on a real FTdx101MP: started from memory mode and from the VFO, Stop worked, and MIC SCAN was put back. Not yet tried on the FTDX10, FT-710 or FT-991A.

**Memories**

- **Import (Add)** leaves out any channel whose frequency and mode are already in your list, so pressing it twice no longer gives two copies of everything. The message after the import says how many were left out. Not yet tried on a radio.

**FT-710 scope**

- Choosing **FT-710 internal scope** as the SDR and saving gave "SDR settings were not applied: The SDR did not start in time." Since v2.5.7-pre16, and so in v2.5.7 as well, saving SDR settings waits for the SDR to say it has started, and the FT-710 scope never did, so the old settings always came back. It now counts as started once its USB link is open. If the first connection after the radio is switched on takes longer than the wait, YWC keeps your choice instead of undoing it. Thanks to Jean-Michel F1EZG for reporting it. Not yet tried on a real FT-710.

---

## 2026-12-22 - v2.5.8-pre22 (pre-release)

*CW Send follows the radio's CW WEIGHT, and there is a Weight control wherever there is CW. Everything in v2.5.8-pre21 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**CW weight** ([D#686](https://github.com/mm5agm/Yaesu_Web_Control/discussions/686))

- CW Send sends a line as short pieces, one after the other, and times each piece so the next starts as the last ends. It timed them as if every dash were three dots long. With the radio's CW WEIGHT set heavier, the dashes are longer, so on an FTDX3000 at 1:3.5 the next piece started before the last had finished and the words ran together. CW Send now reads the weight from the radio at the start of each line and times the pieces by it. Until it has read it, it allows for the heaviest setting, 1:4.5.
- A **Weight** control (1:2.5 to 1:4.5) sits under Speed in CW Send, in the CW Keyer panel on Classic and Flex, and in the Radio Panel's CW keyer (**WEIGHT**). It sets the radio's CW WEIGHT menu, and a change made on the radio shows in YWC.
- For the FTdx101MP/D, FTdx10, FT-710, FTX-1, FT-991A, FTDX3000, FTDX1200 and FTDX5000. The menu numbers come from each radio's CAT manual and have only been tried against YWC's simulated radio so far, not on a real radio. If the Weight control shows the wrong figure, or the words still run together, please say which radio on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

**Also**

- In the Settings window, the tabs stay at the top when you scroll ([#668](https://github.com/mm5agm/Yaesu_Web_Control/pull/668)). This was already in v2.5.8-pre20 but was not listed.

---

## 2026-12-21 - v2.5.8-pre21 (pre-release)

*Export to Radio (Add) no longer copies memories the radio already has. Everything in v2.5.8-pre20 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Radio memories**

- **Export to Radio (Add)** leaves out any memory the radio already holds with the same frequency and mode. Until now, Import followed by Export (Add) wrote a second copy of every channel into the empty ones. The message after the export says how many were left out.
- Tested on a real FTdx101MP: after Import (Replace), Export (Add) wrote nothing and left out all 13 memories. Not yet tried on any other model.
- A single radio channel can't be cleared from YWC: none of the Yaesu CAT manuals has a command for it.

**Please keep testing memories, whatever Yaesu you have**, and tell us on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) what worked and what didn't. Back up first: open **Memories**, press **Import (Replace)**, then save the list as a bank.

---

## 2026-12-21 - v2.5.8-pre20 (pre-release)

*Radio memories: Import and Export keep each memory's channel number, include the PMS channels, and are much faster; and every memory window now has the same controls. Everything in v2.5.8-pre19 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Please test, whatever Yaesu you have.** Before you start, back up: open **Memories**, press **Import (Replace)**, then save the list as a bank. Then try Import, **Export to Radio** and **Export to Radio (Add)**, and tell us on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) what worked and what didn't. Only the FTdx101MP has been tried so far. FT-991A, FTDX5000, FTDX3000, FTDX1200, FTdx10, FT-710 and FTX-1 owners especially welcome.

**Close the radio's memory list first.** While the radio's memory channel list is on its screen, it refuses memory writes. YWC tries again, then tells you which channels were refused and to close the list and export again.

**Radio memories** ([#678](https://github.com/mm5agm/Yaesu_Web_Control/issues/678))

- Import keeps each memory's channel number, shown in a new **Ch** column on the Memories page. Export to Radio puts each memory back in its own channel, so memories stay in the right memory group on the FT-991A (menu 034). Memories with no channel go into channels the list doesn't use, lowest first.
- **Export to Radio (Add)** checked each channel the wrong way, so it could see channels in use as empty and write over them. Fixed: it reads each channel properly, and checks again before writing.
- The **PMS** channels (P-1L to P-9U, numbered 100 to 117) are now imported and exported on the radios that have them.
- Import and Export are much faster. An empty channel no longer costs half a second.
- Frequencies are shown to the Hz.
- The FTDX5000, FTDX3000 and FTDX1200 now use the right memory command layout.
- Tested on a real FTdx101MP: Import, Export, Export (Add), tags and PMS P-1L. Not yet tried on any other model.
- Thanks to Chuck for raising it.

**The same memory controls everywhere**

- The memory panel (Classic page and Experimental UI), the Radio page's Memories window and the Memories page now have the same buttons: **Import (Replace)**, **Import (Add)**, **Export to Radio**, **Export to Radio (Add)**. Buttons your radio can't use are hidden.
- The memory panel adds **Save VFO-A**/**Save VFO-B** (**Save MAIN**/**Save SUB** on two-receiver radios) and **Save to Bank…**, and asks before loading a bank replaces your memories.
- The Radio page's Memories window has a new **RADIO** card for Import and Export. Each button needs two presses.
- The Memories page has a new **Export to Radio (Add)** button.
- Long messages in the panel now wrap instead of being cut off.
- The manual now lists what the radio keeps in a memory and what only YWC keeps (antenna, IF width and shift, roofing, NB, NR, AGC, power and notes). See [Use radio memories](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html).

**Fixes**

- Application Setup's Log4OM hint now says port 2237 (multicast), not 2236 ([#680](https://github.com/mm5agm/Yaesu_Web_Control/issues/680)). Not tested in Log4OM.

---

## 2026-12-20 - v2.5.8-pre19 (pre-release)

*A fix for VFO B's mode on the FTDX3000, FTDX1200 and FT-991A. Everything in v2.5.8-pre18 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Fixes**

- On the FTDX3000, FTDX1200 and FT-991A, YWC showed a wrong mode for VFO B, often USB. These radios can't report VFO B's mode with the command YWC used, so YWC kept an old value. It now reads VFO B's mode the way these radios report it. Thanks to Kelvin for the report and the screenshot ([D#673](https://github.com/mm5agm/Yaesu_Web_Control/discussions/673)).
- On those radios, **Switch VFO B to CW** in CW Send failed with "HTTP 502". These radios can only change the mode of the VFO they're receiving on. YWC now says so in plain words, and you set the other VFO's mode on the radio itself.
- Tested by unit tests only, not yet on any of the three radios.

---

## 2026-12-20 - v2.5.8-pre18 (pre-release)

*A Tiles page that leads to FT8 Tiles and SSB Tiles, an easy way back from the Radio page, and two fixes. Everything in v2.5.8-pre17 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Tiles**

- **Views** and the menu bars now have one **Tiles** entry. It opens a page of big tiles: **FT8 Tiles**, **SSB Tiles** and **Main page**. The tiles page you used last has a ring round it.
- On FT8 Tiles and SSB Tiles, the **Main page** tile is now **Tiles pages**, back to that list.
- After you've used a tiles page, the Radio page shows a big **◀ Back to FT8 Tiles** (or SSB Tiles) button at the top left. One click takes you straight back.
- SSB Tiles: **Stop** after a **Fine** glide now stays where it is. Before, it jumped back as it does after a scan.
- SSB Tiles has now been tried on a real FTdx101MP: scan, stop, back, fine, spots and band tiles. See [Use SSB Tiles](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ssb-tiles.html) and [Use FT8 Tiles](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html).

**Fixes**

- If the radio didn't answer when YWC connected, YWC raised the CAT port's RTS line to try again and left it up. It now puts it back down. Tested by unit tests only.
- In the Settings window, the tabs scrolled away with the page. They stay at the top again.

---

## 2026-12-20 - v2.5.8-pre17 (pre-release)

*A new page, SSB Tiles, for scanning the voice part of a band with one click per tile. Everything in v2.5.8-pre16 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**SSB Tiles**

- A page of large tiles (`/ssb-tiles`, in the menus next to FT8 Tiles) for listening round a band with a switch, eye gaze or Windows Voice Access. Every tile is one click.
- **Scan** keeps tuning down or up the voice part of the band until you click **Stop**. Stop goes back a few seconds (you choose 0 to 10), to where you were when you heard someone, and **Back 2 s** goes further back each click. **Fine** glides 100 Hz a second to get the voice clear. Fast and slow scan speeds.
- Spot tiles show voice stations spotted on the band in the last 30 minutes, when the DX cluster is on. One click tunes to the station.
- Band and mode tiles for 160 m to 10 m, with the usual sideband set for you.
- A scan stops by itself at the end of the voice part, when the radio transmits, when the dial is turned, or when the page is closed.
- Nothing on the page transmits. Tune and voice message tiles are not in this version.
- Designed with, and for, Mike 2E0UMF. Tested on the simulated radio and by unit tests only so far, not yet on a real radio. See [Use SSB Tiles](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ssb-tiles.html) in the manual.

---

## 2026-12-19 - v2.5.8-pre16 (pre-release)

*The log now notes radio changes that YWC didn't make. Everything in v2.5.8-pre15 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Log: transmit and split changes, and who made them**

- When the radio goes into transmit, or its split or transmit VFO changes, the log says whether a command from YWC, or from a program connected through YWC, could have caused it. If none did, it says another program or the radio's own controls did it. An unexplained transmit is logged as a warning.
- Once a minute the log lists the messages from the radio that YWC didn't ask for. When another program shares the radio's port through a splitter, these show what that program is asking.
- Nothing extra is sent to the radio.
- Tested on an FTdx101MP: split from the front panel and from the YWC page are logged correctly. The transmit lines are checked by unit tests only.

---

## 2026-12-19 - v2.5.8-pre15 (pre-release)

*A safety fix for radios that transmit when the RTS or DTR line is raised. Everything in v2.5.8-pre14 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**The radio's COM port now opens with DTR and RTS low**

- Until now YWC raised the DTR and RTS lines on the radio's CAT port for as long as it was connected. A radio whose PC KEYING (or similar) setting uses RTS or DTR can then go into transmit and stay there until YWC is closed. One user's FTdx101D did this.
- YWC now opens the port with both lines low. If the radio doesn't answer, as happens when its CAT RTS menu is on, YWC raises RTS only (DTR stays low) and says so in the log.
- If your radio ever transmits on its own, check that its PC KEYING settings don't use RTS or DTR.
- Tested on an FTdx101MP with CAT RTS off and on: it connects, follows the radio and stays on receive both ways.

---

## 2026-12-18 - v2.5.8-pre14 (pre-release)

*An FTdx10 ACC scope fix. Everything in v2.5.8-pre13 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**ACC scope: some FTdx10s showed no spectrum**

- Some FTdx10s send a few more bytes in each ACC scope frame than others. YWC took those radios for an FTdx101, looked for the frequency in the wrong place, and drew no spectrum. It now tells the two radios apart by the frequency in the frame (YaesuAccScope library 0.4.2).
- Found with a recording from an FTdx10 owner's board. Checked with that recording and the earlier FTdx10 and FTdx101MP recordings, not yet on a radio.

---

## 2026-12-18 - v2.5.8-pre13 (pre-release)

*Reverse Beacon Network stations on the Spot Map, and a CW mode fix. Everything in v2.5.8-pre12 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Spot Map: RBN stations calling CQ**

- A new **RBN stations** button on the Spot Map shows the stations the Reverse Beacon Network hears calling CQ on CW and RTTY, as small dots. Off until you click it.
- It uses the same filters as the RBN strip in DX Spots: continent, World Wide Award stations only, and near me.
- A station's position is approximate, worked out from its callsign.
- Click a dot and press **Tune** to put VFO A on its frequency and mode.
- Tested with live RBN spots and Tune on an FTdx101MP.

**Spot Map: close the "No spots yet" notice**

- The notice now has an **×** at its top right. It stays closed until you open the Spot Map again.

**CW mode change no longer reported as refused**

- Changing to CW straight after a frequency change could say the radio refused, when it had changed mode. The FTdx101MP answers the first CW mode command after a frequency change with an error but changes mode anyway. YWC now goes by the mode the radio reports back. Found with the Spot Map's Tune button on an FTdx101MP.

---

## 2026-12-17 - v2.5.8-pre12 (pre-release)

*HRD Logbook v6 gets the frequency again, and Reverse Beacon Network spots. Everything in v2.5.8-pre11 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**HRD Logbook v6: the frequency and band come through**

- With HRD Logbook v6 connected to YWC, the Radio pane stayed blank and HRD Alert showed the band as "infm". Logbook v6 asks for the frequency in a way YWC didn't answer. YWC now answers the way HRD Rig Control does. Reported by Bruce VK2RT, who also checked what the real Rig Control sends.
- Tested with unit tests only, not yet with HRD Logbook itself. If you use it, please say whether the Radio pane and the band are right now.

**Reverse Beacon Network spots in DX Spots**

- DX Spots can now list CW and RTTY spots from the Reverse Beacon Network (RBN), and show them on the spectrum. Off until you switch it on.
- A strip under the DX Spots title has the switch and the filters: continent (where the station is, or where it was heard), World Wide Award stations only, and near me (heard by a receiver within a distance you set).
- RBN spots can be kept off the spectrum while they are still listed. They are not passed to N1MM Logger+.
- It connects straight to the network with your DX cluster callsign. You don't need a DX cluster.
- The manual has the details: DX spots.

**Spot Map: who hears me**

- A new **RBN** button on the Spot Map shows the Reverse Beacon Network receivers that hear you calling CQ on CW or RTTY. Off by default, and separate from the DX Spots switch.
- YWC keeps each receiver's latest report per band for 24 hours.

The RBN parts were tested with unit tests, a stand-in RBN server and the simulated radio. A real login to the network and live spots in DX Spots work in YWC. "Who hears me" hasn't been tried with real reports yet.

---

## 2026-12-17 - v2.5.8-pre11 (pre-release)

*VFO B's Filter Function Display shows its own receiver's signals. Everything in v2.5.8-pre10 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Filter Function Display: bars for VFO B**

- VFO B's display only ever showed the filter shape, with no signal bars, on every radio. On the FTdx101D, FTdx101MP and FTX-1 it now shows SUB's signals, and VFO A's display shows only MAIN's. Before, VFO A's bars were both receivers mixed together. Reported by Don KE2DC.
- A receiver that is muted on the radio shows no bars.
- It needs the radio's USB sound device to be stereo in Windows. If it is mono, only VFO A has bars, as before.
- The other radios are unchanged: VFO A has bars, and VFO B shows the filter shape alone.
- The APF marker is now drawn only in CW, the only mode where APF works.

I checked the bars with a real FTdx101MP's audio, on the Classic and Experimental pages. The FTX-1 hasn't been checked: I've assumed it sends its two receivers the same way. If you have one, please say whether each display follows its own receiver.

**FTX-1: the VFO B S-meter is confirmed**

- An owner has tried the pre10 fix on a real FTX-1: in dual receive both S-meters match the radio's.

---

## 2026-12-17 - v2.5.8-pre10 (pre-release)

*The FTX-1's VFO B S-meter. Everything in v2.5.8-pre9 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**FTX-1: the VFO B S-meter moves**

- The VFO B (SUB) S-meter always read 0. The radio was sending the reading, but labelled as VFO A's, so YWC didn't recognise it. YWC now puts it on the right meter. Reported, with the log that showed why, by Don KE2DC.
- YWC no longer waits for an answer it can't recognise, so the FTX-1's meters should update faster too.
- Other radios aren't affected.

I checked this against Don's log and with the simulated radio. It hasn't been tried on a real FTX-1 yet.

---

## 2026-12-17 - v2.5.8-pre9 (pre-release)

*YWC turns transmit off when the SWR is too high. This is on when you update, at 3.0 : 1. Everything in v2.5.8-pre8 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**High SWR stop**

- When the SWR goes over your limit, YWC turns transmit off, whichever program keyed the radio: WSJT-X, N1MM, a logger or YWC. It doesn't need a YWC page open. It also tells WSJT-X to halt. Until now YWC only showed a warning.
- A red box gives the SWR, your limit and the time.
- The limit is 3.0 : 1 unless you change it, from 1.5 to 5.0. The setup wizard asks for it, and it is in **Settings**, **Transmit alerts and high SWR stop**, where you can also turn it off. If your antenna is normally near 3 : 1 on a band you use, set it higher.
- It leaves the radio's antenna tuner alone when you start a tune from YWC, and any transmission with the power set to 10 W or less, so you can still tune up.
- It can't release a microphone PTT or footswitch you are holding down; the box tells you to let go. It does nothing on the FT-847, FT-817, FT-818, FT-857 and FT-897, which don't report their SWR. Keep the radio's own protection as well.
- Tested with the simulated radio only, not yet with a real radio and a real mismatch. The manual has the details: [High SWR stop](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#high-swr-stop).

## 2026-12-16 - v2.5.8-pre8 (pre-release)

*YWC lets go of the rotator's COM port when you close the Rotator page. Everything in v2.5.8-pre7 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Rotator: the COM port is free when you aren't using it**

YWC used to hold the rotator's COM port from the first time it was needed until YWC itself was closed, so PSTRotator and other rotator programs couldn't use it. Asked for by Bruce VK2RT.

- Close the Rotator page and the port is free about 5 seconds later. YWC can stay running.
- Open the Rotator page again, or turn the beam from the Spot Map or Callsign Lookup, and YWC takes the port back.
- After a turn from the Spot Map or Callsign Lookup with no Rotator page open, the port is freed a little over a minute later.
- Opening the Radio page, Spot Map, Callsign Lookup or Settings no longer takes the port.
- If the port was busy and a turn couldn't be sent, YWC forgets it when it stops trying, so the beam can't move unexpectedly later.

YWC's log says when the port is let go. I checked this with automatic tests; I don't have a rotator, so it hasn't been tried on a real one.

---

## 2026-12-16 - v2.5.8-pre7 (pre-release)

*Narrower IF widths on the FTDX5000, FTDX3000, FTDX1200 and FT-991A, and click the Rotator page's compass to choose a bearing. Everything in v2.5.8-pre6 is included. Install it over v2.5.7 or any pre-release; your settings are kept.*

**IF width: YWC now works the NAR switch for you**

These radios have two sets of widths, and the NAR (narrow) switch chooses between them. YWC didn't set it, so some widths in the list did nothing. Reported by Mick W8BE on an FTDX5000.

- On the FTDX5000, FTDX3000, FTDX1200 and FT-991A, picking a width now sets NAR to suit it.
- CW, RTTY, PSK and DATA widths from 50 to 450 Hz are in the list for the FTDX5000, FTDX3000 and FTDX1200. They were missing. The CW Reader can now use 250 Hz on these radios too.
- The IF Width box shows the width the radio is really using. If the radio refuses the one you picked, the box goes back.
- On every radio, changing band now puts the saved mode back before the saved width, so the width goes to the right mode.

I built this from Yaesu's CAT manuals and checked it with automatic tests. I don't have any of these four radios, so please tell me how it works on yours.

**Rotator: click the compass to choose a bearing**

- On the Rotator page, click the compass where you want to point. A thin blue line marks the bearing and fills it in beside **Turn to**; press **Turn** and the beam goes there. The click alone never turns the beam, so a stray click does no harm. Suggested by Bruce VK2RT.

I've tested the compass in a browser with a simulated controller, not with a real rotator. The manual's [Rotator page](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/rotator.html) has the details.

---

## 2026-12-16 - v2.5.8-pre6 (pre-release)

*A safety fix for the FTX-1. If you use YWC with an FTX-1, please install this one. Install it over v2.5.7 or any pre-release; your settings are kept.*

**FTX-1: the radio could start transmitting by itself**

In v2.5.8-pre2 to pre5, changing between MAIN and SUB, or pressing Split, could send the FTX-1 its commands in an order that makes it start transmitting without being asked. I found this in the notes ON6DP published after testing their own program on a real radio. What has changed:

- **MAIN and SUB in dual receive:** YWC now changes the side and the transmitter together, in the order reported to be safe. The transmitter follows the side you pick.
- **MAIN and SUB in single receive:** YWC no longer changes sides, because even the safe order was reported to start a transmission. It shows a message instead. Switch the radio to dual receive, or change sides on the radio.
- **Split:** set it on the radio. YWC's Split keys are off for the FTX-1, and YWC shows split when the radio has it on.
- **A safety net:** if the radio starts transmitting within a second and a half of YWC changing sides, and you didn't ask for it, YWC tells it to stop.

I've tested this with a simulated FTX-1 but not with a real one. Please use a dummy load and low power the first time you change sides from YWC, and tell me how it goes on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

No other radio is affected, and nothing else has changed since v2.5.8-pre5.

---

## 2026-12-16 - v2.5.8-pre5 (pre-release)

*Filter width and IF shift fixes for the FT-710, FTDX3000, FTDX1200 and FTDX5000. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Filter width and IF shift**

- **FTDX3000, FTDX1200 and FTDX5000: width and shift commands corrected.** YWC was sending these radios the filter width and IF shift commands in the longer form that newer Yaesu radios use, so the two controls probably did nothing. They now get the form in their own CAT manuals.
- **FTDX3000 and FTDX1200: all the SSB widths.** The list was incomplete and now has every width in the manual. In CW you still get the wide settings only (500 Hz and up); YWC doesn't switch these radios to their narrow CW filters.
- **FTDX5000: the width control now works.** YWC had no list of widths for this radio, so the control was greyed out and said *Fixed*. It now has the widths in the manual, with the same limit in CW.
- **FT-710:** the width list was wrong. About half the widths were missing, and the three widest SSB ones were one step too wide. It now matches the radio's manual.

The FTdx101, FTdx10, FT-991A and FTX-1 work as before.

These corrections come from Yaesu's CAT manuals, and I don't have any of these radios to try them on. If you have one, please set a few widths, narrow and wide, and the IF shift in YWC, check that the radio's own display agrees, and tell me on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) what you see.

---

## 2026-12-16 - v2.5.8-pre4 (pre-release)

*A less crowded Spot Map. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Spot Map**

- **Lines: Newest or All.** On a busy band the map filled up with lines. The page now starts with **Lines** at the top set to **Newest**: only new stations get a line and a big dot, and older ones stay as small dots. New means WSJT-X decoded the station in the last 45 seconds, or PSK Reporter has a spot from the last 3 minutes. Pick **All** for a line to every station, as before. The page remembers your choice.
- **Zoom in to separate the stations.** With **Newest**, the dots are small on the whole world and grow as you zoom in, so crowded places such as Europe spread out. It works on the flat map and the globe.

The manual's [Spot Map page](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spot-map.html) has the details. I've tried it with a mouse on a PC in Edge, not on a tablet, so if you use it on a touch screen, please say on [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) how it behaves.

---

## 2026-12-16 - v2.5.8-pre3 (pre-release)

*The Spot Map has seven maps to choose from, and a globe. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Spot Map**

- **Seven maps.** Press **Maps** at the top and click a picture: Countries, Satellite, Dark, Terrain, Oceans, Atlas or Topographic. The page remembers your choice. It now starts with **Countries**, each country in its own colour; for the map it had before, pick **Dark**.
- **Globe.** Press **Globe** to see any of those maps as a globe, with the paths rising off it. Drag it to turn it, use the wheel to zoom, and press **World** to bring it back to you. Click a station in the list and the globe turns to it. It needs a current version of Edge, Chrome, Firefox or Safari.
- **Coloured maps stay bright at night.** The grey line's shading is lighter on them than on the Dark map.
- **The high SWR and ALC warnings** now show at the foot of the map. They used to cover the buttons at the top.

The manual's [Spot Map page](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spot-map.html) has the details. I've tried it with a mouse on a PC, not on a tablet, so if you use it on a touch screen, please say on GitHub how the globe behaves.

---

## 2026-12-16 - v2.5.8-pre2 (pre-release)

*YWC has an FTX-1 model. Install it over v2.5.7 or any pre-release; your settings are kept. If you don't have an FTX-1, nothing changes for you in this one.*

**FTX-1** *(#71; not tried on a real radio yet)*

- **Choose FTX-1 in Settings > Radio Model** if you've been using FTdx10. The radio needs MAIN firmware 1.08 or later, and YWC uses its **Enhanced** COM port.
- **Both receivers work as VFO A (MAIN) and VFO B (SUB)**, on HF, 6 m, 2 m and 70 cm, with C4FM-DN and C4FM-VW in the mode list.
- **Power** goes to 100 W with the SPA-1 amplifier, 50 W on 2 m and 70 cm, and 10 W with the field head alone.
- **Memories** can be imported from the radio. YWC doesn't write to the radio's memories.
- **Not there yet:** saving the radio's menu to a file, and the Audio Filter popout.

I don't have an FTX-1: this is built from its CAT manual and tested against a simulated radio. If you have one, please start with a dummy load and low power, and say on GitHub what works and what doesn't. The manual's [FTX-1 page](https://mm5agm.co.uk/Yaesu_Web_Control/reference/ftx-1.html) has the setup steps and what I'd most like to know.

---

## 2026-12-16 - v2.5.8-pre1 (pre-release)

*The band buttons remember your frequency, and the FT-857 and FT-897 get VFO A and B. Install it over v2.5.7 or any pre-release; your settings are kept.*

**Band buttons, every radio** *(Felix DF3FX, #379)*

- **A band button takes you back to the frequency you left that band on**, as well as the mode, filter and antenna. Until now it always went to the same starting frequency, such as 14.074 MHz on 20 m. VFO A and VFO B each remember their own. The first time you use a band, it still goes to the starting frequency.
- **Pressing the button of the band you're on now leaves the frequency alone.** To jump to the FT8, CW or SSB frequency, use the segment dropdown.

**FT-857 and FT-897** *(not tried on a real radio yet)*

- **VFO A and B.** YWC reads which VFO the radio is on from the radio's own memory, as it does on the FT-817 and FT-818, so the Radio and Home pages show both VFOs and can swap between them. YWC only reads that memory, it never writes to it. Some of these radios may not say which VFO they're on. YWC checks the first time it swaps, and if the radio doesn't show it, YWC swaps back and shows one VFO, as before.
- **The power meter starts from a table for these radios** (Hamlib's, for the FT-857) instead of a 200 W one. On 2 m and 70 cm it reads high. If you calibrated the meter yourself, your figures are kept.

If you have an FT-857 or FT-897, please say on GitHub whether YWC follows the **A/B** key on the radio, and what the power meter reads against a wattmeter. If something doesn't work, send the log from the **Diagnostics** page.

---

## 2026-12-15 - v2.5.7

*Your logger follows the radio with no COM port splitter, YWC turns your rotator, a setup wizard gets you started, the Radio panel works with a screen reader, and transmit turns itself off if the page goes away. Everything in the v2.5.7 pre-releases is included; their notes are below this entry. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Check these after you update**

- **WSJT-X or a logger on another PC:** YWC now takes WSJT-X packets and rigctld connections from this PC only. To allow another PC, tick **WSJT-X runs on another PC** in **Settings > Application Setup** and restart YWC, and tick **Allow WSJT-X and loggers on another PC** in **Settings > Programs & Spots**.
- **Opening YWC by a DDNS or NAS name, or through a reverse proxy:** add the name under **Settings > Network > Additional host names accepted**. An IP address, this PC's name and `localhost` work as before.
- **A saved DX cluster password:** older versions put it in settings exports, full backups and detailed logs. It now has its own file. If you have shared any of those, change your cluster password. [Advisory](https://github.com/mm5agm/Yaesu_Web_Control/security/advisories/GHSA-f8r6-3c46-5jmh), found and fixed by krisfail JL1LYE.

**Safety and security** [manual](https://mm5agm.co.uk/Yaesu_Web_Control/)

- If you key the radio from a web page and the page closes, the browser crashes or the network drops, YWC drops back to receive within about 10 seconds. After 10 minutes keyed it drops back however it was keyed.
- You can set a password for YWC's web pages. It is off until you set one, and the PC running YWC never asks.
- The command lines YWC starts for other programs can be changed only from the PC running YWC.

**Loggers, with no COM port splitter**

- **[Ham Radio Deluxe Logbook](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/hrd-logbook.html)** shows the frequency and mode, and a spot clicked in it tunes the radio.
- **[N3FJP Amateur Contact Log](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/n3fjp.html)** follows the radio, gets the call of a spot you click in YWC, and logs your WSJT-X QSOs.
- **[DXKeeper and SpotCollector](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/dxkeeper.html)** follow the radio, with YWC standing in for DXLab Commander. A clicked spot fills in DXKeeper's Capture window, and WSJT-X QSOs go into its log.
- **[Log4OM](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html)** gets the call when you click a spot.
- **Logger buttons** open N1MM Logger+, DXLab, HRD Logbook or N3FJP from YWC, and show whether each is running.
- All of them are off until you turn them on. The HRD, N3FJP and DXLab links carry frequency and mode only, so nothing those programs send can make the radio transmit. Thanks to Rick W2JAZ for the ideas and the testing.

**New pages**

- **[Rotator](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/rotator.html):** turns the beam through a Yaesu GS-232A/B controller, or a box that copies one. Type a bearing or a callsign, or click a station on the Spot Map. It turns only when you ask.
- **[Propagation](https://mm5agm.co.uk/Yaesu_Web_Control/reference/propagation.html)** and **[Callsign Lookup](https://mm5agm.co.uk/Yaesu_Web_Control/reference/callsign-lookup.html):** both open as panels on the Spot Map.
- **[QSO Recorder](https://mm5agm.co.uk/Yaesu_Web_Control/reference/qso-recorder.html):** records what the radio receives to .wav files on this PC.
- **[Voice Keyer](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html):** one page for messages kept on this computer and messages kept in the radio.

**Getting started**

- A **setup wizard** asks for the radio, port, baud rate and band plan one at a time, tests the connection, then offers tick boxes for FT8, DX spots, a logger, Remote Audio and more. It is the first tab in **Settings**.
- A new **[user manual](https://mm5agm.co.uk/Yaesu_Web_Control/)** with a search box and numbered pictures of the main screens. **User Manual** in YWC opens it from your own PC, with no internet needed.
- YWC waits for a busy COM port, says when another program has it, and connects as soon as it is free.
- YWC opens on the page you used last.

**Accessibility**

- **[Screen readers](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html)** now work on the Radio panel and the RTTY Contest page as well as Classic, and the dial and knobs work from the keyboard.
- **[FT8 Tiles](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html)** is in the menu of every view. The first time you open it, it says that it can make the radio transmit, and you press **Use FT8 Tiles** to carry on. There is no setting to hunt for.
- **[Voice control](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html)** works on the Experimental and Radio pages too. A new **Voice Setup** page tests each word with your own voice, on tiles as big as you need. 2 m and 70 cm can be said on radios that have them.

**Radio page**

- A **TX** key, the same as the one on Classic.
- Changing to CW or RTTY opens that window, and changing away closes it. One press of a lit window key closes everything it opened.
- More spot callsigns, in rows, so they no longer cover each other.

**Spots and WSJT-X**

- Clicking a spot sets the mode the spot gives, and Region 2 has the US CW segments.
- You can chase CW or SSB with WSJT-X still open: the radio no longer jumps back to FT8 or to DATA-U.
- WSJT-X built on Hamlib 4.7 no longer stalls for 20 seconds on a mode change (krisfail).
- Spot Map lines follow the great circle, by the short or the long path.

**SDR spectrum, by krisfail JL1LYE** [manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html)

- A truer noise floor, much lower CPU use, 5 MHz and 8 MHz spans, receiver settings under a new **RX** button, and removal of the receiver's own spurs.
- The FT-991A with a 69.450 MHz IF OUT board lines up with the dial in every mode.

**Radio Display** [manual](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html)

- Choose the capture dongle once, in Settings or the wizard, and the picture starts by itself. It can have a window of its own on every view, and it starts reliably with slower dongles.

**Other changes**

- **FTDX1200** added. It is built from the CAT manual, so testers are wanted.
- Saved backups are listed in Settings with **Import this one** beside each.
- The RTTY tuner no longer freezes on start, the CW Paddle port list is no longer empty, and closing YWC no longer shows "A task was canceled".

---

## 2026-12-11 - v2.5.7-pre32 (pre-release)

*DXKeeper and SpotCollector follow the radio, and a clicked spot fills in DXKeeper and N3FJP. Everything in v2.5.7-pre31 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**DXLab** *(Rick W2JAZ's idea)*

- **DXKeeper and SpotCollector follow the radio.** They get the radio's frequency and mode from DXLab Commander, which needs the radio's COM port, and YWC already has it. YWC can now stand in for Commander, so DXKeeper's Capture window fills in the frequency and mode, and clicking a spot in SpotCollector tunes the radio. Off unless you turn on **Stand in for DXLab Commander** in **Settings, DXLab DXKeeper**. Don't start the real Commander at the same time: untick it in the DXLab Launcher. Windows only. Frequency and mode only: anything DXLab sends that would transmit is refused and written to the log. Tested here with DXKeeper 18.7.7 and SpotCollector 10.4.3. See **How-to > DXKeeper** in the manual.
- **A clicked spot goes into DXKeeper's Capture window**, with the callsign, frequency and mode, the way SpotCollector does it. Untick **Send a clicked spot's call to DXKeeper** if you don't want it.

**N3FJP**

- **A clicked spot's call goes into N3FJP's Call box**, and N3FJP looks it up. YWC never presses Enter in N3FJP, so nothing gets logged by mistake. Untick **Send a clicked spot's call to N3FJP** in **Settings, N3FJP Amateur Contact Log** if you don't want it.

If you use DXLab or N3FJP, please say on GitHub how it goes, and send the log from the **Diagnostics** page if something doesn't work.

## 2026-12-11 - v2.5.7-pre31 (pre-release)

*Buttons that open your logger, and fixes for N3FJP and the Radio page's spots. Everything in v2.5.7-pre30 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Logger buttons** *(Rick W2JAZ's idea)*

- **Open your logger from YWC.** In **Application Setup**, **Logger Buttons** has a box each for **N1MM Logger+**, **DXLab**, **HRD Logbook** and **N3FJP ACL**. Tick **Show** and the logger gets a button at the top of Home, a lamp key in the top row of the Radio page, and an entry in the Experimental view's **Apps** key. A button is green when the logger is running, red when it isn't, and grey when YWC can't find it at the command line given. All four are off until you tick them. See **Reference > Settings > Logger buttons** in the manual.
- Clicking a grey button opens a dialog that takes you to Application Setup to fix the path, or hides the button. It replaces the browser's own pop-up.

**Fixes**

- **N3FJP Amateur Contact Log now shows the frequency and mode.** YWC was telling ACL about the radio in a way ACL only acts on when its own rig interface is on. Beside YWC that interface is off, because YWC holds the radio's COM port. YWC now asks ACL whether it has a rig interface. If it hasn't, YWC sets ACL's band, mode and frequency boxes directly. YWC never presses Enter in ACL, so nothing gets logged by mistake. The log says which way YWC is talking to ACL. (Rick W2JAZ)
- **Spot callsigns on the Radio page.** The Radio page kept only the 40 newest spots from all bands, so on a busy cluster a spot on your band could drop off within minutes while the Classic page still showed it. The Radio page now keeps 500, as Classic does. Spots close together used to be drawn over each other; now each callsign goes in the first row where it fits, with up to 8 rows on a tall spectrum. The spectrum pop-out works the same way. (Rick W2JAZ)

If you use N3FJP, please say on GitHub whether the band, mode and frequency now follow the radio.

---

## 2026-12-10 - v2.5.7-pre30 (pre-release)

*A new numbered picture of the Radio panel in the manual. Everything in v2.5.7-pre29 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**User manual**

- The numbered picture of the Radio panel, in **Reference > Radio panel**, is new and shows the **TX** key.

**Keyboard shortcuts**

- The Classic page's shortcuts now use the same code as IWC. They work as before, including the **?** list. If any key behaves differently, please say on GitHub.

---

## 2026-12-10 - v2.5.7-pre29 (pre-release)

*Screen readers on the Radio panel and the RTTY Contest page. Everything in v2.5.7-pre28 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Accessibility**

- **Screen readers on the Radio panel.** The Radio panel now works with a screen reader such as NVDA, JAWS or Narrator, as the Classic page already does. Each VFO is read as one item, for example "MAIN, 14.075 megahertz, upper sideband", and the S meter is read too. The dial, clarifier and turnable knobs work from the keyboard: the arrow keys move one step, Page Up and Page Down move ten, and Shift turns the outer ring of a double knob. Keys, band buttons and mode buttons say whether they are on. The screen reader tells you when the frequency changes (once the dial stops), when the mode changes, when the radio goes into transmit and back to receive (not in CW, as on the Classic page), when you select the other receiver, when split goes on or off, and when you tune out of band.
- **Screen readers on the RTTY Contest page.** The main page reads out the frequency, the mode, transmit, and changes of receiver tab, and its tabs and band keys say whether they are on. Parts you open in their own windows stay quiet, so you don't hear everything twice.

If you use a screen reader, please say on GitHub what works and what doesn't.

---

## 2026-12-10 - v2.5.7-pre28 (pre-release)

*A TX key on the Radio page. Everything in v2.5.7-pre27 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Radio page**

- **TX key.** The Radio page now has a **TX** key, the same as the TX button on the Classic page: press it to transmit, press it again to go back to receive. It glows red while the radio transmits, whatever keyed it. In CW, AM or FM it sends a steady carrier, for tuning an amplifier or an external tuner into a dummy load; unlike **TUNE**, it doesn't start the radio's tuner. Like every other way of keying from a web page, YWC drops back to receive if the page closes or loses its connection for 8 seconds, and after 10 minutes. Tested on a dummy load with the FTdx101MP.

---

## 2026-12-10 - v2.5.7-pre27 (pre-release)

*Safety and security: transmit turns itself off if the page goes away, and WSJT-X packets are taken from this PC only. Everything in v2.5.7-pre26 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Safety and security**

- **Transmit turns itself off.** If you key the radio from a web page and the page closes, the browser crashes or the network drops, YWC drops back to receive within about 10 seconds. A normal TX click stays keyed while the page is open, up to 10 minutes. After 10 minutes keyed, YWC drops back to receive however it was keyed, voice commands included.
- **WSJT-X packets from this PC only.** YWC now ignores WSJT-X packets sent from other computers on your network. If WSJT-X runs on a different PC, tick **WSJT-X runs on another PC** in **Settings > Application Setup > WSJT-X UDP Settings**, then restart YWC.
- **Only this PC can change what YWC runs.** The command lines YWC starts for other programs can now be changed only from a browser on the PC running YWC.
- **The user manual starts with "Your safety comes first"**: a short box on the first page listing what YWC does to keep you and your radio safe.

---

## 2026-12-09 - v2.5.7-pre26 (pre-release)

*An optional password for the web pages, rigctld for this PC only by default, and the FTDX1200. Everything in v2.5.7-pre25 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Security**

- **Web page password (optional).** In **Settings > Network > Web Server** you can now set a password for YWC's web pages. It is off until you set one. With a password set, each phone, tablet or other PC signs in once and stays signed in. The PC running YWC never asks. Scripts and other programs can use an API key instead.
- **rigctld now listens to this PC only.** WSJT-X, loggers and other programs on the same PC work as before. If yours run on a different PC, tick **Allow WSJT-X and loggers on another PC** in **Settings > Programs & Spots > WSJT-X and loggers (rigctld)**.
- The manual and a new SECURITY.md explain the risk of opening YWC to the internet with no password.

**Radios**

- **FTDX1200** added as a radio model. Testers wanted: if you have one, please tell us on GitHub Discussions how it goes.

**Fixes**

- **CW Paddle:** the key-port list was always empty. It now lists your COM ports again.
- **Firefox:** the meter needles no longer lag behind the reading.
- Screen readers now hear the right labels on the VFO frequency readouts.
- **SDRplay:** the **Browse** folder dialog now opens in front of the browser, and works when you use YWC by its LAN address. Auto-detect finds SDRplay from the installer's registry entry first.
- The setup wizard says plainly that YWC doesn't install WSJT-X or loggers; you install those yourself.

**User manual**

- A numbered picture of the Radio Scope controls, in **Reference > Radio panel**.

---

## 2026-12-09 - v2.5.7-pre25 (pre-release)

*Numbered pictures of the main screens in the user manual. Everything in v2.5.7-pre24 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**User manual**

- The Radio page, the top of the Classic page, the Classic VFOs and the Experimental page each have a picture with numbered labels on the keys, dials and readouts. A list under each picture says what every number is and what it does. You'll find them in **Reference > Radio panel** and **Reference > Classic page**.
- Example logs, names and decodes in the manual now use made-up callsigns such as AA9ZZZ. Spot lists and the Spot Map still show real calls, because those come from public spot data.

---

## 2026-12-09 - v2.5.7-pre24 (pre-release)

*A new user manual: searchable, in four parts, and built into YWC so it works with no internet. Everything in v2.5.7-pre23 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**User manual**

- The manual is no longer one very long page. It is now a small website in four parts: **Getting started** (install, first setup, a first session), **How-to** (WSJT-X, each logger, the rotator, backups, Remote Audio, screen readers, troubleshooting), **Reference** (every screen, tool and setting) and **Explanation** (how YWC works, and why it does things the way it does).
- A **Search** box at the top of every page finds any word in the manual. Press **/** or **S** to jump to it.
- **User Manual** in YWC opens the manual from your own PC, so it works in a shack with no internet. Search works offline too.
- The same manual is online at [mm5agm.co.uk/Yaesu_Web_Control](https://mm5agm.co.uk/Yaesu_Web_Control/), updated with each release.
- The help links in YWC, and links to the old manual in posts and emails, still go to the right section.

---

## 2026-12-09 - v2.5.7-pre23 (pre-release)

*Radio screen in its own window on the Radio page, YWC waits for a busy COM port, and Import this one for saved backups. Everything in v2.5.7-pre22 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Radio page**

- The Radio screen (the picture of the radio's own display) has a **⧉** key in its top right corner. It puts the Radio screen in a window of its own and the board goes back to the SDR spectrum, so you can see the SDRs and the radio's screen at the same time, on a second monitor or side by side.
- While it is out, the board says so and has a **BRING BACK** key, which returns the Radio screen to the board and closes the window. Closing the window, or its **Reattach** key, brings it back too.
- **POP OUT** in the SCOPE window now does the same.

**Connecting to the radio**

- If another program has the radio's COM port open when YWC starts (WSJT-X, a logger, HRD...), YWC no longer gives up after one try. It says the port is in use by another program, and connects by itself as soon as the port is free. It no longer mistakes a busy port for the radio being switched off. ([#460](https://github.com/mm5agm/Yaesu_Web_Control/issues/460))
- The same happens when the port isn't there (radio switched off, USB cable out): YWC keeps trying and connects when the port appears. If the port opens but the radio doesn't answer, YWC keeps checking and connects when you switch the radio on at the radio.
- The message shows on the Classic, Experimental and Radio pages, with a **Reconnect now** key to try at once.

**Settings: Backup & Restore**

- **Saved backups** lists the zips in YWC's Backups folder, newest first, with the date and size. **Import this one** beside each imports it straight from the folder, so you no longer have to find the folder in a file picker. ([#459](https://github.com/mm5agm/Yaesu_Web_Control/issues/459))
- The file picker is still there as **Import from another file…**, for a zip kept somewhere else. Each replaced file is still kept as a `.bak`, and you still restart YWC afterwards.

---

## 2026-12-09 - v2.5.7-pre22 (pre-release)

*Tidier Radio Display panel. Everything in v2.5.7-pre21 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Radio Display**

- The capture device list and its Refresh button are gone from the Radio Display panel on the Classic and Experimental pages and from the pop-out window. The device is chosen once in **Settings → Radio Display** or the Setup Wizard, so the panel doesn't need them.
- The panel's messages now point to Settings when no device is chosen, and say to check the dongle is plugged in when it disconnects.

---

## 2026-12-09 - v2.5.7-pre21 (pre-release)

*Radio Display set up once. Everything in v2.5.7-pre20 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Radio Display**

- Choose your HDMI capture dongle once, in **Settings → Radio Display** or on the new **Radio Display** page of the Setup Wizard. You no longer pick it on each page.
- **Start the picture automatically** is on by default: when a page shows the Radio Display and the dongle is plugged in, the picture starts by itself. It's one saved setting, so the panel's **Auto** box now applies on every page and browser.
- The Radio Display is on the Classic, Experimental and Radio pages. Experimental now has a **Pop out** button too, so on every one of them you can put the display in a window of its own, on another monitor if you like.

---

## 2026-12-08 - v2.5.7-pre20 (pre-release)

*Security fix for the DX cluster password. Everything in v2.5.7-pre19 is included. Install it over v2.5.6 or any pre-release; your settings are kept. If you use a DX cluster password, please update.*

**DX cluster password kept private** [advisory GHSA-f8r6-3c46-5jmh](https://github.com/mm5agm/Yaesu_Web_Control/security/advisories/GHSA-f8r6-3c46-5jmh)

- Before this version, a saved DX cluster password could be read by anyone who could reach YWC's web page: in the settings export, in full backups, in the Settings page itself, and in detailed logs.
- The password now lives in its own file, like the QRZ.com and HamQTH passwords. It is never sent back to the browser, and is left out of settings exports, full backups and logs.
- Your saved password moves over by itself the first time this version starts. Importing an older backup won't overwrite it.
- The Settings box stays empty and shows **Saved**. Leave it blank to keep the password, type a new one to replace it, or tick **Clear saved password**.
- If you've shared a backup, a settings export or a detailed log with anyone, change your cluster password.
- Found and fixed by krisfail (JL1LYE).

---

## 2026-12-08 - v2.5.7-pre19 (pre-release)

*WSJT-X QSOs into DXLab's DXKeeper. Everything in v2.5.7-pre18 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**WSJT-X QSOs into DXKeeper** [§9.13](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre19/USER_MANUAL.md#913-dxlab-dxkeeper)

- Each QSO you log in WSJT-X goes into DXLab's DXKeeper through its TCP port (52001 with DXLab's default base port).
- DXKeeper fills in country, zones and name, and uploads it if DXKeeper is set to.
- Off by default. Tick **Send WSJT-X QSOs to DXKeeper** in Settings, or on the setup wizard's logging page. Leave it off if JTAlert already logs them to DXKeeper.
- Logging only for now: DXKeeper's frequency display and SpotCollector's spot clicks need DXLab Commander.

---

## 2026-12-08 - v2.5.7-pre18 (pre-release)

*Chase CW with WSJT-X still open, WSJT-X QSOs into N3FJP's log, and rotator problems in the log. Everything in v2.5.7-pre17 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Chase CW and SSB with WSJT-X open** [§9.1](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre18/USER_MANUAL.md#91-wsjt-x)

- Tuning away from FT8 (a spot click, a band button, the knob) no longer jumps back. YWC used to copy WSJT-X's frequency to the radio while WSJT-X was still catching up with the radio. Now it copies only when you change the frequency in WSJT-X.
- WSJT-X no longer turns the radio to DATA-U behind you. When the radio is more than 5 kHz from where WSJT-X last tuned it, YWC keeps your mode, and the log says so. Change band in WSJT-X, or go back near its frequency, and it works as before.
- No need to close WSJT-X or set its Mode to None. Reported by Rick W2JAZ.

**WSJT-X QSOs into N3FJP's log** [§9.12](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre18/USER_MANUAL.md#912-n3fjp-amateur-contact-log)

- Each QSO you log in WSJT-X goes into N3FJP's Amateur Contact Log through its TCP API.
- On by default. Untick **Send WSJT-X QSOs to N3FJP** in Settings if JTAlert or GridTracker already logs them.

**Rotator problems in the log** [§9.10](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre18/USER_MANUAL.md#910-rotator)

- The log now says when the rotator controller stops answering or its COM port can't be opened, and when it comes back.

---

## 2026-12-08 - v2.5.7-pre17 (pre-release)

*WSJT-X built on Hamlib 4.7 no longer stalls on mode changes, contributed by krisfail. Everything in v2.5.7-pre16 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**WSJT-X with Hamlib 4.7: no more 20-second stall** [§9.1](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre17/USER_MANUAL.md#91-wsjt-x)

- WSJT-X built on Hamlib 4.7 asks rigctld (port 4532) about the radio's lock around each mode change. YWC now answers at once, where WSJT-X used to wait 20 seconds.
- YWC tells rigctld programs that it can set the data modes (PKTUSB, PKTLSB, PKTFM), and it answers `chk_vfo` the way Hamlib's own rigctld does.
- Nothing new transmits. Checked against Hamlib 4.7.1's own rigctld by krisfail.

---

## 2026-12-08 - v2.5.7-pre16 (pre-release)

*A faster, more accurate SDR spectrum with two wider spans, receiver settings and spur removal, contributed by krisfail. Everything in v2.5.7-pre15 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**SDR spectrum, for testing** [§6.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre16/USER_MANUAL.md#63-sdr-spectrum-display)

- **More accurate noise floor.** Averaging is now done on power, so the floor no longer reads about 2.5 dB low. **Average ms** (default 100) sets how much it is smoothed.
- **Much lower CPU.** A faster FFT, with a choice of window: Hann (the default), Hamming or Blackman-Harris, which keeps a strong carrier from lifting the floor around it.
- **Faster drawing.** The spectrum reaches the browser in a compact binary stream, and a page that is hidden gets no frames at all. Older browsers fall back to the previous route.
- **5M and 8M spans** [§6.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre16/USER_MANUAL.md#the-5-mhz-and-8-mhz-spans), and FFTs up to 65536 points (1.9 Hz per bin on the zoomed spans).
- **RX button** [§6.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre16/USER_MANUAL.md#receiver-settings--the-rx-button) on every SDR spectrum: gain mode (Guard, Fixed or AGC), IF gain reduction, LNA state and the SDRplay API's DC and IQ correction, plus the FFT window and length. A setting the receiver refuses is not saved and the panel goes back to the value in use.
- **Spur suppression** [§6.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre16/USER_MANUAL.md#spur-suppression) removes the receiver's and radio's own lines from the picture only. Profiles for the RSP1B and for an FT-991A on its IF come with YWC, ticked per VFO; none is ticked by default. You can add your own as JSON files.
- Settings now keeps your SDR choice when the receiver is unplugged.
- Please report how it looks on your receiver, and the CPU use before and after if you can.

**Security:** Yaesu Web Control now refuses requests addressed to a host name it doesn't know, and requests from other web sites, to block DNS rebinding and cross-site attacks. Opening it by IP address, by this PC's name or by `localhost` works as before. If you use a DDNS name, a NAS name or a reverse proxy, add the name under **Settings, Network, Additional host names accepted** [§6.2](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre16/USER_MANUAL.md#62-web-server-settings).

**Fix:** closing Yaesu Web Control could show "Startup Error: A task was canceled". The voice keyer now always releases the radio on close, and a problem while closing is only logged.

## 2026-12-08 - v2.5.7-pre15 (pre-release)

*N3FJP's Amateur Contact Log can follow and tune the radio while Yaesu Web Control has the COM port. Everything in v2.5.7-pre14 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**N3FJP Amateur Contact Log, for testing** [§9.12](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre15/USER_MANUAL.md#912-n3fjp-amateur-contact-log)

- Yaesu Web Control connects to N3FJP's TCP API and tells it the radio's frequency and mode, so ACL shows them without its own rig interface. A spot clicked in ACL tunes the radio. N3FJP's contest loggers share the API and should work too.
- In ACL tick **Settings, Application Program Interface, TCP API Enabled** (port 1100) and leave its rig interface off. In Yaesu Web Control tick **Connect to N3FJP** in **Settings, N3FJP Amateur Contact Log**, or on the setup wizard's **A logging program** page.
- Frequency and mode only: nothing from ACL can transmit. Anything else ACL sends is written to the log, so please send the log if something doesn't work.

**HRD Logbook:** the manual now names Logbook's own connection settings (Radio pane, Connection tab: localhost, 7809, Automatically connect).

## 2026-12-08 - v2.5.7-pre14 (pre-release)

*HRD Logbook can follow and tune the radio while Yaesu Web Control has the COM port. Everything in v2.5.7-pre13 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Ham Radio Deluxe Logbook, for testing** [§9.11](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre14/USER_MANUAL.md#911-ham-radio-deluxe-logbook)

- HRD Logbook gets the radio from HRD Rig Control, which needs the COM port. Yaesu Web Control can now answer on Rig Control's port (7809) instead, so Logbook shows the radio's frequency and mode, and a spot double-clicked in its DX cluster pane tunes the radio. Close Rig Control; no splitter is needed.
- Off unless you tick it in **Settings, Ham Radio Deluxe Logbook**, or on the setup wizard's **A logging program** page.
- Frequency and mode only: the port never transmits and presses no buttons. Anything else HRD asks for is written to the log, so please send the log if something doesn't work.
- The manual also shows how WSJT-X contacts can go straight to HRD Logbook over UDP port 2333.

## 2026-12-08 - v2.5.7-pre13 (pre-release)

*Radio Display starts reliably on slower capture boxes, and on the Radio panel one press of a lit key closes all its windows. Everything in v2.5.7-pre12 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Radio Display** [§19.6](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre13/USER_MANUAL.md#196-troubleshooting)

- Some capture boxes take about a second to send their first picture. YWC allowed 0.75 s, so it took the slow start for an unplug and showed **Disconnected** straight after **Start**. It now ignores the first picture's timing and only gives the device up after 4 late pictures in a row. Thanks to Rick W2JAZ for the log.

**Radio panel: window keys close everything at once** [§5.23](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre13/USER_MANUAL.md#523-radio-panel)

- The keys under the meter (**CW**, **RTTY**, **MEMORIES** and the rest) stay lit while anything they opened is showing, torn-off parts included. Press a lit key to close all of them at once, instead of closing each part with **×**. Press it again and they come back as you left them, torn-off parts still torn off. A window opened in a browser window of its own with **⇱** stays open. Suggested by Rick W2JAZ.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre13/RELEASE_HISTORY.md).

## 2026-12-07 - v2.5.7-pre12 (pre-release)

*Setup wizard fixes from the first-install test. Everything in v2.5.7-pre11 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Setup wizard fixes** [§3.1](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre12/USER_MANUAL.md#31-setup-wizard)

- **Remote Audio** now stars only the Yaesu's own USB sound devices: the ones on the same USB hub as its COM ports, as the Settings page does. Before, any device with "USB Audio" in its name got a star, so another radio's sound card (an Icom's, for example) could be picked by mistake.
- An error from pressing **Next** now goes as soon as you change a field, instead of staying under choices that have put it right.
- The **CW** page links the CW Reader page and the CW Reader and CW Send manual sections.
- The [Quick start](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre12/QUICK_START.md) has pictures of the port and connection test steps.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre12/RELEASE_HISTORY.md).

## 2026-12-07 - v2.5.7-pre11 (pre-release)

*The setup wizard now asks your callsign and grid square, and offers tick boxes for FT8, DX spots, a logger, Remote Audio and more. Everything in v2.5.7-pre10 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Setup wizard: About you and tick boxes** [§3.1](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre11/USER_MANUAL.md#31-setup-wizard)

- After the band plan, **About you** asks your callsign and grid square. Both are optional. The callsign is used for the DX cluster login; the grid square is used by the Spot Map and Callsign Lookup.
- **What else do you want to use?** has a tick box for each of FT8 (WSJT-X), DX spots, a logger (Log4OM, N1MM Logger+), Remote Audio, a spectrum, CW, voice control and the rotator. Tick nothing and the wizard finishes as before.
- Each ticked feature gets one short page. FT8, DX spots, the logger and Remote Audio have their main settings on the page and save them; the others explain what to do and link to the right Settings tab and manual section.
- The last page lists what you set up, with links.
- The [Quick start](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre11/QUICK_START.md) shows the two new steps.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre11/RELEASE_HISTORY.md).

## 2026-12-07 - v2.5.7-pre10 (pre-release)

*Easier to get started: the setup wizard is one click from Settings, and YWC opens it when it can't reach the radio. YWC now opens on the page you used last. Everything in v2.5.7-pre9 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**The setup wizard is easy to find** [§3.1](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre10/USER_MANUAL.md#31-setup-wizard)

- A green **Setup wizard** tab is the first thing in the tab row on **Settings**. The wizard asks for the radio, port, baud rate and band plan one at a time and tests the connection.
- If YWC can't open the radio's COM port when it starts (no port chosen, the wrong port, or another program has it), the browser opens the wizard instead of the long Settings page.
- The **COM port error** message over the Classic and Experimental pages now says **Run the setup wizard**, with Settings beside it.
- The tray icon has a **Setup wizard** item too, on Windows and on the Mac menu bar.
- A radio that is switched off still opens Settings: the port works, and you switch the radio on from the power button.

**YWC opens on the page you used last** [§4](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre10/USER_MANUAL.md#4-starting-the-application)

- Classic, Experimental, Radio or RTTY Contest, whichever you used last. Classic until you open another. Pop-out windows don't count, and a page named on the shortcut still wins. IWC already did this.

**Quick start**

- A new one-page [Quick start](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre10/QUICK_START.md): install, connect the radio, check two radio menus, run the wizard, and which page to open first.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre10/RELEASE_HISTORY.md).

## 2026-12-07 - v2.5.7-pre9 (pre-release)

*Clicking a DX spot now sets the mode the spot says. Everything in v2.5.7-pre8 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**DX spot click: the right mode** [§5.17](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre9/USER_MANUAL.md#517-dx-spots-list)

- A spot that says its mode (CW, SSB, FT8, RTTY and so on, in the mode column or the comment) now sets that mode when you click it, in the DX Spots list and the DX Spots window. SSB means LSB below 10 MHz (USB on 60 m) and USB above.
- With no mode in the spot, the band plan picks it as before. Region 2 now has CW on the US CW-only segments: 7.100-7.125, 14.099-14.150, 21.149-21.200 and 28.190-28.300 MHz. They used to give LSB or USB.
- The Radio and Spectrum pop-out windows now use your band plan region too.
- Reported by Rick W2JAZ: a CW spot click left the radio, and so Log4OM, on LSB.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre9/RELEASE_HISTORY.md).

## 2026-12-06 - v2.5.7-pre8 (pre-release)

*Click a spot and its call goes into Log4OM; the rotator can turn when you call a station; FT-991A IF tap corrected. Everything in v2.5.7-pre7 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Log4OM: click a spot, and its call goes into Log4OM** [§9.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre8/USER_MANUAL.md#93-log4om)

- Switch on **Send a clicked spot's call to Log4OM** in **Settings, Programs, Log4OM** (off by default; `127.0.0.1`, port `2241`), and tick **Enable remote control** in Log4OM (Connections, Remote Control tab).
- Clicking a spot in the DX Spots list, on any spectrum or waterfall, or a callsign in the CW Reader tunes the radio and puts the call in Log4OM's callsign box. Log4OM already follows the frequency and mode through rigctld.
- **Check connection** tests it. Asked for by Rick W2JAZ.

**Rotator: turn the beam when I call a station** [§9.10](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre8/USER_MANUAL.md#910-rotator)

- A new tick box in **Settings, Rotator**, off by default. When it's ticked, calling a station from the Spot Map turns the beam to its short-path heading. A single click never turns it.
- The rotator has now been tested on a real one: Rick W2JAZ's Yaesu G-800DXA.

**FT-991A IF tap corrected** [§6.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre8/USER_MANUAL.md#63-sdr-spectrum-display)

- The USB and LSB offsets from v2.5.7-pre6 were the wrong way round, so signals were drawn 3 kHz from the dial. Fixed and checked on the radio, mode by mode, by krisfail.
- RTTY follows the radio's RTTY SHIFT FREQ, DATA follows menu 064 OTHER DISP, and the axis now moves with IF SHIFT.

**Fixes**

- A CAT set the radio refuses is now reported as an error instead of looking like it worked (krisfail). After a mode change, APF is set again only in CW, so the log no longer fills with refusals.
- Spot Map: the Bands panel and the band column were empty with WS, because WS reports its dial as 0 when it controls the radio through YWC. YWC now uses the radio's frequency.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre8/RELEASE_HISTORY.md).

---

## 2026-12-05 - v2.5.7-pre7 (pre-release)

*One Voice Keyer page for both kinds of message: those kept on this computer and those in the radio's own memories. Everything in v2.5.7-pre6 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Voice Keyer: one page, two places to keep messages** [§25](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre7/USER_MANUAL.md#25-voice-keyer)

- The PC Voice Keyer and the radio's Voice Keyer are now one **Voice Keyer** page. A switch at the top, **Messages kept in**, chooses **This computer** or **The radio (PB1–PB5)**. It opens on This computer and remembers your choice.
- **This computer:** messages recorded in YWC and kept as .wav files on the shack PC. YWC keys the radio and plays them over its USB audio.
- **The radio:** the messages recorded into the radio's own voice memories, played from the radio.
- Open it with **Voice Keyer** in the Classic page's menu bar, or **MENU → PHONE → Voice Keyer** on the Radio page. The old PC Voice Keyer address opens the new page.
- **Play to (the radio)** now finds the sound device inside the Yaesu. It no longer picks the first USB AUDIO CODEC it sees, which on a desk with two radios could be the wrong radio's sound card. If it can't find the Yaesu's sound device it says so, and you can choose the device under Setup.

Earlier versions: [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre7/RELEASE_HISTORY.md).

---

## 2026-12-05 - v2.5.7-pre6 (pre-release)

*FT-991A spectrum from the 69.450 MHz IF OUT tap, and the rotator moves to its own Settings tab with Propagation and Lookup as Spot Map panels. Everything in v2.5.7-pre5 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**FT-991A: SDR spectrum from a 69.450 MHz IF tap (testers wanted)** [§6.3](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre6/USER_MANUAL.md#63-sdr-spectrum-display)

- With an IF OUT board fitted to the FT-991A (for example a PAT-70M) and the SDR set to 69.450 MHz, the SDR spectrum now lines up with the dial in every mode: LSB, USB, DATA, RTTY, CW, AM and FM.
- The offset for each mode can be fine-tuned under **Settings → SDR**. That box shows only when the radio is an FT-991A.
- The tap is used only when the SDR is set within 1 MHz of 69.450 MHz, so other set-ups are unchanged.
- Contributed by krisfail. Please report how it goes on your FT-991A.

**Rotator in Settings** [§9.10](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre6/USER_MANUAL.md#910-rotator)

- The rotator's COM port and baud rate move to a new **Rotator** tab in Settings. The Rotator page's Setup keeps only your grid.
- On the Radio page Menu, Rotator moves to SETUP.

**Spot Map: Propagation and Lookup panels** [§9.6](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre6/USER_MANUAL.md#96-spot-map-psk-reporter)

- Propagation and Callsign Lookup open in panels over the Spot Map that you can drag, resize or pop out to their own window. They leave the Radio page Menu and the Classic nav bar.
- Right-click a station on the map, in the list or in Best DX to look it up.
- The waiting notice says why spots can take a few minutes, and Propagation shows its figures in a table.
- Keys and clicks in the Colours box and the panels no longer reach the map, and Colours always lists all six colours.

---

## 2026-12-03 - v2.5.7-pre5 (pre-release)

*Rotator control for GS-232 rotator controllers, plus four new pages: Propagation, Callsign Lookup, QSO Recorder and a setup wizard. Everything in v2.5.7-pre4 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Rotator control (testers wanted)** [§9.10](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#910-rotator)

- A new **Rotator** page shows where the beam points and turns it, through a Yaesu GS-232A/B controller on a COM port, or a box that copies one (ERC and others).
- Choose the controller's COM port under **Setup**. Saving only reads the heading: **the rotator turns only when you press a Turn button**. STOP, or Esc, stops it at once.
- Type a bearing or a callsign; short path and long path buttons for a callsign.
- Once it is set up, the Callsign Lookup page gets **Turn rotator** buttons, each DX spot gets a compass button, and on the **Spot Map** a click on a station, or on any empty part of the map, gives **Turn rotator** and **Long path** buttons for that heading.
- The Spot Map's hover text now shows the beam heading to each station, short and long path, with or without a rotator, and a click no longer has to be exactly on the dot.
- It has been tested with a simulated controller, not yet with a real rotator. Please report how it goes on your rotator.

**Propagation page** [§9.7](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#97-propagation)

- Solar and band-condition figures from N0NBH's free feed at hamqsl.com, each with a few words on what it means. Made for a second monitor.

**Callsign Lookup page** [§9.8](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#98-callsign-lookup)

- Type a callsign for its country, distance and beam heading, with no account needed. With a QRZ or HamQTH login it adds the name, grid and QTH.

**QSO Recorder** [§9.9](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#99-qso-recorder)

- Records what the radio receives to .wav files on this PC. Type their call if you like, press **Record**, and **Stop** when the QSO is over.

**Setup wizard** [§3.1](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#31-setup-wizard)

- The first time YWC starts on a computer it opens a wizard that asks one question at a time: radio, port, baud rate, a connection test (nothing is transmitted) and band plan. Run it again from the link at the top of **Settings → Radio Connection**.

**N1MM Logger+: a clicked call stays on top** [§9.5](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#95-n1mm-logger)

- When you click a call in the CW Reader, other spots close by no longer push it off N1MM's band map while the radio stays on that frequency. They go to N1MM as soon as you tune away.
- The Settings help now says **Edit Favorites**, N1MM's own name for the button.

**Voice Setup link** [§17.8](https://github.com/mm5agm/Yaesu_Web_Control/blob/v2.5.7-pre5/USER_MANUAL.md#178-voice-setup-test-your-words)

- The voice command list starts with a link to the Voice Setup page.

---

## 2026-12-03 - v2.5.7-pre4 (pre-release)

*On the Radio page the mode now opens and closes the CW and RTTY windows, and the front panel reminder spells settings out in words. Everything in v2.5.7-pre3 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Radio page: the mode opens the CW and RTTY windows** [§5.23](USER_MANUAL.md#523-radio-panel)

- Changing to CW or CW-R opens the CW window; changing to RTTY or RTTY-R opens the RTTY window.
- Changing to any other mode closes that window again, so pressing **USB** while the RTTY window is open closes it and changes the mode.
- It follows the radio's own mode, so the radio's mode keys and voice control do the same. Torn-off pieces are left as they are.

**Front panel reminder in plain words** [Radio Menu](USER_MANUAL.md#radio-menu)

- The reminder now says *Mic gain changed from 50 to 0 in USB* rather than *MIC GAIN*, and the same for every setting: *Squelch*, *Automatic gain control*, *Preamp* (IPO), *Digital notch filter*, *Speech processor* and so on. Only RF and VOX stay as letters.
- Saved files are unchanged, so older files still load.

**Radio page: the SDR light says it's a light**

- Its hover text now says it's a light, not a switch: green while the spectrum source is sending, amber while it starts, red for a fault.

---

## 2026-12-02 - v2.5.7-pre3 (pre-release)

*Voice control now works on the Experimental UI and the Radio page, not just Classic. Everything in v2.5.7-pre2 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Voice control on every view** [§17.2](USER_MANUAL.md#172-enabling-voice-control)

- **Experimental UI:** the mic buttons in the VFO A and VFO B panels now work. Before, they stayed hidden.
- **Radio:** a new **VOICE** key under WINDOWS opens a window with a mic for MAIN and, on dual-receiver radios, SUB. Each has its step size and shows what was last heard. There is a **VOICE SETUP** link too. The key only appears when voice control is on in Settings.
- Right-click any mic, on any view, for the list of commands you can say.

---

## 2026-12-02 - v2.5.7-pre2 (pre-release)

*A new Voice Setup page tests each voice word one by one, voice can now reach 2 m and 70 cm on radios that have them, and the RTTY tuner no longer freezes on start. Everything in v2.5.7-pre1 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Voice Setup: test your words** [§17.8](USER_MANUAL.md#178-voice-setup-test-your-words)

- A new page, opened from Settings → Voice Control. Every word you can say is a big tile: tap it, say the word up to 3 times, and the tile goes green (**Works**), red (**Not heard**, with what it heard instead, such as "heard: forty") or orange (**Nearly**, the right word but not sure enough to act on).
- Groups: **Numbers**, **Whole frequencies**, **Modes** (in the same order as the mode list) and **Bands**. Only the bands and MHz your radio can tune are shown.
- Choose the grid size, from 1 × 1 up to 6 × 6 tiles. Big tiles suit switch and eye-gaze users.
- Results are saved after every try, so you can stop and carry on later.
- **Hear tries** plays back what the program heard on a tile's last try. **Test this page** listens for any word on the page.
- **Not for me** hides a tile for a word you'd never say, and takes it out of your voice words so it can't be heard by mistake. A word stays if it's the only way to say something. **Undo** and **Show hidden** bring tiles back.

**Teach Windows your voice first** [§17.2](USER_MANUAL.md#172-enabling-voice-control)

- Voice control works much better after Windows Speech Recognition training, which takes about 15 minutes. The manual, Settings and the Voice Setup page now say how to start it. Without it, the speech engine mishears number words such as fifteen and thirteen.

**Voice words** [§17.1](USER_MANUAL.md#171-what-you-can-say)

- Frequencies on 2 m and 70 cm can now be said, such as "tune to one four four point one seven four megahertz", and the bands as "two metres" and "seventy centimetres". Only on a radio that tunes them, such as the FT-991A.
- Whole MHz can be said digit by digit too: "one four point zero seven four" for 14.074.
- Only whole MHz in the ham bands are listened for, so fewer numbers get mixed up.
- New mode words, so every mode in the mode list can be said, including "ritty" for RTTY.
- "oh" for zero and "mega hertz" are gone; they were heard by mistake. Use "zero" and "megahertz".
- The band command won't send a band the radio can't tune.

**Fixes**

- The RTTY tuner could freeze after starting, until YWC was restarted. The capture device was opened twice at once. Thanks to Bruce VK2RT, whose log showed it.

---

## 2026-12-01 - v2.5.7-pre1 (pre-release)

*Spot Map lines follow the great circle, the short or the long way round. Everything in v2.5.6 is included. Install it over v2.5.6 or any pre-release; your settings are kept.*

**Spot Map: short or long path** [§9.6](USER_MANUAL.md#96-spot-map-psk-reporter)

- Each line from you to a station now follows the great circle, the way a signal really travels, so on the flat map it curves. Before, lines ran straight across the map, so a path from Australia to the USA could go the wrong way round the world.
- **Path** at the top picks **Short** (the start) or **Long**, and the page remembers it. PSK Reporter doesn't say which way a signal went, so pick the one you think it took. With **Long**, the tooltip also gives the long path distance; the list and Best DX stay short path.
- The same feature as Icom Web Control v1.7.0. Thanks to Paul, who spotted the lines on IWC.

---

## 2026-11-29 - v2.5.6

*A Spot Map for a second monitor, FT8 Tiles for one-click FT8, N1MM Logger+ sharing the radio, an audio waterfall for every radio, the radio menu file saving the front panel, four more radios, and Settings in a window of its own with tabs. Everything in the v2.5.6 pre-releases is included; their notes are below this entry. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spot Map** [§9.6](USER_MANUAL.md#96-spot-map-psk-reporter)

- A world map with a spot list, made for a second monitor: who hears you and who you hear, live from PSK Reporter, with the grey line, a UTC clock, a **Best DX** box and a **Bands** panel.
- Stations you decode appear within seconds, straight from WSJT-X, coloured for what they are doing: CQ, calling you, in QSO, 73 sent.
- Double-click a station you decoded and WSJT-X calls it. State borders and Maidenhead grid squares can be shown as you zoom in.

**FT8 Tiles** [§24](USER_MANUAL.md#24-ft8-tiles)

- A page of large one-click tiles for FT8 and FT4, for a switch, an eye-gaze tablet or Windows Voice Access: **Call 1** to **Call 9**, **Call CQ** (stops after 6 unanswered CQs), Stop transmit, Sort, Main page and the last QSO. The status line shows ALC and SWR while you transmit.
- Best with WSJT-Z. It is off until you turn it on in Settings. Made with and for Mike 2E0UMF.

**N1MM Logger+** [§9.5](USER_MANUAL.md#95-n1mm-logger)

- N1MM can share the radio with YWC: band buttons, frequency, mode and CW macros (PC KEYING = RTS) work through YWC. Start YWC first.
- Click a callsign in the CW Reader and it goes to N1MM's band map as a spot (port 7373). Thanks to Rick W2JAZ for testing.

**WSJT-X and loggers** [§9.1](USER_MANUAL.md#91-wsjt-x)

- If another program holds port 4532 when YWC starts, YWC keeps trying, so WSJT-X no longer says **Rig failure** until a restart. YWC stays open while WSJT-X, a logger or N1MM is connected.
- Log4OM shows the radio's frequency again, and Hamlib split works through rigctld.
- When WSJT-X or another program changes the mode, YWC now shows the new mode. Before, YWC could show AM while the radio was in DATA-U, and save the wrong mode for that band.

**Audio waterfall, for every radio**

- A waterfall of the radio's USB receive audio, 0 to 4 kHz, with a guess at each signal's mode (FT8, FT4, RTTY, CW, PSK and others). Click a signal to tune to it. On the Radio page (AUDIO), the RTTY Contest page and a page of its own.

**Radio menu file: the front panel too** [Radio menu](USER_MANUAL.md#radio-menu)

- **Save radio menu to file** now also saves the front panel settings (RF GAIN, AGC, IPO, NB, MIC GAIN, PROC, power and the rest), each per band or per mode the way the radio keeps it. YWC reminds you to save when they change.
- Now on the FTdx101MP and FTdx101D, and for testing on the FTDX10, FT-710 and FT-991A. Testers with those three radios are wanted.

**Transmit alerts** [§6.11](USER_MANUAL.md#611-transmit-alerts-high-swr-high-alc)

- A large red box on every YWC page when the SWR, or the ALC in the data modes, goes over your limit, whichever program is transmitting. YWC only reads the meters.

**New radios, for testing** [The FT-817, FT-818, FT-857 and FT-897](USER_MANUAL.md#the-ft-817-ft-818-ft-857-and-ft-897)

- The FT-817, FT-818, FT-857, FT-897 and FT-847, with VFO A and B on the FT-817 and FT-818. The FT-817 has been tried on a real radio; the others are built from the manuals.

**Settings** [§6](USER_MANUAL.md#6-settings-page)

- Settings opens in a window of its own, like WSJT-X's, with tabs along the top: Overview, Radio, Audio & SDR, Programs & Spots, CW & RTTY, Voice & Accessibility, Network, Backup and All settings. Save still saves every setting.
- The Serial Port box names each port and marks the Yaesu CAT port with a star. It picks nothing for you.
- A new installation opens on Settings, so you start by choosing the radio and its port.
- **Close YWC** from any browser frees the radio's COM port for another program.

**Spectrum and scope**

- Every spectrum has a **Sharp** look, now the default; **Classic** is still there for weak DX.
- The FTdx101's audio scope from the ACC board, and the ACC scope on the FTDX10.
- RTL-SDR, Airspy and HackRF receivers are found and stream again.

**Other changes**

- The CW window's panels can each go to a browser window of their own.
- The dial tunes on 2 m and 70 cm, with segments and the mouse wheel on the FT-991A.
- The DX cluster can log in to clusters that need a password.
- Docker: a host-network option for WSJT-X decodes, Linux by-id port names, and no app buttons.
- Voice Phrases no longer flags "off" as a duplicate.

---

## 2026-11-29 - v2.5.6-pre53 (pre-release)

*Click a callsign in the CW Reader and it goes to N1MM Logger+ as a spot, ready to take with the space bar. Everything in v2.5.6-pre52 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Click a call, and N1MM has it** ([#394](https://github.com/mm5agm/Yaesu_Web_Control/issues/394), [manual](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/USER_MANUAL.md#95-n1mm-logger))

- In a contest, N1MM users pick calls from the band map, and with YWC there was no way to get a call from the CW Reader there. N1MM takes no callsign from other programs, but it takes spots, as it does from CW Skimmer. Yaesu Web Control now has a spot feed for N1MM's Telnet window (**Settings**, **N1MM Logger+**, **Turn on the spot feed for N1MM**, port 7373).
- In N1MM's **Telnet** window, on the **Clusters** tab, click **Edit List** and add `127.0.0.1:7373`. Put your callsign in **Logon with**, choose the entry and click **Connect**.
- Click a callsign in the **CW Reader** and it goes to N1MM as a spot on the radio's frequency. It's in N1MM's band map, and N1MM puts it in the call-frame above the callsign box: press the space bar to pull it in.
- N1MM connects to one cluster at a time, so the feed passes on the spots from YWC's DX cluster as well (you can turn that off).
- Thanks to Rick W2JAZ, who found it missing in CQ WW CW.

---

## 2026-11-28 - v2.5.6-pre52 (pre-release)

*The Spot Map shows what each station you hear is doing, calls a station when you double-click it, and adds state borders and grid squares. Everything in v2.5.6-pre51 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spot Map: I heard, straight from WSJT-X** ([#485](https://github.com/mm5agm/Yaesu_Web_Control/pull/485), [manual](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/USER_MANUAL.md#96-spot-map-psk-reporter))

- Stations you decode now appear as **I heard** within seconds, taken straight from WSJT-X (or WS, WSJT-Z, JTDX) over UDP. Before, they came in bursts a few minutes apart, when WSJT-X's reports reached PSK Reporter. This works when the callsign comes from WSJT-X. The top bar shows **WSJT-X decodes: N**.

**What each station is doing, in colour**

- Each station you decoded takes a colour for its last message: **CQ**, **Calling you**, **In QSO** or **73 sent**. After 2 minutes it goes back to blue. The list shows a short tag (CQ, You, QSO, 73), and the station's tooltip says it in words.
- **Colours** at the top lets you choose your own colours. The standard set is chosen to stay apart for red-green and blue-yellow colour blindness.

**Call a station from the map**

- **Double-click** a station you decoded, on the map or in the list, and WSJT-X calls it. It's the same as double-clicking its decode in WSJT-X: WSJT-X sets up the QSO and transmits on the next period if **Enable Tx** is on, or if its settings turn it on.
- A single click opens a box with a **Call** button. For a station that's **In QSO**, it says **Call anyway**, as it's better to wait for its 73.
- WSJT-X needs **Accept UDP requests** ticked (Settings, Reporting tab), as for the FT8 Tiles.

**States and grid squares on the map**

- **States** (on to start with): zoom in and the borders of the US states, Canadian provinces, Australian states and the regions of Russia, Brazil, China, India, Indonesia and South Africa appear, with abbreviations (TX, ON, NSW) and then full names.
- **Grid** (off to start with): the Maidenhead grid, labelled: fields (FN, IO), then squares (FN31) as you zoom in, then subsquares (FN31pr).

**Spot Map fixes** ([#481](https://github.com/mm5agm/Yaesu_Web_Control/pull/481), [#482](https://github.com/mm5agm/Yaesu_Web_Control/pull/482), [#484](https://github.com/mm5agm/Yaesu_Web_Control/pull/484))

- **World** no longer cuts off the south (South Africa, South America, Australia) on a wide window.
- An empty map now says why: a **No spots yet** notice says when PSK Reporter last heard you, if it knows, and how spots will arrive.
- Pressing **Spot Map** again reuses the Spot Map window instead of opening another one.

See the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md) for earlier pre-releases.

## 2026-11-28 - v2.5.6-pre51 (pre-release)

*FT8 Tiles: Call CQ stops by itself, and the status line shows your transmit levels. Everything in v2.5.6-pre50 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT8 Tiles: Call CQ stops after 6, and ALC and SWR** ([#478](https://github.com/mm5agm/Yaesu_Web_Control/pull/478), [manual](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/USER_MANUAL.md#242-using-the-tiles))

- **Call CQ stops by itself** after 6 CQs in a row that nobody answered. The last CQ finishes first, and an answer starts the count again, so a QSO is never cut off. The tile says **Calling CQ 3 of 6** while it calls, and **stopped after 6, no answer** when it stops. It works with the browser closed.
- Change the number in Settings, under WSJT-X UDP Settings: **Call CQ stops after**. 0 keeps calling until you click **Stop transmit**.
- **Your transmit levels** on the status line: the radio's ALC and SWR while you transmit, for example **ALC 4% · SWR 1.2:1**, and the last transmission for 10 minutes after. It turns red over the TX alert limits, and says to turn **Pwr** down in WSJT-X if the ALC is too high.
- Thanks to Mike 2E0UMF, who asked for both.

FT-710, FT-991A and FTDX10 owners: testers are still wanted for the radio menu file and front panel save in v2.5.6-pre45 and pre47. Please tell us how it went in [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

See the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md) for earlier pre-releases.

## 2026-11-28 - v2.5.6-pre50 (pre-release)

*The Spot Map fits one whole world in the window. Everything in v2.5.6-pre49 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spot Map: one whole world** ([#476](https://github.com/mm5agm/Yaesu_Web_Control/pull/476), [manual](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/USER_MANUAL.md#96-spot-map-psk-reporter))

- The map opens with exactly **one world across the window**, centred on you, and keeps it fitted when you resize the window or the right-hand side.
- The mouse wheel and the **+** and **−** buttons zoom in **small steps**, so you can get the view just right.
- Pan or zoom, and the page **opens on that view** next time.
- **World** at the top brings back the whole world.

FT-710, FT-991A and FTDX10 owners: testers are still wanted for the radio menu file and front panel save in v2.5.6-pre45 and pre47. Please tell us how it went in [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

See the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md) for earlier pre-releases.

## 2026-11-28 - v2.5.6-pre49 (pre-release)

*The Spot Map gets a UTC clock, the grey line and a Best DX box. Everything in v2.5.6-pre48 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spot Map: clock, grey line and Best DX** ([#474](https://github.com/mm5agm/Yaesu_Web_Control/pull/474), [manual](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/USER_MANUAL.md#96-spot-map-psk-reporter))

- A **UTC clock** in the top bar.
- **The grey line:** the night side of the Earth is shaded on the map, with a thin yellow line where the sun is rising or setting, and a sun where it is overhead. It moves with the time. **Grey line** at the top hides or shows it.
- **Best DX** at the top of the right-hand side: your furthest station each way, the one that heard you and the one you heard, with band, time and distance. It follows **Last** and a band picked in the band panel. Click one to go to it on the map. **Best DX** at the top hides or shows it.

FT-710, FT-991A and FTDX10 owners: testers are still wanted for the radio menu file and front panel save in v2.5.6-pre45 and pre47. Please tell us how it went in [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

See the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md) for earlier pre-releases.

## 2026-11-28 - v2.5.6-pre48 (pre-release)

*The Spot Map gets a band panel: who heard you, and who you heard, on each band. Everything in v2.5.6-pre47 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spot Map: band panel** ([#471](https://github.com/mm5agm/Yaesu_Web_Control/pull/471), [#472](https://github.com/mm5agm/Yaesu_Web_Control/pull/472), [manual](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/USER_MANUAL.md#96-spot-map-psk-reporter))

- A panel above the spot list shows, for each band, how many stations **heard you** (orange bar) and how many **you heard** (blue bar), over the **Last** time you picked. The busiest band stands out at a glance.
- A station heard on two bands counts on both, so the bands can add up to more than the totals at the top.
- **Click a band** to show only that band on the map, in the list and in the totals. Click it again, or **All bands**, to see every band.
- **Bands** at the top hides or shows the panel, and is remembered like **List**. Drag the bar beside the map to resize the right-hand side.

FT-710, FT-991A and FTDX10 owners: testers are still wanted for the radio menu file and front panel save in v2.5.6-pre45 and pre47. Please tell us how it went in [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

See the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md) for earlier pre-releases.

## 2026-11-28 - v2.5.6-pre47 (pre-release)

> **Testers urgently needed: FT-710 and FT-991A owners.** This pre-release adds the radio menu file and front panel save to the FT-710 and FT-991A. It was built from Yaesu's CAT manuals and has not been tried on either radio, because I don't have one. If you have an FT-710 or FT-991A, please save a file, check that the values match your radio's menu, and tell us how it went in [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions). Even "it worked" helps. FTDX10 owners are still wanted for v2.5.6-pre45 too.

*The FT-710 and FT-991A can now save their menu and front panel settings to a file and load them back, as the FTdx101 and FTDX10 can. Everything in v2.5.6-pre46 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Radio menu file: FT-710 and FT-991A** ([#469](https://github.com/mm5agm/Yaesu_Web_Control/pull/469), [manual](USER_MANUAL.md#radio-menu))

- **Save radio menu to file** (Settings) now works on the FT-710 and FT-991A. It saves every menu item and the front panel settings (RF GAIN, AGC, ATT, IPO, NB, MIC GAIN, PROC, power and the rest).
- **FT-710:** all 296 menu items, including the five PRESET groups. The front panel settings are the same as the FTdx101's. RF POWER and MAX POWER go up to 100 W.
- **FT-991A:** all 152 menu items. Its menu is numbered 001 to 153, so the file shows three-digit menu numbers. ATT is OFF/ON, WIDTH is step 0 to 21, and there is no PSK mode. BREAK-IN DELAY, VOX DELAY and VOX GAIN are menu items on this radio, so they are saved with the menu. 2m and 70cm are bands of their own.
- Each radio's menu is its own, so menu items only load into the same model. Front panel settings still load.
- **Testers, please check:**
  - that **Save** finishes and the file's values match your radio's menu;
  - that **Load** of a file with one changed setting changes only that setting;
  - that front panel settings such as WIDTH, NB and AGC come back on the right band and mode.

---

## 2026-11-28 - v2.5.6-pre46 (pre-release)

*Fixes WSJT-X losing its link to the radio ("Rig failure") after YWC restarts, and YWC closing while WSJT-X or N1MM is still using it. Everything in v2.5.6-pre45 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**WSJT-X and loggers: rigctld link** ([#467](https://github.com/mm5agm/Yaesu_Web_Control/pull/467), [manual](USER_MANUAL.md#91-wsjt-x))

- If another program has port 4532 when YWC starts, even for a second, YWC now tries again every 2 seconds. Before, it tried once and gave up, and WSJT-X said **Rig failure** or "connection refused" until YWC was restarted. Thanks to the tester whose log found it.
- The log names the program holding the port, and says when the port comes free.
- **Settings → WSJT-X and loggers (rigctld)** is a new section. It shows whether YWC is listening on port 4532 and how many programs are connected.
- YWC no longer closes itself while WSJT-X, a logger or N1MM is connected, even when the last browser tab has gone. It closes about 30 seconds after they disconnect, if **Automatically exit when no browser is connected** is on.

---

## 2026-11-27 - v2.5.6-pre45 (pre-release)

> **Testers urgently needed: FTDX10 owners.** This pre-release adds the radio menu file and front panel save to the FTDX10. It was built from Yaesu's manuals and has not been tried on a real FTDX10, because I don't have one. If you have an FTDX10, please save a file, check that the values match your radio's menu, and tell us how it went in [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions). Even "it worked" helps. v2.5.5 has been downloaded 377 times, but only two or three people have sent feedback.

*The FTDX10 can now save its menu and front panel settings to a file and load them back, as the FTdx101MP and FTdx101D can. Everything in v2.5.6-pre44 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Radio menu file: FTDX10** ([#465](https://github.com/mm5agm/Yaesu_Web_Control/pull/465), [manual](USER_MANUAL.md#radio-menu))

- **Save radio menu to file** (Settings) now works on the FTDX10. It saves every menu item and the front panel settings (RF GAIN, AGC, IPO, NB, MIC GAIN, PROC, power and the rest) in the same way as on the FTdx101.
- The FTDX10 menu has its own items: AF TREBLE/MIDDLE/BASS GAIN, the FM repeater and tone settings, SPLIT FREQ DISPLAY, and CW WAVE SHAPE 4/6/8 ms.
- RF POWER and MAX POWER go up to 100 W.
- The FTDX10 and FTdx101 use the same menu numbers for different items. So menu items in a file from an FTdx101 are never loaded into an FTDX10, or the other way round. The preview shows them as not loaded. Front panel settings still load.
- **Testers, please check:**
  - that **Save** finishes and the file's values match your radio's menu;
  - that **Load** of a file with one changed setting changes only that setting;
  - PREAMP (IPO) and WIDTH in a few modes.

---

## 2026-11-27 - v2.5.6-pre44 (pre-release)

*The radio menu file now saves the front panel too: RF GAIN, AGC, IPO, NB, MIC GAIN, PROC, power and the rest. YWC reminds you to save when they change. Everything in v2.5.6-pre43 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Radio menu file: front panel settings** ([#462](https://github.com/mm5agm/Yaesu_Web_Control/pull/462), [manual](USER_MANUAL.md#radio-menu))

- **Save radio menu to file** (Settings, FTdx101MP and FTdx101D) now also saves every front panel setting except the volume (AF GAIN) and the frequency.
- Each is saved the way the radio keeps it:
  - once for the radio: RF GAIN, SQUELCH, KEY SPEED and similar;
  - per band: IPO, ATT, NB and NR;
  - per band and mode: AGC, WIDTH, NOTCH and CONTOUR;
  - per mode: MIC GAIN, AMC, PROC, RF POWER, MONITOR and VOX GAIN.
- Per-band settings are saved for the band you are on. To keep another band's, change band and save again.
- To read the per-mode settings, YWC switches the main band through the modes and then puts your mode back. It never changes mode while the radio transmits.
- Loading lists them as, for example, **MIC GAIN (USB)** or **AGC (USB, 20m)**.
  - Settings that change how the radio transmits are marked TX and start unticked.
  - A setting saved for another band is skipped, with a note.
- Files from an older YWC still load as before.

**Reminder to save the radio menu**

- When YWC starts, a banner asks you to save if:
  - there is no saved file yet;
  - the newest file is 30 days old;
  - a front panel setting differs from the newest file, for example *MIC GAIN changed from 50 to 0 in USB*.
- **Save now** saves straight away. **Not now** waits a week.
- When you close YWC, the Close YWC page and the tray's Exit offer **Save and close** if a front panel setting changed while YWC was running.

**Manual: no power in DATA-U** ([#461](https://github.com/mm5agm/Yaesu_Web_Control/pull/461), [manual](USER_MANUAL.md#151-wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode))

- The WSJT-X setup now covers the Audio tab.
- FAQ 15.1 has a checklist for when the radio shows no power.

## 2026-11-26 - v2.5.6-pre43 (pre-release)

*Two fixes from an FT-817 tester: the power meter no longer sits at full scale, and Settings keeps the baud rate you choose. Everything in v2.5.6-pre42 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-817/818/857/897 power meter at full scale** ([#458](https://github.com/mm5agm/Yaesu_Web_Control/pull/458), Discussion [#379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))

- If you first ran YWC before it had a table for your radio, your calibration file kept the table for a 200 W radio. On that scale even 1 bar of power showed as 5 W or more.
- YWC now checks each meter when it starts. If a meter still has a table you never edited, and that table isn't the one for your radio, YWC swaps in the right one.
- Meters you calibrated yourself are kept.

**Settings: Baud Rate and Web Address are kept** ([#458](https://github.com/mm5agm/Yaesu_Web_Control/pull/458))

- Saving Settings changed any baud rate below 38400 (4800, 9600, 19200) to 38400, and changed Web Address "localhost" to All Interfaces. Both now keep what you chose.
- If either was changed on you, set it once more in Settings and save.

## 2026-11-25 - v2.5.6-pre42 (pre-release)

*Close YWC from any browser with one click, and free the radio's COM port for another program. Everything in v2.5.6-pre41 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Close YWC from the browser** ([#454](https://github.com/mm5agm/Yaesu_Web_Control/pull/454), [manual](USER_MANUAL.md#4-starting-the-application))

- A new page with two big buttons, **Close YWC** and **Cancel**. Close YWC shuts the app down the same way as the tray's Exit, from any browser, including a tablet in another room.
- The radio's COM port is then free, so another program (HRD, for example) can open it.
- Open it from **Close YWC** in the Radio page menu (EXIT), in the Classic menu bar, or the red button at the top right of the FT8 Tiles page.
- If **Turn the radio off when Yaesu Web Control closes** is ticked in Settings, the page says the radio will switch off too.
- To start YWC again, use its desktop shortcut on the PC it runs on.
- In Docker the button is greyed out: stop it with `docker compose down`.

## 2026-11-25 - v2.5.6-pre41 (pre-release)

*A new Spot Map page shows who hears you and who you hear, live from PSK Reporter, for a second monitor. FT8 Tiles gets a Call CQ tile. Everything in v2.5.6-pre40 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spot Map** ([#451](https://github.com/mm5agm/Yaesu_Web_Control/pull/451), [manual](USER_MANUAL.md#96-spot-map-psk-reporter))

- A new page, made for a second monitor: a world map with a spot list beside it. Open it from the Radio page menu (RECEIVE) or the Classic menu bar.
- Orange dots are stations that heard you, blue dots are stations you heard, and yellow is you. Spots from the last 3 minutes are drawn bigger.
- The list shows Who, Band, SNR, Distance and Time UTC. Click a column heading to sort it, or click a row to go to that station on the map. Drag the grip to resize the list, or hide it with **List**.
- **Show** (both, heard me, I heard), **Last** (5 minutes to 24 hours) and km or miles are remembered.
- Your callsign and grid come from WSJT-X. Without WSJT-X the page asks once and remembers them.
- Spots arrive live from PSK Reporter, and the last 24 hours load when the page opens. PSK Reporter spots can be up to 5 minutes late, because WSJT-X sends them in batches.
- It only receives. The page never touches the radio.

**FT8 Tiles: Call CQ** ([#452](https://github.com/mm5agm/Yaesu_Web_Control/pull/452), [manual](USER_MANUAL.md#242-using-the-tiles))

- **Call CQ** replaces the **Auto Call off** tile. It turns on WSJT-Z's Auto CQ, and WSJT-Z then calls CQ until a station answers, works them and logs the QSO.
- It waits for the start of the next period, so the first CQ always goes out in full. Until then the tile reads **CQ next period**.
- While CQ is going out the tile turns orange and reads **Calling CQ**, whatever started it.
- **Stop transmit** now also turns Auto CQ and Auto Call off, so WSJT-Z doesn't start again on the next period.
- Call CQ needs WSJT-Z. WS and standard WSJT-X have no Auto CQ and ignore it.

---

## 2026-11-25 - v2.5.6-pre40 (pre-release)

*The FT-817/818 now writes the raw power bytes to the log while you transmit, so the power meter going to full scale can be tracked down. The N1MM help is clearer too. Everything in v2.5.6-pre39 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-817/818: power meter bytes in the log** ([#449](https://github.com/mm5agm/Yaesu_Web_Control/pull/449), [D#379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))

- While the radio transmits, the log gets a line `transmit power bytes F7=.. BD=.. -> n/255` each time the radio's answer changes. It shows what the radio sent and what YWC made of it.
- This is logging only. The meters work as they did in pre39.

**N1MM Logger+ help** ([#448](https://github.com/mm5agm/Yaesu_Web_Control/pull/448), [manual](USER_MANUAL.md#95-n1mm-logger))

- Settings and the manual now say to start YWC before N1MM, or restart N1MM if it was started first.
- They also say to set PC KEYING on the radio to RTS, to match N1MM's CW keying pin.

---

## 2026-11-25 - v2.5.6-pre39 (pre-release)

*Each panel of the CW window can now go to a browser window of its own, so the keyer, memories, reader and send can each sit on a different monitor. Everything in v2.5.6-pre38 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**CW window: tear off any panel** ([#446](https://github.com/mm5agm/Yaesu_Web_Control/pull/446), [manual](USER_MANUAL.md#523-radio-panel))

- The CW window on the Radio page looks as it did, but **KEYER**, **MEMORIES**, **READER** and **SEND** each have a **⇱** key now. It opens just that panel in a browser window, which you can put on a second or third monitor.
- **⇱ WINDOW** in the title bar still takes the whole CW window out, and its panels have the same **⇱** keys there.
- While a panel is out it leaves the CW window. **REATTACH**, or closing its window with **×**, puts it back where it came from.
- If every panel of a popped-out CW window goes to a window of its own, the empty CW window closes, and closed panels then go back to the Radio page.
- Closing any panel's own window with **×** now puts the panel back, as **REATTACH** does. That includes the RTTY tuner and DX spots.

Thanks to Rick W2JAZ for the idea.

**For developers**

- `core/js/radio-panel/panel-windows.js`: a panel marked `popAlone` keeps its own ⇱ in a group that pops out whole. `window-popout.js` takes `onPopout` and returns `setPanelShown`. Both are opt-in, so IWC is unchanged.
- `/RadioWindow?g=cw&p=keyer` (or `p=cwMem`) shows one panel alone.

---

## 2026-11-24 - v2.5.6-pre38 (pre-release)

*The FT8 Tiles page gets a Main page tile, a Sort tile, a plainer status line and the last QSO. Everything in v2.5.6-pre37 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT8 Tiles** ([#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332), [manual](USER_MANUAL.md#24-ft8-tiles))

- **A Main page tile** goes to YWC's Radio page. Until now the only way off the tiles page was the browser's address bar.
- **A Sort tile** puts the stations in order: as heard, by strength, newest first or by callsign, stepping to the next each click. Stations calling you stay first. The stations move only when you click it, so a tile you're reaching for doesn't change under you.
- **A status line** under the top bar says what WSJT-Z is doing in words: transmitting, waiting to transmit or not transmitting, who to, and the message it is sending or sent last.
- **The last QSO** shows on the status line, with whether WSJT-Z logged it.
- **Stop transmit** is now the same size as the other tiles, to make room. It is still red and still in the top-right corner.

**For developers**

- `/api/wsjtx/calls` includes `txMessage`, the Tx Message from WSJT-X's Status (WSJT-X 2.6 or later; empty from older versions).
- `Tests/js` holds Node tests for the tiles' sort, status and last-QSO logic: `node --test "Tests/js/*.test.mjs"`.

---

## 2026-11-24 - v2.5.6-pre37 (pre-release)

*N1MM Logger+'s band buttons change band straight away again. Everything in v2.5.6-pre36 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**N1MM Logger+** ([#394](https://github.com/mm5agm/Yaesu_Web_Control/issues/394))

- **N1MM's band buttons no longer snap back to the old band.** N1MM asks the radio for some things it doesn't answer, such as the mic gain in CW. YWC waited for each of those answers, so N1MM's questions piled up, and a band change could wait 15 seconds behind them while N1MM put the old band back. Now, once the radio has missed the same question twice, YWC stops asking it for 30 seconds and moves straight on. The log says when that happens.

---

## 2026-11-24 - v2.5.6-pre36 (pre-release)

*The WSJT-X launcher button can be switched on again, and the DX cluster can log in to clusters that ask for a password. Everything in v2.5.6-pre35 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Application Setup**

- **The WSJT-X button's Show switch is saved again.** Since v2.5.6-pre14, Application 1 (WSJT-X by default) always went back to off when you pressed Save, so its button never appeared on the main page. The other four buttons weren't affected. ([#439](https://github.com/mm5agm/Yaesu_Web_Control/issues/439))

**DX cluster** ([manual](USER_MANUAL.md#66-dx-cluster))

- **A Password box in Settings, DX Cluster**, for clusters that ask for a password after the callsign. YWC sends it after your callsign, and **Test cluster connection** sends it too. Leave it blank if your cluster doesn't ask. Cluster logins aren't encrypted, so don't reuse a password from anywhere else. The password isn't written to the logs.
- **A password prompt no longer gets your callsign as the answer.** YWC used to answer any cluster prompt ending in ":" with the callsign, so a cluster that asked for a password got the callsign instead, and the login failed.

**For developers**

- **`/api/cat/status` includes the RF gain** of both receivers (`rfGain` in `vfoA` and `vfoB`).

## 2026-11-24 - v2.5.6-pre35 (pre-release)

*FT-991A users on 2 m and 70 cm can tune with the mouse wheel on the spectrum and on the Video page's digits. Everything in v2.5.6-pre34 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-991A**

- **The mouse wheel and drag on the main page's SDR spectrum tune above 75 MHz.** Both stopped at a fixed 75 MHz, so on 2 m every wheel notch sent the radio to 75 MHz, which it refused, and the display jumped there for a second or two. They now go up to the radio's own limit, 470 MHz on the FT-991A. The same fix applies to the dial on the spectrum window and to voice control's "move to" and "tune up/down". ([D#404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))
- **The wheel on the Video page's frequency digits works above 75 MHz.** It said "out of range" for anything higher.
- **The Flex-style UI's spectrum** had the same 75 MHz limit, and it's fixed too.

## 2026-11-24 - v2.5.6-pre34 (pre-release)

*An RTL-SDR that stopped straight after starting now streams, and the FT8 Tiles show a banner when WSJT-Z logs a QSO. Everything in v2.5.6-pre33 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**SDR spectrum**

- **RTL-SDR (and other SoapySDR devices) keep streaming when the first reads time out.** The dongle opened and started, then YWC stopped it 70 ms later and restarted it every few seconds, so the spectrum never appeared. The RTL-SDR takes a moment to deliver its first samples, and YWC treated SoapySDR's "timeout, try again" as a failure. Timeouts and overflows are now retried. A device that sends nothing for 5 seconds still stops, and the log says so. ([D#404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))

**FT8 Tiles** ([manual](USER_MANUAL.md#24-ft8-tiles))

- **A green "Logged ✓" banner when WSJT-Z logs a QSO**, for example *Logged ✓ G4ABC · 14.075.512 · FT8 · sent -10 rcvd -12*, shown for 30 seconds. WSJT-Z's Log QSO window can't be clicked from the tiles, so to log without going to the shack PC, untick **Prompt me to log QSO** on WSJT-Z's Reporting tab: WSJT-Z then logs each QSO by itself and the banner confirms it. ([#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332))

## 2026-11-24 - v2.5.6-pre33 (pre-release)

*For FT-817 and FT-818 users: setting the mode or frequency of the other VFO works, and a click on a VFO panel's header selects that VFO. Everything in v2.5.6-pre32 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-817 and FT-818** [The FT-817, FT-818, FT-857 and FT-897](USER_MANUAL.md#the-ft-817-ft-818-ft-857-and-ft-897)

- **The mode and frequency of the other VFO can be set.** The radio can only change the VFO it's on, so YWC swaps to the other VFO, makes the change and swaps back. YWC checked which VFO the radio was on only 60 ms after the swap. Some radios still showed the old VFO then, so YWC gave up: the change wasn't made, and the radio was left on the other VFO. YWC now waits up to 400 ms for the radio to show the swap, makes the change and swaps back. If the radio still hasn't shown it, the log says so. ([D#379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))

**Main page**

- **Click a VFO panel's header to select that VFO** on a radio with one receiver: it does what the RX A / B buttons in the toolbar do. Clicks on the buttons inside the header still work as before. On the FTdx101, the header already selected MAIN or SUB. Not on the FT-991A, which can't choose its receive VFO over CAT. ([D#379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))

**Logs**

- **A frequency change is logged only when the band changes.** Every frequency update wrote a line, which made up 90% of one user's log and buried the lines that mattered. The full record is still there at Debug level.

## 2026-11-24 - v2.5.6-pre32 (pre-release)

*For N1MM Logger+ testers: the log now shows what N1MM sends, to track down band buttons that don't work and a lock-up. Everything in v2.5.6-pre31 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**N1MM Logger+** [N1MM Logger+](USER_MANUAL.md#95-n1mm-logger)

- **The log shows every command N1MM sends to change the radio**: frequency, mode, band and macro commands. It also notes up to 50 reads the radio didn't answer (up from 10), and says when N1MM was kept waiting more than 1.5 seconds. ([#394](https://github.com/mm5agm/Yaesu_Web_Control/issues/394))
- **A read after a change gets a fresh answer.** When N1MM changes the frequency and then reads it back, the read can no longer share an answer the radio gave before the change, which would have carried the old band. ([#394](https://github.com/mm5agm/Yaesu_Web_Control/issues/394))

## 2026-11-23 - v2.5.6-pre31 (pre-release)

*RTL-SDR, Airspy and HackRF devices should now start streaming. Everything in v2.5.6-pre30 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**SDR spectrum** [SDR Spectrum Display](USER_MANUAL.md#63-sdr-spectrum-display)

- **SoapySDR devices are asked for their receive side.** YWC used the wrong number for "receive", which SoapySDR reads as "transmit". So an RTL-SDR was found and opened, then refused to stream, and the log said only "setupStream returned null stream". YWC now asks for the receive side. If a device still refuses, the log gives the driver's own reason. ([D#404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))

## 2026-11-23 - v2.5.6-pre30 (pre-release)

*N1MM Logger+ gets every answer quickly, and RTL-SDR, Airspy and HackRF scans should no longer crash. Everything in v2.5.6-pre29 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**N1MM Logger+** [N1MM Logger+](USER_MANUAL.md#95-n1mm-logger)

- **N1MM's reads are answered, and quickly.** When N1MM and YWC asked the radio the same thing at once (both read the transmit state), one of them could lose the answer and wait a second for nothing. That slowed N1MM's band buttons, and a run of missed answers is what makes N1MM show "Click to Reset Radio". In a bench test that polls like N1MM, 5 of 136 polls went unanswered before this fix and none after, and the slowest poll dropped from about 1 s to 74 ms. Each answer now goes back to N1MM as soon as the radio gives it, and the log counts any read the radio didn't answer in time. ([#394](https://github.com/mm5agm/Yaesu_Web_Control/issues/394))

**SDR spectrum** [SDR Spectrum Display](USER_MANUAL.md#63-sdr-spectrum-display)

- **The SoapySDR scan brings its own Visual C++ runtime.** The RTL-SDR, Airspy and HackRF drivers need Microsoft's Visual C++ runtime. YWC used whatever copy Windows had, and an older one crashes every scan, even with nothing plugged in. The runtime now comes with YWC, and the log shows which copy loaded. ([D#404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))
- **Disable SDR / Clear Device saves straight away.** It used to empty the boxes only, so unless Save Settings was pressed too, the old device stayed saved and YWC kept trying to open it. ([D#404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))

## 2026-11-23 - v2.5.6-pre29 (pre-release)

*Launch buttons always have a name, and the release date is right. Everything in v2.5.6-pre28 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Application launch buttons** [Application Setup](USER_MANUAL.md#7-application-setup)

- **A launch button can't lose its name.** On Application Setup, an empty Button Name box shows the default name in grey, so it looked filled in, and saving it gave a Home button with no text: a thin red line. An empty name now means the default (WSJT-X, JTAlert, Log4OM, GridTracker, Fldigi), and settings already saved that way are mended when YWC starts. ([#420](https://github.com/mm5agm/Yaesu_Web_Control/issues/420))

**About and Diagnostics**

- **The release date is the day the build was made.** Every pre-release showed a date set by hand, so pre28 said 2026-11-16 when it came out on 2026-11-23. ([#420](https://github.com/mm5agm/Yaesu_Web_Control/issues/420))

## 2026-11-23 - v2.5.6-pre28 (pre-release)

*FTdx101: the Radio Display's tiles cover both VFOs. Everything in v2.5.6-pre27 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FTdx101 Radio Display** [Radio Display](USER_MANUAL.md#19-radio-display)

- **VFO B's frequency has tiles.** Only VFO A's digits had them. Now each digit of VFO B can be stepped with the mouse wheel too.
- **Large and small digits.** The radio draws the active VFO's frequency large and the other one small. Each VFO now has tiles for both sizes, and the page uses the set that matches, by whether the scope shows MAIN or SUB. Checked on an FTdx101MP both ways round.
- **ANT, ATT, IPO, R.FIL and AGC for each VFO.** These tiles were five cells stretched across both VFOs. Now there are five for VFO A and five for VFO B, and a click changes the setting on the VFO it is under.
- **The meter tile** reaches the SWR meter's right-hand scales (dB, VDD, A).

## 2026-11-23 - v2.5.6-pre27 (pre-release)

*Docker and macOS: the scope works again. Nothing changes on Windows. Everything in v2.5.6-pre26 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Docker and macOS** [Linux Docker](USER_MANUAL.md#23-linux-docker-including-raspberry-pi)

- **The scope's settings load again.** Since v2.5.6-pre18 the scope API failed in Docker and on macOS with "Unable to resolve service", because a part it needs was only set up in the Windows build. It is now set up on every platform, and a new test checks that every API's services exist on all of them. ([#390](https://github.com/mm5agm/Yaesu_Web_Control/issues/390))

## 2026-11-23 - v2.5.6-pre26 (pre-release)

*FT-817 and FT-818: the Home page follows VFO A and B. Everything in v2.5.6-pre25 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-817 and FT-818** [The FT-817, FT-818, FT-857 and FT-897](USER_MANUAL.md#the-ft-817-ft-818-ft-857-and-ft-897)

- **Home shows VFO A and B.** It showed only VFO A, as it does for the FT-847, FT-857 and FT-897. Now both VFOs are there, with a frame round the one the radio is on, and the **RX A / B** keys swap between them. The TX keys stay hidden: split isn't on these radios' CAT. ([#379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))
- **Band keys work on VFO B.** With the radio on VFO B, a band key for VFO A did nothing. Now a band, frequency or mode for the VFO the radio isn't on swaps to it, sets it and swaps back, as Hamlib does, so the radio stays on the VFO it was on. Never while transmitting.
- **TX key:** with CAT PTT off (it always is on these radios), the TX key no longer shows the radio as transmitting.

## 2026-11-23 - v2.5.6-pre25 (pre-release)

*A host-network option for Docker, for WSJT-X and JTDX decodes. Nothing changes for Windows or macOS. Everything in v2.5.6-pre24 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Docker: host network for the decodes** [Linux Docker](USER_MANUAL.md#23-linux-docker-including-raspberry-pi)

- `docker-compose.yml` now has a `network_mode: host` line, commented out. Uncomment it and the decodes from WSJT-X or JTDX (UDP multicast on 239.255.0.1 port 2237) reach YWC, which they can't through Docker's normal bridge network. YWC on 8080 and 8443, rigctld on 4532 and the N1MM CAT port on 4535 are then on the host's own address. Glenn confirmed host mode works on Ubuntu. ([#390](https://github.com/mm5agm/Yaesu_Web_Control/issues/390))
- For the normal bridge network, there are commented-out port lines for rigctld (4532) and the N1MM CAT port (4535).
- **Two radios:** one container per radio, with its own data folder and serial port; the comments show the ports to give the second one.

## 2026-11-23 - v2.5.6-pre24 (pre-release)

*FT-817 fixes from the first test on a real radio, and a PC load panel in Diagnostics. Everything in v2.5.6-pre23 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-817, FT-818, FT-857 and FT-897** [The FT-817, FT-818, FT-857 and FT-897](USER_MANUAL.md#the-ft-817-ft-818-ft-857-and-ft-897)

- **Wrong frequency after a change.** These radios answer every command that sets something with a one-byte "OK". YWC didn't read it, so when it came late it got in front of the next frequency reading, and 432.039 MHz showed as 4.320390 MHz. YWC now waits for it. ([Discussion #379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))
- **Changes made on the radio now reach YWC.** A mode change, or A/B pressed on the radio, never showed in YWC, because the meter readings kept YWC too busy to check the radio. It now checks every 300 ms whatever else is going on. ([Discussion #379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))
- **Power on the FT-817 and FT-818.** YWC now reads the power the way Hamlib does, so 5 W reads 5 W, not near zero. The PO meter on the Radio page reads 0 to 5 W (FT-818: 0 to 6 W) instead of 0 to 200 W. ([Discussion #379](https://github.com/mm5agm/Yaesu_Web_Control/discussions/379))

**Diagnostics: PC and YWC load** [Diagnostics](USER_MANUAL.md#11-diagnostics)

- A new **PC and YWC load** panel shows the PC's CPU, YWC's CPU and how long YWC waits for a free thread, every 2 seconds, with the last 50 events since YWC started. **Copy to clipboard** copies it for pasting into a GitHub report. ([#412](https://github.com/mm5agm/Yaesu_Web_Control/pull/412))
- When YWC is starved of time (the PC is busy, or was asleep), the log now says so, and says when it recovered. If the meter readings stop moving for 20 seconds, the log says what they were waiting for.

## 2026-11-22 - v2.5.6-pre23 (pre-release)

*More detail in the log when the SDR scan crashes. Everything in v2.5.6-pre22 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**SDR scan diagnostics** [SDR Spectrum Display](USER_MANUAL.md#63-sdr-spectrum-display)

- When the SDR scan crashes and YWC scans each driver on its own, the USB library the drivers share (libusb) now writes its own step-by-step record to the log. The last lines before a crash show which USB device it had reached. It's only on for those re-scans, so a scan that works logs nothing extra. ([Discussion #404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))

## 2026-11-22 - v2.5.6-pre22 (pre-release)

*The SDR scan names the driver that crashes it, and finer control on the Classic page. Everything in v2.5.6-pre21 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**SDR scan: each driver on its own after a crash** [SDR Spectrum Display](USER_MANUAL.md#63-sdr-spectrum-display)

- SoapySDR asks every SDR driver for devices in one go, so when one driver crashed the scan, the others' devices were lost too and nothing said which driver it was. Now, when the scan crashes, YWC scans each driver (RTL-SDR, HackRF, Airspy and so on) again on its own. The ones that work list their devices as usual, and the note on the Settings page and the log name the one that crashed. ([Discussion #404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))
- If you see that note, please report it with the log.

**Classic page: mouse wheel on sliders** [Main Control Panel](USER_MANUAL.md#5-main-control-panel)

- Every slider moves one step for each notch of the mouse wheel while the mouse is over it, ten with **Shift** held. Scrolling the page past a slider doesn't change it. ([#145](https://github.com/mm5agm/Yaesu_Web_Control/issues/145))
- The transmit sliders (Power, MIC Gain, PROC, Mon level, VOX and the remote audio TX gain) only take the wheel after you click on them, so a stray wheel can't raise the power.

**Classic page: frequency keypad** [Frequency Display and Tuning](USER_MANUAL.md#56-frequency-display-and-tuning)

- A new **.** key: type `3.630` for 3.630 MHz or `14.074` for 14.074 MHz, with no leading zero. The **.** or **,** key on your keyboard does the same. ([#148](https://github.com/mm5agm/Yaesu_Web_Control/issues/148))
- A new **000** key zeroes the last three digits.

## 2026-11-22 - v2.5.6-pre21 (pre-release)

*RTL-SDR and HackRF receivers are found again, and N1MM Logger+ can share the radio with YWC. Everything in v2.5.6-pre20 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**RTL-SDR and HackRF fixed** [SDR Spectrum Display](USER_MANUAL.md#63-sdr-spectrum-display)

- The installer has shipped the wrong `libusb-1.0.dll`, the USB library the SDR drivers use, since April. It was too old for the HackRF driver, so `hackrf.dll` failed to load ("The specified procedure could not be found") and the SDR scan could crash before it reached an RTL-SDR. It now ships the right one. ([Discussion #404](https://github.com/mm5agm/Yaesu_Web_Control/discussions/404))
- A new check in the tests reads every SDR driver file the installer ships and fails if one needs something another doesn't provide, so this can't slip through again.
- SDRplay receivers weren't affected.

**N1MM Logger+ CAT port (for testing)** [N1MM Logger+](USER_MANUAL.md#95-n1mm-logger)

- N1MM can now control the radio through YWC over the network, with no virtual COM port pair. In N1MM, Config → Configure Ports: Port = TCP, Radio = your Yaesu model (FTDX101D for an FTdx101MP), IP Addr:Port = 127.0.0.1:4535. In YWC, **Settings → N1MM Logger+** turns it on. It is off to start with. ([#394](https://github.com/mm5agm/Yaesu_Web_Control/issues/394))
- N1MM sends the radio's own CAT commands and YWC passes them on, so both see the same radio. YWC keeps the radio's auto information on for itself.
- Transmit safety: if N1MM disconnects while it has the radio keyed, or holds CAT transmit for over 3 minutes, YWC sends the radio back to receive.
- New and not yet tried with N1MM itself. Reports welcome.

## 2026-11-22 - v2.5.6-pre20 (pre-release)

*A warning you can't miss when the SWR or ALC is too high, whichever program is transmitting. Everything in v2.5.6-pre19 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**High SWR and high ALC alerts** [Transmit alerts](USER_MANUAL.md#611-transmit-alerts-high-swr-high-alc)

- When the SWR stays over your limit for 0.4 s while the radio is transmitting, a large red box appears at the top centre of every YWC page, pop-out windows included, with the reading in big numbers. It pulses while the reading is over the limit. After the transmission it stays, showing the peak and the time, until you click **Dismiss** or five minutes pass. Dismissing closes it in every tab. ([Discussion #257](https://github.com/mm5agm/Yaesu_Web_Control/discussions/257))
- High ALC gets the same box, but only in the DATA and PSK modes, where the audio comes from the PC and too much of it makes a wide signal. Not in RTTY FSK, SSB or CW.
- It works when N1MM, WSJT-X or any other program keys the radio, because YWC reads the meters itself. It only reads; it never transmits or changes the power. The log has a line when an alert starts and when it ends.
- **Settings → Transmit alerts** switches each alert on or off and sets the limits: SWR 2.5 : 1 and ALC 50% to start with.

## 2026-11-21 - v2.5.6-pre19 (pre-release)

*Log4OM shows the radio's frequency again, and Hamlib split works through rigctld. Everything in v2.5.6-pre18 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Log4OM's live frequency** [Log4OM](USER_MANUAL.md#93-log4om)

- Log4OM's CAT Status stayed OFFLINE with YWC's rigctld, so it never showed the radio's frequency. Log4OM asks in Hamlib's extended format: `;V ?` once, then `+\get_vfo_info` for VFO A and VFO B every 0.6 s. YWC answered all of them with an error, so Log4OM stopped asking. YWC now answers the extended format exactly as Hamlib's own rigctld does, and takes the VFO off the front of commands when the program uses VFO mode, as Log4OM does. Log4OM shows the frequency and mode and can tune VFO A. A command aimed at VFO B is refused rather than applied to A. ([#387](https://github.com/mm5agm/Yaesu_Web_Control/issues/387), [#18](https://github.com/mm5agm/Yaesu_Web_Control/issues/18))

**rigctld's one-letter commands match Hamlib** [WSJT-X](USER_MANUAL.md#91-wsjt-x)

- Some of YWC's one-letter rigctld commands meant something different from Hamlib's: `x`, `z`, `r` and `c` were split, split frequency, RIT and XIT here, and `s`, `S`, `i`, `I`, `j` and `J` were missing. Programs using Hamlib's NET rigctl send the Hamlib letters, so split and RIT commands from them failed. They now mean what they mean in Hamlib.

## 2026-11-21 - v2.5.6-pre18 (pre-release)

*The FTdx10's scope controls no longer wait for the radio, and its AF-FFT and oscilloscope settings are kept between runs. Everything in v2.5.6-pre17 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Scope controls on the FTdx10** [CAT scope controls](USER_MANUAL.md#194-cat-scope-controls)

- The FTdx10 doesn't answer any of the CAT reads for its scope settings, though it accepts the settings themselves. YWC waited for each answer and then asked again, so scope button presses and the scope panel were slow. YWC no longer asks the FTdx10.
- YWC now saves the AF-FFT ATT, OSC ATT and OSC time values when it changes them. After a restart, the first press keeps the other two at the values YWC last set, instead of setting them to 0. With the ACC board, the radio's real settings come from the board as before.
- Found and tested by [Eugene YO9VA](https://github.com/Eugen68) on his FTdx10 ([Yaesu_ACC_Spectrum #83](https://github.com/mm5agm/Yaesu_ACC_Spectrum/pull/83)).

## 2026-11-21 - v2.5.6-pre17 (pre-release)

*The FTdx10's audio scope settings, and a fix for its AF-FFT and oscilloscope buttons. Everything in v2.5.6-pre16 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**AF-FFT ATT, OSC ATT and OSC time no longer reset each other** [CAT scope controls](USER_MANUAL.md#194-cat-scope-controls)

- On an FTdx10, pressing any of the three set the other two back to 0. The radio keeps them in one CAT setting, so YWC reads it before changing one, and the FTdx10 didn't answer that read. YWC now takes the other two from the ACC board's frames, or from what it last read or set itself, and only falls back to 0 when it knows nothing, with a warning in the log. Reported by [Eugene YO9VA](https://github.com/Eugen68) ([#396](https://github.com/mm5agm/Yaesu_Web_Control/issues/396)).

**The FTdx10's audio scope shows its settings** [Audio scope](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- With the ACC board, the line under the FTdx10's audio scope now shows the attenuators and timebase, as on the FTdx101. Eugene found where the FTdx10's frames keep them ([Yaesu_ACC_Spectrum #83](https://github.com/mm5agm/Yaesu_ACC_Spectrum/pull/83)); YWC uses YaesuAccScope 0.4.1.

## 2026-11-21 - v2.5.6-pre16 (pre-release)

*The ACC scope on the FTdx10. Everything in v2.5.6-pre15 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**The FTdx10's own scope from its ACC socket** [ACC scope](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- With the ACC board, YWC now shows the FTdx10's own scope in the spectrum panels, as it does the FTdx101's. Set the radio model to FTdx10, press Scan in Settings → SDR Spectrum Display, and choose **ACC scope, Main** for VFO A. The FTdx10 has one receiver, so there is no ACC scope, Sub. Its Main audio scope is in the MULTI group too. The board, wiring and firmware are the same as for the FTdx101.
- Thanks to [Eugene YO9VA](https://github.com/Eugen68), who captured and decoded the FTdx10's frames on his own radio ([Yaesu_ACC_Spectrum #80](https://github.com/mm5agm/Yaesu_ACC_Spectrum/pull/80)). I don't have an FTdx10, so YWC on one hasn't been tried yet: please say if it works for you.
- The ACC scope's entries in the source lists now read **ACC scope, Main (radio's ACC socket)**, not "FTdx101 ACC socket".

## 2026-11-20 - v2.5.6-pre15 (pre-release)

*Segments on 2 m and 70 cm, and Linux by-id port names work. Everything in v2.5.6-pre14 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**2 m and 70 cm segments** [Band and Segment Selection](USER_MANUAL.md#59-band-and-segment-selection)

- The Segment drop-down now works on 2 m and 70 cm, for the FT-817, FT-818, FT-857, FT-897, FT-847 and FT-991A. It offers CW, FT8, SSB and FM at your region's calling frequencies. Before, it showed "--" on those bands. Japan has CW and FM only for now. The FTdx101 and FTdx10 don't cover these bands, so nothing changes for them.

**Linux and Docker: /dev/serial/by-id ports work** [Linux Docker](USER_MANUAL.md#23-linux-docker-including-raspberry-pi)

- The manual recommends a `/dev/serial/by-id/...` path for the radio's ports, because it doesn't change when the radio is switched off and on. YWC turned those paths away as "not found", for CAT and for the CW paddle's key line, because Linux's port list only has `ttyUSB` names. In Docker, with only the by-id path passed in, the list was empty. YWC now accepts any by-id path that exists, and Settings and the CW Paddle page list them. Not yet tried on a real Linux radio: please say if it works for you.

## 2026-11-20 - v2.5.6-pre14 (pre-release)

*No app buttons in Docker. Everything in v2.5.6-pre13 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Docker: the app buttons are hidden** [Linux Docker](USER_MANUAL.md#23-linux-docker-including-raspberry-pi)

- In Docker, the buttons that start WSJT-X, JTAlert, Log4OM, GridTracker and fldigi are now hidden. They couldn't work there: a container has no desktop and none of your programs. Application Setup says so and gives the settings to use instead. Start the programs on the host and point them at YWC's rigctld on port 4532 and UDP 2237. Thanks to Glenn on groups.io for finding it. Windows and macOS are unchanged.

## 2026-11-20 - v2.5.6-pre13 (pre-release)

*The audio waterfall on the Radio page, and a rigctld fix for Hamlib programs. Everything in v2.5.6-pre12 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**The Radio page: an AUDIO key** [Radio panel](USER_MANUAL.md#523-radio-panel)

- **AUDIO** now sits beside **HOLD** and **SCOPE** in the corner of the waterfall. It opens the audio waterfall in a window of its own: the radio's receive audio, 0 to 4 kHz, with a guess at each signal's mode. It's handy for checking a signal that looks wide. Click a signal there to tune to it. Before, it was only in the Radio page's MENU, and was hard to find. Thanks to Bruce VK2RT for asking, and for deciding the audio waterfall stays.

**rigctld: Hamlib's layout exactly** [WSJT-X and other Hamlib programs](USER_MANUAL.md#91-wsjt-x)

- YWC's answer to Hamlib's `dump_state` was missing the ITU region line, so Hamlib read the radio's HF receive range as the region and dropped it from the radio's list. Programs connected anyway; now Hamlib sees the radio's full receive range. If you had Log4OM showing the wrong frequency, please try it again.
- A command that arrives split across two network packets is now put back together instead of being misread.
- If a program is set to the radio's own Hamlib model (FTDX101MP and so on) with `localhost:4532` as its device, it sends Yaesu CAT to YWC's rigctld port, gets no answer and gives up. YWC's log now says so and names the fix: choose **NET rigctl** (model 2) as the rig. Found from an IWC user's fldigi trouble.

## 2026-11-20 - v2.5.6-pre12 (pre-release)

*VFO A and B on the FT-817 and FT-818. Everything in v2.5.6-pre11 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT-817 and FT-818: VFO A and B** [The FT-817, FT-818, FT-857 and FT-897](USER_MANUAL.md#the-ft-817-ft-818-ft-857-and-ft-897)

- The Radio page now shows **VFO-A** and **VFO-B** on the FT-817 and FT-818, and the **VFO A / B** key swaps between them. The radio's manual has no command that says which VFO it's on, so YWC reads it from the radio's own memory, the way Hamlib does. If you press A/B on the radio, YWC follows.
- The VFO the radio is on is live. The other shows the frequency and mode it had when the radio was last on it; YWC swaps to it and back once when it connects, to fill it in.
- YWC only tunes the VFO the radio is on, never swaps while you're transmitting, and only ever reads the radio's memory, never writes to it.
- The FT-857 and FT-897 keep this somewhere else and some can't be read, so they still show one VFO. Not yet tried on a real radio. Thanks to Felix DF3FX for asking.

## 2026-11-20 - v2.5.6-pre11 (pre-release)

*The dial tunes on 2 m and 70 cm. Everything in v2.5.6-pre10 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Radio page: the dial works above 75 MHz**

- On the radios that go above 75 MHz (the FT-817, FT-818, FT-857, FT-897, FT-847 and FT-991A), the big dial, the digit wheel and a click on the spectrum did nothing on 2 m and 70 cm, while + and - and the band keys still worked. They now tune up to the radio's own top frequency. The RTTY Contest page's dial keeps to the radio's range too. Thanks to Felix DF3FX for reporting it.

## 2026-11-19 - v2.5.6-pre10 (pre-release)

*The FT-817, FT-818, FT-857 and FT-897 can be chosen as the radio. Everything in v2.5.6-pre9 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**New radios: the FT-817, FT-818, FT-857 and FT-897** [The FT-817, FT-818, FT-857 and FT-897](USER_MANUAL.md#the-ft-817-ft-818-ft-857-and-ft-897)

- **Radio Model** in Settings now offers the **FT-817** (and FT-817ND), **FT-818**, **FT-857** (and FT-857D) and **FT-897** (and FT-897D). They use the same older CAT as the FT-847, so YWC sets and reads the frequency and mode, reads the S-meter and the power meter, and hides the controls their CAT can't reach. The band keys have 2 m and 70 cm.
- DATA, RTTY and PSK go out in the radio's **DIG** mode, and DATA-FM as **PKT**.
- YWC never sends the commands that lock the front panel on these radios, never raises DTR or RTS, and doesn't key them.
- They're built from the radios' manuals and haven't been tried on a real radio yet. If you have one, please try it and say how it went on the Discussions tab. Thanks to Felix DF3FX for asking for them.

## 2026-11-19 - v2.5.6-pre9 (pre-release)

*RTTY Auto says plainly when it ticks or unticks Rev. Everything in v2.5.6-pre8 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**RTTY: Auto explains Rev**

- When **Auto** ticks **Rev**, its message now says so in a sentence of its own: the station is sending with mark and space swapped, and if it is your own signal, check the Rev setting in the program you send with. When Auto unticks Rev, it says the station is sending the normal way round. Before, the only sign was the word "reversed" at the end of the list. Thanks to Bruce VK2RT for asking for it.

## 2026-11-18 - v2.5.6-pre8 (pre-release)

*Every spectrum gets a Sharp look, now the default, and the audio scope shows only with the ACC board. Everything in v2.5.6-pre7 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Spectrum: a Sharp look** [§5.23](USER_MANUAL.md#523-radio-panel)

- **Look** in each spectrum's SCOPE panel: **Classic** or **Sharp**. Sharp draws the SDR or ACC spectrum like the audio waterfall: a sharp thin line, dB labels, and the audio waterfall's colours, spread over the same levels as the trace. **Sharp is now the default**; Classic is still there. **When to use Classic:** Sharp shows each signal crisply, and strong and medium signals stand out far more. Classic smooths the noise and keeps it nearly black, so the very faintest traces stand out a little better there. If you're hunting a weak DX station that could be in the noise, try Classic. Its smoothed trace is also calmer for watching SSB.
- The Classic page and the Experimental UI have it too: **Look** beside Smooth, for each VFO.
- The RTTY Contest page has a **CLASSIC** / **SHARP** key on the scope row that shows the look and switches it, one setting for both receivers.

**The audio scope only with the ACC board** [§5.20](USER_MANUAL.md#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)

- The Main and Sub audio scope in MULTI shows only when the ACC scope is the source for a spectrum. With an SDR on both, it isn't shown and YWC doesn't open the board for it.
- It also stays hidden until the board sends frames, and hides again if the board isn't found or is lost. The line under it says why.

**Fixed**

- The filter spectrum and the ACC audio scope could stop updating for good if one frame's trip to the page never finished. They now recover within 2 seconds, as the audio waterfall has since pre7.

## 2026-11-18 - v2.5.6-pre7 (pre-release)

*The audio waterfall gets a fixed level scale, so you can see how strong things are. Everything in v2.5.6-pre6 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**Audio waterfall: a fixed level scale** [§5.20](USER_MANUAL.md#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)

- The spectrum line and the waterfall now use a fixed scale in dB, like the radio's own scope, so you can see the level. Before, each moment was stretched to fill the display, so hiss with no aerial looked just like a live band.
- **REF** under the waterfall sets the top of the scale (‑30 dB to start; the bottom is 60 dB lower). Press **+** if everything looks too bright, **−** if it looks too dim. Your USB audio level setting on the radio decides where signals sit. REF is remembered in each browser.
- When the radio's IF width is under 1 kHz, the line under the waterfall says so. The waterfall only shows what gets through the radio's filter, so in RTTY-L at 300 Hz you see one 300 Hz slice and the rest stays dark, whatever the band is doing. Open **WIDTH** to 2.4 or 3 kHz to see the whole band.
- Fixed: the waterfall could sit on "Waiting for the radio's audio..." for good while audio was coming in. It now recovers within 2 seconds.

## 2026-11-18 - v2.5.6-pre6 (pre-release)

*The audio waterfall on the RTTY Contest page. Everything in v2.5.6-pre5 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**AUDIO on the RTTY Contest page** *(new, for testing)* [§5.24](USER_MANUAL.md#524-rtty-contest)

- A new **AUDIO** key on the RTTY Contest page's POP OUT bar opens the audio waterfall in a window of its own, so you can put it beside the spectrum or on another monitor. Click a station there and YWC tunes it onto the orange line, the RTTY tuner's mark-space midpoint.
- The key lights while the window is open. Click it again, or **CLOSE** in the window, to close it. Saved layouts remember it.

**Click-to-centre**

- When a click can't tune (in AM, say, or while transmitting), the reason now shows in amber for 10 seconds, so it isn't missed.

**Fixed**

- In v2.5.6-pre5 the Radio page and the RTTY Contest page opened blank: an apostrophe in a new menu item stopped the page's script. Both open normally again, and a new test catches that mistake on every page.

## 2026-11-18 - v2.5.6-pre5 (pre-release)

*A waterfall of the radio's USB audio, with a guess at each signal's mode, for every radio. Click a signal to tune to it. Everything in v2.5.6-pre4 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**AUDIO waterfall and mode guesses** *(new, for testing)* [§5.20](USER_MANUAL.md#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)

- A new **AUDIO** group in the Radio Scope controls shows a waterfall of the radio's USB receive audio, the same audio WSJT-X decodes, from 0 to 4 kHz. It needs no ACC board, only the RX device set in Settings > Remote Audio.
- Over each signal is a label saying what mode it looks like: FT8, FT4, RTTY, CW, a carrier, PSK31/63/125, Piccolo, MFSK16, Olivia or Contestia, or voice. A **?** means it's a guess. When WSJT-X has decoded something at that frequency, the label is green and has no **?**.
- A busy FT8 band, where the signals run together, is named by the quiet at the end of each 15 s cycle. The first guesses come after 16 seconds of listening.
- On the air it has only been tried on a busy FT8 band so far; the other modes have only been tested with made-up signals. Please tell me what it gets wrong, with a screenshot.
- **Every radio:** the same waterfall is on a page of its own, **Audio Waterfall** in the menu bar (and in the MENU on the Radio and RTTY Contest pages). The AUDIO group is still in the Radio Scope controls on the FTdx101 and FTdx10.

**Click a signal to tune to it** *(new, for testing)* [§5.20](USER_MANUAL.md#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)

- Click a signal on the audio waterfall and YWC moves the dial so it sits on the dashed orange line: the RTTY tuner's mark-space midpoint (2210 Hz for 2125/170), or your CW pitch in CW. A click on or near a bracketed RTTY pair centres the pair.
- Works in LSB, USB, CW, RTTY and DATA-L/U. Moving the VFO moves your transmit frequency too unless you're working split, so it's for search and pounce, not running. YWC never transmits from here.

## 2026-11-18 - v2.5.6-pre4 (pre-release)

*FT8 Tiles is now off until you turn it on. Everything in v2.5.6-pre3 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT8 Tiles is opt-in** [§24.1](USER_MANUAL.md#241-setting-up-wsjt-z)

- To use FT8 Tiles, click **Application Setup** in the menu bar, tick **Show the FT8 Tiles page** under **WSJT-X UDP Settings**, and click **Save All Settings**. Until then, the **FT8 Tiles** menu item is hidden, and YWC refuses the page's tile clicks from any browser, apart from **Stop transmit**. If you don't use WSJT-Z, nothing changes for you.

## 2026-11-18 - v2.5.6-pre3 (pre-release)

*FT8 Tiles, for testing. Everything in v2.5.6-pre2 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**FT8 Tiles** *(new, for testing)* [§24](USER_MANUAL.md#24-ft8-tiles)

- A page of large one-click tiles for working FT8 and FT4 with a switch, an eye-gaze tablet or Windows Voice Access, made for [#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332). Open it from **FT8 Tiles** in the menu bar.
- Stations calling CQ, stations that have just finished a QSO, and stations calling you each get a numbered tile, **Call 1** to **Call 9**. One click asks WSJT-Z to answer that station, as a double-click in WSJT-Z would. With Voice Access, say *"click Call 3"*.
- Tiles for **Stop transmit**, **Auto Call on** and **Auto Call off** (WSJT-Z), **Next page** and **Change band**.
- Best with [WSJT-Z](https://github.com/sq9fve/wsjt-z). Standard WSJT-X only answers CQ stations this way. In WSJT-Z, tick **Accept UDP requests** on the Reporting tab.
- Tested with simulated WSJT-Z messages only, not yet with WSJT-Z on the air. Please say on [#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332) how it goes.

## 2026-11-17 - v2.5.6-pre2 (pre-release)

*The Yaesu FT-847, for testing. Everything in v2.5.6-pre1 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**The FT-847** *(new, and not yet tested on a real FT-847)* [The FT-847](USER_MANUAL.md#the-ft-847)

- Choose **FT-847** under **Radio Model** in Settings. Asked for by Laurent F1MCO in [#362](https://github.com/mm5agm/Yaesu_Web_Control/discussions/362).
- The FT-847's CAT is older than the other radios', and much smaller. It can set and read the main VFO's frequency and mode and read the S-meter and the power meter, and that's all. So with the FT-847 chosen, YWC hides every control it can't reach, on the Classic page, the Flex UI, the Radio panel and RTTY Contest. What's left is the frequency, mode, band keys (2 m and 70 cm included), the two meters, and everything YWC does on the computer: SDR spectrum, CW reader, RTTY tuner, DX spots, voice and YWC's own memories.
- Use the CAT socket with a null-modem cable, and set the baud rate to match the radio's menu 37 (CAT RATE, 4800 by default).
- YWC doesn't key the FT-847 over CAT, and never raises DTR or RTS on its port. Key it as you do now.
- It was built from the FT-847 manual, because I don't have one to test on. **If you have an FT-847, please try it and post screenshots on [#362](https://github.com/mm5agm/Yaesu_Web_Control/discussions/362)**: of the Classic page, the Radio panel and the Flex UI, and of anything that looks wrong or is missing.

## 2026-11-16 - v2.5.6-pre1 (pre-release)

*The FTdx101's audio scope from the ACC board, and fixes. Everything in v2.5.5 is included. Install it over v2.5.5 or any pre-release; your settings are kept.*

**The FTdx101's audio scope** *(experimental, Windows only)* [§5.20](USER_MANUAL.md#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)

- With the [ACC board](https://github.com/mm5agm/Yaesu_ACC_Spectrum) plugged in, the **MULTI** group of the Radio Scope controls shows the radio's own audio scope for Main and Sub: the AF-FFT from 0 to 4 kHz, with an audio waterfall under it. The waterfall shows about 16 seconds, so a whole FT8 cycle fits: each station is a stripe, and the gaps between cycles are dark lines across it.
- Tick **Oscilloscope in place of the waterfall** for the radio's oscilloscope instead. YWC remembers your choice.
- It's taken before AF GAIN, so the volume doesn't change it. For the best picture, turn the AGC on (SLOW was best on FT8) and set the filter width to 4000 Hz.
- YWC reads the board only while the group is open and on screen.
- Tested on one FTdx101MP so far. The radio sends the audio scope whatever its own screen shows, so MULTI doesn't need to be showing there. Please say on GitHub how it goes on yours.

**Fixes**

- **Band names for Region 2 and 3.** YWC always used the Region 1 band plan, whatever the Band Plan setting said, so a US operator on 3.9 MHz saw the band as "Unknown". It now reads the setting.
- **Radio Display capture size** ([#175](https://github.com/mm5agm/Yaesu_Web_Control/issues/175)). After a restart, the Capture size list offered only Auto size until the stream had run once. YWC now remembers the sizes each device offered last time, so you can choose one straight away.
- **SDRplay RSPduo** ([#165](https://github.com/mm5agm/Yaesu_Web_Control/issues/165)). While one tuner was streaming, Scan dropped the RSPduo's other tuner from the list. It now stays, marked "(in use)", with a note. YWC still runs an RSPduo on one tuner at a time, so it can't feed both VFO A and VFO B yet.
- **Voice control.** If Windows resets the microphone, YWC now opens it again, instead of hearing nothing until a restart.

**Other changes**

- The manual's name for the About page button is now **Report a bug**, and the DVI-D videos are credited to the M8KHC channel.

## 2026-11-15 - v2.5.5

*The FTdx101's own scope from its ACC socket, no SDR needed, and a much better SDR spectrum. Everything in the v2.5.5 pre-releases is included; their notes are in [RELEASE_HISTORY.md](RELEASE_HISTORY.md). Install it over v2.5.4 or any pre-release; your settings are kept.*

**The FTdx101's own scope, no SDR needed** *(experimental, Windows only)* [§6.3](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- On an FTdx101MP or FTdx101D, a small ESP32-S3 board on the rear ACC socket brings the radio's Main and Sub scope into the SDR panels, 25 frames a second. In **Settings → SDR Spectrum Display**, press **Scan**, then choose **ACC scope, Main** in the **VFO A SDR** list and **ACC scope, Sub** in the **VFO B SDR** list, and save. The board's firmware and wiring are in the [Yaesu ACC Spectrum](https://github.com/mm5agm/Yaesu_ACC_Spectrum) project.
- **Refine** settles the noise floor so weak signals stand out: a slider beside Bright on a panel showing the ACC scope, and a **REFINE** list beside SPAN on the Radio panel, its pop-out spectrum and RTTY Contest.
- **Each spectrum says where it comes from**, ACC scope or SDR, because the two look alike.
- **LEVEL too low** shows on a panel when the radio's scope Level is so low that weak signals are lost. Raise Level until it goes; the radio keeps Level for each band.
- The SPAN list offers only the radio's own spans, 1 kHz to 1 MHz.
- Tested on one FTdx101MP so far. Please say on GitHub how it goes on yours.

**SDR spectrum** [§6.3](USER_MANUAL.md#63-sdr-spectrum-display)

- **The 500 kHz span really is 500 kHz.** It showed 1 MHz, so signals appeared at half their true distance from the dial.
- **25 frames a second at every span**, so the trace moves smoothly. It managed about 10 a second up to 100 kHz.
- **No false signals from stations outside the span.** At 1 MHz a medium-wave broadcaster showed on 160 m, 46 dB above the noise.
- **Weak signals on a busy band.** The SDRplay's automatic gain is off, so strong stations no longer push weak ones into the noise. If the SDR overloads, YWC backs the gain off, and gives it back later.

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **SPOTS** opens the DX spots list in a window of its own, so you can check whether a station has been spotted while the spot tags are off.
- **WF BRIGHT** brightens the waterfall, from OFF to +60 dB, without changing the spectrum trace.
- **15 kHz** is in the SPAN list for an SDR.

**Settings**

- **A search box** at the top finds any setting, and a link can go straight to one.
- **Both SDR lists go red** with "A and B can't use the same source" when VFO A and VFO B have the same one, and Settings won't save until you change one.
- **Meter Poll Interval** is saved. Overlapping SDRplay scans no longer crash YWC, and saving keeps each VFO's span.

**Voice control**

- Commands that start a transmission need a much clearer match, and are held until you say "confirm" within 6 seconds. Stop commands are not held. "Key transmitter" has been removed.
- The Test this pack window works, a dry run stays dry, and Trace is fixed.

**Other changes**

- The Radio and RTTY Contest views say when there is a new release.
- The Mac app build has the right icons.

## 2026-11-14 - v2.5.5-pre5 (pre-release)

*SDR spectrum fixes. This build was not put out as a pre-release: it went straight into v2.5.5.*

**SDR spectrum** [§6.3](USER_MANUAL.md#63-sdr-spectrum-display)

- The 500 kHz SDR span really showed 1 MHz of band. Signals were drawn at half their true distance from the dial, so a signal 200 kHz away appeared 100 kHz away. It now shows 500 kHz. The other spans were checked against the radio's own scope and were already right.
- SDR panels now update 25 times a second at every span. Before, they managed only about 10 a second up to 100 kHz, so the trace looked jerky. Signals don't look any clearer, but the trace moves smoothly.
- At wide spans, part of the SDR's signal was being thrown away before it reached the screen. It isn't now.
- At the 1 MHz span, a strong station outside the span could show up inside it as a false signal. On 160 m a medium-wave broadcaster appeared 241 kHz above the dial, 46 dB above the noise. The SDR now filters it out properly, so only real signals are drawn.
- On a busy band the SDR missed weak signals. Its automatic gain turned the gain down for the strong stations, and weak ones sank into the noise. On the 31 m broadcast band it found fewer than half as many weak signals as it does now. The automatic gain is now off and the gain is fixed. If a very strong signal overloads the SDR, as medium-wave stations do on 160 m at night, YWC turns the gain down only as far as it needs to, and turns it back up a little while after the overload ends. Quiet bands look the same as before.

**ACC scope (FTdx101)** [§6.3](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- A panel showing the ACC scope now says **LEVEL too low** when the radio's scope Level is so low that the noise floor sits on the bottom of the radio's scale, where weak signals are lost. Raise Level until it goes. The radio keeps Level for each band, so check it on every band you use; +05 was too low on 160 m and 10 m here, and +23.5 was fine everywhere.

**Other changes**

- Changes from v2.5.5-pre1 to pre4 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md#2026-11-14---v255-pre4-pre-release).

## 2026-11-14 - v2.5.5-pre4 (pre-release)

*A fix for the SPAN list on the FTdx101's own scope. Install it over v2.5.4 or any pre-release; your settings are kept.*

**SPAN on the ACC scope** [§6.3](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- On a panel showing the ACC scope, the SPAN list now offers only the radio's own spans, 1 kHz to 1 MHz. Before, it also offered 15, 30 and 40 kHz and 2 MHz, which the radio's scope doesn't have: picking 15 kHz kept the scope at 10 kHz while the list read 15 kHz. This is on RTTY Contest, the Radio panel and its pop-out spectrum. An SDR still has every span.
- If a span can't be set, every SPAN list now goes back to the span you're actually seeing.

**Other changes**

- Changes from v2.5.5-pre1 to pre3 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md#2026-11-12---v255-pre1-pre-release).

## 2026-11-14 - v2.5.5-pre3 (pre-release)

*Three things for RTTY Contest that Bruce VK2RT asked for during the WAE. Install it over v2.5.4 or any pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **SPOTS**, beside DX SPOTS, opens the DX spots list in a window of its own: the band you're on, or all bands. You can check whether a station has been spotted while the spot tags on the spectrum are off. DX SPOTS still turns the tags off and on.
- **15 kHz** is in the SPAN list, between 10 and 20 kHz. It is on the Radio panel and in Settings too. It's for an SDR: the FTdx101's own scope has no 15 kHz span, so on an ACC scope panel the span stays as it is.
- **WF BRIGHT**, in the scope row, brightens the waterfall so weak signals show up more, from OFF to +60 dB in 6 dB steps. The spectrum trace isn't changed. It's kept for each receiver, and the waterfall windows follow it.

**Other changes**

- Changes from v2.5.5-pre1 to pre2 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md#2026-11-12---v255-pre1-pre-release).

## 2026-11-13 - v2.5.5-pre2 (pre-release)

*Each spectrum says where it comes from, and choosing the ACC scope is easier to find. Install it over v2.5.4 or any pre-release; your settings are kept.*

**The FTdx101's own scope** [§6.3](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- Each spectrum now says where it comes from, because the ACC scope and an SDR look alike: **Spectrum — VFO A · ACC scope** (or **· SDR**) on Classic and Experimental, and **MAIN · ACC SCOPE** on the Radio panel, its pop-out spectrum and RTTY Contest.
- **Settings → SDR Spectrum Display** now says the ACC scope is in the **VFO A SDR** and **VFO B SDR** lists after you press **Scan**.

**Other changes**

- The new-release notice no longer shows a line pointing at notes that aren't there.
- Changes from v2.5.5-pre1 still need testing too: see the [release history](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/RELEASE_HISTORY.md#2026-11-12---v255-pre1-pre-release).

## 2026-11-12 - v2.5.5-pre1 (pre-release)

*The FTdx101's own scope from its ACC socket, Refine, and a settings search. Everything in v2.5.4 is included. Install it over v2.5.4 or any pre-release; your settings are kept.*

**The FTdx101's own scope, no SDR needed** *(experimental, Windows only)* [§6.3](USER_MANUAL.md#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

- On an FTdx101MP or FTdx101D, a small ESP32-S3 board on the rear ACC socket brings the radio's Main and Sub scope into the SDR panels, 25 frames a second. In **Settings → SDR Spectrum Display**, press **Scan**, then open the **VFO A SDR** list and choose **ACC scope, Main**, and in the **VFO B SDR** list choose **ACC scope, Sub**. Save. The board's firmware and wiring are in the [Yaesu ACC Spectrum](https://github.com/mm5agm/Yaesu_ACC_Spectrum) project.
- **Refine** settles the noise floor so weak signals stand out: a slider beside Bright on a panel showing the ACC scope, and a **REFINE** list beside SPAN on the Radio panel, its pop-out spectrum and RTTY Contest. On 20m FT8 signals stood about two and a half times as high above the floor at the top step. An SDR's spectrum is averaged already, so Refine only appears for the ACC scope.
- Tested on one FTdx101MP so far. Please say on GitHub how it goes on yours.

**Settings**

- **A search box** at the top finds any setting, and a link can go straight to one.
- **Meter Poll Interval** is saved.
- Overlapping SDRplay scans no longer crash YWC, and saving keeps each VFO's span.

**Voice control**

- Commands that start a transmission need a much clearer match, and are held until you say "confirm" within 6 seconds. Stop commands are not held. "Key transmitter" has been removed.
- The Test this pack window works, a dry run stays dry, and Trace is fixed.

**Other changes**

- The Radio and RTTY Contest views say when there is a new release.
- The Mac app build has the right icons.
- The manual says macOS and Linux are not CAT-only, and that Remote Audio works in Docker.
- The release notes' links are checked before each release.

## 2026-11-03 - v2.5.4

*RTTY Contest, a screen for RTTY contesting, and the CW Paddle, for sending CW from your own paddle when you operate remotely. Everything in the v2.5.4 pre-releases is included; their notes are in [RELEASE_HISTORY.md](RELEASE_HISTORY.md). Install it over v2.5.3 or any pre-release; your settings are kept.*

**RTTY Contest** *(still being tested)* - pick it from **Views** on the Radio panel, or go to `/rtty-contest`. [§5.24](USER_MANUAL.md#524-rtty-contest)

- **One screen:** the frequency, mode, Mark/Shift and compact meters along the top, band keys for MAIN and SUB that go to each band's RTTY spot, the spectrum over the waterfall, and the RTTY tuner with its decoded text. Bruce VK2RT asked for it, and his testing shaped almost everything on it.
- **MODE** holds the radio in RTTY-L, RTTY-U, DATA-L or DATA-U, and turns amber when the radio is in some other mode. In DATA-L and DATA-U the spectrum is centred on the passband, and Auto tunes the mark onto your Mark.
- **A tuning dial** under the tuner, in a box headed VFO WHEEL, that spins like a weighted knob. **DECODE** swaps it for the decoded text.
- **MEM** lists your memories, and a click tunes the receiver on screen to one. **MONI** switches the radio's monitor on and off and sets its level.
- **PWR and WIDTH are kept for each band**, and a band key puts them back. **AUTO** beside WIDTH goes back to the starting width.
- **CAT SET** sends the CAT commands you keep in Settings under RTTY setup, with lines for each band.
- **FIXED** holds the spectrum still while the dial moves, and turns a page at the edge. **SPAN** includes 30 and 40 kHz.
- **Pop-outs and layouts:** the spectrum, the waterfall, the tuner, the dial and the decoded text each go into a window of their own, and **LAYOUT** saves all of it by name. The page has its own theme list, and VIEWS and MENU keys by its title.
- Receive has been tested on an FTdx101MP and an FTdx101D. RTTY Contest is receive only: transmit from your logger, or from MMTTY.

**CW Paddle** *(new and still being tested)* [§23](USER_MANUAL.md#23-cw-paddle)

- **Send CW from your own paddle** when you operate the radio remotely. The paddle goes into a USB adapter that shows up as a MIDI device: a **HaliKey MIDI**, or an **ESP32-S3 board** that you program from the page with one button. The keyer and sidetone run in the browser, and YWC keys the radio by DTR on its Standard COM port.
- **Dry run at every start**, so you can practise without transmitting. Choosing a key line can put the radio in transmit at once, so have a dummy load or be ready to be on the air.
- **What you send shows in the CW Send log**, on lines tagged *paddle*, beside what you type.
- **HTTPS**, an option in Settings, lets a browser on another computer use the MIDI adapter.
- Tested on an FTdx101MP with an ESP32-S3 adapter. At the radio, plug the paddle into its KEY jack as usual.

**Radio panel** [§5.23](USER_MANUAL.md#523-radio-panel)

- **The CW window has the memory keyer**: M1 to M5 with their messages, and **SAVE**. **BREAK-IN is a key** that steps OFF → SEMI → FULL, and the mouse wheel steps SPEED and PITCH.
- **The pop-out spectrum window tunes on a click or the mouse wheel**, with a readout of the frequency under the mouse.
- **A corner grip scales the panel** to any size, and the main dial spins like a weighted knob. Idea from the tuning dial in Brian Clark's IC-7300-Scope.
- DATA-L and RTTY-U mode keys, and a window's key brings it to the front when it is popped out.

**Everywhere else**

- **The CW Reader has a Save button**, and prints less junk between overs.
- **Turn the radio off when YWC closes**, a new setting under Settings > Radio connection, off by default.
- **Hide spectrum on the Classic page.** A button above the spectrum folds it away; it also folds by itself while no SDR is streaming.
- **IDD and VDD meters on every model.** The FTdx10, FT-710 and FTDX5000 had them hidden.
- **Open YWC on the page you want** from a shortcut: add `rtty-contest`, `radio`, `classic`, `experimental` or `settings` after the program in its Target.
- **Voice control no longer clips the first word after a pause.**
- **radio_state.json is not rewritten when nothing has changed**, which saves writes to a Raspberry Pi's SD card.

**Fixed**

- Memories recalled to SUB on the FTdx101 set MAIN's IF width, shift, roofing filter, NB, NR, AGC and antenna instead of SUB's.
- The SWR needle on the Radio panel jumped to full scale on a good aerial while sending CW.
- In the CW Reader, a slow sender heard straight after fast or fading signals had the callsign broken up ("I W 2 B TA" for IW2BTA).
- Holding down a TX toggle key that is also a shortcut letter ran that shortcut on every key repeat, so the radio was retuned while you transmitted.
- The Mic Gain slider didn't follow MIC GAIN turned on the radio ([#228](https://github.com/mm5agm/Yaesu_Web_Control/issues/228)).
- A Radio panel window popped out to its own browser window drew and then never updated.
- Radio panel: CW BREAK-IN showed FULL after you set SEMI.
- The readout of the frequency under the mouse went stale while the dial moved.
- A pop-out window on a screen too short for it never kept its size.

## 2026-11-03 - v2.5.4-pre16 (pre-release)

*One change to RTTY Contest, from Bruce VK2RT's testing. Everything in v2.5.4-pre15 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **MONI is under PWR**, in the box below the tuner, instead of under INNER on the VFO WHEEL. It sits with PWR, the other control that only matters when you transmit, and works as before: on or off and the level are kept, and put back after your RTTY setup is sent. It doesn't transmit.

RTTY Contest is receive only: transmit from your logger, or from MMTTY.

## 2026-11-02 - v2.5.4-pre15 (pre-release)

*Two changes to RTTY Contest. Everything in v2.5.4-pre14 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **Its own theme list**, beside LAYOUT. The page used to take whatever theme the Radio panel was last on. It still starts from that, but a theme picked here is kept for RTTY Contest and its windows alone.
- **The MODE list is labelled**, and turns amber when the radio is in a mode outside RTTY-L, RTTY-U, DATA-L and DATA-U, such as CW from the last time it was used, so it is clear where to change it.

RTTY Contest is receive only: transmit from your logger, or from MMTTY.

## 2026-11-02 - v2.5.4-pre14 (pre-release)

*More from Bruce VK2RT's testing of RTTY Contest. Everything in v2.5.4-pre13 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **MONI, under INNER on the VFO WHEEL**: a key to switch the radio's monitor on and off, and a slider for its level, so your own transmit audio can sit lower than the receiver. MONI is on each time the page opens unless you turned it off, and the level you set is put back. Both are put back after your RTTY setup is sent too, so an ML command in the setup doesn't undo them. It doesn't transmit.
- **The MEM list scrolls.** With more memories than fit on the screen it ran off the bottom; all 99 can be reached now.
- **The VFO WHEEL box reaches the bottom of the window.**
- **The tuner's pop-out key reads RTTY TUNER**, under the POP OUT keys for the spectrum and waterfall, rather than a second POP OUT.

RTTY Contest is receive only: transmit from your logger, or from MMTTY.

## 2026-11-01 - v2.5.4-pre13 (pre-release)

*More from Bruce VK2RT's testing of RTTY Contest, and a setting to switch the radio off when YWC closes. Everything in v2.5.4-pre12 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **MEM, next to BANDS**, opens a list of your memories. Click one to tune the receiver on screen, MAIN or SUB, to it; the memory it is on is lit. The list stays open while you work, and **EDIT** opens the Memories page in a new tab. To keep a set just for the contest, save it as a memory bank and load it before the contest ([§8.5](USER_MANUAL.md#85-memory-banks)).
- **The tuning dial has a heading, VFO WHEEL, and its own POP OUT**, so it can go to a window of its own, on another monitor.
- **DECODE swaps the dial for the decoded text**, in the same place under the tuner, and starts the decoder. The key then reads **VFO WHEEL**, to swap back. Either can be in a window while the other has the place.
- **No DOCK left on the page.** While the tuner, the dial or the decoded text is in a window, its place on the page has only a note. **DOCK** or **Reattach** in the window puts it back.
- **AUTO on WIDTH goes back to your RTTY setup's width.** With an SH command in the setup for the band, AUTO gives that width, as a band key does. With none, the tuner works it out as before.
- **The dial spins.** Turned fast, each step goes further; let go mid-spin and it runs on briefly, as a weighted VFO knob does. A click stops it. The same on the Radio panel's main dial. Idea from the tuning dial in Brian Clark's IC-7300-Scope.

**Everywhere else**

- **Turn the radio off when YWC closes**, a new setting under Settings > Radio connection, off by default. YWC already switches the radio on when it starts.
- **IDD and VDD meters on every model.** The FTdx10, FT-710 and FTDX5000 had them hidden. The FTDX5000 gets the 40-55 V VDD dial.
- **Voice control no longer clips the first word after a pause.** The mic level now follows the loudest part of what you say, so a pause doesn't wind it up.
- **Memories recalled to SUB on the FTdx101 set SUB's filter**, AGC, NB, NR and antenna, not MAIN's.
- **Hide spectrum on the Classic page.** A button above the spectrum folds the spectrum and waterfall away, and the choice is kept. They also fold by themselves while no SDR is streaming, with a note of what each SDR is doing, and come back when it starts ([§5.4](USER_MANUAL.md#54-spectrum-display)).
- **radio_state.json is not rewritten when nothing has changed**, which saves writes to a Raspberry Pi's SD card.

RTTY Contest is receive only: transmit from your logger, or from MMTTY.

## 2026-11-01 - v2.5.4-pre12 (pre-release)

*Changes from Bruce VK2RT's testing of RTTY Contest. Everything in v2.5.4-pre11 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **WIDTH is kept for each band.** A width you set on MAIN in your RTTY mode is kept for that band, even after a restart, and a band key puts it back when you return to the band. With the tuner closed too. On a band where you haven't set one, an SH command in your RTTY setup gives the width, and with no SH the tuner works it out. Until now one width was kept for the mode and followed you to every band. Widths kept before this version are not used; set each band's once.
- **CAT SET forgets the kept widths**, so every band goes back to the setup's width.
- **WIDTH no longer flashes through other widths on a band key.** It shows the width the band change ends on.
- **CAT SET goes when the RTTY setup is emptied.** Settings opens in a new tab from MENU, and RTTY Contest kept the key until it was reloaded. It looks again when you come back to it.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from RTTY Contest yet.

## 2026-10-31 - v2.5.4-pre11 (pre-release)

*One fix from Bruce VK2RT's testing of the RTTY setup. Everything in v2.5.4-pre10 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **The frequency on screen follows an FA line in the RTTY setup.** A band key went to the band's RTTY spot and then sent the setup, so a setup with its own frequency put the radio there while the screen kept the spot (14.090 on the radio, 14.080 on screen). The radio doesn't report a frequency change made over CAT, and the read-back after the setup didn't read the frequency. It does now.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from RTTY Contest yet.

## 2026-10-31 - v2.5.4-pre10 (pre-release)

*Two changes from Bruce VK2RT's testing of the RTTY setup. Everything in v2.5.4-pre9 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **Band changes with an RTTY setup are quicker.** Each command in the setup waited for an answer that a set command never gives, so ten lines added about 1.5 seconds to a band key. They are now sent without waiting; the radio is still read back afterwards so the screen shows what the setup changed.
- **The SETUP key is now CAT SET**, so it isn't confused with SETUP in the radio's MENU. The setup itself and where you keep it are unchanged.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from RTTY Contest yet.

## 2026-10-31 - v2.5.4-pre9 (pre-release)

*Bruce VK2RT's tuning dial on RTTY Contest, FIXED spectrums that turn a page at the edge, AUTO beside WIDTH, and three fixes from his testing. Everything in v2.5.4-pre8 is included. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **A tuning dial.** The Radio panel's concentric dial, made smaller, sits under PWR, WIDTH and SHIFT. The outer ring tunes in big steps and the inner knob in small ones: turn the mouse wheel over a part, or drag it round. The step for each part is chosen in a list beside the dial (OUTER starts at 100 Hz, INNER at 10 Hz) and remembered in the browser.
- **AUTO beside WIDTH** puts the tuner's own width back. It is lit while the tuner works the width out and dark while a width you set is kept. Press it to forget the kept width for MAIN's mode.
- **A cleared RTTY setup saves.** An empty setup box refused the whole Settings save, so the SETUP key never went away.
- **WIDTH shows what the radio has after SETUP.** The setup was sent but nothing read the radio back, so an SH line changed the radio's width while the screen kept the old one. Mode, width, shift and power are now read back after the setup is sent.

**RTTY Tuner** [§22](USER_MANUAL.md#22-rtty)

- **The tuner goes to the exact mode you chose.** At start it accepted either sideband, so DATA-U was left as DATA-U when DATA-L was chosen. While the tuner runs, a change to the other sideband is still left alone.

**Spectrum**

- **FIXED turns a page at the edge.** Tune off one edge and the signal comes back near the other, so you carry on tuning the same way instead of the view jumping to centre. A band change, a typed frequency or a spot still centres.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from RTTY Contest yet.

## 2026-10-30 - v2.5.4-pre8 (pre-release)

*Bruce VK2RT's next four requests: his own RTTY setup string, PWR and WIDTH that stay where he puts them, a shortcut that opens RTTY Contest, and a fix for the tuner's Mark going back to 2125. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **Your RTTY setup.** Paste your CAT commands into **RTTY setup** in Settings, under RTTY Tuner. A **SETUP** key by MENU sends them. A line starting `20m:` goes only on 20 m, and a switch sends the setup after each band key. Nothing that can transmit or write a memory is sent: TX, MX, VX, KY, KM, PB, LM, AC, AM, BM, MW, MT, QI and PS refuse the whole setup.
- **PWR is kept for each band**, and a band key puts it back.
- **WIDTH stays where you put it.** A width set while the tuner is open is kept for that mode and used each time the tuner starts, instead of the one it worked out. Closing the tuner no longer puts the old width back.
- **Open YWC on RTTY Contest from a shortcut**: add `rtty-contest` after the program in the shortcut's Target. `radio`, `classic`, `experimental` and `settings` work too.

**RTTY Tuner** [§22](USER_MANUAL.md#22-rtty)

- **Mark and Shift are kept by YWC, not only by each browser.** Every window and every address (http or https, localhost or the PC's name) starts from the last tones used, so one that had never been set can't put the Mark back to 2125. If it still happens, YWC's log names the page that changed it.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from RTTY Contest yet.

## 2026-10-30 - v2.5.4-pre7 (pre-release)

*Three more changes Bruce VK2RT asked for after trying pre6: a MENU key for Settings, 30 and 40 kHz spans, and FIXED holding to the edge. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **VIEWS and MENU keys next to the RTTY CONTEST title.** VIEWS goes to the other GUIs, as on the Radio panel. MENU has Settings, Application Setup, Memories, Labels, Meter Calibration, Diagnostics, the User Manual and About, each in a new tab, so the contest page keeps running behind it.
- **FIXED holds the spectrum until the passband reaches the edge of the screen.** It used to re-centre when the dial got into the outer 15% on either side.
- **The page shows the version**, pre-release suffix and all, as Classic and Experimental do.

**Spectrum**

- **30 kHz and 40 kHz spans**, to fill the jump from 20 to 50. They are on RTTY Contest, the Radio panel, its pop-out spectrum window and in Settings, but not on Classic's span buttons. Like every span of 100 kHz or less, they cost nothing: the SDR's picture is cut down, with no retune.

**Radio panel** [§5.23](USER_MANUAL.md#523-radio-panel)

- **A window's key brings it to the front when it is popped out**, instead of drawing a second copy on the panel.
- **The panel shows the version**, as RTTY Contest now does.

**CW Reader** [§20](USER_MANUAL.md#20-cw-reader)

- **A Save button** saves the decoded text to a `.txt` file. In Chrome and Edge on the PC running YWC it opens in the folder you saved to last. [§20.4](USER_MANUAL.md#204-the-panel-controls).

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from RTTY Contest yet.

## 2026-10-29 - v2.5.4-pre6 (pre-release)

*FIXED fills the spectrum to both edges with an SDR, as Bruce VK2RT asked after trying pre5. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **With FIXED on, the side of the spectrum away from the dial is no longer blank.** The SDR's picture was cut out around the dial, so once the dial moved off the middle there was nothing to show on the far side. Now it is cut around the held picture. FIXED still re-centres when the dial gets into the outer 15% on either side.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from this GUI yet.

## 2026-10-29 - v2.5.4-pre5 (pre-release)

*Three changes Bruce VK2RT asked for after trying pre4: the tuner's buttons stay in Tones only, the scope's arms straighten at the same dial setting, and a FIXED spectrum. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **From radio and Auto are in the RTTY Tuner heading**, so they are still there when the tuner shows **Tones only**.
- **The scope's arms no longer lean when the signal is on tune.** Each arm leaned about 4 degrees, so getting mark flat and then space upright put the dial in two places; on Bruce's FTdx101D they were 50 Hz apart. The tone filters are shaped differently now and both arms straighten at the same dial setting.
- **FIXED**, in the row above the spectrum, holds the spectrum still while the dial moves: a click moves the passband and the dial line, not the picture. It moves on when the passband gets near an edge, or when you change the span or the band. It is kept in your layouts.
- **The frequency readout is all one colour.**

Known limits: receive has been tested on an FTdx101MP only, the scope change has been checked in tests but not yet on air, and nothing has been transmitted from this GUI yet.

## 2026-10-27 - v2.5.4-pre4 (pre-release)

*The spectrum centres on the DATA passband with a fine line at its middle, and Auto tunes to your Mark in DATA-L, as Bruce VK2RT asked after trying pre3. Install it over v2.5.3 or any earlier pre-release; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **In DATA-L and DATA-U the spectrum is centred on the passband**, not the dial, so the signal you are reading sits in the middle and you can zoom right in; at a 2 kHz span it used to be off the screen. The dial line sits wherever the dial falls, off to one side, and **a fine line marks the middle of the orange band**: with Mark 1415 / 170 that is where the pair sits when it is tuned in, so put the signal on it. The same on the Radio panel. Other modes are centred on the dial as before.
- **Auto tunes to your Mark in DATA-L and DATA-U** when MODE holds the radio there: one press moves the dial so the mark lands on the tuner's **Mark**, the same place a click puts it. Set the Mark to match your RTTY software (1415 for MMTTY) and the tones arrive where it expects them. If the signal is already within 25 Hz, Auto leaves the dial and the Mark alone. Tested receive-only on an FTdx101MP: from 200 Hz off either side, each press landed within 3 Hz.
- **A click in DATA-U** puts the dial below the signal, so the tones fall inside the DATA passband; it used to tune onto the signal and the decoder printed noise.
- **The tuner's trace is red for mark and amber for space** on a blue face, with the labels in the same colours.
- **The DATA passband is drawn where the radio listens.** In DATA-L and DATA-U the shading sits on the radio's DATA SHIFT (1500 Hz by default) from the dial, not just beside it, so the tones fall inside it. The same on the Radio panel.
- **SPAN** is a list in the spectrum's label, beside the frequency.

Known limits: receive has been tested on an FTdx101MP only, and nothing has been transmitted from this GUI yet.

## 2026-10-26 - v2.5.4-pre3 (pre-release)

*RTTY Contest gets the controls Bruce VK2RT asked for after trying pre2. Install it over v2.5.3, pre1 or pre2; your settings are kept.*

**RTTY Contest** [§5.24](USER_MANUAL.md#524-rtty-contest)

- **MODE** is a list: RTTY-L, RTTY-U, DATA-L or DATA-U. The tuner holds the radio in the mode you pick, and the band keys use it, so AFSK in DATA-L is no longer pulled back to RTTY-L. It is the same choice as **RTTY mode** in Settings.
- **PWR, WIDTH and SHIFT** sit in a box under the tuner, and the docked tuner is much smaller.
- **BANDS** chooses which band keys show on each row, and can hide SUB.
- **Arrows** at the edges of the spectrum move the dial one span down or up.
- **TRACE** sets how thick the spectrum line is.
- **The decoded text** has a box of its own under the tuner, with its own POP OUT.

**Radio panel**

- **DATA-L and RTTY-U mode keys.**

Known limits: as for pre2. Receive has been tested on an FTdx101MP only, and nothing has been transmitted from this GUI yet.

## 2026-10-26 - v2.5.4-pre2 (pre-release)

*A first look at RTTY Contest, a new GUI for RTTY contesting, for Bruce VK2RT and anyone else who wants to try it before the WAE DX RTTY Contest. Nothing else changes from v2.5.4-pre1. Install it over v2.5.3 or pre1; your settings are kept.*

**RTTY Contest** - pick it from **Views** on the Radio panel, or go to `/rtty-contest`. [§5.24](USER_MANUAL.md#524-rtty-contest).

- **One screen:** the frequency, mode, Mark/Shift and compact meters along the top, **Main / Sub**, **DX SPOTS** on and off, **SPAN**, the spectrum over the waterfall, and the RTTY tuner docked at the side.
- **Band keys for MAIN and SUB** go to the RTTY part of the band in RTTY-L. 60 m and 4 m (2 m and 70 cm on the FT-991A) go to the radio's band memory, then RTTY-L.
- **Tuning:** click a signal on the spectrum or the waterfall, turn the mouse wheel over the spectrum or over any digit of the frequency, or click the frequency and type one. A click never changes the mode ([#169](https://github.com/mm5agm/Yaesu_Web_Control/discussions/169)).
- **REF, AUTO, RANGE and FIT** set the scale in dB above the noise floor. **WF ON TOP** swaps the spectrum and the waterfall. **FIXED** holds the spectrum still while the dial moves, so stations stay where you saw them.
- **DECODE** on the tuner's bar shows the decoded text with the tuner.
- **Pop-outs:** the spectrum, the waterfall, both, or the tuner each go into a window of their own. The tuner can also go **ON TOP**, above your logger, where the browser allows it.
- **Sizes and layouts:** drag the edges and corner of the spectrum and the tuner. **LAYOUT** saves all of it by name, including which windows are open and where.
- **The mouse wheel over a digit of the Radio panel's frequency** works as before; the panel and RTTY Contest now share that code.

Known limits: while RTTY Contest is open its tuner holds the radio in RTTY, so CW Reader Mode can't switch to CW. The 60 m and 4 m keys have not yet been tried on the air. Receive has been tested on an FTdx101MP only, and nothing has been transmitted from this GUI yet.

## 2026-10-23 - v2.5.4-pre1 (pre-release)

*The Radio panel's CW window gets the memory keyer and a BREAK-IN key, the pop-out spectrum window tunes on a click or the mouse wheel, and the CW Reader prints less junk. Install it over v2.5.3; your settings are kept.*

**Radio panel**

- **The CW window has the memory keyer.** A **MEMORIES** panel beside KEYER has the five memory keys, M1 to M5, with their messages, **SAVE**, and a line saying whether a memory went on the air or only to the monitor. The messages are the same ones as in the Classic page's Memory Keyer. [§5.23](USER_MANUAL.md#523-radio-panel).
- **BREAK-IN is a key.** Click it to step OFF → SEMI → FULL, and the mouse wheel over **SPEED** or **PITCH** steps them as the − and + keys do. A change of SEMI or FULL made on the radio's front panel now shows within a couple of seconds, and the app no longer shows FULL after you set SEMI. Not yet checked on every model.
- **The pop-out spectrum window tunes like the panel.** Click it to tune there, and turn the mouse wheel to move the dial by the panel's **STEP** a notch. A line and a readout follow the mouse and show the frequency a click would send, with **→ dial** in RTTY. Each pane has the panel's **SCOPE** settings beside **HOLD**, the window can be resized from its corner, and its text is larger and readable in every theme. [§5.23](USER_MANUAL.md#523-radio-panel).
- **A corner grip scales the Radio panel.** Drag it to any size; the size picker lists it as a percentage and keeps it.
- The labels under the keys are drawn in each key's own colour, so they can be read on the dark keys.
- **The manual explains the passband shading**: where the shaded passband sits for each mode, and why it can sit above or below the dial. [§5.23](USER_MANUAL.md#523-radio-panel).

**CW Reader**

- **Less junk between overs.** It no longer prints the lone weak E, I and T, or words made only of weak dits, that noise produces when nobody is sending, and it drops held text that nothing has followed for five seconds. A run of real dahs, such as a slow `TTT` or `MMM`, is no longer thrown away as chatter.

**Fixed**

- **The SWR needle on the Radio panel jumped to full scale on a good aerial while sending CW.** It now ignores readings taken when the radio puts out under 1 W, and averages the rest as the Classic page does.
- **A slow sender heard straight after fast or fading signals had his callsign broken up** ("I W 2 B TA" for IW2BTA) in the CW Reader.
- **Holding down a TX toggle key that is also a shortcut letter** (say j) ran that shortcut on every key repeat, so the radio was retuned while you transmitted. The **?** list now names the TX key.
- **The Mic Gain slider didn't follow the radio** when MIC GAIN was turned on its front panel ([#228](https://github.com/mm5agm/Yaesu_Web_Control/issues/228)). It now follows, on Classic and the Experimental UI.
- **A Radio panel window popped out to its own browser window never updated.** It drew and then sat still. It now gets live updates.
- **The readout under the mouse went stale while the dial moved.** With the mouse held still over the spectrum, the readout now keeps showing the frequency under it as the trace moves.
- **A pop-out window on a screen too short for it never kept its size**, and opened at the default size every time, which didn't fit either.
- Spectrum panes say **Waiting for data** rather than **No SDR** until the first frame arrives.
- The User Manual explains how to update the Docker container to a new release. [§2.3](USER_MANUAL.md#23-linux-docker-including-raspberry-pi).

## 2026-10-16 - v2.5.3

*Two new ways of working the radio beside the Classic page: Fabio Valente's (CS7CDC) Experimental UI, and a Radio panel laid out like the front of a transceiver. RTTY now prints the text as well as drawing the cross, and the CW Reader can tune a station in by itself. Everything in the v2.5.3 pre-releases is included. Install it over v2.5.2 or any pre-release; your settings are kept.*

**New ways to work the radio**

- **Experimental UI** (Fabio Valente, CS7CDC). **Experimental UI** in the top bar opens a dark, dockable workspace at `/flexui`. The VFOs, spectrum, meters, Radio Display, Radio Scope and the other controls are panels that can be dragged, docked, tabbed together, resized and popped out, and an arrangement can be saved as a named layout. Since pre7, a popped-out panel draws and works instead of staying blank ([#213](https://github.com/mm5agm/Yaesu_Web_Control/pull/213)), clicking a VFO's tab makes it the active band, the AF Gain sliders work, and the RTTY panel has the RTTY reader in it. [§5.22](USER_MANUAL.md#522-experimental-ui).
- **Radio panel.** **Radio** in the top bar opens a third view at `/radio`, laid out like the front of the radio: the meter and keys down the left, the VFOs and spectrum in the middle, the main dial on the right and the knobs along the bottom. The keys, the knobs and the dial all work, with the mouse wheel or a drag. On the FTdx101 both receivers are on it, and the dial's outer ring tunes MAIN and its inner knob SUB. The keys under the meter open windows for CW, RTTY, memories, DX spots, meters, Remote Audio, the radio's own scope, and RX and TX setup; they can be moved, resized, torn apart and popped out to a second screen. The spectrum shows a pane per SDR, tunes on a click or the wheel, and shows exactly where a click will tune; it can be swapped for the radio's own screen, which can be clicked as on Radio Display. **TUNE** tunes the ATU and, because that transmits, asks for a second press. **VOX** switches VOX on and off. **M.STORE** saves the receiver into a memory bank in two clicks: press it, then click the bank. **MENU** in the top strip opens Settings, Memories, the manual and YWC's other pages in a new tab. [§5.23](USER_MANUAL.md#523-radio-panel).
- **The Classic page is unchanged** and is still where YWC opens. All three can be open in different tabs at once.

**RTTY**

- **The RTTY Tuner reads the text.** A **Decode** pane beside the crossed figure prints what the tones say, using the Mark, Shift, Speed and Rev you tuned with. It also works on the Classic page, where an early version printed nothing. Receive only. [§22](USER_MANUAL.md#22-rtty).
- **Auto works the settings out by listening.** It listens for about four seconds and measures both tones, the shift, the speed and which way round they are, then moves the dial so the pair sits in the middle of the radio's filter, and sizes the filter to the pair. When it can't make sense of the signal it says so and changes nothing. **From radio** takes the radio's own MARK and SHIFT settings. Two switches under Settings → RTTY Tuner say whether the tuner may set the mode and filter, and whether Auto may move the dial.
- **The shaded passband is where the radio's filter really is.** The centre is measured for each model and follows IF SHIFT. On the FTdx101MP, in RTTY, it is the middle of the pair the radio's own RTTY menu expects (MARK plus half the SHIFT), which I proved by changing the menu and nothing else. [§22.8](USER_MANUAL.md#228-what-the-tuner-changes-on-your-radio).
- **Contest Mode**, a switch under Settings → RTTY Tuner, trims the panel to the figure and holds it still, for a logger that has its own decoder. Bruce VK2RT asked for it after CQ WW RTTY. [§22.7](USER_MANUAL.md#227-contest-mode-the-tuner-on-its-own).
- In RTTY-U the tuner listened for space at 1955 Hz instead of 2295, and the band plan put 20, 15 and 10 m RTTY in RTTY-U, where the radio reads amateur RTTY reversed. Both are fixed. The tuner also no longer freezes after its tab has been in the background.

**CW**

- **CW Reader Auto.** It finds the station, moves the dial so its tone sits on your CW pitch, and sets the filter for the speed it is sending: your Reader Mode width at most speeds, up to 500 Hz for fast CW. **Stop** puts your filter back; the dial stays on the station. [§20.6](USER_MANUAL.md#auto-tune-the-station-in-for-you).
- **The CW Reader copies more.** It re-learns the speed when a new transmission starts, keeps the first letter when a station starts on a quiet band, and splits two letters the sender has run together instead of losing both. Slow, mostly-dit text such as "5NN" is no longer thrown away as noise.
- **CW Send stops within a word or two**, and refuses to send when the transmit VFO isn't in CW, offering to switch it. The radio accepts the text in other modes and silently sends nothing. [§21](USER_MANUAL.md#21-cw-send).
- **The break-in delay and Full break-in reach the radio** on the FTdx101, FTdx10 and FT-710. [§5.12](USER_MANUAL.md#512-cw-keyer-panel).
- With voice announcements on, CW with break-in no longer says "transmit, receive" on every over.

**Spectrum, Radio Display and pop-outs**

- **Pop-out windows for a second monitor**: the CW Reader, CW Send, RTTY Tuner, Audio Filter and DX Spots list each have a **↗** button. **Reattach** puts them back at the size you left them, at any browser zoom. [§5.21](USER_MANUAL.md#521-pop-out-windows).
- **The spectrum panel can be any height** from 40 to 1000 pixels, **can be dragged to tune**, and the **VFO panels, meters and Clarifier can be hidden** so the page is just the spectrum ([#171](https://github.com/mm5agm/Yaesu_Web_Control/discussions/171)). [§5.4](USER_MANUAL.md#54-spectrum-display).
- **Free the SDR when the last browser closes**, a new setting under Settings > SDR, off by default. Settings now warns if the same SDR is chosen for both VFOs.
- **FT-710: the radio's own scope in the spectrum panel, with no SDR** *(experimental)*, through the SCU-LAN10 menu and FTDI's LibFT4222. Checked on receive on a real FT-710; not yet while transmitting. [§6.3](USER_MANUAL.md#63-sdr-spectrum-display).
- **Radio Display: click the meters to choose the TX meters** the radio shows ([#177](https://github.com/mm5agm/Yaesu_Web_Control/pull/177)). Two capture dongles of the same model are now told apart by the dongle, not by their place in the list, as long as each stays in the same USB socket. On the RTTY and CW decode screens the click zones no longer act on a screen they don't match ([#179](https://github.com/mm5agm/Yaesu_Web_Control/issues/179)). [§19](USER_MANUAL.md#19-radio-display).

**Radios, meters and the rest**

- **The FT-991A is a model of its own** ([#86](https://github.com/mm5agm/Yaesu_Web_Control/discussions/86)), with 2m, 70cm and C4FM, its own IF widths and shift, and power capped at 50 W on 2 m and 70 cm. Built from its CAT manual and still being tested on a real radio.
- **Meter readings stay with their own meter.** A late reply could show the compression or SWR reading on the power gauge, or VFO A's S-meter on VFO B's. The power needle no longer stays up after you stop transmitting.
- **WSJT-X, Log4OM and other rigctld programs are told the right mode.** CW, RTTY and DATA all read back as USB before, so FT8 on DATA-U showed as USB.
- **CAT Disconnect closes the COM port**, so another program can open it; before, the key only turned red.
- On the FTdx101MP/D, YWC sets the radio's own meters to PO and SWR while transmitting in CW, RTTY, PSK and DATA, where COMP went past full scale.
- The FT-710 no longer shows an antenna list for its one antenna socket.
- **The installer** offers the folder YWC is already in when upgrading ([#192](https://github.com/mm5agm/Yaesu_Web_Control/issues/192)), and Start menu search finds "Yaesu" again.

The pre-release notes in [RELEASE_HISTORY.md](RELEASE_HISTORY.md) have the detail of each fix.

## 2026-10-07 - v2.5.3-pre7 (pre-release)

*An Experimental UI beside the Classic one, meter readings that stay with their own meter, and capture dongles remembered by device instead of by their place in the list. Everything in v2.5.3-pre6 is included. Install it over v2.5.2 or an earlier pre-release; your settings are kept.*

- **Experimental UI** (Fabio Valente, CS7CDC). A new **Experimental UI** link in the top bar opens a dark, dockable workspace at `/flexui`. The VFOs, spectrum, meters, Radio Display, Radio Scope and the other controls are panels that can be dragged, docked, tabbed together and resized, and an arrangement can be saved as a named layout. The Classic page is unchanged and is still where YWC opens. The one change Classic users will see is the top bar: its links have been reordered and have icons, and none has been removed. It is experimental: a fix made to the Classic page doesn't automatically reach it. I've tested it on my FTdx101MP on receive and transmit, on both receivers. [§5.22](USER_MANUAL.md#522-experimental-ui).
- **Meter readings stay with their own meter.** A reply from the radio that arrived late was given to the next reading of the same kind, so the power gauge could briefly show the compression or SWR reading instead, and VFO B's S-meter could show VFO A's. Each reading now only accepts its own reply.
- **Two capture dongles of the same model** - one per radio - are told apart by the dongle itself, not by their place in the device list, so Radio Display no longer opens the wrong radio's screen after a replug or a reboot. Keep each dongle in the same USB socket: these dongles have no serial number, so the socket is what identifies them, and a dongle moved to another socket has to be chosen again. If the chosen dongle isn't plugged in when the stream starts, the panel says **Not connected** instead of disappearing. The first time you pick a device after installing, the setting moves to the new form; until then it works as before. [§6.9](USER_MANUAL.md#69-radio-display).

---

## 2026-10-05 - v2.5.3-pre6 (pre-release)

*The FT-991A gets a model of its own, and WSJT-X and Log4OM are told the right mode. Everything in v2.5.3-pre5 is included. Install it over v2.5.2 or an earlier pre-release; your settings are kept.*

- **FT-991A** ([#86](https://github.com/mm5agm/Yaesu_Web_Control/discussions/86)). Choose **FT-991A** under **Settings > Radio Model** instead of setting it up as an FT-710. It adds **2m** and **70cm** band buttons and the **C4FM** mode, which the FT-710 setting showed as PSK. The power slider stops at 50 W on 2 m and 70 cm. The IF width, IF shift, split, break-in, RTTY tones and memory import all use the 991A's own commands. The IF width used to show as "1;". All of this comes from the 991A's CAT manual and is still being tested on a real radio. [§3](USER_MANUAL.md#3-first-time-setup), [§5.5](USER_MANUAL.md#55-vfo-panels).
- **WSJT-X and Log4OM are told the right mode.** Through YWC's rigctld connection, CW, RTTY and every DATA mode were reported as USB, so FT8 on DATA-U read back as USB. They now get PKTUSB, PKTLSB, CW, CW-R, RTTY or RTTY-R as appropriate.

## 2026-10-04 - v2.5.3-pre5 (pre-release)

*Pop-out windows keep their size at any browser zoom, and panels stay on the screen. Everything in v2.5.3-pre4 is included. Install it over v2.5.2 or an earlier pre-release; your settings are kept.*

- **Pop-outs keep their size at any browser zoom.** With the browser's zoom other than 100%, a pop-out window came back bigger every time it was reattached and popped out again - twice the size at 50%. It now comes back the size you left it, however small. A size saved by an earlier build is not trusted, so each pop-out opens at its first-time size once and is remembered from then on. [§5.21](USER_MANUAL.md#521-pop-out-windows).
- **Reattach keeps the size.** The CW Reader, CW Send and RTTY Tuner come back into the main page at the size you left the pop-out window, as far as the main window has room.
- **No more pop-outs stuck full screen.** After the browser was closed and reopened, a pop-out could open as an ordinary tab filling the main browser window, with no edges to resize. It now always opens as a window of its own. If you have such a tab open from an earlier build, close it once.
- **Panels stay on the screen.** A panel dragged to one place at one zoom could open off the window at another, so its button seemed to do nothing; it is brought back into view when it opens, and a panel that runs off the right or bottom is moved fully on. The first time, the CW Reader, CW Send and RTTY Tuner open across the top of the window.

## 2026-10-04 - v2.5.3-pre4 (pre-release)

*Hide the VFO panels for a spectrum-only page, drag to tune, the radio's own meters right in CW and the data modes, and a few fixes. Everything in v2.5.3-pre3 is included. Install it over v2.5.2 or an earlier pre-release; your settings are kept.*

- **Hide the VFO panels** ([#171](https://github.com/mm5agm/Yaesu_Web_Control/discussions/171)). Each spectrum card has a **VFOs** button beside its title that hides both VFO panels and shows them again, so a contest page can be just the spectrum. The meters (**Hide meters**, at the end of the meter toolbar) and the Clarifier strip (**Hide**) fold away the same way. The browser remembers all three, and the VFO panels always come back if the spectrum is not showing. [§5.4](USER_MANUAL.md#54-spectrum-display).
- **The Height box reads in percent**, 50% to 300% of the normal height, instead of Shortest to Tallest. A height dragged with the grip shows its own percentage, and a height saved on one of the old choices is kept.
- **Drag the spectrum to tune.** Hold the left button and slide, and the signals follow the pointer. A press that doesn't move is still click-to-tune, and a drag never changes the mode. [§5.4](USER_MANUAL.md#54-spectrum-display).
- **The radio's own meters in CW, RTTY, PSK and DATA** (FTdx101MP/D). While you transmit in those modes, YWC now sets the radio's meters to PO and SWR, not COMP and SWR, where the COMP needle went past full scale and looked like PO. SSB, AM and FM are unchanged.
- **The power needle settles on the latest reading.** It could stay up after you stopped transmitting, at a figure from early in the over, while the label under it read 0 W. Every gauge had this fault.
- **Free the SDR when the last browser closes**, a new setting under Settings > SDR, off by default. With it on, YWC lets go of the SDR 3 seconds after the last browser closes, so another program can use it, and opens it again when a browser comes back.
- **Settings warns when both VFOs are set to the same SDR**, and won't save until one is changed. Before, one VFO's panel showed *SDR device unavailable*.
- **No "transmit, receive" speech in CW.** With voice announcements on, break-in spoke on every over, across the Morse. TX and RX are no longer announced while the transmit VFO is in CW; the TX timeout warning is still spoken. [§5.16](USER_MANUAL.md#516-voice-announcements).
- **The CW Reader's Tune box comes back as you left it**, in a pop-out window and on a fresh page, and its pop-out opens at a quarter of the screen the first time instead of 720 x 480.
- **The DX Spots list opens in view.** On a long page it could open below the bottom of the window, so its button seemed to do nothing. A click beside the **All bands** switch now works the switch too.
## 2026-10-02 - v2.5.3-pre3 (pre-release)

*CW fixes: CW Send stops within a word or two and opens in its own window, and the break-in settings reach the radio. Everything in v2.5.3-pre2 is included. Install it over v2.5.2 or an earlier pre-release; your settings are kept.*

- **CW Send stops within a word or two.** The radio can't stop a keyer memory once it is playing, so a line used to go out up to 50 characters at a time and **Stop** could leave about 20 seconds still to send. Lines now go out a word or two at a time, and the pauses between the pieces are shorter. [§21.5](USER_MANUAL.md#215-stopping).
- **CW Send refuses in the wrong mode.** With the transmit VFO in a mode other than CW, such as DATA-U, the radio accepted the text and sent nothing. CW Send now says so and offers a **Switch VFO A to CW** button; the mode changes only if you press it. The M1-M5 buttons give the same message. [§21.7](USER_MANUAL.md#217-troubleshooting).
- **CW Send can open in its own window** ([#190](https://github.com/mm5agm/Yaesu_Web_Control/issues/190)) with its **↗** button, for a second monitor beside the CW Reader. **Reattach** puts it back. [§21.6](USER_MANUAL.md#216-the-panel).
- **The break-in delay and Full break-in now reach the radio** on the FTdx101, FTdx10 and FT-710. Before, the radio ignored the delay set in YWC, the slider didn't show the radio's own setting, and choosing Full left the radio on Semi. The slider runs 30-3000 ms and moves to the nearest step the radio can hold. Full is offered on the FTdx101MP/D only for now. [§5.12](USER_MANUAL.md#512-cw-keyer-panel).
- **The close button in pop-out windows is red**, as in the main page. It was dark on the dark title bar and hard to see.

## 2026-10-01 - v2.5.3-pre2 (pre-release)

*Pop-out windows for a second monitor, a resizable spectrum panel, two installer fixes, and everything in v2.5.3-pre1. Install it over v2.5.2 or pre1; your settings are kept.*

- **Pop-out windows** ([#190](https://github.com/mm5agm/Yaesu_Web_Control/issues/190)). The **CW Reader**, **RTTY Tuner**, **Audio Filter** and **DX Spots** list each have a **↗** button that opens them in a window of their own, which can go on a second monitor at any size. **Reattach** puts them back. The CW Reader and RTTY Tuner windows pause, rather than close, when the mode leaves the modes they work in. They are meant for a second monitor: on the same screen as the main page, clicking the main page covers them, and the panel's button or Alt+Tab brings them back. [§5.21](USER_MANUAL.md#521-pop-out-windows).
- **The RTTY Tuner can be resized** by its corner, with the scope staying square, and **Tones only** hides everything but the scope so it can be made very small. [§22](USER_MANUAL.md#22-rtty).
- **The RTTY Tuner open in two places** (two tabs, or two PCs) no longer stops in one when it is closed in the other.
- **The Audio Filter reads the radio again** when you click on it or come back to its window, so a change made on the radio's own menu shows up. [§5.18](USER_MANUAL.md#518-audio-filter-popout).
- **The DX Spots pop-out follows the auto mode change setting** at each click, so a spot changes the mode as well as the frequency when that setting is on.
- **The spectrum panel's height can be set** ([#171](https://github.com/mm5agm/Yaesu_Web_Control/discussions/171)): a **Height** box on its control bar, and a grip along the bottom that can be dragged, or used from the keyboard, to anything from 40 to 1000 pixels, remembered per VFO. The grip draws an amber outline when it has keyboard focus. [§5.4](USER_MANUAL.md#54-spectrum-display).
- **The spectrum's Range, Speed, Bright and Smooth sliders** now have a clear outline, like the Notch slider.
- **Movable windows no longer let the page show through them**, and when two overlap, the one you last clicked comes to the front.
- **An upgrade now offers the folder YWC is installed in** ([#192](https://github.com/mm5agm/Yaesu_Web_Control/issues/192)), not the default one.
- **Searching Start for "Yaesu" finds YWC.** The Start menu entry is now a top-level entry, not inside a folder named MM5AGM, and an upgrade removes the old one.

## 2026-09-28 - v2.5.3-pre1 (pre-release)

*The FT-710's own scope in the spectrum panel, with no SDR, for FT-710 owners to try, plus the fixes made since v2.5.2. The scope part is experimental: it has been checked on one FT-710 on receive only. Everything else works exactly as in v2.5.2, and with the scope not selected the FT-710 behaves as it did before. Install it over v2.5.2; your settings are kept.*

- **FT-710: the radio's own scope in the spectrum panel, with no SDR** *(experimental)*. Switch the radio's **SCU-LAN10** menu ON (no unit needed), connect the USB cable, and pick the FT-710 scope as the SDR in Settings. FTDI's driver and LibFT4222 have to be installed separately. ut9fj has checked it on his FT-710 on receive: signals land at their true frequency at every span, and the panel follows the span you set on the radio. Please note:
  - Set the radio's **SCOPE CTR** to **CARRIER POINT** for now. On **FILTER**, RTTY, PSK and FM stay centred on the dial, but USB and LSB have not been confirmed yet.
  - **Change the span on the radio.** The panel follows it; YWC does not set it.
  - **Not yet tested while transmitting.**
  This is built on protocol work by the Nexus project and ON8ST. [§6.3](USER_MANUAL.md#63-sdr-spectrum-display).
- **The FT-710 no longer shows an antenna dropdown.** The radio has one ANT jack and no CAT command for choosing one. On single-antenna radios (FT-710, FTdx10, FT-991A) YWC no longer asks the radio for an antenna it cannot report.
- **Radio Display no longer goes blank for a second or two** after an antenna change or any other change the app saves.
- **Radio Display on the RTTY or CW decode screen** ([#179](https://github.com/mm5agm/Yaesu_Web_Control/issues/179)): the click zones stayed live over a screen they no longer matched, so DEC LVL changed the scope placement. The zones now switch off away from the scope screen; the ANT to AGC readouts stay clickable, and DEC LVL and DEC OFF say what to do on the radio.
- **RTTY Tuner in RTTY-U** listened for space at 1955 Hz instead of 2295, so it needed *Rev* to show a cross. The band plan's RTTY segment on 20/15/10m now selects RTTY-L, as the radio's own decoder reads amateur RTTY reversed in RTTY-U.
- **RTTY Tuner froze on *Stopped.*** after its tab had been in the background; it now starts again by itself.
- **RTTY Tuner opened just after YWC started** could use the last session's mode instead of the radio's.
- **The RTTY Tuner and CW Reader close** when MAIN leaves the modes they work in.

## 2026-09-24 - v2.5.2

*A substantial update for RTTY operators with an SDR connected. Nearly everything the spectrum display did in RTTY and DATA modes was out by something — where signals were drawn, where the passband was shaded, where a click tuned to — and all of it is now measured on my FTdx101MP and fixed. Most of it came from Bruce VK2RT's reports while getting ready for CQ WW RTTY. It also carries the fixes from nine pre-releases, listed below. Install it over v2.5.1 or any v2.5.2 pre-release; your settings are kept.*

**For RTTY operators with an SDR**

- **Signals are drawn where you hear them, in every mode** ([#172](https://github.com/mm5agm/Yaesu_Web_Control/discussions/172)). On the FTdx101 the radio slides its filter one way in the upper sideband and the other way in the lower, and YWC slid the trace the same way in both. In LSB a station was drawn about 2.6 kHz right of the dial; in DATA-L a signal you were copying was drawn on the dial instead of about 1.5 kHz below it. Re-measured in every mode, using the tone the receiver actually hears; on air it now lands within a few Hz.
- **YWC reads the radio's DATA SHIFT (SSB) menu** ([#172](https://github.com/mm5agm/Yaesu_Web_Control/discussions/172)). The radio centres its DATA filter on that menu, so anyone who had moved it from 1500 Hz saw every DATA signal off by the difference. The FTdx101 now reports it when a VFO goes into DATA-L or DATA-U, and the trace and passband follow it (measured at 1000 and 1500 Hz). To pick up a change made while already in DATA, switch mode away and back. [§5.4](USER_MANUAL.md#54-spectrum-display).
- **The IF Width list in DATA modes is the one the radio uses** ([#172](https://github.com/mm5agm/Yaesu_Web_Control/discussions/172)). DATA-L and DATA-U showed the SSB widths, but the radio uses its narrower CW/PSK set in DATA: "2.4 kHz" gave 1.4 kHz and "1.8 kHz" gave 450 Hz. The list, the Filter Function Display and the shaded passband now show what you really get. For FT8 and other wide data modes, pick **3.0 kHz** or wider. [§5.8](USER_MANUAL.md#58-if-width-audio-filter-if-shift-and-af-gain).
- **The shaded passband in RTTY-L and RTTY-U is over the two tones** ([#178](https://github.com/mm5agm/Yaesu_Web_Control/issues/178)), where the radio's RTTY filter is (measured), instead of where plain LSB or USB would put it. The filter display centres RTTY on 2210 Hz.
- **Click-to-tune lands on RTTY signals** ([#169](https://github.com/mm5agm/Yaesu_Web_Control/discussions/169)). In the radio's own RTTY-L the dial sits on the mark tone (measured), and a click now puts mark there; before, it landed 2.2 kHz away, outside the 500 Hz filter. In DATA-L a click puts the tones on your RTTY software's own mark and shift — type them into the RTTY Tuner once (**1415** if that is what you use) and they are remembered. DATA-U (FT8 and the like) still tunes straight onto the click. [§5.4](USER_MANUAL.md#54-spectrum-display), [§22.2](USER_MANUAL.md#222-mark-shift-speed-and-rev).
- **An RTTY tuning scope** — the crossed-ellipse display, with a limiter in front so the cross holds its size through fading. [§22](USER_MANUAL.md#22-rtty).
- **A tuning step you can set, down to 1 Hz** ([#168](https://github.com/mm5agm/Yaesu_Web_Control/discussions/168)), for the spectrum wheel. The FTdx101MP accepts single-hertz steps over CAT on both receivers, even though its own dial stops at 10 Hz.
- **Stop YWC changing the mode when you click** (**Settings → Band Plan**, [#169](https://github.com/mm5agm/Yaesu_Web_Control/discussions/169)). A RTTY contest runs above 14.100, which the band plan calls USB, and a mode change you did not ask for can cut your data software out of the transmit path while receive carries on normally.
- **YWC read the radio's RTTY MARK setting wrongly**: a radio set to 2125 Hz showed as 1275.

**Other fixes and additions**

- **The Filter Function Display shows the receiver's real audio** from the radio's USB audio ([#161](https://github.com/mm5agm/Yaesu_Web_Control/issues/161)), with the passband drawn where it really is at every width (measured), a fixed 0–4 kHz span like the radio's own, and AM and FM drawn as the radio draws them ([#166](https://github.com/mm5agm/Yaesu_Web_Control/issues/166)). IF Width and IF Shift are greyed out in AM and FM, where the radio ignores them.
- **RSPduo: pick Tuner 1 or Tuner 2** ([#161](https://github.com/mm5agm/Yaesu_Web_Control/issues/161)) — it streamed only a flat noise floor before.
- **The SDR device scan can no longer crash the app** ([#143](https://github.com/mm5agm/Yaesu_Web_Control/issues/143)); it runs in a throwaway process. SoapySDR drivers (RTL-SDR, Airspy, HackRF) load from the copy YWC ships, not whatever is on the PATH ([#164](https://github.com/mm5agm/Yaesu_Web_Control/issues/164)).
- **An idle tab no longer takes the host down** ("localhost refused to connect" after ~25 minutes). Pages reconnect for ever, and every open page counts as a browser, including Remote Audio.
- **Refreshing the main page repeatedly could make the app vanish** on a PC with an HDMI capture stick fitted. Page load no longer opens capture devices.
- **Memories:** Save failed with a blank HTTP ERROR 400 above 52 memories ([#167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167)); loading a bank dropped every advanced field; Save renumbered every memory. All fixed, and memories can be sorted and reordered.
- **The frequency display stopped following the radio** once you clicked one of its digits.
- **Full-screen mode could not scroll** ([#163](https://github.com/mm5agm/Yaesu_Web_Control/issues/163)); the **300 Hz roofing filter** tick did not save on the FTdx101D or FTdx10 ([#156](https://github.com/mm5agm/Yaesu_Web_Control/issues/156)); **PA temperature** stuck on its first reading ([#151](https://github.com/mm5agm/Yaesu_Web_Control/issues/151)); **VFO controls** spilled out of their panel at 150–175 % zoom ([#157](https://github.com/mm5agm/Yaesu_Web_Control/issues/157)); ten **manual contents links** did nothing in the app ([#158](https://github.com/mm5agm/Yaesu_Web_Control/issues/158)).
- **The NR dropdown** offered NR1/NR2, which no supported radio has; it is ON/OFF with the DNR level beside it ([#144](https://github.com/mm5agm/Yaesu_Web_Control/issues/144)).
- **Keyboard shortcuts** ([#150](https://github.com/mm5agm/Yaesu_Web_Control/pull/150) — Fabio Valente, CS7CDC). Press **?** on the main page. [§13](USER_MANUAL.md#13-keyboard-shortcuts).
- **Pre-release testers are offered newer pre-releases**; on a full release the update banner behaves exactly as before. Every release page carries its own notes.
- **Hard crashes are written to the log** before the process dies, and the log's first lines record the exe path, process ID, OS and runtime.

The pre-release notes below have the detail of each fix.

## 2026-09-24 - v2.5.2-pre9 (pre-release)

*Three more fixes for CQ WW RTTY this weekend, all from Bruce VK2RT's reports. The spectrum now draws signals where you hear them, and a DATA-L click follows your own RTTY software's tones. It carries everything in pre1 to pre8.*

- **Signals were drawn in the wrong place on the spectrum in LSB, DATA-L and CW-L** ([#172](https://github.com/mm5agm/Yaesu_Web_Control/discussions/172)). On the FTdx101 the radio slides its filter one way in the upper sideband and the other way in the lower, and YWC was sliding the trace the same way in both. In LSB a station came out about 2.6 kHz right of the dial, outside the shaded passband. In DATA-L a signal you were copying was drawn on the dial instead of about 1.5 kHz below it. USB, DATA-U and AM were a little off as well. I measured it again on my FTdx101MP in every mode, using the tone the receiver actually hears as the reference, and on air it now lands within a few Hz. In DATA modes this assumes the radio's **DATA SHIFT (SSB)** menu is at its default of 1500 Hz ([§5.4](USER_MANUAL.md#54-spectrum-display)).
- **In DATA-L, click-to-tune always put a RTTY signal's tones on 2125/2295 Hz** ([#169](https://github.com/mm5agm/Yaesu_Web_Control/discussions/169)), however your RTTY software was set. With the 1415 Hz mark many operators use, every click landed 710 Hz off. It now uses the **Mark**, **Shift** and **Rev** set in the RTTY Tuner, so type your software's mark in there once. It is remembered, and clicks follow it with the tuner closed ([§22.2](USER_MANUAL.md#222-mark-shift-speed-and-rev)).
- **The shaded passband was in the wrong place in RTTY-L and RTTY-U** ([#178](https://github.com/mm5agm/Yaesu_Web_Control/issues/178)). This was the known problem in pre8. It was drawn as plain LSB or USB. It is now drawn over the two tones, where the radio's RTTY filter really is (measured), and the filter display under the S-meter centres RTTY on 2210 Hz instead of 1500.

## 2026-09-23 - v2.5.2-pre8 (pre-release)

*For CQ WW RTTY this weekend: click-to-tune now lands on RTTY signals in both modes people use for it, and there is a crossed-ellipse RTTY tuner. It carries everything in pre1 to pre7. Before the contest I could not find any RTTY on the air to try the whole chain on, so if this build lets you down, go back to pre7.*

- **Clicking a RTTY signal on the spectrum tuned to the wrong place** ([#169](https://github.com/mm5agm/Yaesu_Web_Control/discussions/169)). In the radio's own **RTTY-L**, YWC treated the dial as a suppressed carrier and put it 2.2 kHz above the signal. On the FTdx101 the dial sits on the mark tone (measured twice), so every click landed outside the 500 Hz RTTY filter and you heard nothing. A click now puts mark on the dial. On my FTdx101MP, a click at 14.081424 put the dial on 14.081509, the mark of a 170 Hz pair centred on the click. In **DATA-L**, the usual mode for AFSK RTTY from a PC, YWC did the opposite and tuned straight onto the signal. That left the tones near 0 Hz audio, where no software can decode them. The tones now land at 2125/2295 Hz. DATA-U (FT8 and the like) still tunes straight onto the click. [§5.4](USER_MANUAL.md#54-spectrum-display).
- **An RTTY tuning scope.** The **RTTY Tune** button opens the crossed-ellipse display that used to sit beside every RTTY terminal unit. You tune for a clean cross. The arms lean and open up when you are off tune, and one arm goes missing when the shift or polarity is wrong. As on a terminal unit, the signal passes through a limiter first, so the cross holds its size through fading. You set mark, shift and polarity in the tuner itself; the defaults, 2125 Hz and 170 Hz, match the radio's. It uses the same USB audio as the CW Reader, and transmits nothing. [§22](USER_MANUAL.md#22-rtty).
- **YWC misread the radio's RTTY MARK setting.** The CAT manual numbers the choices 1 = 1275 Hz and 2 = 2125 Hz, but the radio answers 0 and 1 (measured). So a radio set to the default 2125 showed as 1275.
- **Known problem: the spectrum's shaded passband is in the wrong place in RTTY-L and RTTY-U.** It is drawn as plain LSB, about 0.6-1.8 kHz below the dial. The dial marker and click-to-tune are right. Aim by the marker, or untick **Passband**. I am fixing it next, once I have measured where the radio's RTTY filter actually sits.

## 2026-09-22 - v2.5.2-pre7 (pre-release)

*Bruce VK2RT's band-plan switch, in time for a RTTY contest, and a crash that only showed up on machines with an HDMI capture stick fitted. It carries everything in pre1 to pre6.*

- **You can stop YWC changing the mode when you tune** ([#169](https://github.com/mm5agm/Yaesu_Web_Control/discussions/169)). Clicking the spectrum, or a DX spot, always set the mode the band plan gives for that frequency, and there was no way off. Operators do not follow the band plan — a RTTY contest runs well above 14.100, which the plan calls USB, and 40m SSB is used around 7.050, which it calls DATA-U — so the mode you chose by hand only lasted until your next click, and clicking signals on the spectrum is exactly how you work a contest. **Settings → Band Plan → "Change mode automatically when tuning from the band plan"**, on by default so nothing changes for anyone who liked it as it was. It is worth more than a tidy label: the FTdx101 and FTdx10 take transmit audio from the microphone in SSB (`SSB MOD SOURCE` = MIC) but from the rear or USB port in DATA (`DATA MOD SOURCE` = REAR), so a mode change you did not ask for can quietly cut your data software out of the transmit path — while receive carries on decoding perfectly, which is why you would not find out until you sent something. Turning it off also keeps the tuning offset the mode you are *actually* in implies, so a click on a RTTY signal above 14.100 no longer zero-beats onto it. Picking a named segment from a VFO's band dropdown still sets that segment's mode: that is a choice you made by name, not one guessed from a frequency. [§5.4](USER_MANUAL.md#54-spectrum-display), [§6.1](USER_MANUAL.md#61-radio-connection).
- **Refreshing the main page repeatedly could make the application vanish** — no error dialog, no window, nothing written to the log — on any PC with an HDMI capture stick plugged in for Radio Display. Every page load asked each USB capture device what resolutions and frame rates it supported, and the only way to ask is to open it; opening a capture stick that is already open takes the process down at a level no managed error handler can see, let alone report. Page load now reads device names only. The **Refresh** button on the Radio Display page is the one thing that interrogates a device, and it will not do it while the stream is running. The filter display's receive audio also now waits two seconds after the last tab closes before letting the radio's USB codec go, so a burst of refreshes no longer churns it.
- **Pre-release testers are told about new test builds.** The update banner announced full releases only, to everybody, so anyone running a pre-release heard nothing until the finished version shipped — however many pre-releases fixed things in between. That is how somebody reports a fault that was fixed three builds ago. It now decides from the build you are running and nothing else: **on a full release nothing changes**, and no setting can change it, so you will never be nudged towards a test build while you are operating. On a pre-release you are offered newer pre-releases, labelled as such, with what is in them. Nightly `unstable-` builds are never offered either way. It also had a plain arithmetic fault — "2.5.2-pre3" and "2.5.2" compared equal — which left testers unaware the full release of their own version had shipped. Shared code now, so Icom Web Control gets the same. [§5.1](USER_MANUAL.md#51-top-bar).
- **Every release page now carries its own notes** rather than a single line pointing back at this README, pre-releases included.

## 2026-09-20 - v2.5.2-pre6 (pre-release)

*Bruce VK2RT's two reports from an imported FTdx101D memory list, and the tuning step he asked for. If you have more than about fifty memories, or use the spectrum wheel for CW or RTTY, this is the build. It carries everything in pre1 to pre5.*

- **Saving the Memories page failed with a blank "HTTP ERROR 400"** for anyone with more than 52 memories ([#167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167)) - which is anyone who has imported a reasonably full radio. The page sends every memory in one form and the web framework refused any form with more than 1,024 fields. It now accepts a thousand memories; I tested Save at exactly that. The same blank page can still appear for a different reason - a page left open a very long time - and [§15.12](USER_MANUAL.md#1512-the-memories-page-shows-a-blank-http-error-400-when-i-press-save) tells the two apart.
- **A tuning step you can set** ([#168](https://github.com/mm5agm/Yaesu_Web_Control/discussions/168)). The mouse wheel over the spectrum moved the dial a fixed 1 kHz. Each VFO now has its own step, 1 Hz to 10 MHz, set from the Step box on the spectrum panel, a right-click on the spectrum, clicking the digit you want to move on the frequency display, or the voice command *"set step size one hertz"*. The FTdx101MP was measured accepting single-hertz steps over CAT on both receivers even though its own dial stops at 10 Hz. [§5.4](USER_MANUAL.md#54-spectrum-display), [§5.6](USER_MANUAL.md#56-frequency-display-and-tuning).
- **The frequency display stopped following the radio once you clicked a digit.** Found while building the above: after a click on the display, tuning from the wheel, the radio's own knob or another CAT program moved the rig while the digits sat still.
- **Put your memories in the order you want.** Click **Label**, **Frequency** or **Mode** on the Memories page to sort, again to reverse; each row has move-to-top, up and down buttons. The order is the order of the Mem panel tiles and the order memories go to the radio - the radio has 99 channels and YWC holds a thousand, and **Export to Radio** writes the first 99, so the order is how you choose which 99. [§8.1](USER_MANUAL.md#81-memories-editor).
- **Loading a memory bank dropped every advanced field** - antenna, IF width and shift, roofing, NB, NR, AGC, power, notes - so anything captured with **Save to Mem** came back as bare frequency and mode. The fields were in the bank file all along; only the loader lost them, so a bank saved with an older version recovers on its next load.
- **Save on the Memories page renumbered every memory**, so after deleting or reordering a row the Mem panel tiles below it pointed at a different memory until the panel happened to reload.
- **IF Width and IF Shift are greyed out in AM and FM** ([#166](https://github.com/mm5agm/Yaesu_Web_Control/issues/166)), where the radio ignores both - and on the FTdx101, IF SHIFT does not move the AM filter at all (measured). The filter display draws AM and FM as the radio's own does, and the spectrum's passband overlay in AM is the fixed 9 kHz window about the dial.
- **Manual:** the radio's 99 channels and YWC's memory list are two separate things, and §8 now says so; new §15.12 on the blank 400.

## 2026-09-19 - v2.5.2-pre5 (pre-release)

*Two things: the app no longer quits underneath an idle tab, and the Filter Function Display is now a real picture of the filter. If you have seen "localhost refused to connect" after leaving a page open a while, this is the build. It carries everything in pre1 to pre4.*

- **An idle tab could lose its connection and take the host down with it.** Leave the About page open and untouched for about 25 minutes, click Home, "localhost refused to connect". Browsers throttle the timers in a tab they think is in the background, the server gave up on a browser that had been silent for 30 seconds, and the page's own reconnect gave up for good after four tries. The server now waits two minutes, pages retry for ever, and a tab retries the moment it becomes visible again. Closing a tab still shuts the host down promptly. Separately, the Remote Audio page never counted as a browser at all - it is not built on the main layout - so listening on it with no other tab open had the app exit mid-QSO. Every open page counts now.
- **The Filter Function Display shows the receiver's real audio** ([#161](https://github.com/mm5agm/Yaesu_Web_Control/issues/161)). The green bars were random numbers unless Remote Audio was running - Bruce VK2RT's earthed-antenna pictures made that plain. They are now the spectrum of the radio's RX audio, taken from the radio's USB audio by the app itself, no Remote Audio session needed; only the **Radio RX device** in Settings > Remote Audio has to be set. With nothing coming in the box shows a low floor, as the radio's does.
- **... and draws the passband where it really is.** Measured on my FTdx101MP at every IF Width in SSB and CW: the old drawing was right only at the 3 kHz SSB default, and sent wide CW filters off the left of the display. The display now uses the same fixed 0-4 kHz span as the radio's own, is half as big again, and no longer clamps the shape to the roofing filter - a narrow roofing filter shows as a hump in the bars instead, as on the radio.
- **AM ignored IF SHIFT in the filter display** ([#166](https://github.com/mm5agm/Yaesu_Web_Control/issues/166)).
- **The CW sections of the manual are rewritten for a beginner.**

## 2026-09-18 - v2.5.2-pre4 (pre-release)

*A batch of fixes, most of them from Kees ON9KVE's reports on the FTdx101D, plus the follow-up to pre3's SDR scan work. Nothing here is a reason to upgrade if v2.5.1 is behaving for you; it carries everything in pre1 to pre3.*

- **Full-screen mode could not scroll** ([#163](https://github.com/mm5agm/Yaesu_Web_Control/issues/163)). Press **f** and everything below the meters was unreachable. One `overflow: hidden` on the page body, now gone.
- **300 Hz roofing filter tick did not save on the FTdx101D** ([#156](https://github.com/mm5agm/Yaesu_Web_Control/issues/156)). The Settings page has a set of filter boxes for every model and only shows the one for yours - but a hidden box that was ticked still got submitted, and the FTdx10's 300 Hz box carries the same filter code as the FTdx101D's, so unticking yours changed nothing. Hidden models' boxes are now disabled. The same look found that on an FTdx10 the 300 Hz tick was never saved at all - the save code was checking for the FTDX3000's filter codes - so that is fixed too. Reported by Kees ON9KVE.
- **PA temperature on the main page did not match the Calibration page** ([#151](https://github.com/mm5agm/Yaesu_Web_Control/issues/151)). The main page's glitch filter, written before the temperature was calibrated, treated anything more than about 4 degrees from the first reading after page load as a glitch - forever - so the gauge showed whatever it happened to see first. A change is now accepted once two readings in a row agree. Reported by Kees ON9KVE.
- **VFO controls spilled out of their panel at 150-175 % browser zoom** ([#157](https://github.com/mm5agm/Yaesu_Web_Control/issues/157)). The AGC / IPO / NR / NB column now drops beneath the band buttons when the panel gets too narrow for it, instead of running under VFO B. Reported by Kees ON9KVE.
- **User manual: ten table-of-contents links did nothing in the app** ([#158](https://github.com/mm5agm/Yaesu_Web_Control/issues/158)) - every heading with a dash, slash or ampersand in it, including 5.20 Radio Scope. The in-app manual built its heading anchors slightly differently from GitHub, which is what the links are written for. Sections 15.7 and 15.8 were also in the wrong order. Reported by Kees ON9KVE.
- **SoapySDR drivers now load from the copy YWC ships** ([#164](https://github.com/mm5agm/Yaesu_Web_Control/issues/164)). Windows was resolving the RTL-SDR / Airspy / HackRF drivers' USB libraries by name from `System32` or the PATH before ever looking in YWC's own `SoapySDR` folder, so a stray copy anywhere on the PC won the toss - which is the likeliest reason Dave G0CER's scan still faulted in pre3, and quite possibly why an RTL-SDR has never worked for some people from the installer. The scan worker now loads the shipped libraries by full path first. The scan also no longer repeats on every Settings visit once it has crashed in a session (the **Scan** button still runs it), and the log lists the SoapySDR folders and modules it found before the scan starts, so there is something to read even when the scan does not survive. Bench-checked only on my own PC - if you have an RTL-SDR, Airspy or HackRF, please say on #164 whether it now appears in the scan.

## 2026-09-17 - v2.5.2-pre3 (pre-release)

*Fix for [#143](https://github.com/mm5agm/Yaesu_Web_Control/issues/143) - "localhost refused to connect" the moment the Settings page is left. If that is happening to you, this is the build. Everyone else can stay on v2.5.1; it also carries everything in pre1 and pre2.*

- **The SDR device scan can no longer take the whole app down** ([#143](https://github.com/mm5agm/Yaesu_Web_Control/issues/143)). Dave G0CER's Event Viewer entry from pre1 named it: an access violation inside SoapySDR's device enumeration, which the Settings page runs when it opens. SoapySDR probes every SDR driver it can find, and each of those loads its own USB libraries - a clashing copy of one of them somewhere on the PC faults in native code, and a native fault ends a .NET process outright, with nothing any error handler can do about it. You do not need to own an SDR for this to bite; Dave has none. The scan now runs in a separate, throwaway process (the same `Yaesu_Sdr_Worker.exe` that streams an SDR, in a new one-shot mode). If it dies, YWC carries on and the Settings page says so - *"The SoapySDR device scan crashed inside a native driver ... Yaesu Web Control itself is unaffected"* - and the log records which `SoapySDR.dll` was loaded so the clash can be found. Reported by Dave G0CER.
- The SDR worker now finds the bundled `SoapySDR.dll` by itself. Until now it relied on `SoapySDR.dll` being on the PATH, so a SoapySDR device (RTL-SDR, Airspy, HackRF) opened in the worker only on a PC that happened to have it there. SDRplay devices were never affected.

## 2026-09-17 - v2.5.2-pre2 (pre-release)

*Pre-release for [#161](https://github.com/mm5agm/Yaesu_Web_Control/issues/161) - the SDRplay RSPduo. If you use an RSPduo for the spectrum display, this is the build to try. Everyone else can stay on v2.5.1; it also carries everything in pre1 and the new keyboard shortcuts below.*

- **RSPduo: pick Tuner 1 or Tuner 2** ([#161](https://github.com/mm5agm/Yaesu_Web_Control/issues/161)). An RSPduo streamed happily but showed only a flat noise floor, because I never told the SDRplay service which of its two tuners to use - every other RSP has one, and on the RSPduo the service is left to choose. The RSPduo now appears twice in the SDR device list, **Tuner 1** and **Tuner 2**; pick the entry matching the socket the IF cable is in (Tuner 1 is the 50 ohm SMA socket). An RSPduo already selected in Settings is treated as Tuner 1. I do not own an RSPduo, so this is unverified until an RSPduo owner reports back - please do, on #161, either way. Reported by Bruce VK2RT.
- **Keyboard shortcuts** ([#150](https://github.com/mm5agm/Yaesu_Web_Control/pull/150) - Fabio Valente, CS7CDC). The main page can now be driven from the keyboard: **?** or **h** opens a dialog listing every shortcut, and there is a keyboard-icon button in the top bar for it. Tuning by 1 Hz / 50 Hz / 100 Hz / 1 kHz / 10 kHz steps, band up/down, VFO swap and copy, mode, IF width and shift, mute, memories, DX cluster, the S-meter history and VFO B panels, and the radio's own scope (span, mode, hold, marker) when **t** points the keys at it. Shortcuts stay quiet while you are typing in a text box. See [USER_MANUAL.md section 13](USER_MANUAL.md#13-keyboard-shortcuts) for the table.

## 2026-09-15 - v2.5.2-pre1 (pre-release)

*Diagnostic pre-release for [#143](https://github.com/mm5agm/Yaesu_Web_Control/issues/143). Logging only - nothing about how the app behaves has changed. Install it if you are seeing "localhost refused to connect" after the first page; otherwise stay on v2.5.1.*

- **A hard crash is now written to the log before the process dies.** Until now an exception on a background thread (a timer, the serial port's receive handler, a Windows message handler) took the whole process down with nothing in `ywc-<date>.log` - the log just stopped. Dave G0CER's report in #143 was exactly that shape, and the log could not say whether YWC had crashed or been killed by something else. The exception type and stack now go into the log first.
- **The idle-shutdown countdown logs when it is cancelled**, not only when it starts, so "a page change cancelled it within a second" and "it ran out and the app quit" no longer look the same. The start line is also reworded: it used to say *All browser tabs closed. Shutting down in 30s* on every page change, which reads like the app deciding to quit when it is routine.
- The log's first lines now record the exe path, process ID, OS and .NET runtime, so a Task Manager check or an Event Viewer entry can be matched to a log.

## 2026-09-15 - v2.5.1

*Hotfix. v2.5.0 was installed without the SDR worker, so the spectrum display could not open any SDR. Nothing else has changed.*

- **`Yaesu_Sdr_Worker.exe` is back in the installer** ([#142](https://github.com/mm5agm/Yaesu_Web_Control/pull/142)). YWC opens each SDR in a separate worker process, and the v2.5.0 (and v2.4.3-pre6) installers went out without that worker, so on an installed copy the spectrum panel could not start its SDR. A build-script condition was answered before the worker had been compiled, which on a clean build machine meant "not there"; on my own PC the previous build's copy was always present, so I never saw it. Thanks to the user who noticed the file was missing. The release build now stops if the worker is not in the package, so this cannot slip out again. If you installed v2.5.0 and use an SDR, install this one over it.

## 2026-09-14 - v2.5.0

*The biggest release since the SDR spectrum. Five things that were not there in v2.4.2: the radio's own screen in the browser — and now clickable — a Morse reader and a Morse sender to go with it, the radio's audio in the browser and your microphone back to it, and YWC running outside Windows. Two of the five are Fabio Valente's (CS7CDC) work, and the release is as much his as mine.*

### Radio Display — the radio's screen in the browser ([#97](https://github.com/mm5agm/Yaesu_Web_Control/pull/97), [#117](https://github.com/mm5agm/Yaesu_Web_Control/pull/117), [#120](https://github.com/mm5agm/Yaesu_Web_Control/pull/120) — Fabio Valente, CS7CDC)

**This is Fabio's feature from start to finish; I tested it and made a couple of suggestions.** The FTdx101, FTdx10 and FT-710 repeat their front-panel TFT on a rear DVI-D socket. Plug that into a cheap HDMI-to-USB capture stick and YWC shows the radio's screen — scope, 3DSS, meters, menus, all of it — in the browser beside the SDR panels, popped out into its own window, or on a tablet in another room. The picture is one-way, so beside it sits a docked **Controls** column that drives the radio's own scope over CAT: centre / cursor / fix, 3DSS or waterfall, span, speed, level, peak, marker, hold, colour, and the AF-FFT and oscilloscope settings; change something on the front panel and the button in the browser follows. On the FTdx101 both MAIN and SUB scopes are driven. Works on Windows, macOS and Linux, including Docker on a Raspberry Pi.

Two videos: [what the radio's DVI-D output actually is, and what can go wrong connecting it to HDMI](https://www.youtube.com/watch?v=dtlziYEsXxE) — watch this before plugging anything in — and [the feature in action](https://www.youtube.com/watch?v=1EY7m5e91TI). The [cable](https://www.amazon.co.uk/dp/B0002GRUIC?th=1) and [capture card](https://www.amazon.co.uk/dp/B0C4STMPS2?th=1) I use are linked in the Radio Display section above and in the manual. **Set the radio's EXT MONITOR PIXEL menu to 800×600 first** — at the 800×480 default the capture stick silently stretches the picture. Manual [§19](USER_MANUAL.md#19-radio-display).

**The picture is now clickable** ([#138](https://github.com/mm5agm/Yaesu_Web_Control/pull/138)) — this part was my idea, built on Fabio's Radio Display and his CAT scope controls, and I wanted it so the radio's own screen could stand in for an SDR panadapter. HDMI capture is one-way, so a click can never reach the touchscreen — instead YWC works out what is under the mouse and sends the CAT for it. On the FTdx101MP/D and FTdx10 in MONO W/F: hover over the scope or waterfall for the frequency under the cursor and click to tune there (the frequency is measured from the radio's own VFO marker line, so it is right whatever the span); click the ANT / ATT / IPO / R.FIL / AGC readouts to cycle them; click the CURSOR / SPAN / 3DSS / HOLD soft-buttons for the same commands as **Controls**. Where a soft-button has no CAT command (MONO, MULTI, EXPAND, MEM CH) a click says so on the label rather than doing nothing silently. EXPAND is the one limitation: it grows the scope up over the readout row on both radios, the radio does not report it over CAT, so the overlay assumes it is off. The FTdx10 table (no ANT on a one-jack radio; SPEED in place of HOLD), the six screenshots that settled what EXPAND and L/N/S actually do on that radio, and the drag-to-measure tool for mapping a new screen are Fabio's contribution to it. The FT-710 has no overlay yet. Manual [§19.4](USER_MANUAL.md#194-cat-scope-controls).

### CW Reader ([§20](USER_MANUAL.md#20-cw-reader))

A **CW Read** button on the main panel opens a reader that decodes the Morse in the radio's receive audio and prints it as text, with no extra hardware and nothing transmitted. Neither Yaesu nor Icom hand their decoder's output over CAT, so I wrote one; it lives in the shared [Radio_Web_Control_Core](https://github.com/mm5agm/Radio_Web_Control_Core) and the identical code reads Morse in Icom Web Control. Its status line says what it is actually hearing — signal or not, the tone against your pitch, the filter width, SNR, how far off pitch the station is — and when two stations are in the filter or the tone is breaking up it says so and prints nothing rather than guessing. **Reader Mode** sets the radio up (CW, a narrow filter, APF on) and restores your settings on Stop; **ZIN** puts the station on your pitch; **Tune** shows the passband with a pitch marker and a zero-beat figure. Every session writes a timestamped transcript, and a log form offers the callsign and report the reader *thinks* it saw as one-click suggestions rather than pre-filling them — a callsign silently filled in from junk is worse than an empty box. Confirmed contacts append to a plain ADIF file. Runs on Windows, macOS, Linux and Docker.

### CW Send ([§21](USER_MANUAL.md#21-cw-send))

The reader's other half: a **CW Send** button opens a box, you type a line, press **Enter**, and the radio keys it — nothing goes out until Enter, so you can type ahead or paste. Only the CAT cable is needed, so it runs everywhere the reader does. Built on the same keyer memories as M1–M5: the line is cut into pieces of up to 50 characters at word boundaries, each written to keyer memory 5 and played, your own M5 put back at the end. The wait between pieces is standard Morse timing from the text and the keyer speed, because the radio's own "playback finished" flag turned out never to assert through a whole message on the air; the gap between pieces is a fraction of a second. The character being keyed is highlighted as it goes — the same clock, and it stays with the sidetone across a full line on my '101MP. Break-in **Off** plays to the monitor with a banner and nothing transmitted; **Stop** / **Escape** drops everything not yet started, the piece on the air finishing because the radio cannot stop a playback — which is the reason it is sent in pieces at all. Lines typed while one is sending are queued; the sent-lines log wraps and the panel (and the CW Reader's) can now be resized by its corner instead of stretching across the screen to fit a long line.

### Remote Audio ([#92](https://github.com/mm5agm/Yaesu_Web_Control/pull/92), [#112](https://github.com/mm5agm/Yaesu_Web_Control/pull/112) — Fabio Valente, CS7CDC; [§18](USER_MANUAL.md#18-remote-audio))

The radio's receive audio in the browser's speakers, and the browser's microphone into the radio's USB audio for transmit, over a WebSocket on the YWC host — Opus or PCM16, with an optional local HTTPS certificate because browsers will only open a microphone on a secure page. PTT is still the normal TX button. A pop-out player, per-direction gain, and device pickers that find the radio's USB CODEC for you. Intended for the LAN or a VPN (YWC has no login — do not port-forward it). The CW Reader and Remote Audio share one capture of the radio, so you can listen and read at the same time. Native hosts only; not in Docker.

### macOS, Linux and Docker ([#90](https://github.com/mm5agm/Yaesu_Web_Control/pull/90), [#133](https://github.com/mm5agm/Yaesu_Web_Control/pull/133), [#134](https://github.com/mm5agm/Yaesu_Web_Control/pull/134) — Fabio Valente, CS7CDC)

**All of this is Fabio's work — the port, the macOS app, the Docker image and the build pipeline. My only contribution was testing it on a Raspberry Pi 3B.** First seen in pre6 and now in a full release: an unsigned macOS app (Apple Silicon and Intel) and a multi-architecture Docker image that runs on a Raspberry Pi 3B. CAT, the web panel, Radio Display, Remote Audio (native hosts) and the CW Reader all work there; the SDR spectrum and SAPI voice control stay Windows-only. Manual [§2.2](USER_MANUAL.md#22-macos-dmg), [§2.3](USER_MANUAL.md#23-linux-docker-including-raspberry-pi) and [§15.10](USER_MANUAL.md#1510-whats-different-on-macos--linux-vs-windows).

### SDR spectrum display

- **Signals are now drawn where they really are on the FTdx101.** The IF OUT sockets are at 9.005 MHz (MAIN) and 8.900 MHz (SUB), not at the SDR's centre, and the radio slides its IF with the IF width, IF shift and CW pitch. YWC ignored both, so everything was drawn 5–7 kHz from its true frequency and a click on a peak tuned *near* it. Each SDR is now tuned to its own centre (9.000 / 8.895 MHz) and the panel corrects the axis from the filter settings it already knows, so a signal sits at its true frequency, the amber dial marker is drawn where the dial really is (a few kHz left of centre — that is correct), and a click on a CW signal lands on it, on your pitch, ready for the reader. Measured on both receivers against a broadcast carrier and by stepping the dial a known amount. The FTdx10 and FT-710 are unmeasured and keep the old dial-at-centre drawing.
- **The span buttons are now the radio's own list — 1k, 2k, 5k, 10k, 20k, 50k, 100k, 200k, 500k, 1M — plus 2M.** Everything from 100 kHz down is a software zoom: the SDR stays at a fixed 125 kHz, the worker runs a 16k-point FFT (7.6 Hz per bin) and sends only the slice under the window, so stepping between 1k and 100k is instant — no retune, no blank trace. The window is cut around where the dial really is (the IF OUT plus the radio's own LO slide) and follows a filter, shift or pitch change live. Above 100 kHz a span change still restarts the SDR, and now only the one you changed. The 15.6k / 31.3k / 62.5k / 125k buttons of the pre-releases are gone. Manual [§5.4](USER_MANUAL.md#54-spectrum-display) and [§6.3](USER_MANUAL.md#63-sdr-spectrum-display).
- **Per-SDR frequency trim.** At a 1 kHz span an SDR whose crystal is 5 ppm out draws a carrier 44 Hz — a fifth of the screen — beside the dial line. My original RSP1 on VFO B did exactly that; the RSP1B on VFO A, which has a TCXO, did not. **SDR frequency trim** in Settings corrects it per SDR (mine is −44 Hz), and the manual says how to set it.
- **The default sample rate is 2,000,000 Hz** (was 2,048,000); a saved 2,048,000 is migrated. Two SDRs at 1 MHz or 2 MHz plus the radio's USB audio all on one USB hub starve the audio — measured, and cured by plugging them into separate PC ports; see the manual.
- **Every span was a quarter of its label, and the IF was inverted.** SDRplay's low-IF mode decimates by four before the decimation YWC asks for, so a "250k" panel was 62.5 kHz wide; and the radio's IF tap is spectrally inverted, so bin 0 was the highest frequency. Both measured and fixed; this is why click-to-tune used to land in odd places.
- **The permanent spike at the centre is gone.** The RSP's DC offset drew a +47 dB "signal" exactly on the tuned frequency. Low-IF plus a long-running IQ average puts it below the noise floor at every span.
- **IF passband overlay.** The receiver's passband is shaded on the trace, moving with IF width, shift and CW pitch, so you can see which of the signals on screen you are hearing. A **Passband** tick box per panel turns it off.
- **Smooth control, and the default no longer buries CW.** The old fixed 13-bin average took ~11 dB off a one-bin CW carrier — a station plainly visible in the waterfall had no peak in the trace. Smooth is now a slider (Off to 8, default 2); set it to Off for CW.
- **Mode changes re-read the IF width and shift from the radio**, so a filter changed at the front panel or by another CAT program is picked up. (Measured while doing it: the FTdx101 does not keep a separate width code per mode — a code set in USB is what CW-U reads back.)

### Radio Scope card — driving the radio's own display over CAT ([#109](https://github.com/mm5agm/Yaesu_Web_Control/pull/109))

Even without a capture stick, the FTdx101 and FTdx10 now have a **Radio Scope** card that sets the radio's own scope — span, centre/cursor/fix, waterfall or 3DSS, level, speed, hold, marker, colour — with every write followed by a read-back so the radio stays the source of truth, and the buttons following the front panel when you turn the knobs there. Enabling Radio Display folds these same controls into the video panel. Bench-verified on the FTdx101 only; the FTdx10 and FT-710 tables exist but stay off until someone probes them on a real radio.

### CW keyer — M1 to M5 finally send

Pressing an M button had done nothing since v1.6.0: it sent `KY <text>;`, and `KY` plays a memory the radio already holds — the text-carrying command is `KM`, which was never used. The buttons now load the slot (only if it differs from what the radio has) and play it. Measured on the FTdx101MP along the way: with break-in off the message plays to the sidetone monitor rather than being refused; the buttons stay held for the message's duration (PARIS timing against the keyer speed) and the panel says how long it will take; a press while one is playing is ignored. There is no stop — `KY1;` clears the radio's playback flag and transmits on regardless, so the "stop" I briefly shipped in a pre-release has been withdrawn. **Monitor level** had also never worked: `ML`'s first parameter selects on/off versus level, not the receiver, so the slider toggled the monitor at the bottom of its travel and did nothing elsewhere. Fixed.

### Meters

- **SWR meter freezing and dipping** ([#124](https://github.com/mm5agm/Yaesu_Web_Control/issues/124)) — four stacked faults, the worst being that a fabricated zero was indistinguishable from a real reading. The needle also now says when it has run off the end of the scale.
- **The FTdx101's front-panel meters are yours again outside transmit** ([#107](https://github.com/mm5agm/Yaesu_Web_Control/pull/107)). YWC sent `MS13` twice a second to harvest Comp and SWR, so the meter pair you chose on the touchscreen was stomped continuously. It now borrows the pair when TX starts and hands your choice back ten seconds after TX ends.
- **Meter updates pushed over SignalR with less CAT and disk overhead, and RF power scaled to each radio's own rating** ([#122](https://github.com/mm5agm/Yaesu_Web_Control/pull/122), Fabio) — a 100 W radio's gauge no longer tops out at the FTdx101MP's 200 W.
- Frozen S-meter readings are no longer drawn during transmit (the FTdx101 stops updating `SM` while keyed).

**Other fixes and additions**

- **ATU Tune button and voice commands** ([#105](https://github.com/mm5agm/Yaesu_Web_Control/pull/105)) — the auto-tune was only reachable by a long press, which a screen reader cannot announce and voice cannot perform. A keyboard-reachable **Tune** button that becomes **Stop** while a cycle runs, plus tuner voice intents. Existing phrase packs keep your edits.
- **CTCSS never worked** — six separate faults in the write, the tone table, the parser and the init read; and the Clarifier read never reached the app. All fixed while removing a dead block of start-up code.
- **One screen-reader announcement per action** ([#123](https://github.com/mm5agm/Yaesu_Web_Control/issues/123), Thomas OZ1JTE) — a band change or QMB recall used to be read an unpredictable number of times.
- **Both VFO panels stay live on single-receiver radios**, and an inactive-VFO mode change no longer rewrites the active VFO ([#119](https://github.com/mm5agm/Yaesu_Web_Control/pull/119), Fabio).
- **Frequency requests the radio refuses as out of range are now reported** instead of silently ignored.
- **Upgrading no longer leaves the old JavaScript behind** ([#110](https://github.com/mm5agm/Yaesu_Web_Control/pull/110)) — the browser was keeping cached modules across installs, so fixes living in JavaScript never arrived for some users.
- **Draggable dialogs no longer jump to the top of a scrolled page.**
- **The log is a tenth of the size** — 94,000 lines a day of routine polling moved to Debug — with an opt-in **Detailed logging (for bug reports)** checkbox in Settings that takes effect at once, no restart. Diagnostics has **Start fresh test log / Download test log** for sending me just the bit that matters.
- **QMB Store / Recall / V-M buttons** (pre5; confirmed on Thomas OZ1JTE's FTdx10) and **no internet connection needed** (pre4) — carried forward from the pre-release series.
- Unit tests now run in CI; a release build fails if an asset is missing; the Apps & features entry no longer repeats the version; daily `unstable` snapshot builds from `develop` for anyone who wants to try a fix before it is released ([#115](https://github.com/mm5agm/Yaesu_Web_Control/pull/115), Fabio).

*Not in this release: the FTdx10 and FT-710 spectrum axis are unmeasured (dial-at-centre as before); FT-710 CAT scope control stays off until probed; RSPduo dual-tuner mode is still not driven.*

## 2026-08-10 - v2.4.3-pre6 (pre-release)

*A tester build that lets YWC run on macOS and Linux for the first time — including a Raspberry Pi over Docker — as a lightweight CAT-and-browser host beside the radio. Windows is completely unchanged. My thanks to Fabio Valente (CS7CDC), whose [#90](https://github.com/mm5agm/Yaesu_Web_Control/pull/90) is the whole of this.*

**YWC now runs outside Windows.** Until now YWC was a Windows-only program. This build adds two more ways to run it: an unsigned macOS app (both Apple-Silicon and Intel Macs), and a Linux container image that runs anywhere Docker does — a Raspberry Pi 3B is enough. The idea is a small always-on box sitting next to the radio, serving the same web control panel you already use and reachable from any browser in the house.

**What the Mac and Linux builds do and don't do.** They give you the full CAT side — frequency, mode, band, PTT and everything else the browser panel drives — but not the SDR spectrum display or the voice control, which stay Windows-only. The macOS app is not yet signed by Apple, so the first time you open it macOS will warn you and you'll need to right-click it and choose Open (or allow it under Privacy & Security). Remote Audio — hearing the radio and talking back through the browser — is not in this build; it is coming separately.

**Windows users see no change.** The Windows installer, the SDR, voice control and everything else are exactly as they were in pre5. There is nothing here you need to install.

*This is mainly a build-pipeline test: it is the first release to publish a macOS `.dmg` and a multi-architecture Docker image alongside the Windows installer, and I want to confirm all three land correctly before building further on top of them.*

## 2026-08-07 - v2.4.3-pre5 (pre-release)

*A small tester build adding Quick Memory Bank buttons to the main screen, aimed especially at operators working entirely from the browser. Highlights:*

**Store and recall the radio's Quick Memory Bank from the screen.** Next to the band buttons there are now three small buttons — **Store**, **Recall** and **V/M**. Store drops the current frequency and mode into the radio's Quick Memory Bank — the same scratch stack you reach by holding the front-panel QMB key. Recall steps into it and moves through the stored slots, and V/M brings you back to normal VFO tuning. It's the quick "park this frequency somewhere I can jump straight back to" memory, separate from the named channels in the Mem panel. For screen-reader users the buttons speak each action, and re-announce on every Recall press so you can hear yourself stepping through the slots. Confirmed on the FTdx101MP — if you have another Yaesu, I'd like to know whether Store and Recall behave the same on yours.

### Update post-release

- **Quick Memory Bank confirmed on the FTdx10** (Thomas OZ1JTE). Thomas has now tested the QMB buttons on his FTdx10 and reports that Store, Recall and V/M all behave exactly as they do on my FTdx101MP, so the feature is confirmed on two radios rather than one. He also found V/M sitting beside the other two buttons a help rather than clutter.

- **How Recall cycles, which isn't in Yaesu's manual.** Pressing Recall repeatedly steps through the stored slots and then drops back to VFO, with the next press starting the cycle again. That is the radio doing it, not YWC — all YWC sends is a single "step to the next slot" command per press, and it doesn't track which slot you're on. How many slots you get is a radio menu setting: **OPERATION SETTING → GENERAL → QMB CH**, which is five by default and can be set to ten. The FTdx10 manual describes the stepping and the V/M exit but never mentions the return to VFO at the end, so this is worth knowing before it surprises you.

- **Known: screen readers announce the status line twice per Recall** ([#123](https://github.com/mm5agm/Yaesu_Web_Control/issues/123)). Thomas also noticed that his screen reader reads out band, mode, frequency and power twice for each memory he steps to. That one is mine rather than the radio's, and it isn't really a QMB fault — it affects anything that changes several values at once, such as a band change or a VFO swap. It is filed, and it does not affect the QMB buttons themselves.

## 2026-08-05 - v2.4.3-pre4 (pre-release)

*YWC no longer needs an internet connection. If your shack PC is online, nothing you can see changes and you can safely ignore this one. If it is not, this is the release that makes YWC work at all.*

**The control panel could open with no meters, no icons and no value that ever changed.** Up to pre3 the page fetched three files — the meter-gauge library, the icon font, and the library that carries live updates from the radio to the browser — from public servers on the internet rather than from your own PC. Without the last of those, the page's script stopped before it started: you got the layout and the buttons, but dead gauges, a frequency that never moved, and empty boxes where the icons should be.

This went unnoticed for a long time because it is invisible on any PC that has ever been online. Browsers keep their own copy of those files for a year, so once they had arrived they kept working — including with the network unplugged. Only a PC that had **never** been online saw the failure, which is a perfectly ordinary way to run a shack computer and one I had not thought about. It was found in YWC's sister app, Icom Web Control, when an operator sent a screenshot of the page stuck on "Transferring data from cdn.jsdelivr.net…"; YWC had the same three files and the same problem.

All three now ship inside YWC and are served from your own PC. **Nothing on the page is fetched from the internet any more.**

**What still uses the internet, and what happens without it.** Exactly two things, both optional and both already well-behaved offline: the **DX cluster** spot feed, which is off until you switch it on and simply shows *Disconnected* if it cannot reach the server, and the **update check**, which stays silent rather than complaining. Everything else — the radio link, the SDR, meters, spectrum, the rigctld bridge for WSJT-X — is local and always was.

**Documentation:** the User Manual now says plainly what needs an internet connection and what does not (Section 1), and the symptom above is in Troubleshooting (Section 14.2) for anyone still on an older build.

## 2026-08-05 - v2.4.3-pre3 (pre-release)

*Follows pre2 with a spectrum-return fix, a friendlier "already running" box, and better SDR diagnostics.*

**The spectrum comes straight back when you return to the main screen.** After a trip to another page — Meter Calibration, say — coming back to the home page could leave the spectrum blank for several seconds before it filled in, and sometimes needed a hard refresh. The cause was on the server: while YWC was still holding the connection from the page you'd just left, the spectrum feed to every open page could stall for a few seconds until that old connection was cleaned up. The feed no longer waits on any one page like that, so the spectrum starts drawing again the moment the panel appears.

**A more useful "already running" box.** If you start YWC while a copy is already running, the message is no longer a dead-end **OK** — it now offers **Yes** (open the running copy in your browser), **No** (close the running copy and start fresh) and **Cancel** (do nothing). This matters most when the running copy has got stuck with no visible window: before, the only way out was Task Manager.

**Sharper diagnostics when an RTL-SDR isn't found.** For the case where a dongle works in other SDR programs but YWC's device scan comes up empty, the log now records exactly how many devices the scan returned and — decisively — the full path each SDR support DLL was actually loaded from. That makes it easy to spot when another SDR app's copy of a library, sitting on the Windows PATH, has quietly shadowed the one YWC ships. No day-to-day change; it only helps when chasing a "no device detected" report.

## 2026-08-05 - v2.4.3-pre2 (pre-release)

*Follows pre1 with a rework of the spectrum waterfall controls.*

**A dedicated waterfall Brightness control.** The three sliders under each spectrum are now **Range**, **Speed** and **Bright**. The old **Gain** slider is gone — with the trace now scaling itself automatically, that control only ever changed the waterfall's brightness anyway, so it's been replaced by a proper **Bright** slider that lifts weak signals up the waterfall's colour scale without touching the trace above it. At **Off** the waterfall now sits at a genuinely dark baseline: the colours are keyed to the automatically-tracked noise floor, so noise stays dark and only real signals show colour, then Bright brings the weak ones up as far as you want.

## 2026-08-05 - v2.4.3-pre1 (pre-release)

*A tester build with the region-aware band handling and a rework of how the meter calibration defaults are built. Highlights:*

**Band and segment display now agree with your region.** The server and the on-screen band plan used to work out band edges separately, so they could disagree about where a band starts and ends. They now read the same region-aware table (IARU Region 1/2/3), so the band name, the band buttons and the waterfall always tell the same story.

**A clear "out of band" marker.** When you tune outside every allocation in your region, the nearest band button is now marked in red instead of simply going blank — before, nothing was selected and it looked as though the display had frozen. The segment dropdown shows **out of band** in the same situation (which is different from "--", meaning no activity plan for that segment). This also fixed two long-standing segment-matching bugs where the top segment claimed everything above it and a below-the-band frequency was quietly snapped to the lowest segment.

**Better meter-calibration defaults under the hood.** The calibration figures that ship with the app are no longer hand-edited. Every operator's contributed calibration is kept, and each shipped value is the median across all contributions for that radio — so a second person sending numbers no longer overwrites the first, a single odd reading is outvoted, and a bad one can be removed cleanly. This is invisible in day-to-day use; it just means the meters a new owner of each model starts with should get more accurate over time as real numbers come in.

## 2026-08-01 - v2.4.2

*The first stable release since v2.4.1, consolidating the whole v2.4.2-pre1 … pre24 run. Highlights:*

**New radios to try — FTDX5000MP and FTDX5000D.** I've added both FTDX5000 variants as dual-receiver models. They're brand new and still being proven on real hardware with an owner's help, so I'd call them *available to test* rather than fully signed off — if you have an FTDX5000, please give it a go and let me know how you get on (#85).

**FTDX3000 now works both ways.** Frequency syncs radio-to-web and web-to-radio, band changes and direct entry work, and split — including reverse split and the "+5k" quick-split — is confirmed on real hardware. One thing still outstanding: the **power meter reads high** because it's using a placeholder calibration. If you own an FTDX3000 and can send me your real power readings from the Meter Calibration page, I'll ship an accurate power curve for it.

**Clearer spectrum display.** The spectrum now finds and flattens the noise floor automatically and pins it near the bottom of the display, with two-stage smoothing for a cleaner trace and better-defined signal peaks. The old Low/High level sliders are replaced by a single **Range** control; the SDR **Gain** slider stays as before.

**Voice control improvements.** "Transmit on" now actually keys the radio (it previously asserted receive by mistake); the British-English (en-GB) voice pack loads reliably; you can tune to any exact frequency by voice; band commands are easier to say (the lead-in word is optional, plus digit forms like "two zero metres"); right-click a mic button to see the full command list for your own phrase set; the mic button shows three clear states; and you can choose the microphone and announcement speaker, each with a Test button.

**Optional WSJT-X integration.** YWC listens for WSJT-X on its UDP port (2237) so it can show WSJT-X status — but it did so at every startup, even when you weren't using WSJT-X, which held the port and stopped other WSJT-X tools from using it. There's now an **Enable WSJT-X integration** toggle on the **Application Setup** page (on by default, so nothing changes unless you touch it). Turn it off and YWC no longer binds the port, leaving it free for another WSJT-X program. Restart YWC after changing it.

**Easier log sharing for testing.** The **Diagnostics page** (now linked in the top menu) has **Start fresh test log** and **Download test log** buttons — start a capture, do the test, and download just that test's log to drag into a discussion.

**Email your calibration to help improve the defaults.** The Meter Calibration page has an **Email calibration to developer** button that opens a pre-addressed email with your radio's calibration data filled in — a one-click way to send real per-radio numbers so future users of your model start with accurate meters.

## 2026-07-31 - v2.4.2-pre24 (pre-release)

More voice control fixes.

- **"Transmit on" now actually keys the radio.** A bug meant the voice transmit command asserted *receive* instead of keying, so "transmit on" did nothing. Now "transmit on" keys the radio via CAT and "transmit off" returns to receive, on the FTdx101MP, FTdx10 and FT-710.
- **The en-GB (British English) voice pack loads reliably** — fixed a grammar-compile error that could stop the British-English command set from building on some systems.
- **Tune to any frequency by voice** — voice tuning now accepts full-Hz precision, so you can ask for exact frequencies rather than being limited to kHz steps.
- **More natural command wording** — added spoken synonyms for asking the radio's status ("frequency", "mode", "band") and for transmit, so the commands work the way they come naturally.

If you use voice control with the en-US pack, download the refreshed **YWC-VoicePack-en-US-v2.zip** from the voice section of the User Manual to pick up the new synonyms.

## 2026-07-30 - v2.4.2-pre23 (pre-release)

Voice control improvements and a quicker Settings page.

- **Right-click a mic button** to see the full list of voice commands, generated live from your own phrase set (so it always matches what your installation actually responds to).
- **Clearer mic button** — three distinct states (armed / listening / recognised) so it's obvious what the button is doing, with a pressed-in shape change as well as colour.
- **Band commands are easier to say** — the lead-in word is now optional ("forty metres" works as well as "go to forty metres"), and each band also accepts an unambiguous digit form ("two zero metres", "eight zero metres") for microphones or accents where "twenty" and "eighty" get confused. "top band" works for 160 m.
- **Better recognition on quiet microphones** — YWC now amplifies a weak mic automatically and is a little more forgiving, so fewer correct commands get dropped.
- **Choose the microphone and announcement speaker** used by voice control, each with a Test button.
- **Inline "Save Settings" buttons** in every long section of the Settings page, so you can save without scrolling to the bottom.
- Dialog close (✕) buttons are now solid red for visibility.

## 2026-07-28 - v2.4.2-pre22 (pre-release)

Adds the **FTDX5000MP** and **FTDX5000D** as dual-receiver models (#85).

## 2026-07-22 - v2.4.2-pre21 (pre-release)

Meter calibration: an **Email calibration to developer** button, plus the developer-side tooling to fold emailed calibration data back into the shipped defaults so future users of a model start with more accurate meters.

## 2026-07-20 - v2.4.2-pre20 (pre-release)

FTDX3000 frequency-write fix, take two — now on the right code path. The 8-digit frequency fix from pre18 was applied to the wrong internal send path, so it never actually took effect. This build applies it where the frequency writes really go out, so an FTDX3000 should finally accept frequency changes (and +5k) from the browser. Still under investigation on Discussion #78; other radios are unaffected.

## 2026-07-20 - v2.4.2-pre19 (pre-release)

Diagnostic build. Adds extra logging to pin down why frequency changes from the browser aren't reaching an FTDX3000 (investigation on GitHub Discussion #78). No functional change from pre18 — of interest only to that investigation.

## 2026-07-20 - v2.4.2-pre18 (pre-release)

Two frequency fixes.

**The radio now tunes live while you hold the ▲/▼ buttons (or spin the mouse wheel).** Previously the on-screen frequency moved as you held, but the radio itself only jumped to the final value when you let go. It now sends the intermediate steps as you go, so the radio tracks your input in real time. Applies to all radios.

**FTDX3000: changing frequency from the browser now works.** The FTDX3000 uses an 8-digit frequency format where every other supported radio uses 9, and YWC was sending 9 digits to all of them — so frequency changes (and the +5k Quick Split) from the web UI were silently ignored by the FTDX3000, even though the display and the radio's own knob worked. YWC now detects each radio's frequency format automatically and matches it. Other radios are unaffected. Thanks to Giovanni (iu1teu) for the testing and logs that pinned this down.

## 2026-07-20 - v2.4.2-pre17 (pre-release)

Frequency-sync fallback for single-receiver radios.

**Live frequency now works even when the radio doesn't broadcast it.** YWC learned about frequency changes only from the radio's auto-information (`AI1;`) pushes, and never polled for frequency itself. On single-receiver radios — particularly the FTDX3000 over a shared-CAT / VSPE connection — those pushes don't reliably arrive, so the on-screen frequency could stop tracking the radio in either direction. YWC now polls the frequency about once a second on single-receiver radios (FTdx10, FT-710, FTDX3000, FT-991A) as a fallback, so the display stays in sync regardless of the radio's auto-info behaviour. It backs off briefly while you're tuning from the browser so it never fights your input. The dual-receiver FtdX101MP/D, where auto-info works reliably, is unchanged. Diagnosed from a log supplied by Giovanni (iu1teu) on his FTDX3000 — thank you.

## 2026-07-20 - v2.4.2-pre16 (pre-release)

Small fix on top of pre15.

**SUB VC Tune control hidden on hardware that can't use it.** On FtdX101MP hardware revisions that don't support VC Tune over CAT (e.g. ID0682), the MAIN VC Tune control was correctly hidden but the SUB one was not — it appeared on VFO B even though it could never work. Both are now hidden together on those revisions. This only affects the specific blocked hardware revision; other FtdX101MP radios are unchanged.

## 2026-07-20 - v2.4.2-pre15 (pre-release)

Split-related work, mostly for the single-receiver radios.

**The +5k (Quick Split) button works now.** It was formatting the VFO B frequency with too many digits, so the radio rejected the command and nothing happened — on every model, it had just never been noticed. It now correctly sets VFO B to VFO A + 5 kHz and enables split, and gives a brief flash when pressed so you can see the press register. Thanks to Giovanni (iu1teu) for reporting it on his FTDX3000; I confirmed it was broken on my own FtdX101MP too.

**New: independent RX / TX VFO selectors (single-receiver radios).** On the FTdx10, FT-710 and FTDX3000, split was previously locked to "VFO A receives, VFO B transmits." There are now separate **RX** and **TX** VFO selectors, so you can choose either VFO for receive and either for transmit — reverse split (B receives, A transmits) and both-on-one-VFO included. Split is simply on whenever RX and TX are different VFOs. This is single-receiver only; the dual-receiver FtdX101 is unchanged. Built on Giovanni's (iu1teu) suggestion and his confirmed FTDX3000 command details — I can't exercise split on my own '101, so I'd particularly welcome his (and other single-receiver owners') confirmation that it behaves correctly.

## 2026-07-18 - v2.4.2-pre14 (pre-release)

Two radio-specific fixes.

**FTdx101: the active VFO is shown again.** On the dual-receiver FTdx101, the panel that the main tuning knob currently controls (MAIN or SUB) now has a subtle highlight, and it follows along live when you select MAIN/SUB on the radio. You can also click a VFO panel's header to make that band active from the browser. This indicator had been lost in an earlier VFO-panel rework — thanks to Pierre VK6IS for spotting it. Tested on my own FTdx101MP.

**FTDX3000: the Split button works now.** The Split button was sending a command the FTDX3000 doesn't have, so it silently did nothing on that radio. It's now driven through the correct command (the one that selects which VFO transmits). Thanks to Giovanni (iu1teu) for confirming the fault on his FTDX3000 — this fix is on his radio's word rather than mine, so I'd welcome his confirmation that it now behaves.

## 2026-07-17 - v2.4.2-pre13 (pre-release)

Point fix on top of pre12. The keyboard TX-toggle shortcut added in pre11 introduced a regression where the **Settings page would silently fail to save** whenever the TX toggle key was left blank (which it is by default, and always on a fresh install) — the same class of problem as the earlier Settings-save bug: an empty optional field was being treated as required and the browser quietly blocked the whole form before it could be submitted. That's fixed, and the Save button now only shows "Saving…" when the form is genuinely being submitted (and jumps to the offending field if something really is invalid). Thanks to Fabio Valente (CS7CDC) for catching and fixing his own earlier change. If you were on pre11 or pre12, this is the one to move to.

## 2026-07-17 - v2.4.2-pre12 (pre-release)

Two contributions from Fabio Valente (CS7CDC), both focused on the single-receiver radios (FTdx10 / FT-710 / FTDX3000).

**Roofing filter fixes.** The FTdx10's roofing filter is now selectable from the VFO panels — it was previously assumed to be automatic and offered no control. On the FTDX3000, the roofing read-back is corrected: the radio reports its filter in a different code space than the one used to set it, which had mislabelled 600 Hz / 300 Hz and desynced the dropdown while in AUTO. Both were verified against the CAT manuals and Hamlib's roofing-filter tables.

**Single-receiver VFO handling.** A set of fixes for how YWC tracks which VFO is active on single-receiver radios: settings changed on VFO B no longer carry over to VFO A when you switch, memory recall now tunes the *active* VFO rather than always VFO A, and the display re-reads the radio after a front-panel A/B press so it stays in step. Also fixed — a browser tab or device that connects *after* startup (a second tab, a phone, a remote session) now receives the full current state on connect, instead of showing defaults for things like Split and the active-VFO indicator.

I've tested these on my own FTdx101 (dual-receiver) to confirm nothing regressed there, and Fabio has tested on his FTdx10 — but the single-receiver behaviour would really benefit from confirmation on an FTdx10, FT-710 or FTDX3000. If you run one of those, this is a good release to try and report back on.

## 2026-07-16 - v2.4.2-pre11 (pre-release)

Two things in this build.

**A transmit safety net for the WSJT-X / rigctld bridge (follow-up to pre10's PTT fix).** After pre10 got the radio keying correctly again, wa6auf found that using WSJT-X's Tune could leave the radio stuck transmitting — WSJT-X keyed it, but its "stop" never reached YWC, so the carrier stayed on until he dropped it by hand with YWC's own Transmit button. Whatever the reason a release goes missing, YWC shouldn't ever let itself be left transmitting, so I've added a safety net: if the radio is keyed through the rigctld bridge and no release arrives, YWC now forces it back to receive automatically — both if the connection drops while keyed, and after a timeout. I haven't been able to reproduce wa6auf's exact setup, so I'm treating this as a safeguard rather than a confirmed fix pending his retest.

**A keyboard transmit shortcut and split-mode fixes (contributed by Fabio Valente).** Fabio added an optional keyboard shortcut to toggle transmit — off by default; set a key under Settings → Accessibility — fixed the inactive-VFO greying in split mode so the TX button and split badge stay full-colour and clickable, and hardened the transmit-state detection so the on-screen TX indicator clears the instant you unkey. Thank you Fabio. The greying fix applies to the single-receiver radios (FTdx10 / FT-710 / FTDX3000); it's been tested on Fabio's FT-DX-10 and the transmit changes on my FTdx101.

## 2026-07-16 - v2.4.2-pre10 (pre-release)

Follow-up to pre9's diagnostic logging on the WSJT-X PTT issue wa6auf reported. The new log line pointed at something concrete: WSJT-X sent `set_ptt 3`, not `1` — Hamlib's PTT code for "on, via the data port," which it uses when its PTT method is running in Data/Pkt mode. YWC's rigctld handler only recognised an exact `1` as "key the radio," so that `3` was silently treated as "off" instead, which lines up with "nothing happens" when Test PTT is pressed. This release treats any non-zero PTT value as "on." I haven't been able to reproduce wa6auf's exact setup myself, so I'm treating this as a likely cause rather than a confirmed fix pending his retest.

## 2026-07-15 - v2.4.2-pre9 (pre-release)

Diagnostic follow-up to pre8. wa6auf reported that WSJT-X's "Test PTT" button does nothing against his FTDX101D over rigctld, even though Test CAT works and his WSJT-X radio settings are all correct. The log he sent didn't have enough detail to tell whether WSJT-X ever actually sends a PTT command to YWC, or whether YWC receives it and fails to act — the `set_ptt` rigctld command wasn't logged at all, unlike `set_freq` and `set_func`. This release adds that missing log line so the next capture will show definitively which side the problem is on. No behaviour change.

## 2026-07-15 - v2.4.2-pre8 (pre-release)

Eighth pre-release in the 2.4.2 line, adding a feature request and carrying forward a follow-up fix from pre7.

iu1teu asked ([discussion #76](https://github.com/mm5agm/Yaesu_Web_Control/discussions/76)) for the antenna tuner to be controllable over rigctld, the same way WSJT-X and other Hamlib clients already drive frequency and mode through YWC. Added `get_func`/`set_func TUNER` (short forms `u`/`U`), wired to the same `AC` CAT command the on-screen ATU button already uses, so a rigctld client can query and toggle the tuner and see it reflected in the web UI's ATU indicator, and vice versa. Since Hamlib's `get_func` model is boolean but the radio also reports a "tuning in progress" third state, `get_func TUNER` reports "on" throughout an active tune cycle rather than inventing a three-state response — iu1teu's own suggested approach. Hardware-tested against my own FTdx101MP: driving the tuner on and off over rigctld correctly moved both the radio's physical TUNE LED and YWC's own ATU indicator.

Also, I've narrowed the Settings-save radio reconnect further. Pre7 made the reconnect run in the background instead of blocking the Save button, but it still fired on every single save regardless of which field changed — so ticking an unrelated toggle like an Accessibility or Voice Control option would still visibly reconnect the radio and reload the home page. The reconnect now only fires when something that actually affects the CAT link changes: Radio Model, Serial Port, or Baud Rate. Everything else saves and returns straight away.

## 2026-07-15 - v2.4.2-pre7 (pre-release)

Seventh pre-release in the 2.4.2 line. After pre6, wa6auf reported that the very first Settings save after upgrading "just hung" (it self-resolved on a restart, and every save since worked fine). Looking at the Settings save handler, I found it was waiting on the full radio reconnect sequence — CAT command burst, up to a 5-second wait for a response, state restore, a settle delay — before the page would respond at all, so the Save button could legitimately sit there doing nothing visible for several seconds even when nothing was wrong. I've made that reconnect run in the background instead, so Save returns immediately and the existing initializing overlay on the main page shows progress the same way it does on startup. I haven't been able to reproduce wa6auf's exact one-off hang myself, so I can't say for certain this was the whole story — I've asked him for his log from that session to check for a related thread-pool contention issue I found already-instrumented in the code from an earlier fix. Either way, Settings save should no longer be able to visibly stall like this.

## 2026-07-14 - v2.4.2-pre6 (pre-release)

Sixth pre-release in the 2.4.2 line, addressing two more issues wa6auf isolated while retesting pre5 on his FTdx101D. First, unchecking every optional roofing filter checkbox on the Settings page and saving would silently bring them back checked — the checkboxes post nothing at all to the server when none are ticked, and ASP.NET Core's model binder was leaving that field completely untouched in that case rather than clearing it, so the previously-saved filters just stuck around. Added a small hidden field that guarantees the form always submits something for that setting, so an all-unchecked save is now handled correctly. Second, the intermittent "stuck at Initializing" he saw specifically when starting YWC with the radio already powered on turned out not to be a connection problem at all — his own screenshots showed live meter readings changing while the "Initializing" overlay sat frozen on screen, which only makes sense if the radio link was actually fine and just the on-screen status got stuck. Traced it to the page accidentally starting two copies of the same status-check loop, which could race each other right at the moment startup finished and leave the overlay believing it was still waiting. Removed the duplicate. Neither fix has been hardware-confirmed yet — wa6auf, if you get a chance to put pre6 through the same paces (both the filter checkboxes and a few restarts with the radio already on), that would be very helpful.

## 2026-07-14 - v2.4.2-pre5 (pre-release)

Fifth pre-release in the 2.4.2 line. Looking into wa6auf's report that a Settings-page save "seemed to crash the server" (after pre4 had already fixed his original #73 startup hang), I found no crash at all in his log — instead, YWC's own designed 30-second idle-shutdown had fired: when every browser tab's live connection drops, the backend waits 30 seconds for one to reconnect and then quits the whole process if none does, which looks exactly like a crash if you're not expecting it. Digging into why a reconnect wouldn't land in time, I found a real gap: the browser-side connection was built without SignalR's automatic-reconnect option, so any transient drop — a network blip, a brief server stall — had no way to recover short of manually reloading the page. I can't reproduce wa6auf's exact trigger myself (repeating his steps on my own FTdx101MP didn't cause a drop), so I can't say for certain this is what he hit, but the missing reconnect logic was a genuine gap regardless, and I've confirmed a forced disconnect now recovers on its own without a reload. wa6auf, if you get a chance to retest and see whether this holds up under whatever you were doing before, that's the most useful next step.

## 2026-07-13 - v2.4.2-pre4 (pre-release)

Fourth pre-release in the 2.4.2 line. wa6auf retested pre3 and #73 was still happening — the CAT-buffer lock in pre3 was a real fix for a real bug, but it wasn't the one causing his startup hang. Going back through his new log line by line: during startup, dozens of CAT responses and meter polls generate a burst of log lines, and YWC's file logger was writing every one of them synchronously (and, on top of that, taking a cross-process file lock per line). Under enough concurrent load that can block enough thread-pool threads at once that the whole app slows to roughly one operation per second — including the startup command burst, which then never finishes within the time wa6auf was willing to wait. It's a threshold effect: whether it hits depends on antivirus scanning, core count and disk speed, which is my best guess as to why this shows up for him and not (yet) for anyone else. Fixed: logging now goes through an async sink instead of blocking the calling thread, the noisiest per-poll log lines are dropped to Debug level, and the thread pool's minimum thread count is raised so a startup burst has headroom. I've also added thread-pool diagnostic log lines during startup so the next log will show directly whether this was actually the problem. As with pre2 and pre3, I can't reproduce this myself and haven't been able to confirm it against real hardware — wa6auf, if you get a chance to retest, that's the most useful thing that could happen next.

## 2026-07-13 - v2.4.2-pre3 (pre-release)

Third pre-release in the 2.4.2 line. My pre2 fix for #74 (draining pending serial bytes instead of discarding them) introduced a new bug: it made two different threads write to the same CAT message buffer at once, and that buffer wasn't thread-safe. The corruption this caused explains why pre2 testers were still seeing #74's frozen frequency display, and also explains wa6auf's #73 report of the startup overlay taking well over a minute to clear (a slow-motion CAT session, with every response and even unrelated file reads dragging to seconds each) even after the pre2 overlay-retry fix landed. Fixed: the buffer's reads and writes are now protected by a lock, so the two writer threads can no longer step on each other. Not yet confirmed against real hardware — if you're iu1teu or wa6auf, this is the one to retest.

## 2026-07-13 - v2.4.2-pre2 (pre-release)

Second pre-release in the 2.4.2 line, fixing two more reporter-found bugs. Not a general recommendation to upgrade — if v2.4.1 is working fine for you, there's no need to touch this; if you're hitting either symptom below, please do try it.

### "Initialising…" spinner never clears even though the app is live ([#73](https://github.com/mm5agm/Yaesu_Web_Control/issues/73))

Reported by wa6auf (FTdx101D) — the app would connect, the SignalR feed would be live (meters updating, frequency tracking the radio), but the startup overlay just never went away. Cause: the front-end poll that's responsible for hiding the overlay gave up permanently after a single failed HTTP request instead of retrying, so a one-off network hiccup during startup could strand the overlay forever with a fully working app underneath it. Fixed: the poll now retries on failure the same way it already did on a thrown error.

### FTDX3000 frequency display freezes over a VSPE virtual COM port ([#74](https://github.com/mm5agm/Yaesu_Web_Control/issues/74))

Reported by iu1teu, who runs YWC through VSPE (Virtual Serial Ports Emulator) to share one physical COM port with other CAT applications. Meters kept updating live, but the frequency display would freeze — a strong clue, since frequency is the one value YWC only ever learns about via the radio's unsolicited auto-info push, not by polling. Cause: before sending each queued CAT command, YWC discarded any bytes already sitting in the serial receive buffer to clear stale data — but on a slower virtual port, a genuine unsolicited frequency push could land in that buffer in the split second before the next command was sent, and got silently thrown away with it. Real hardware is fast enough that this race rarely loses; a virtual port emulator is not. Fixed: pending bytes are now drained through the normal message pipeline instead of being discarded, so an auto-info push arriving at the wrong moment is processed instead of dropped. See also [§15.6](USER_MANUAL.md#156-can-i-use-vspe-omnirig-com0com-or-a-similar-virtual-com-port-sharer) for background on virtual COM port sharers and YWC.

## 2026-07-11 - v2.4.2-pre1 (pre-release)

First pre-release in the 2.4.2 line. Fixed a startup redirect loop that made the FTDX3000 completely unusable: YWC sent a command during startup that other radios in the range respond to, but the FTDX3000 doesn't, and YWC was treating the missing response as fatal instead of just moving on. Reported and confirmed by iu1teu on [#65](https://github.com/mm5agm/Yaesu_Web_Control/issues/65).

## 2026-07-10 - v2.4.1

Bug-fix release, out of the normal cadence, because the bug it fixes turned out to block basic connectivity for real users on day one of v2.4.0.

### Settings page silently failing to save ([#65](https://github.com/mm5agm/Yaesu_Web_Control/issues/65))

Reported by yozhin (FTdx10) and independently by Steve K3FZT (FTdx101MP, via the Groups.io list) within hours of the v2.4.0 release. The **SDRplay install path** field in Settings → SDR Spectrum Display was a non-nullable string, which under this project's `<Nullable>enable</Nullable>` triggers an implicit "required" validation rule — invisible in the UI, but enough for the browser's client-side validation to silently block the *entire* Settings form from submitting whenever that field was blank (the default for almost everyone). No error appeared anywhere; clicking Save just did nothing.

For Steve this wasn't just an annoyance — it meant he couldn't change the serial port away from the shipped default (`COM3`) to match his own PC, so YWC couldn't reach his FTdx101MP at all even though nothing else was using the port. Fixed: the field is now nullable, matching the pattern already used by the other optional Settings fields, and a second latent bug (the field's value was never actually copied into the saved settings object, even before this) is fixed alongside it.

### English (US) voice control language pack

Added a US-English variant of the built-in Voice Control phrase pack (same commands, "meters" instead of "metres", the one UK-only trigger phrase dropped) — install it via **Settings → Voice Control → Preview import** using the pack shipped at `/voice-packs/YWC-VoicePack-en-US-v2.zip`. See [USER_MANUAL.md §17.7](USER_MANUAL.md#177-more-languages) for how to author and share further language packs.

## 2026-07-10 - v2.4.0

Headline release: **Voice Control v1** — hands-free operation via on-PC speech recognition, previewed across four pre-releases and now fully landed with independent per-VFO mic buttons and a full Voice Language Pack Manager. Alongside it: the dual-VFO S-meter gauge is back, frequency ▲/▼ buttons now repeat while held, spectrum panels gained a draggable splitter, and a batch of CAT-command fixes reported by Alessandro IK2XRW, Thomas OZ1JTE, Bill W1WRH, solson888, and Jacek SP3L.

### Headline feature — Voice Control v1

Hands-free voice control of common operating actions, previewed across v2.4.0-pre1 through pre4 and now landing as a full feature. Recognition runs entirely on-PC via Windows' built-in speech engine (SAPI 5) — no audio ever leaves the machine. See [USER_MANUAL.md §17](USER_MANUAL.md#17-voice-control) for the complete reference.

- **Independent mic button per VFO**, on the Index page next to each VFO's band/mode controls (replacing an earlier single navbar button) — press and hold VFO A's button to control VFO A, VFO B's to control VFO B. Only one VFO listens at a time; single-receiver radios (FTdx10, FT-710, FTDX3000) show just VFO A's button.
- **Full command set**: set frequency, change band, step up/down with a configurable step size, band up/down, set mode, swap VFOs, set attenuator/preamp/AGC/AF gain, nudge IF filter width, transmit on/off, split on/off, spoken status read-back ("what frequency", "what mode", "what band"), help, and a macro group (noise reduction, noise blanker, copy A↔B, fine step, roofing filter).
- **Spoken confirmation after every command** ("Move to fourteen point zero seven four megahertz, successful") — the safety net against misrecognition, since a misheard command is easy to catch by ear before it does anything unwanted.
- **Low-confidence matches are rejected** rather than fuzzy-fitted to the nearest rule, so background noise or an ambient TV can't accidentally trigger a command.
- **Voice Language Pack Manager** (Settings → Voice Control): a full phrase editor with hot-reload (no restart needed to change wording), a macro editor for custom CAT command sequences, per-row "Try it" mic testing, a **Test this pack** dry-run modal for checking phrases without touching the radio, version history (last 5 saves/imports, one-click undo), and export/import of shareable `.zip` language packs with per-collision merge resolution.
- **Diagnostics panel** (Settings → Voice Control) shows engine state, last phrase heard, last intent matched, active language, installed pack version, and last recognition confidence — plus a filtered Voice Control Log on the Diagnostics page for troubleshooting without digging through the raw log file.
- **Multi-language architecture**, though only English (UK) ships as the built-in default today — the Active language dropdown, pack import, and hand-authored `Commands.<culture>.json` files are all already wired up for anyone who wants to contribute another language.

### Dual-VFO S-meter gauge restored

v2.3.9 dropped the top-row S-meter to a single gauge (VFO A/MAIN only), on the belief that the SUB receiver's `SM1;` reading was junk on the FTdx101 family. That belief was never re-verified and turned out to be wrong. The second gauge is back: on dual-receiver radios (FTdx101MP/D) the top meter row now shows **two S-meter gauges and two 30-second history strips**, one per VFO, confirmed against a live FTdx101MP. Single-receiver radios (FTdx10, FT-710, FTDX3000, FT-991A) are unaffected — they only ever had one gauge.

Also fixed while working on this: the S-meter history strip(s) would **slowly grow wider the longer YWC stayed open**. The strip's canvas was styled at 100% of a container that only set a `min-width`, so the container's actual width ended up depending on the canvas's own backing-store size — every resize made the canvas a little bigger, which made the container a little bigger, which triggered another resize. The container now has a fixed width, so the strip holds steady.

### Frequency ▲/▼ buttons now repeat while held

The optional on-screen frequency ▲/▼ buttons (Settings → Accessibility → "Show frequency arrow buttons") used to step the selected digit once per click, which made reaching a distant frequency a lot of clicking. Press-and-hold now repeats that same step every 500 ms until released — mouse, touch, and keyboard (Enter/Space) all supported.

### Spectrum display — draggable splitter

Each SDR spectrum panel has a **draggable splitter between spectrum trace and waterfall.** Hover the boundary; the cursor becomes a vertical-resize arrow. Drag up to give the spectrum more vertical room (useful for low-signal work), drag down to give the waterfall more history. The ratio is persisted per-VFO in browser localStorage and operates independently on each panel in a dual-SDR setup. Default is unchanged (45 % spectrum / 55 % waterfall), so users who don't touch it see no difference.

### Fullscreen shortcut no longer hijacks browser find (Ctrl+F)

YWC's fullscreen toggle is **F** (bare letter, no modifiers) per [§13 Keyboard Shortcuts](USER_MANUAL.md#13-keyboard-shortcuts). The handler had a missing-modifier-check bug that also fired on **Ctrl+F**, which meant the browser's find-in-page box never appeared on any YWC page — Ctrl+F just put the app fullscreen. Fixed: the handler now only triggers on bare F, so Ctrl+F (Windows/Linux) and ⌘+F (Mac) pass through to the browser as the user expects.

### Fldigi launch button ([#52](https://github.com/mm5agm/Yaesu_Web_Control/issues/52))

YWC now has a fifth external-app slot for **Fldigi**, requested by Bill W1WRH. Same pattern as the existing WSJT-X / JTAlert / Log4OM / GridTracker buttons: configure the path in **Application Setup**, tick **Show**, save, and the launch button appears on the main page after GridTracker. Defaults to hidden so existing users see no change until they opt in. Process detection uses the `fldigi.exe` task-manager name.

### PROC button + level slider now actually drive the radio ([#51](https://github.com/mm5agm/Yaesu_Web_Control/issues/51))

Reported by solson888 on the FTdx10, confirmed on the FTdx101MP too — the universal bug was that YWC was sending `PR0;`/`PR1;` for the speech-processor on/off button, but per the Yaesu CAT manual that's a **read** command, not a set. The radio dutifully read back its state and changed nothing. YWC now sends the correct `PR00;`/`PR01;` set commands. (Bench testing also confirmed the manual's P2 values are wrong — the documented `1=OFF / 2=ON` is actually `0=OFF / 1=ON`. The CAT manual will be reporting itself shortly.) The PROC level slider now reads the value back from the radio after each write so the on-screen number is always what the radio really has, not just what YWC sent.

### Audio Filter popout (replaces broken IF Low Cut)

The "IF Low Cut" dropdown on each VFO panel was sending the `SL` CAT command — which is not documented for any current Yaesu HF transceiver (FTdx101MP/D, FTdx10, FT-710, FTDX3000, FT-991A). The radio silently ignored it, so the control was a phantom: changing the dropdown looked like it was doing something but nothing actually reached the radio. Confirmed by Jacek SP3L on FTdx10 (#48) and my own FTdx101MP.

The fix replaces the dropdown with a new **Audio Filter** button on each VFO panel that opens a dedicated popout dialog exposing the full per-mode passband shaping the radio actually has:

- **LCUT FREQ** — low-cut cutoff frequency, OFF or 100–1000 Hz in 50 Hz steps
- **LCUT SLOPE** — 6 dB/oct or 18 dB/oct
- **HCUT FREQ** — high-cut cutoff frequency, OFF or 700–4000 Hz in 50 Hz steps
- **HCUT SLOPE** — 6 dB/oct or 18 dB/oct

The radio stores these values **per mode class** (one set per SSB / AM / FM / PSK-DATA / RTTY / CW), so changing mode automatically restores that mode's stored settings. The dialog reads the current mode's values when opened and writes back via the Yaesu `EX` (menu) command; on the FTdx101 family the values are shared between MAIN and SUB when both receivers are in the same mode (the dialog shows a discreet "VFO B is also in SSB" note when that's the case). On older radios where some entries aren't exposed via CAT — e.g. FT-991A in FM has no LCUT/HCUT settings, FTDX3000 in RTTY has no LCUT SLOPE — the corresponding control is greyed out.

One **Audio Filter** button per VFO panel; both dialogs can be open simultaneously on dual-receiver radios. Each dialog is independently draggable and remembers its position. Per-radio EX address tables for all five supported models are bundled in `wwwroot/data/audio-filter-ex-map.json`.

### SDRplay API auto-detect + install-path Settings field ([#53](https://github.com/mm5agm/Yaesu_Web_Control/issues/53))

IK2XRW Alessandro discovered that on his system YWC couldn't find `sdrplay_api.dll` even though the SDRplay API was installed, because Windows P/Invoke search doesn't reach the SDRplay install folder unless its `x64` directory was added to `PATH` (which it wasn't on his machine). YWC now actively searches for the DLL rather than relying on `PATH`:

1. A new user-configurable **SDRplay install path** field in **Settings → SDR Spectrum Display** (advanced, blank = auto-detect)
2. YWC's app directory next to `Yaesu_Web_Control.exe`
3. `C:\Program Files\SDRplay\API\x64\sdrplay_api.dll`
4. `C:\Program Files (x86)\SDRplay\API\x64\sdrplay_api.dll`
5. Fall back to default Windows DLL search (which honours `PATH`)

The Settings page also shows what the auto-detect resolved to (`Auto-detected: <path>` in green) or a warning if nothing was found, and includes a **Browse…** button that opens a native Windows folder picker on the YWC host's desktop. The picker refuses (with a clear error) when called from a remote browser, since the dialog only appears on the host machine.

For most users with a standard SDRplay install the change is invisible: the SDR just works without needing to touch `PATH`. For users like Alessandro who had to copy the DLL into YWC's folder as a workaround, the copy is no longer needed.

### ZIN button for CW ([#55](https://github.com/mm5agm/Yaesu_Web_Control/issues/55))

Requested by IK2XRW Alessandro. Triggers the radio's CW Auto-Zero-In function (`ZI` CAT command) — the radio nudges the VFO so the received CW signal sits exactly at the operator's preferred CW pitch.

After Alessandro's feedback that S&P-mode operating doesn't fit well with popout-only controls, ZIN appears in **two places**:

- **One ZIN button in each VFO panel's header** — always visible, no popup needed. Each button targets its own VFO explicitly: VFO A's button fires `ZI0;` (MAIN); VFO B's fires `ZI1;` (SUB on the FTdx101 family; silently maps to MAIN on single-receiver radios).
- **Plus the existing ZIN button on the Speed WPM row of the CW Keyer popout** — kept because some operators prefer keeping their CW controls clustered. This one follows whichever VFO is currently active per VS.

### Spectrum click — crosshair follows the clicked frequency

When you click the spectrum to QSY, the spectrum recentres on the new VFO frequency. The live crosshair (the vertical line that tracks your mouse position) used to stay at its pixel position — which meant the *frequency* under the cursor briefly shifted by hundreds of Hz after the click, until you next moved the mouse. The crosshair now jumps to the canvas centre at click time, where the clicked frequency now sits, so the readout label stays on the frequency you just picked. The next real mouse movement resumes normal tracking.

### Spectrum display — Low/High/Gain sliders for noise-floor tuning ([#53](https://github.com/mm5agm/Yaesu_Web_Control/issues/53))

Three continuous sliders on each spectrum panel replace the static four-option dB-range preset dropdown:

- **Low** (−160 to −60 dBFS) — noise floor (bottom of the scale). Drag up to push the static noise shelf out of view; drag down to reveal signals buried near the floor.
- **High** (−100 to 0 dBFS) — ceiling (top of the scale). Leave at 0 for a full-range view or tighten to compress empty headroom.
- **Gain** (0 to +30 dB, shown as **+N dB**) — pre-display digital gain applied to the FFT data before the floor/ceiling window. Lifts the whole trace proportionally. Labelled **Gain** rather than "Zoom" to avoid confusion with the existing frequency-span buttons.

The Low and High sliders enforce **low < high**: dragging one past the other nudges the other slider rather than rejecting the input. Changes take effect on the next SDR frame — no restart, no page reload. Settings persist server-side in `appsettings.user.json` per VFO, so a browser reload or a second browser inherits the same calibrated view.

### VC Tune preselector hidden for hardware revisions that don't support VT CAT ([#59](https://github.com/mm5agm/Yaesu_Web_Control/issues/59))

The FTdx101MP's VC Tune preselector is physically present on many units and works from the front panel. However, some hardware revisions — confirmed on units returning `ID0682` — do not expose VC Tune over CAT. Sending `VT VCT` commands to these units returns `?;?;` (CAT error) even on fully up-to-date firmware (MAIN V01-28 / DISPLAY V01-51 / DSP V01-20).

YWC now reads the radio's `ID;` response on startup and compares it against a list of known-unsupported hardware IDs. When the radio is on the list the VC Tune controls are hidden entirely. The physical preselector is unaffected and continues to work normally from the front panel.

### DX Spots list — click now sets mode as well as frequency ([#57](https://github.com/mm5agm/Yaesu_Web_Control/issues/57))

Requested by IK2XRW Alessandro. Clicking a row in the DX Spots popup now follows the QSY with a band-plan-aware mode change, matching what spectrum-panel clicks have always done. Click an FT8 spot from USB and the radio flips to DATA-U; click a CW spot from FT8 and it flips to CW-U; and so on. The mode is derived from the band-plan (not from the spot's free-text comment) so it's consistent and reliable.

### Esc key now closes the Memory panel ([#61](https://github.com/mm5agm/Yaesu_Web_Control/issues/61))

Reported by Thomas OZ1JTE. The Frequency Entry keyboard has always closed on **Esc**; the Memory panel did not, because it opens as a non-modal dialog (so the rest of the app stays usable while it's open) and non-modal `<dialog>` elements don't get the browser's built-in Esc-to-close behaviour the way modal ones do. Esc now closes the Memory panel too, including when it's open at the same time as the Frequency Entry keyboard.

---

## 2026-06-22 - v2.3.9

The release that finally closes out Jacek SP3L's R1–R12 single-receiver UI spec on [#34](https://github.com/mm5agm/Yaesu_Web_Control/issues/34) (a saga that ran from pre1 to pre8 across eight pre-release iterations — thank you Jacek), plus a major frequency-keyboard accessibility round driven by Yuri W4YSW, plus the radio-state init cluster (#38–#47) that was making YWC start up out of sync with the radio on a bunch of controls.

### Single-receiver radio UI — R1–R12 fully landed

The v2.3.8 release implemented Jacek SP3L's R1–R12 spec for the FTdx10 / FT-710 / FTDX3000 / FT-991A single-receiver path. Eight pre-releases of v2.3.9 closed out the rough edges that Jacek's hands-on testing surfaced:

- **VFO-B-as-active case (R7/R8).** Pressing Split with VFO-B as the receive VFO was showing panel A as white (should be grey — TX) and panel B as grey (should be white — RX), inverted from what the radio was actually doing. The fix is a simpler invariant — white = active RX VFO, grey = the other one, in both normal and split mode — applied to panel coloring, SPLIT TX badge position, and red card border.
- **Outbound P1=0 routing.** When the user clicked a receive-control on a single-receiver radio (Contour, APF, IF Width, IF Shift, AF Gain, NR, NB, NB Level, NR Level, Auto Notch, Manual Notch on/off + freq, AGC, IPO, Attenuator, RF Gain, Squelch, IF Low Cut), the command was being sent with the wrong P1 parameter on radios where P1 is hardcoded to 0. Thirteen endpoints fixed in one pass.
- **TX button position in split mode.** The TX button now sits on the TX VFO's panel even when the FT command doesn't move (FTdx10 split-mode quirk).
- **SPLIT TX badge follows the actual TX VFO.** Was previously hardcoded to VFO B's header and never shown/hidden by code.
- **S-meter relocated to the top meter row.** Yaesu radios only have one calibrated S-meter (tied to MAIN on FTdx101, the only physical receiver on single-receiver rigs), so showing it once at the top is the honest presentation. The per-VFO S-meter gauges are gone; the 30-second history strip moves with it.
- **Transient S-meter zero-flash debounced.** The radio occasionally returns a transient zero to `SM0;` during FA auto-info bursts (typically while the dial is being turned). Three-consecutive-zeros debounce on the *zero* path only — non-zero readings still propagate instantly so the needle stays snappy when there's signal.

### Frequency display accessibility — Yuri W4YSW

The VFO frequency display is now fully keyboard-driven. Tab into a display (a blue focus ring appears), then:

- **ArrowUp / ArrowDown** — step the selected digit by ±1.
- **PageUp / PageDown** — step the selected digit by ±10.
- **ArrowLeft / ArrowRight** — move the selection cursor.
- **Home / End** — jump to the leftmost (most significant, tens of MHz) or rightmost (least significant, Hz) digit.

First arrow-press with no digit selected just highlights the kHz digit — a second press steps it. This protects against an accidental ArrowUp changing the radio without you realising a digit was selected.

Optional on-screen **▲/▼ buttons** sit next to each VFO's frequency display when **Settings → Accessibility → Show frequency up/down arrow buttons** is on. Each click steps the selected digit by 1, the same as a single ArrowUp/ArrowDown. Off by default so users with mouse wheels see the uncluttered default. Useful for head-tracking input, on-screen keyboard users, and reduced-dexterity operators.

The selected digit highlights yellow. Selection persists across the meter polling cycles so you can press ArrowUp ten times in a row and the selection stays put. Click outside the display + ▲/▼ controls to deselect.

USER_MANUAL chapter 13 (Keyboard Shortcuts) has the full reference table; §16.7 covers the accessibility-focused summary.

### Radio-state init fixes (Jacek SP3L #38–#47)

A cluster of bug reports from Jacek showing YWC starting up displaying stale values for things that the radio actually had set differently — IPO/AMP showing OFF when the radio was on AMP1, Auto Notch showing OFF, Manual Notch showing OFF, NB OFF, NR OFF, etc.

- **Radio init no longer overwrites radio state on connect.** Root cause of #40–#46. YWC was reading the radio state correctly during connect, then immediately overwriting most of it from persisted-state-on-disk. Fixed: persisted state is now a fallback only for fields the radio doesn't report, not a blanket overwrite.
- **Dropdowns render with actual radio state on first paint.** Was rendering the persisted state and only updating after the first SignalR push, leading to a visible flicker.
- **NR / DNR Level (RL command) added, with FTdx10-aware UI rework (#47).** The level slider was missing; the FTdx10 has just one NR with a level whereas FTdx101 has NR1 / NR2 modes. UI now adapts per model.
- **DNR label.** Was rendered as "no." rather than "No." (the proper abbreviation of "Number").

### Other improvements

- **Settings page reorganised as collapsible sections.** Each settings category is a native HTML `<details>`/`<summary>` block — built-in keyboard accessibility, screen-reader support, and no JavaScript required. The Accessibility section is the first one, just below the network access URLs.
- **USER_MANUAL §15.7 — what the TX button does.** Common confusion for new users (raised by Luis LU1CBQ on Groups.io): the TX button sends `TX1;` to the radio to put it in transmit mode without engaging YWC's audio routing, useful for tune-up / external amplifier testing / digital-mode latency checks. The §15.7 FAQ entry explains this.

---

## 2026-06-17 - v2.3.8

A quick follow-up to v2.3.7 (two days ago) — we don't normally ship this close together, but Jacek SP3L's hands-on testing on his FTdx10 surfaced a UI behaviour problem that the Yaesu manual was too ambiguous to anticipate. Working out what single-receiver VFO panels should *do* in normal mode versus split mode needed empirical testing: which VFO is "active", which controls respond, what happens when split is engaged via the front panel versus YWC, what about the frequency field on the inactive panel? Jacek wrote a 12-point spec (R1–R12) describing the answers from his point of view, [posted on #34](https://github.com/mm5agm/Yaesu_Web_Control/issues/34), and v2.3.8 implements it. Plus a few filter-scope improvements that came out of the testing.

### Single-receiver radio UI rework (FTdx10, FT-710, FTDX3000, FT-991A)

Driven by Jacek SP3L's R1–R12 spec in [#34](https://github.com/mm5agm/Yaesu_Web_Control/issues/34).

- **Split-mode greying flipped.** In normal mode the inactive VFO is grey (as before). In split mode the **TX** VFO is grey and the **RX** VFO is white — the opposite. The TX-side controls are read-only-but-displayed; the RX side is where the operator's attention belongs. Previously the same greying applied regardless of split, which left the operator looking at a greyed-out RX VFO they actually needed to interact with.
- **TX button and SPLIT badge follow the grey panel in split mode.** Implicit from the new greying logic — both already track the TX VFO.
- **TX frequency editable on the grey panel in split.** When in split mode the grey panel IS the TX VFO; you need to be able to set the TX frequency without un-splitting first. Click a digit and scroll the mouse wheel, or use the keyboard-icon button next to MHz to type one in. Other controls (mode, IF Width, notch, etc.) stay read-only on the grey panel — they show their stored values for reference but can't be edited.
- **Antenna selector hidden on radios with a single antenna jack** — FTdx10 and FT-991A. Showing a per-VFO antenna dropdown on a radio with one ANT jack was visual noise.

### Filter scope display improvements

- **Wide CW filters now fit on the canvas.** At 3 kHz and 12 kHz CW the audio passband centres on +700 Hz and extends into negative Hz on the lower side; the axis previously ran 0–3.5 kHz and clipped the left half of the trapezium right off the canvas edge. The axis now tracks the current passband, so the full trapezium with both red slope lines is visible at every IF Width.
- **Trapezium fills more of the canvas at narrow filters.** Where a 300 Hz CW filter previously occupied ~10 % of the panel width with the rest empty, the axis now zooms to the passband at all widths — making the trapezium, contour arrowhead, manual notch marker, and APF marker proportionally bigger and easier to read.
- **Contour slider range matches the current passband.** Setting contour to 2 kHz on a 300 Hz CW filter has no audible effect — the contour position is outside the filter. The slider now restricts to the current passband's audio range (clamped to the radio's hard CAT range as an outer bound), so every position on the slider has an audible effect. When the IF Width narrows past the current contour value, the value is clamped in place and pushed to the radio automatically.

### Other fixes

- **Filter-scope axis labels at the canvas edges no longer get clipped.** The leftmost "-1k" label was rendering as just "k" on wide CW because the centred text placement put half the label off-screen — now the first and last labels are left- / right-aligned to the canvas edges.
- **TX0; safety command** sent to the radio on both connect and disconnect, so YWC never leaves the radio in transmit even if the operator closes mid-transmit. Some Yaesu firmwares preserve MOX/TX state across power cycles, so a radio powered off mid-transmit could otherwise come back up still keying.

### Bug fix
- **#35 take 2 (Jacek SP3L) — RF Power read-back on connect.** The v2.3.7 fix added `PC;` to YWC's "read these properties from the radio on startup" list, but the loop that processes that list discarded responses instead of routing them through the state dispatcher — so YWC kept showing the persisted Power value (e.g. 5 W) on startup instead of reading the radio's current value (e.g. 33 W). The same loop was silently failing for ~20 other properties too (MIC Gain, Speech Processor, AGC, IPO, Attenuator, NR, NB, NB Level, Auto Notch, RF Gain, Squelch, AF Gain, Monitor, CW Pitch/Speed/Break-in, VOX) which now all populate correctly on startup.
- **#37 (Jacek SP3L) — RF Power slider max on non-FTdx101MP radios.** The slider's max value only named the two FTdx101 variants explicitly; every other 100 W radio (FTdx10, FT-710, FTDX3000, FT-991A) fell through to a 200 W default, letting operators drag the slider to 150 W on a 100 W radio. The slider now reads its max from a single radio-model lookup, and clamps the displayed value if it ever exceeds the new max (e.g. when changing radio model in Settings during a session).

### Diagnostics page improvements

A few quality-of-life changes during the FTdx10 testing this round:

- **Start / Stop capture instead of always-on.** The Diagnostics page no longer fills its event-log buffer continuously while you're not looking — press **Start** to begin capturing, **Stop** to halt. An idle Diagnostics tab now uses zero buffer and zero render work.
- **Inline COM Ports / CAT Status panels.** The two buttons used to open new browser tabs (and the back arrow didn't return you to Diagnostics); they now expand collapsible panels inline on the Diagnostics page itself. New `/api/ports` endpoint backs the COM Ports panel.
- **Render throttling and pre-filtering.** With a filter set, the log buffer fills only with matching events, and the on-screen render runs at most 10 Hz — both make rare events (like SplitMode toggles) survive long enough to be inspected at meter-poll rates.
- **VFO / Split investigation preset.** New "Split investigation set" entry in the filter dropdown selects the minimal set of properties that actually fire during a split toggle and A↔B swap test — useful when capturing diagnostics for a split-mode bug report.

## 2026-06-15 - v2.3.7

Reporter-driven release across five contributors — Jacek SP3L, Thomas OZ1JTE, Ken KN2D, plus my own bench testing. The biggest single change is a UI overhaul for single-receiver radios (FTdx10, FT-710, FTDX3000) driven by Jacek's hands-on testing. Eight new features and improvements; six bug fixes; one calibration update; one accessibility improvement specifically for screen-reader users; the v1 of the Voice Control documentation lands as a preview.

### New features

- **Per-band antenna memory.** Each band now remembers which antenna (Ant 1 / 2 / 3) you last used on it, independently per VFO. Set Ant 1 on 20 m, Ant 2 on 6 m once, and from then on switching bands restores the right antenna automatically. The Yaesu radios don't recall this internally when frequency is changed via CAT (only via the front-panel BAND button), so YWC now does the remembering. Setting an antenna writes immediately to disk, and a startup backfill auto-populates empty fields on existing installs so you don't have to manually click through every band.

- **ATU long-press auto-tune trigger** (Jacek SP3L, #34). Press and hold the ATU button for ≥500 ms to start the radio's auto-tune cycle (CAT command `AC002;`). Button turns red "Tuning…" for the duration; tap during a running tune to stop it early. Short tap still toggles ATU on/off as before — matches the radio's own front-panel TUNE button.

- **Per-VFO ATU state sync** (Jacek SP3L, #34). On single-receiver radios the ATU on/off state is remembered per VFO by the radio firmware and re-applied when you swap A/B. YWC now re-queries the ATU state after a VFO swap so its button matches.

- **Diagnostics block now shows host CPU and Memory.** The About page's "Copy diagnostics" output (which feeds bug reports automatically) now includes the CPU model + logical core count and total physical RAM of the host PC. Useful for triaging performance-related reports — particularly relevant now that dual-SDR support means a shack PC might be running two SDR worker processes plus radio polling plus spectrum render.

### User interface — single-receiver radios

- **VFO panels reflect what's actually possible on the radio** (Jacek SP3L, #34). On FTdx10, FT-710, and FTDX3000, only one physical receiver chain exists inside the radio — VFO B is effectively a frequency/mode memory slot, not a real sub-receiver. The UI now greys out the inactive VFO panel on these radios to make this clear: its receive-side controls (AGC, NB, NR, IF Width, etc.) are still editable but only take effect once you swap that VFO to be active via the A↔B button. On dual-receiver radios (FTdx101MP/D) both panels remain fully active because each VFO genuinely is its own receiver.

- **Single spectrum panel on single-receiver radios.** The spectrum display layout used to show a single panel on single-receiver radios but kept the "Stacked / Side-by-side / VFO A / VFO B / Both" toggle visible. The toggle is now hidden when only one physical receiver exists; the single panel always tracks the active VFO.

### Accessibility

- **Spectrum tick / crosshair / segment label font sizes increased.** The MHz frequency tick labels under the spectrum (10 → 13 px), the dB-scale Y-axis labels (10 → 12 px), the band-plan segment markers like FT8/CW/SSB (11 → 13 px), and the hover-crosshair frequency readout (11 → 14 px) are all larger so they're readable without a magnifying glass.

- **Screen reader announcements made less talkative** (Thomas OZ1JTE, #20). Three changes addressing his feedback that the screen reader was reading every passed-over button on the way to the target:
  - ARIA live region changed from `polite` (queues announcements) to `assertive` (each new announcement interrupts the previous) — directly matches Thomas's request that "the speech queue should be cleared/cancelled whenever a new reading is triggered".
  - Hover-to-announce debounce 200 ms → 400 ms — Memories table sweeps now only announce the element you deliberately pause on.
  - Frequency display ARIA debounce 300 ms → 500 ms — rapid wheel scrolling announces only the settled value, not intermediates.

### Bug fixes

- **Installer no longer fails with file-lock errors when upgrading** (Ken KN2D). The NSIS installer's Install section had no provision for stopping a running YWC before copying new files — so upgrading on top of a running app produced "Error opening file for writing: ...Accessibility.dll" with Abort/Retry/Ignore, repeating for every locked DLL. Added a `taskkill` of `Yaesu_Web_Control.exe` and `Yaesu_Sdr_Worker.exe` at the start of Install with a 1.5 s settle delay.

- **RF Power no longer reset on YWC startup** (Jacek SP3L, #35). YWC was overwriting whatever Power you'd set on the radio's front panel while YWC was off, with its own last-saved value. Same anti-pattern as the MIC GAIN / Speech Processor fix from #16 in v2.2.0. The radio is now the source of truth on connect; YWC reads the current Power via the `PC;` query and the UI follows.

- **RF Power slider now follows front-panel changes** (Jacek SP3L, #36). The SignalR Power handler was updating the per-VFO `powerSliderA` element but not the unified `powerSlider` used on single-receiver radio layouts, so a front-panel power change moved the numerical label but left the slider visually frozen. Also: "100W" → "100 W" with a space, per Jacek's closing note on #36.

- **RF Power label now shows the exact radio value, not the snapped slider position.** Edge case caught while bench-testing #35: if the radio is set to an odd value like 91 W, the slider has step=5 so it snaps to position 90 — and the label was reading from the snapped slider position, showing "90 W" while the radio was at 91 W. The label now reflects the exact value the radio reports; the slider position is a visual approximation.

- **Front-panel TUNE button state now propagates to YWC.** Pre-existing parser bug: `CatMessageDispatcher` was reading byte P1 of the `AC` reply for ATU on/off state, when the Yaesu CAT manual defines P1 as "Fixed at 0" — the actual state lives in P3. Send-side was always correct (YWC's ATU button commands worked fine), but radio-initiated changes silently failed to update the UI. Fixed.

- **Direct CAT command replies now flow through state correctly.** Pre-existing bug uncovered while implementing the ATU work: `CatMultiplexerService.OnMessageReceived` consumes replies to outgoing commands BEFORE the dispatcher sees them, so any post-command state queries (like the new post-swap `AC;` refresh) silently returned a value to the controller but never updated state. The affected paths now parse the reply in the controller directly.

### Calibration

- **FTdx10 default S-meter calibration updated** with real-world measurement from Jacek SP3L (Discussion #30). The shipped default's +40 dB point moved from raw=208 to raw=213 to match what Jacek measured on his radio. PWR / SWR / Compression / ALC / TPA / IDD / VPA all agreed with the existing default, so only this one point changed.

### Documentation

- **"Project direction" section added to README.** A short evergreen statement about how YWC develops, which radios get tested, and how reporter-driven the project is. Aimed at new users and prospective sponsors.

- **VOICE_CONTROL.md preview included.** A 700+ line document covering the in-progress voice control feature (Alexa via Cloudflare Tunnel). The feature itself is not shipping in v2.3.7 — it's still gated on an open Amazon support case. The docs ship as a preview so interested users can review the setup commitment and judge whether they'll want voice control once the feature lands. The document includes a clear "not yet shipped" banner at the top.

- **Spectrum span list typo fixed** in README. The spectrum-display feature list was missing the 62.5 kHz and 125 kHz spans.

- **USER_MANUAL aligned with all of the above.** Seven sections updated to describe the new behaviour: Power section (radio-as-source-of-truth), VFO Panels (single-receiver greying), ATU button (short tap vs long press), Antenna control (per-band memory), Backup & Restore table (Antenna added to per-band list), Diagnostics (CPU/Memory mention), Screen Reader Support (assertive + debounces).

### Update post-release

- **#20 — FTdx10 IF Width dropdown 3.0 kHz entry — RESOLVED.** Thomas OZ1JTE re-tested v2.3.6 after restarting YWC and found the 3.0 kHz dropdown entry was present and all step increments tracked correctly. The original report appears to have been a stale-state issue (browser cache, in-memory state, or a UI not refreshing) that cleared with a restart. Issue #20 closed 2026-06-15. No code change in v2.3.7 was related to this; the dropdown table was unchanged.

---

## 2026-06-12 - v2.3.6

Two reporter-driven bug fixes plus a significant calibration improvement.
Recommended update for everyone running v2.3.5.

### Bug fixes

- **YWC no longer changes the radio's frequency on startup or tab
  navigation.** Reported by Jacek SP3L (#33), reproduced on my
  FTdx101MP. On every Index-page load, YWC was auto-tuning the radio
  to the last-clicked band segment for each VFO (e.g. snapping to the
  saved FT8 frequency on 20m even if you'd just manually tuned the rig
  somewhere else). The auto-tune call has been removed; the segment
  dropdown still restores its visual value, but YWC no longer pushes a
  frequency back to the radio. The rig's current frequency is the
  source of truth.

- **S-meter calibration now correctly drives the gauge needle.**
  Reported by Jacek SP3L (#29), reproduced and traced on my
  FTdx101MP. The v2.3.3 fix wired the SignalR refresh and the
  numeric-table loader, but two further bugs prevented the needle from
  moving correctly:

  1. **Label-to-number translation was missing.** S-meter calibration
     files store labels as strings ("S0", "S1", "+10", "+60"). The
     loader was falling back to identity (raw ADC value) for those,
     so the gauge needle ended up on a raw 0-255 scale instead of
     the calibrated S-unit 0-60 scale.
  2. **Static gauge tick positions didn't match the visual labels.**
     The gauge labels are drawn at *evenly-spaced* angles on the
     dial, but our needle-position mapping assumed they sat at the
     numeric `majorTicks` values. Calibrating raw→S5 put the needle
     at a position that visually corresponded to S3 — exactly Jacek's
     "2 S-units low" complaint.

  Both fixed. Calibration changes now reach the gauge needle live via
  SignalR push, and the needle points at the correct S-unit label.

### Other fixes

- **`0+60` typo** in the last S-Meter entry of all 6 shipped
  calibration default files corrected to `+60`. I noticed this
  while bench-testing #29.

- **Dev-mode no longer corrupts the shipped calibration files.**
  When running from source (`dotnet run`), the calibration Save
  endpoint was writing to `wwwroot/calibration.default.<model>.json`
  instead of the user's APPDATA file. That meant a developer doing
  routine calibration testing would silently overwrite the shipped
  defaults committed to the repo. Now both dev and release builds
  always write to the user's APPDATA file.

### Documentation

- **USER_MANUAL §10 expanded** with a proper step-by-step calibration
  procedure:
  - §10.1 S-Meter calibration walkthrough — emphasises the
    [RF/SQL] knob must be in "RF" mode (not SQL), uses the **lower**
    of the two FTdx101MP front-panel knobs (MAIN AF / RF-SQL), and
    describes the dummy-load + RF-gain-walk technique that needs no
    extra test equipment.
  - §10.2 Power meter calibration via known TX power levels.
  - §10.3 Brief notes for ALC / SWR / Compression / IDD / VPA / TPA.

  The S-Meter writeup was prompted by discovering the on-rig
  meter behaviour during calibration: the S-meter is displayed
  automatically during receive on the FTdx101MP/D, and is NOT
  selectable from the touchscreen meter chooser (which is for
  TX-time meters only).

---

## 2026-06-11 - v2.3.5

Fixes Test Connection properly. **If you have v2.3.4 installed, please
update — v2.3.4 made the button safe (no longer crashes) but it still
reported a false-negative "Radio did not respond" on every click because
the probe-validation logic was wrong.**

### Bug fixes (all in the Test Connection flow)

- **Probe-validation no longer demands a trailing semicolon.** The CAT
  multiplexer strips the `;` terminator as part of response parsing, so
  the validation check `probe.Contains(';')` always failed against the
  parsed reply (e.g. `ID0682` rather than `ID0682;`). Validation now
  requires the reply to start with `ID` and be at least 6 characters
  long — enough to be sure we got back a real radio identifier.
- **Stay on Settings after success.** Previously a successful Test
  Connection click redirected the browser to the home page after 1
  second — leftover behaviour from when this button was "Reinitialize"
  and made sense as "init then start using the radio". For a
  confirmation-only Test Connection, the redirect was jarring. Now the
  button just shows "Connection succeeded — radio ID 0682" for 3
  seconds and reverts.
- **Friendlier success message.** Was "Radio responded (ID0682)" —
  reads like internal debug language. Now reads
  "Connection succeeded — radio ID 0682".

---

## 2026-06-11 - v2.3.4

Critical hotfix on v2.3.3. **If you have v2.3.3 installed, please update.**

### Bug fix

- **Settings page "Test Connection" button no longer crashes YWC.**
  v2.3.3 wired Test Connection to run the same heavyweight startup
  initialization sequence the app uses on launch (multiplexer connect
  + ~30 CAT read queries + state restoration). That's safe at startup
  when nothing else is running yet — but on a running system it races
  with the meter poller, the SDR workers, and any in-flight
  WebUI commands, and on my bench it consistently crashed the
  YWC process on the first or second click.

  Replacement: Test Connection now sends just the `ID;` probe through
  the existing CAT client (which the multiplexer queues correctly
  alongside the running meter polls). The deep init only runs if the
  multiplexer is genuinely disconnected — i.e. the original
  "configure Settings, then verify connection" use case.

Other improvements:
- Probe timeout raised from 1 s to 2 s so a Test Connection click
  during a busy multiplexer queue has time to surface the response.
- Error wording slightly tightened (the message used to talk about
  "COM port opened but the radio did not respond" — which assumed
  re-init had run; with the new logic it just talks about CAT).

---

## 2026-06-11 - v2.3.2

Small hotfix on top of v2.3.1 — suppresses a startling Windows dialog
that could pop up on the Settings page for users who have certain other
SDR software installed.

### Bug fix

- **Windows "Entry Point Not Found" dialog suppressed.** The Settings
  page's auto-scan (new in v2.3.0) enumerates SoapySDR plugins
  (HackRF, RTL-SDR, Airspy etc.). If the user has a `hackrf.dll` or
  similar in `C:\Windows\System32` from another SDR application (SDR#,
  HRD, SDR Console, etc.), Windows may load that DLL ahead of YWC's
  bundled one — and if it has different libusb dependencies, the OS
  pops up a modal "Entry Point Not Found" error dialog. YWC was already
  handling the underlying plugin-load failure gracefully (the unloadable
  plugin just doesn't appear in the device list), but the dialog itself
  is startling. Now suppressed via `SetErrorMode` at process startup;
  the plugin load still fails silently for users with the conflict, but
  no dialog interrupts the session.

There are no other changes in v2.3.2 — see v2.3.0 / v2.3.1 below for
the actual feature set of this release line.

---

## 2026-06-11 - v2.3.1

Hotfix on v2.3.0. **No user-facing changes — v2.3.0 itself shipped with a
broken installer build** and v2.3.1 is the same code with the build
pipeline fixed. If you've never installed v2.3.0 (no installer was
produced), just install v2.3.1 and read the v2.3.0 release notes below
for what's new.

### Build pipeline fix

- **Worker exe was missing from the published installer.** The new
  `Yaesu_Sdr_Worker.exe` (for the dual-SDR architecture) is built by a
  separate `.csproj` and copied into YWC's output via `<None Include>` items
  in the main `.csproj`. The path patterns assumed no `RuntimeIdentifier`
  was set — true for `dotnet build` / `dotnet run` but false for the CI's
  `dotnet publish -r win-x64`, where outputs go into a `win-x64`
  subfolder. CI publish failed with `MSB3030: Could not copy the file
  Yaesu_Sdr_Worker.exe because it was not found`.

  Fixed with a second `<ItemGroup Condition="'$(RuntimeIdentifier)' != ''"...>`
  block that uses the RID-suffixed path during publish. Both paths now
  resolve correctly: local dev `dotnet run` AND CI's
  `dotnet publish -r win-x64`.

---

## 2026-06-11 - v2.3.0

The first big-ticket v2.x feature: **one SDR per VFO** on dual-receiver
radios, plus a handful of bug fixes from real reporter feedback on v2.2.2.

### Headline feature — Dual-SDR

On the FTdx101MP and FTdx101D, both receivers have their own IF output
socket; YWC can now drive an independent SDR on each, with two synchronised
spectrum panels on the main page.

- **Per-VFO SDR assignment.** The Settings page SDR section gained two
  dropdowns — **VFO A SDR** and **VFO B SDR** — so you can tell YWC which
  physical SDR is wired to which VFO's IF output. Either can be left empty
  for a single-SDR setup; the existing single-SDR behaviour is preserved.
- **Two spectrum panels on the main page** when both VFOs are configured,
  each tracking its own VFO's frequency. Click on panel A tunes VFO A;
  click on panel B tunes VFO B.
- **Independent span per VFO.** Each spectrum panel has its own 62.5k /
  125k / 250k / 500k / 1M / 2M span buttons — set VFO A to 2 MHz for a
  wide overview of the calling band while VFO B sits at 62.5 kHz zoomed on
  the QSO. **62.5k and 125k spans are new in this release** (narrowest
  span the SDRplay API can deliver via decimation, useful on the narrow
  amateur bands).
- **Layout toggles above the spectrum panels** (only visible when both VFOs
  have an SDR):
  - **VFO A / VFO B / Both** — show just one panel or both side by side.
  - **Stacked / Side by side** — stack the two panels vertically (more
    detail per panel) or place them horizontally (both at half-width).
  Both choices are remembered across page reloads.
- **Hold and persistent-cursor scope features.** Each panel has a Hold
  button that freezes its display at the current frame (yellow Hold badge
  + "HOLD" canvas banner). Shift-click anywhere on a spectrum to drop a
  cyan persistent-cursor "bookmark" at that frequency — useful for
  marking a station to come back to while tuning around.
- **Per-region band-edge guard rails.** Red dashed lines marking the edges
  of each amateur band now reflect the region selected in Settings — UK
  operators see 3.500–3.800 MHz for 80m, not the US 3.500–4.000 limits.
- **Settings page Scan** now surfaces SDRs that are currently held by a
  running worker, labelled "(in use)", so you can see your active device
  even though the SDRplay API hides it from a fresh enumeration call.

### Other new features

- **Per-model meter calibration.** YWC now ships separate default S-meter
  / power / SWR / ALC calibration tables for each supported radio
  (FTdx101MP, FTdx101D, FTdx10, FTDX3000, FT-710). The FTdx101MP tables
  are measured; the others are placeholders pending real user
  measurements — please share yours via
  [Discussion #30](https://github.com/mm5agm/Yaesu_Web_Control/discussions/30)
  so other users of your radio benefit.
- **"Reset to Defaults" button** on the Meter Calibration page. Use it
  after changing radio model in Settings to pick up the new model's
  shipped defaults instead of editing files manually.
- **Test Connection now actually probes CAT.** The Settings page Test
  Connection button used to report success the moment the COM port
  opened, with no actual radio communication. It now sends a CAT `ID;`
  query and requires a parseable reply before declaring success — and
  the failure message names the most common cause (a virtual port
  sharer like VSPE / OmniRig sitting between YWC and the radio).
- **Band plans are now externalised** to `wwwroot/bandplan.default.json`.
  Future regulator updates (RSGB, FCC, JARL) can ship as a one-file drop
  into the install folder, no full app reinstall required.
- **Filter scope panel now shows the active roofing filter** in the
  top-right corner. Previously, choosing 12k vs 3k roofing produced the
  same trapezium when the DSP filter was the limiting factor (which is
  most of the time) — there was no visible way to tell which roofing was
  selected. Now a small "Roof 12k" / "Roof 3k" label removes the
  ambiguity.

### Bug fixes

- **WSJT-X frequency-bounce on the FTdx10 (Issue #22, Bill W1WRH).**
  YWC's rigctld bridge used to send a fresh CAT query on every
  `get_freq` from a Hamlib client, which raced against YWC's own CAT
  poller. WSJT-X's display briefly bounced back to the old frequency
  for a second or two after every set. Now reads from the cached
  RadioStateService state (which `set_freq` updates immediately), so
  WSJT-X tracks instantly.
- **Calibration saves were being silently ignored at the gauge (Issue #29,
  Jacek SP3L-Jacek).** Two layered bugs: the frontend's in-memory
  calibration tables weren't refreshed after a save, and the numeric
  S-meter table was never loaded from the backend at all (only the
  snap-to-nearest label table was). Both fixed; calibration changes now
  propagate to all open browser tabs live via SignalR.
- **Dead DX cluster examples in Settings (Issue #27, djrino).** All four
  example clusters listed on the Settings page were dead; replaced with
  five verified-alive servers led by dxspider.co.uk:7300.
- **WSJT-X rig control on FTdx10 (Issue #22, Bill W1WRH).** YWC's
  rigctld bridge rejected `PKTUSB` / `PKTLSB` / `PKTFM` mode commands
  with "E_MODE: Unsupported mode for this rig" — WSJT-X's standard FT8
  mode-set call. Added Hamlib → Yaesu mode translation so the FTdx10's
  WSJT-X CAT path no longer drops control every 20 seconds.

### Settings file migrations (silent, no user action)

- Legacy single `SdrDeviceKey` → split into `SdrDeviceKeyA` and
  `SdrDeviceKeyB`. Old value auto-promoted to A on first read; legacy
  field cleared on next save.
- Legacy single `SdrSampleRateHz` → split into `SdrSampleRateHzA` and
  `SdrSampleRateHzB`. Same pattern.
- `sdrplay:<serial>` → `sdrplay:hw<N>-<serial>` (hwVer prefix). Auto-applied
  the first time the SDR scan runs.

### Architecture (under the hood)

The SDRplay API v3 service enforces **one Selected device per host process** —
we confirmed this against the actual hardware with a four-pattern probe before
committing to the design. So YWC main no longer opens an SDR directly. Each
configured SDR runs in its own `Yaesu_Sdr_Worker.exe` process, with FFT frames
streamed back to YWC over a localhost TCP socket. The worker exe is shipped
alongside `Yaesu_Web_Control.exe` and managed automatically — you'll just see
one or two extra entries in Task Manager when YWC is streaming.

Full architectural reasoning is in `docs/decisions/0001-dual-sdr-architecture.md`
in the repo.

### Reporters credited

Special thanks to **Bill W1WRH** (PKTUSB CAT translation + frequency-bounce
race), **Jacek SP3L** (S-meter calibration discovery + the per-model
calibration system that grew from it), **djrino** (DX cluster examples
replaced + the Test Cluster Connection button), **Juergen WB4EM** (Test
Connection real-probe fix + the FAQ entry about Silabs USB driver conflicts
from other ham software), and **Antonino Rinaldi** (DX cluster country
flags + QRZ click-through on the roadmap).

---

## 2026-06-09 - v2.2.2

A small hotfix on top of v2.2.1, primarily addressing one reporter-filed
bug and one regression that v2.2.1 itself introduced.

### Bug fixes

- **Sticky navbar actually works now.** v2.2.1's release notes promised
  this feature but shipped with `sticky-top` applied to the wrong element
  — the `<nav>` inside `<header>`, where `position: sticky` couldn't track
  body scroll. The class is now on `<header>` where it does what was
  intended. The User Manual no longer needs Page-Up to get back to the
  nav links.

- **DX cluster examples in Settings replaced** — closes
  [#27](https://github.com/mm5agm/Yaesu_Web_Control/issues/27) (djrino).
  The in-line examples (`cluster.dl4ny.de:7300`, `dxc.k4ldc.com:7300`) on
  the Settings page were both at hostnames whose DNS no longer resolved.
  Anyone copying them faithfully got a silent failure. v2.2.2 lists five
  verified-alive clusters led by `dxspider.co.uk:7300`. The USER_MANUAL
  §6.6 list was already correct.

### New features

- **Test cluster connection button.** Settings → DX Cluster section gains
  a yellow **Test cluster connection** button. Click it and YWC opens a
  TCP connection to the host/port/callsign typed into the form (without
  saving them), sends the callsign, reads ~10 seconds of output, and
  shows the transcript in a popup. The button turns solid green with a
  "Cluster connection successful" label after a successful test, so it
  is unambiguous what's working and what isn't — exactly the diagnostic
  that would have made the #27 silent-failure obvious in 10 seconds.

### Internal / preparing for v2.3.0

- **SDRplay device key format migrated** to `sdrplay:hw<N>-<serial>` so
  the upcoming dual-SDR work can distinguish two devices that happen to
  share a serial — notably the original RSP1's factory-default
  `0000000001` placeholder. Existing v2.2.x keys (`sdrplay:<serial>`)
  continue to work and are silently rewritten to the new format on the
  next Save Settings. No user action required. New FAQ §15.2 explains
  the background.

- Default `set/qra` example locator updated to `IO85CX` (my actual
  square). Cosmetic only.

## 2026-06-09 - v2.2.1

A quick hotfix on top of v2.2.0 — closes one silently-affecting bug, adds a
hardware-safety warning, and includes two small UX fixes.

### Bug fixes

- **WSJT-X "orange rig" failure** ([#22](https://github.com/mm5agm/Yaesu_Web_Control/issues/22), W1WRH).
  YWC's rigctld bridge was rejecting Hamlib's `PKTUSB` mode name with
  `E_MODE: Unsupported mode for this rig.` whenever WSJT-X tried to set
  the mode at connect time. The result was WSJT-X dropping the rig
  control indicator to orange and re-trying every 20 seconds in an
  infinite loop. Bug affects any radio when the WSJT-X profile is set
  up to push mode explicitly (typical on fresh installs). The
  **read** path was already translating outbound `DATA-USB` → `PKTUSB`
  correctly, but the **write** path didn't accept it coming back —
  inconsistent. Fix accepts `PKTUSB` / `PKTLSB` / `PKTFM` and translates
  them to `DATA-U` / `DATA-L` / `DATA-FM`. Similar translation added
  for `CW` / `CW-R` / `RTTY` / `RTTY-R`.

### New features and improvements

- **⚠️ SDR safety warnings.** Connecting an SDR to a TX antenna —
  or an antenna close to one you're transmitting on — can permanently
  damage the SDR's front end. README and User Manual §6.3 now carry a
  prominent safety section explaining the safe connection options
  (IF output, dedicated RX antenna, or T/R switch). The Settings page
  shows a corresponding warning whenever an SDR is configured, and a
  more prominent red **danger** banner if the selected radio is an
  FTdx10 or FT-710 (no IF tap, SDR must connect to an antenna).
- **Sticky top navigation bar.** The top nav (About / User Manual /
  Home / Settings / Application Setup / Meter Calibration / Memories /
  Accessibility Labels) now stays visible when scrolling. Particularly
  useful in the long User Manual — no more page-ups to get home.
- **About page — bug-report links consolidated.** Two slightly-different
  bug-report links previously caused confusion. The plain "Report a bug"
  link (no diagnostics) has been removed; only the **Report a bug**
  button under the Diagnostics block remains, since the diagnostics
  block is what makes the report actually actionable.

## 2026-06-06 - v2.2.0

A focused bug-fix release on the back of v2.1.0 — closes seven reporter-filed
bugs, smooths several internal rough edges, and substantially refreshes the
Log4OM documentation now that we understand exactly what works (QSO logging)
and what doesn't (Log4OM's own live frequency display).

**Yaesu Web Control passed 100 downloads on 2026-06-06.** Thank you to every
operator who's tried it, and especially to those who took the time to file
bug reports — almost every change in this release came from a real user
report rather than from me hypothesising.

### New features

- **Settings: HTTP port is now configurable, with automatic fallback.** YWC
  was previously hardcoded to port 8080 and would fail to start if anything
  else (Plex, Jenkins, MiniTool ShadowMaker, etc.) had already grabbed it.
  v2.2.0 adds an **HTTP Port** field in Settings (default 8080), and at
  startup tries the configured port plus nine fallbacks, binding the first
  free one. The tray-icon tooltip and the browser auto-open URL both follow
  the actually-chosen port. If all ten are taken, a dialog names the owning
  process for each. (#13, Manuel Cobreros Gómez)

- **Settings: "Restart YWC to apply your changes" banner + one-click
  Restart Now button.** Some settings (radio model, web server address,
  HTTP port) need a full app restart to take effect. v2.2.0 detects when
  these change, shows a prominent banner, and provides a Restart Now
  button that gracefully stops and (for the installed build) auto-relaunches
  YWC. (#9)

- **Click-to-tune now works in the waterfall.** Previously you could click
  the live spectrum to QSY VFO A; now you can also click any signal trail
  in the waterfall and the radio jumps to that column's frequency. Natural
  way to chase a signal you've been watching drift down the screen.

- **Front-panel antenna change now syncs to the UI.** Switching antennas on
  the radio's front panel now updates the YWC antenna dropdown within a
  couple of seconds. (The radio doesn't auto-broadcast antenna changes,
  so YWC polls for them.)

### Bug fixes

- **FTdx10: IF Width dropdown off-by-one above 2900 Hz.** Selecting "3.2 kHz"
  set the radio to 3.0 kHz; selecting "4.0 kHz" was unreachable. Missing
  3 kHz entry restored to the SSB bandwidth table. (#20, Thomas OZ1JTE)

- **YWC was overwriting MIC GAIN and PROC LEVEL on every connect.** Stored
  values were being pushed to the radio at startup, wiping any front-panel
  tweaks the operator had made. Removed all three writes — the radio is
  now the source of truth, and YWC reads back the current values on
  connect. (#16, SP3L-Jacek)

- **Log4OM (and other apps with spaces in their path) refused to launch.**
  The command-line parser was splitting at the first space. Rewritten to
  a strict, predictable contract: wrap the path in double quotes if it
  contains spaces; everything after the closing quote is passed as
  arguments. Existing unquoted paths are auto-migrated on first read.
  New USER_MANUAL §7.1 documents the rule with examples. (#15, SP3L-Jacek)

- **SDR scan: RSPdx and RSP1A were mis-identified.** HwVerToModel had model
  names shifted by one slot at codes 3-5 (so RSPdx showed as "RSP DUO") and
  was missing RSP1A's hwVer 255 entirely. Fixed to match the official
  sdrplay_api.h header. (#10)

- **Settings Save was silently doing nothing when optional fields were
  empty.** A subtle interaction between `<Nullable>enable</Nullable>` and
  jQuery unobtrusive validation caused empty DX-cluster inputs to silently
  abort the form POST — no banner, no log entry, no save. The genuinely-
  optional fields are now nullable in the model so the client-side block
  doesn't trigger.

- **Tray-icon Exit could take 30+ seconds.** Four contributing causes
  identified and fixed; Tray → Exit now completes in about **1.2 seconds**
  end-to-end and the browser cleanly shows a "Yaesu Web Control has
  stopped" overlay.

- **FTdx101 Power needle disappeared after exiting YWC.** During normal
  operation YWC sets the radio's meter to MS13 (Comp + SWR) so it can read
  SWR; without restoring on quit, the Power meter stayed blank. v2.2.0
  sends `MS01` (Power) on shutdown so the needle is back when YWC closes.
  FTdx101MP/D only. (Discussion #6, F1UBW / Régis)

- **CAT dispatcher: front-panel control changes didn't always reach the
  UI.** Coverage now includes PA (IPO/preamp), RA (attenuator), BC (auto
  notch), CO (contour/APF) and AN (antenna), plus the existing handlers.
  (#17, SP3L-Jacek)

- **Power gauge jitter during transmit.** Smoothing window extended from
  7 to 15 samples to handle the steepness of the PWR calibration curve
  above 100 W. SWR smoothing stays at 7 samples
  so high-SWR faults are still seen quickly.

### Documentation

- **Log4OM section (§9.3) overhauled.** New "Known limitation — live
  frequency display" callout makes it clear that Log4OM's main-window
  frequency indicator stays OFFLINE against YWC's rigctld, **but** that's
  purely cosmetic — QSO logging via the WSJT-X → ADIF path captures the
  frequency correctly. Four screenshots prove it end to end.

- **GridTracker section (§9.4) expanded** with screenshots of the General
  and Logging tabs.

- **External Applications section (§7.1)** has a new path-quoting
  subsection with examples — including the JTAlert-with-`/wsjtx` pattern.

- **Calibration help text** corrected (it was still pointing at the
  pre-rename AppData folder).

### Known issues carried forward

- **Log4OM NextGen's live-frequency display still doesn't update from YWC's
  rigctld.** Investigated extensively; this is a feature gap rather than a
  regression (same symptom reproducible on YWC v1.5.4). QSO logging works
  regardless via the WSJT-X → ADIF path documented in §9.3. Tracked as
  issue #18.

- **WSJT-X loses rig control after a frequency change on FTdx10.** Reported
  by W1WRH against v2.1.0; appears to be an FTdx10-specific edge case in
  YWC's rigctld readback path. Awaiting reproduction logs. Tracked as
  issue #22.

## 2026-06-03 - v2.1.0

A "tidy up the seams" release on the back of v2.0.0 — adds the About page, system tray icon, full backup/restore, ADIF import, and a long list of UX polish + bug fixes that came out of testing.

### New features

- **About page.** New **About** link in the top navigation bar. Shows version, build date, copyright, project description, supported radios, and links to the User Manual / GitHub Issues / Discussions / source / sponsor. Includes a **Diagnostics** block (radio model, COM port, baud, browser, OS, .NET runtime, band plan, SDR device, cluster login) with two buttons:
  - **Copy diagnostics** — puts the whole block on your clipboard
  - **Report a bug on GitHub** — opens a pre-filled bug-report form on GitHub in a new tab (template already chosen, diagnostics already inserted; you only need to type the description)
- **System tray icon.** A small YWC icon now appears in the Windows system tray when the app is running. Right-click for menu: *Open Yaesu Web Control · About · Open user data folder · Exit*. Double-click to open the browser. Provides a visible "the app is alive" indicator and a clean way to shut it down — no more Task Manager dance.
- **Unified backup / restore.** The Settings-page backup is now a **single zip** containing settings, memories, memory banks, calibration overrides and label customisations. Replaces the v2.0.0 settings-only version. Atomic — every replaced file is preserved as a `.bak`, and the whole import rolls back if any single file fails.
- **ADIF memory import.** Memories page gains an **Import from ADIF…** button. Reads any standard ADIF file (e.g. a Log4OM export), creates a memory for each unique frequency/mode pair, skips duplicates by label so re-importing is safe.
- **"Show only watched callsigns" toggle.** New checkbox in the DX Watch popup. When ticked, the spectrum overlay and DX Spots list hide every spot that doesn't match a watch-list entry — declutter on busy bands without losing the watched-callsign alerts.
- **Spectrum click sets mode automatically.** Click anywhere on the spectrum and the radio not only QSYs but also flips mode to match the segment (DATA-U around 14.074, USB in the SSB sub-band, CW below the digital sub-band, etc.).
- **Segment dropdown auto-syncs to your current frequency.** Tune via the radio knob / spectrum click / on-screen keyboard — the per-VFO Segment dropdown follows.
- **Red band-edge guard rails on the spectrum.** Dashed red vertical lines at the upper and lower edges of every amateur band in the visible window. Visually obvious when you've tuned outside the allocation.

### Improvements & polish

- **GitHub Issues now have a template picker.** New `.github/ISSUE_TEMPLATE/` files give every new issue a structured skeleton (Describe / Steps / Expected / Actual / Diagnostics / Screenshots).
- **README gains live download / latest-release badges** via shields.io.
- **DX cluster watch list now updates live** — edit the list and the next incoming spot is matched against your new entries without restarting YWC.
- **Mem button is now bold black** instead of pale blue — easier to read against the toolbar.
- **In-app User Manual now renders USER_MANUAL.md directly** (single source of truth via Markdig). Edits to the markdown show up in the app on next page load, no separate Razor file to keep in sync. Heading anchors match GitHub's exactly, so TOC links work.
- **UTC clock info popover** in the top bar — explains where the time comes from and how to verify Windows time-sync.
- **About / Report a bug on GitHub** flow makes future bug reports two clicks (one if you're already signed in).
- **Browser zoom shortcuts documented** (Ctrl + + / − / 0) — useful for partially sighted operators.
- **GNU GPL v3.0** licence explicitly named on the About page (was just "the project licence" before).
- **All remaining "FTdx101 WebApp" references in source / configs / scripts** renamed to "Yaesu Web Control" to match the rebranding from earlier.

### Bug fixes

- **Long-standing latent bug in the outer SignalR handler.** A `ReferenceError` was silently swallowing every FrequencyA event past line `state.lastBackendFreq.A = update.value;` (the `state` variable was defined inside an IIFE further down the file, not in the outer scope). The frequency display was kept up to date by an unrelated polling loop in the IIFE, which is why nobody noticed — but it blocked every later addition to the FrequencyA path, including this release's segment-dropdown auto-sync.
- **FTdx10 SWR meter now uses the documented RM6 read directly**, not the FTdx101-specific MS13+RM0 workaround. (Reported by OE5HMR.)
- **Settings backup endpoint** rewritten to atomic zip-based flow with per-file rollback on any error.

### Reminder
- YWC is **Windows-only**.
- Bug reports and discussion belong on **GitHub** ([Issues](https://github.com/mm5agm/Yaesu_Web_Control/issues) / [Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions)) — searchable, threaded, traceable. With v2.1.0, the About page's **Report a bug on GitHub** button makes this near-frictionless.
- The **user manual** is comprehensive: read it from inside the app via the **User Manual** link in the top nav (full screenshots), or on GitHub at [USER_MANUAL.md](USER_MANUAL.md).

---

## 2026-06-01 - v2.0.0

A major-version release covering ~20 user-facing features added since v1.8.0. Worth the version bump because the app has crossed a threshold from "Yaesu control panel" to "comprehensive shack companion."

### New features

**DX cluster integration**
- Direct TCP/telnet connection to your chosen cluster server (user-selectable host, post-login command list).
- Incoming spots overlaid on the spectrum display as clickable yellow callsign labels — click to QSY VFO A.
- New **DX Spots list panel** (toolbar button) — sortable, scrollable table of cluster activity. Works whether or not an SDR is connected. Click a row to QSY.
- **DX Watch** popup — keep a list of callsigns or prefixes (`G4*`, `P29VR`, etc.). When one is spotted, you get a draggable popup alert, an audible beep, and the spot is drawn in bright red on the spectrum.
- DX cluster connection state shown as a coloured badge in the spectrum corner.

**Memory channels**
- **YWC Starter Bank**: ~40 region-aware memory entries shipped with the app (FT8/FT4 watering holes, 60m channels, SSB/CW DX windows, RTTY centres, beacons). Appears as a built-in entry at the top of the Banks dropdown.
- Every memory now optionally stores antenna, IF width, IF shift, roofing filter, NB on/off, NB level, NR level, AGC mode, and power — not just frequency and mode. Click a memory tile and the radio is configured exactly the way you left it.

**Spectrum display**
- Click anywhere on the spectrum to QSY VFO A — and the mode now follows automatically (DATA-U around the FT8 watering holes, USB in the SSB sub-band, etc.).
- Dashed red **band-edge guard rails** at the upper and lower edges of every amateur band in the visible window.
- Cyan tick marks at standard CW / FT8 / FT4 / RTTY / SSB activity centres, with vertical label stacking where close pairs would otherwise overlap.

**VFO controls**
- **B→A copy** and **A→B copy** toolbar buttons — copy the other VFO's frequency and mode without enabling split.
- **Per-VFO status line** inside each VFO panel — band, mode, frequency, power and split state at a glance, banner-coloured to match the receiver.
- **Segment dropdown auto-syncs** to your current frequency. Change frequency on the radio knob, the spectrum, or via the on-screen keyboard — the dropdown follows.

**Accessibility / convenience**
- **Voice announcements** (Web Speech API) — optional spoken cues for band, mode, TX/RX state, manual freq entry, DX alerts and TX timeout. Designed for partially sighted operators.
- **UTC clock** in the top bar with a click-for-details popover.
- **TX timeout warning** banner + repeating beep when TX has been on continuously beyond a configurable threshold (default 120 s).

**External apps**
- **GridTracker launcher** — joins WSJT-X, JTAlert and Log4OM as a one-click launchable app with green/red status.

**Configuration**
- **Settings backup / restore** — export your full configuration as a single JSON file and re-import on another PC.
- New **FAQ section** in the manual — first entry covers the one-time radio menu change (REAR SELECT = USB) needed for WSJT-X DATA-mode TX audio.

### Bug fixes
- A long-standing latent bug in the SignalR `RadioStateUpdate` handler was silently swallowing exceptions, blocking new features from running. Found and fixed via the segment-sync diagnostic in this cycle.
- FTdx10 SWR meter now uses the documented RM6 command directly rather than the FTdx101-specific MS13+RM0 workaround. Reported by OE5HMR.
- DX watch list updates take effect live without restarting the app.

### Removed
- The "Use USB audio for DATA modes" toggle on the Settings page. Testing in this cycle proved the CAT commands it sent were not actually REAR SELECT — the auto-config feature had never worked. Configure REAR SELECT manually on the radio (see FAQ §15.1 in the manual).

### Reminder
- YWC is **Windows-only**.
- Bug reports and discussion belong on **GitHub** ([Issues](https://github.com/mm5agm/Yaesu_Web_Control/issues) / [Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions)) — searchable, threaded, traceable.
- The **user manual** is comprehensive: read it from inside the app via the **User Manual** link in the top nav (full screenshots), or on GitHub at [USER_MANUAL.md](USER_MANUAL.md).

---

## 2026-05-30 - v1.8.0

### Fixed / Improved

- **IF Width dropdown is now mode-aware.** The SH command takes the same code regardless of mode but the resulting bandwidth differs per mode — in SSB code 8 = 1650 Hz; in CW the same code 8 = 400 Hz. Until now the dropdown showed SSB labels in every mode, so selecting "1.5 kHz" while in CW actually gave 350 Hz on the radio. The dropdown now rebuilds with the correct labels each time the mode changes, and the Filter Function Display uses the mode-aware width when drawing the passband.

- **IF Width dropdown is automatically hidden in AM and FM modes.** The SH command does not apply in these modes (the radio uses fixed filters or a separate NA narrow toggle), so the row disappears rather than showing misleading SSB labels.

---

## 2026-05-29 - v1.7.1

### Fixed

- **IF Width mapping was wrong on the FTdx101MP/D** (carried over from the original v1.0 implementation). The dropdown showed 9 linear steps from 200 Hz to 3.0 kHz, but the actual FTdx101 SH command uses 22 non-linear steps with code 0 = mode-dependent default (typically 3 kHz). The labels in the dropdown did not match what the radio actually did — selecting "3.0 kHz" gave 1650 Hz, selecting "200 Hz" gave 3000 Hz. The Filter Function Display rendered the wrong passband for the same reason. Replaced with the correct 22-step table per Table 3 of the FTdx101MP/D CAT Operation Reference Manual. Identical structure to the FTdx10 fix in v1.7.0.

  Thanks to Régis F1UBW for the detailed bug report with screenshots that made this reproducible.

---

## 2026-05-29 - v1.7.0

### 🙏 Testers wanted

I personally operate SSB and FT8 on the FTdx101MP only. **I still need testers for:**

- **FT-710, FTdx10, FTDX3000** — basic operation, split, memories, and all controls
- **VOX**, **CW Keyer**, and **FM Repeater** — I don't use these myself; please test the popup panels and report whether the controls match the radio's behaviour

Please report any issues or feedback on the [GitHub issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues). Even a quick "works fine on FT-710" is genuinely helpful.

### Fixed

- **AF Gain silenced the radio on every startup (FTdx101MP, FTdx101D)** — the app was sending `AG0000;` to the radio on connect when no AF Gain had been previously saved, forcing the volume to zero. Now the AF Gain is read from the radio on connect; the slider shows the radio's actual value
- **AF Gain slider showed 0 on page load** — the slider's initial Razor value was hardcoded to 0 rather than reading from radio state. Fixed
- **IF Width dropdown completely wrong on FTdx10** — the bandwidth lookup table was 16 linear steps (400 Hz–3.4 kHz) when the FTdx10 actually has 23 non-linear steps with code 0 = 3 kHz (the wide default). Replaced with the correct 23-step mapping in both the dropdown and the Filter Function Display
- **IF Width dropdown went blank when the radio sent an unrecognised filter code** — the SignalR handler now silently keeps the dropdown's last valid selection if the incoming code is not in the option list (e.g. CW-mode SH codes that don't appear in the SSB dropdown)
- **TX button flickered momentarily on hardware PTT** — the meter polling loop was counting busy-radio null responses as "TX off", and the TX-off debounce was too short. Null responses are no longer counted, and the debounce was raised from 2 to 5 readings (~2.5 s)
- **Contour Filter Function Display arrow not appearing when toggling Contour on** — the panel was only updating via SignalR echo; now updates immediately on click

### Added

- **RF Gain** — slider 0–255 per VFO in the receiver controls. Useful for taming overload from strong nearby signals when AGC and IPO alone are not enough. Read from the radio on connect
- **Squelch** — slider 0–255 per VFO. Shown automatically only when the VFO is in FM, FM-N, DATA-FM, or DATA-FM-N mode; hidden in other modes. Read from the radio on connect
- **CW Pitch** — sidetone pitch slider in the CW Keyer panel, 300 Hz to 1050 Hz in 10 Hz steps. Read from the radio on connect
- **TX Monitor on/off toggle** — Mon button in the toolbar now toggles the TX monitor on and off (ML0 CAT command), in addition to the existing volume slider. Both the on/off state and level are read from the radio on connect
- **Per-band IF Width / IF Shift / Mode memory** — when you switch away from a band, the app saves the current filter and mode for that band; when you return to it, those settings are automatically restored on the radio. Saved per-VFO and persisted between sessions. Have a 500 Hz CW filter on 40m and a 2.4 kHz SSB filter on 20m; the app will switch between them as you change bands
- **USB audio for DATA modes** — a Settings checkbox that makes the app configure the radio on every connect to route DATA mode audio (FT8, FT4, RTTY, PSK etc.) through the **USB audio codec** rather than the rear DATA/ACC connector. Enable this if you run WSJT-X via USB and don't have the rear connector wired. Supports FTdx101MP/D, FTdx10, FT-710, and FTDX3000

### Improved

- **Read all settings from radio on connect** — the initialisation sequence now queries ~30 settings (IF Width, RF Gain, Squelch, AF Gain, MIC Gain, Speech Processor, Monitor, NR, NB, NB Level, Auto Notch, AGC, IPO, Attenuator, CW Speed, CW Pitch, CW Break-in / delay, VOX state / gain / delay) so the UI reflects the radio's actual current state immediately. The app no longer overwrites the radio's state with software defaults
- **IF Width read on connect (all models)** — the persisted IF Width is no longer written back to the radio at startup; instead the radio's current filter is read and the dropdown updates to match
- **User Manual** — updated to cover RF Gain, Squelch, CW Pitch, Monitor button, per-band memory, and the USB audio for DATA modes setting

---

## 2026-05-27 - v1.6.1

### 🙏 Testers wanted

I personally operate SSB and FT8 on the FTdx101MP only. **I need testers for:**

- **FT-710, FTdx10, FTDX3000** — basic operation, split, memories, and all controls
- **VOX** — I don't use VOX; please test the VOX panel and report whether the controls match the radio's behaviour
- **CW Keyer** — I don't operate CW; please test speed, break-in modes, semi break-in delay, and the M1–M5 memory keyer buttons
- **FM Repeater** — I don't use FM repeaters; please test shift, offset, CTCSS encode/decode, and the Apply button

Please report any issues or feedback on the [GitHub issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues). Even a quick "works fine on FT-710" is genuinely helpful — it tells me what I can stop worrying about.

### Fixed

- **Radio power-off detection** — the Connect button now automatically switches to red/Disconnected within a few seconds when the radio is powered off or stops responding. Previously it remained green until the app was restarted
- **Contour filter display** — the white arrow on the Filter Function Display was not appearing when Contour was toggled on if the radio was not connected at the time of the click. Fixed; the arrow now appears immediately on toggle

### Added

- **Pop-up panel position memory** — the VOX, CW Keyer, and FM Repeater panels now remember their on-screen positions between sessions. Drag them wherever is convenient — they reappear there next time

### Improved

- **Screen reader / NVDA** — `aria-label` attributes added to all toolbar buttons (Mem, VFO-B, A↔B, Split, +5k, Connect, Power), clarifier controls, memories toolbar, dialog close buttons, and action buttons for consistent NVDA and Windows Narrator announcements

---

## 2026-05-27 - v1.6.0

### Added

- **ATU Tune button** — initiates a tuner cycle (AC CAT command); shows ATU On/Off state
- **NB Level control** — noise blanker depth dropdown (1–20) inline next to NB On/Off, per VFO
- **TX Monitor level** — monitor level slider (0–100) in the TX controls row (ML command)
- **Manual Connect/Disconnect button** — manually connects or disconnects the CAT serial link; useful when the radio is powered on after the app starts
- **Connection health monitoring** — the Connect button automatically switches to red/Disconnected within a few seconds if the radio powers off or stops responding, with no action required from the user
- **VOX pop-up panel** — VOX on/off toggle, gain, hang delay, and anti-VOX sliders (VX/VG/VD CAT commands)
- **FM Repeater pop-up panel** — shift direction, offset (kHz), CTCSS mode, and CTCSS tone selects with an Apply button (RS/RO/CT/CN CAT commands); 50 standard CTCSS tones
- **CW Keyer pop-up panel** — speed (WPM), break-in mode (Off/Semi/Full), and semi break-in delay controls (KS/BI/SD CAT commands)
- **CW Memory Keyer M1–M5** — five memory message buttons in the CW panel; clicking a button sends the message via the radio's KY CAT command
- **CW Message Editor** — M1–M5 messages are editable on the Settings page and persisted to application settings
- **IF Low Cut (TX bandwidth)** — DSP low-cut filter select per VFO, range OFF–1.1 kHz in 100 Hz steps (SL CAT command), inline next to IF Width
- **Read all settings from radio on connect** — app now queries ATU, VOX, FM repeater, CW keyer, and NB level on startup/reconnect so the UI reflects the radio's current state
- **Pop-up panel position memory** — the VOX, CW Keyer, and FM Repeater panels remember their on-screen positions between sessions; drag them wherever is convenient and they reappear there next time

### Improved

- **Screen reader / NVDA** — `aria-label` added to all toolbar buttons, clarifier controls, memories toolbar buttons, and dialog close buttons for consistent NVDA and Windows Narrator announcement

---

## 2026-05-26 - v1.5.6

### Fixed

- **User Manual screenshots missing** — the `pictures/` folder was not included in the installer, so all screenshots in the WSJT-X, JTAlert and Log4OM setup sections showed as broken images. Fixed; all screenshots now appear correctly.
- **Browser launch on first install** — on some machines the browser opened but did not navigate to the app on the very first launch after installation. A short delay is now applied before opening the browser to ensure the web server is fully ready.

---

## 2026-05-26 - v1.5.5

### Fixed

- **Update notification** — the startup check for new versions was silently failing due to a JavaScript error, so the update banner never appeared. Fixed; users will now see a notification in the bottom-right corner when a newer version is available.
- **Update notification dismiss** — clicking Dismiss now remembers the decision in browser storage so the banner does not reappear on every page load. It will reappear automatically when a newer version is released.

---

## 2026-05-26 - v1.5.4

### Added

- **Speech processor control** — PROC on/off button and PROC Level slider (0–100) added to the main panel alongside Mic Gain. The state is persisted and restored to the radio on startup. Available on all supported radios.
- **Memory panel right-click context menu** — right-click any memory tile to Recall, Rename, change Mode, or Delete without opening the full editor.

### Fixed

- **Screen reader / NVDA** — frequency display no longer announces every scroll step. Only the final tuned frequency is announced after scrolling stops, preventing a rapid stream of readings.

### Changed

- **Toolbar button order** corrected to WSJT-X → Log4OM → JTAlert (the correct startup order for these applications).
- **In-app user manual** updated: WSJT-X, JTAlert, and Log4OM setup sections rewritten with screenshots; PROC controls documented.
- **Exe file properties** — version number, product name, company, and description are now visible on the Windows Details tab (right-click the exe → Properties → Details).

---

## 2026-05-25 - v1.5.3

### New

- **Banks dropdown in Mem popup** — switch memory bank directly from the floating Mem panel without opening the full Memories editor. The dropdown appears alongside the Save to Rig buttons and is hidden when no banks have been saved.
- **Startup update check** — on launch the app silently checks GitHub for a newer release. If one is available a dismissible banner appears with a Download link.

### Fixed

- **VFO A↔B Swap button missing on FTdx10 and FT-710** — both radios have full dual-VFO operation and support the SV CAT command. The Swap button is now shown on all supported models.

### Changed

- **User manual** — updated to document the Banks dropdown, startup update check, and corrected VFO swap availability.

---

## 2026-05-24 - v1.5.2

### Fixed

- **Server freeze / ERR_CONNECTION_REFUSED** — the app was shutting itself down whenever the user switched browser tabs or minimised the window for more than 30 seconds. The shutdown timer is now only triggered when the browser tab is actually closed or navigated away from.
- **Memory recall frequency offset (~700 Hz)** — when recalling a memory channel on FTdx10 (and other modes that apply a carrier offset, such as CW), the VFO would land roughly 700 Hz from the correct frequency. The recall sequence now sets the mode first, then the frequency, so the radio applies the correct offset before tuning.
- **VFO-B Show/Hide toggle not responding** — a duplicate click listener in the JavaScript caused the toggle to cancel itself. Fixed; the Show/Hide VFO-B button now works reliably.
- **Swap button entering Memory mode on FTdx10** — the Swap button sent the SV CAT command before the radio mode was set, causing incorrect VFO-B behaviour. Fixed in v1.5.3 — the Swap button is now correctly available on all models.
- **VDD supply voltage meter reading 44.7 V on FTdx10** — the Temperature, IDD (drain current), and VDD (supply voltage) meters are specific to the high-voltage PA board in the FTdx101MP, FTdx101D, and FTDX3000. These meters are now hidden for FTdx10 and FT-710.

### Changed

- **User manual** — updated to document meter availability by model, VFO swap limitation on single-receiver radios, the 30-second shutdown grace period and how to force-quit using Task Manager, Log4OM rigctld setup, and Omni-rig conflict note.

---

## 2026-05-22 - v1.5.1

### Fixed

- **User manual band plans** — the manual only mentioned UK and USA. It now documents all four supported plans: IARU Region 1 (Europe, Africa, Middle East — includes 4m), Region 2 (Americas), Region 3 (Asia-Pacific), and Japan (JARL), including which bands are available in each region and the 60m channel differences.

---

## 2026-05-22 - v1.5.0

### Added

- **FT-710 and FTDX3000 support** — the app now supports the FT-710 and FTDX3000 in addition to the FTdx101MP, FTdx101D, and FTdx10. Select your radio in Settings. The FTDX3000 supports split operation; the memory tag (MT) command is not available on that model.
- **Split frequency and Swap VFO** — a Split button enables split TX/RX operation (transmit on VFO B while receiving on VFO A). A Swap button exchanges the VFO A and VFO B frequencies in one click.
- **Clarifier** — the clarifier (RIT/XIT) offset is now displayed and controllable from the main panel.
- **Radio Memories panel** — a new collapsible Memories panel on the main page shows a summary of your stored memories. Click Edit to open the full Memories editor.
- **Memories page** — a dedicated page for managing radio memory channels: add, edit, and delete entries, import all channels from the radio, and export to a JSON file for backup.
- **Save to Mem buttons** — each VFO panel has a Save to Mem button that saves the current frequency and mode to a memory channel in one click.
- **Memory Banks** — on the Memories page you can save the current set of memories as a named bank (e.g. "Contest", "Daily"), then load or delete banks. Useful for switching between different operating setups without re-entering frequencies.
- **Viewport-too-narrow warning** — a dismissible banner appears when the browser window is narrower than the minimum supported width, with a suggestion to zoom out. It hides automatically when the window is widened.

### Fixed

- **Memory import returning 0 channels** — the import used the recall command (`MR{ch}0;`) instead of the read command (`MR{ch};`). The radio silently ignored the recall form, so all 100 channels imported blank. All channels now import correctly.
- **isFtdx10 ReferenceError** — a JavaScript error fired when toggling VFO-B visibility on non-FTdx10 models if the VFO-B script ran before the model variable was set. Fixed.
- **Memories panel drag handler hijacking Edit link clicks** — clicking the Edit navigation link in the memories panel was sometimes intercepted by the drag handler. Fixed.
- **Memories frequency input** — the memories editor was expecting raw Hz values; it now accepts MHz (e.g. 14.074) matching the rest of the UI.
- **Delete-all memories** — deleting all memories left a stale count in the panel header. Fixed.

### Changed

- **App renamed to Yaesu Web Control** — the application was previously named FTdx101_WebApp. It is now Yaesu Web Control throughout the UI, documentation, and file paths. Settings stored under `%APPDATA%\MM5AGM\Yaesu Web Control\` are migrated automatically on first run.

---

## 2026-05-17 - v1.4.0

### Added

- **Roofing filters per model (Settings)** — the Settings page now shows the correct roofing filter information for each radio. The FTdx101MP comes fully loaded with all five filters as standard (12 kHz, 3 kHz, 1.2 kHz, 600 Hz, 300 Hz) — no configuration needed. The FTdx101D has 12 kHz, 3 kHz, and 600 Hz as standard, with checkboxes to tick the optional 1.2 kHz and 300 Hz filters if installed. The FTdx10 section explains that its roofing filter is selected automatically by the radio based on DSP bandwidth and mode, with informational checkboxes for the optional YF-130CN (1.2 kHz) and YF-130CW (300 Hz) filters.
- **VFO-B show/hide toggle** — the **VFO-B** button in the toolbar now works: click it to collapse or reveal the VFO B panel. The last state is remembered across sessions.
- **IF Width Reset button** — a **Reset** button next to the IF Width dropdown (for both VFO A and VFO B) resets IF Width to the widest bandwidth in one click, matching the Zero button that already exists for IF Shift. *(Subsequently removed — the dropdown already provides direct access to every option including the default.)*
- **FTdx10 IF Width options** — the FTdx10 now shows the correct IF Width options (400 Hz – 3.4 kHz, 16 steps), replacing the FTdx101 values that were shown previously.

### Fixed

- **Mouse wheel tuning without clicking a digit** — wheeling the mouse over the VFO frequency display no longer requires clicking a digit first. Wheeling now automatically selects the 1 kHz digit and begins tuning. Previously, wheeling without a prior click was silently ignored (felt like a lockup).
- **Frequency keyboard locale bug** — on European locales where `.` is a thousands separator, NVDA would read "28.000000 megahertz" as "28 million megahertz". The announcement now strips trailing zeros (e.g. "28 megahertz" or "14.074 megahertz").
- **Segment dropdown double-announcement** — hovering the band segment dropdown caused NVDA to announce the selected option twice (once from the live region, once from NVDA's own select handling). The live region no longer duplicates the selected option text for dropdowns.
- **TX-only meters not announcing a value** — hovering the VDD, IDD, or Compression meter canvases before the radio had transmitted would announce the meter name only, with no reading. A "—" placeholder is now shown until the first real reading arrives.
- **PA Temperature showing stale value on startup** — the temperature meter previously displayed the persisted value from the previous session on startup, which could appear unrealistically high if the radio had been warm. It now shows "—" until the first live reading arrives from the radio.
- **Roofing filter dropdown direction** — the roofing filter now lists options narrow-to-wide (300 Hz → 12 kHz) to match the IF Width dropdown direction.
- **FTdx10 roofing filter removed from VFO panels** — the FTdx10 selects its roofing filter automatically based on mode and DSP bandwidth; there is no CAT command to control it. The dropdown has been removed from the VFO panels for FTdx10 users.
- **Navigation bar inaccessible to screen readers on non-main pages** — the navigation bar was hidden from the accessibility tree on every page (Settings, User Manual, Diagnostics, etc.), making it impossible for NVDA or Narrator users to navigate between pages. It is now only hidden on the main control panel page, where the omission is intentional.

---

## 2026-05-12 - v1.3.2

### Fixed

- **FTdx10 Settings badge** — the Current Configuration panel on the Settings page was showing an incorrect configuration for the FTdx10. It now correctly shows "100W · Single RX". The FTdx10 has two VFOs (used for split operation and easy frequency switching) but only a single receiver — it cannot receive on two frequencies simultaneously.

---

## 2026-05-12 - v1.3.1

### Fixed

- **FTdx10 VFO B panel** — the FTdx10 has VFO A and VFO B (used for split operation and memory), but only a single receiver — it cannot receive on two frequencies simultaneously. The VFO B panel is shown so that split TX/RX and memory operation are accessible.

---

## 2026-05-12 - v1.3.0

### Added

- **Accessibility Labels editor** — a new **Accessibility Labels** page (available from the navigation bar) provides a web-based editor for all screen reader labels. Labels are grouped into sections (Band Buttons, Meters, VFO Controls, Frequency Keyboard, Radio Controls, Spectrum Display, Navigation) and can be edited and saved without touching any files. Changes take effect automatically when you switch back to the main page. A **Reset to Defaults** button restores all labels in one click.
- **Spectrum display labels** — the RF spectrum canvas and the four span buttons (250k, 500k, 1M, 2M) are now included in the Accessibility Labels editor.
- **Navigation bar label** — the application home link in the navigation bar is now included in the Accessibility Labels editor.

### Improved

- **NVDA meter announcements** — meter gauges are now hidden from NVDA's accessibility tree (`aria-hidden`). An ARIA live region takes over all meter announcements. When you hover over a meter, NVDA announces the meter name (from your saved label) followed by the current reading — for example, *"Amplifier supply voltage meter: 50.2 V"*. This fixes a long-standing bug where canvas-gauges was re-injecting its own `title` attribute at 10 Hz, overriding any label the user had saved.
- **No announcements on startup** — the main control panel now uses `role="application"`, which prevents NVDA from reading the page in browse mode on load. The navigation bar is hidden from the accessibility tree, so the list of page links is no longer announced when the app opens.
- **Label changes take effect without F5** — after saving labels on the Accessibility Labels page, switching back to the main page automatically reloads the labels without a manual refresh.
- **Frequency keyboard button** — the keyboard open button now uses a numeric (⑁) icon for clearer visual identification.

### Fixed

- **Attenuator (ATT)** — the CAT command format was wrong. The FTdx101 uses a single-digit code (0–3) but the app was sending and parsing the dB values (00/06/12/18) directly. ATT changes now work correctly in both directions.
- **IF Width** — the `SH` command format was wrong (missing leading zero and incorrect digit count). IF Width changes and restores on startup now work correctly.
- **IF Shift** — the `IS` command format was wrong (the FTdx101 uses a sign character and absolute Hz value, not a 0–9999 linear scale). IF Shift changes and restores on startup now work correctly.
- **Label saves not taking effect** — the browser was caching `labels.json` responses. The fetch now uses `cache: no-cache` to ensure the latest saved labels are always loaded.

---

## 2026-05-11 - v1.2.3

### Added

- **On-screen frequency keyboard** — a keyboard icon button (🖮) now appears next to the MHz label on each VFO panel. Click it to open a floating number pad for typing in a frequency directly. The keyboard pre-fills with the current VFO frequency, supports cursor movement, backspace, and clear, and validates the entry before sending it to the radio. The keyboard is draggable, resizable, and remembers its position and size across sessions. All keys have accessible labels for screen readers.
- **Auto-shutdown when browser is closed** — when the last browser tab is closed, the app waits 30 seconds and then exits automatically. Reopening the page within those 30 seconds cancels the shutdown.
- **Version number in navbar** — the current app version is now shown in the top-left corner of every page.

### Fixed

- **AppVersion display** — the version was showing as "vunknown" due to disabled assembly attribute generation. Now reads from a simple constant that is updated alongside the installer version.

---

## 2026-05-11 - v1.2.2

### Fixed

- **Installer no longer requires .NET 10** — the app is self-contained and bundles its own runtime. The installer was incorrectly blocking installation on machines without a system-wide .NET 10 installation.

---

## 2026-05-10 - v1.2.1

### Fixed

- **Calibration data location** — calibration.user.json was being written to the wrong AppData subfolder (`MM5AGM\FTdx101\WebApp\` instead of `MM5AGM\Yaesu Web Control\`). It now lands in the correct folder alongside appsettings.user.json and radio_state.json.
- **Labels file** — labels.json is now copied to `%APPDATA%\MM5AGM\Yaesu Web Control\` on first run so users can easily locate and edit it.

---

## 2026-05-10 - v1.2.0

### Added

- **FTdx10 support** — the app now works with the Yaesu FTdx10 as well as the FTdx101MP and FTdx101D. Select FTdx10 in Settings to enable it.
  - VFO B panel and its toggle button are hidden automatically (the FTdx10 has one VFO).
  - Power slider limited to 100 W.
  - SDR Settings page shows a notice that the FTdx10 has no rear-panel IF output.
- **Band button keyboard navigation** — Tab moves focus into the band group; Left/Right arrow keys move between bands and switch immediately. Correct `radiogroup` ARIA semantics applied.
- **User manual** — comprehensive built-in user manual covering all features, external application setup, meter calibration, diagnostics, and accessibility.
- **Diagnostics page** — live meter readings table (raw 0–255 values, CAT command, last-updated time) and a scrollable SignalR event log with per-property filtering, pause, clear, and save-to-file controls.

### Fixed

- **SWR calibration** — corrected to use the reflection-coefficient formula so SWR readings now scale accurately from raw CAT values.
- **Band button screen reader support** — NVDA and Windows Narrator now consistently announce the full band name (e.g., "20 metres, radio button") when hovering over or focusing a band button. Previously NVDA would sometimes read the short label ("20m") or nothing.
- **Accessible labels** — removed abbreviations that caused screen readers to mispronounce meter names (e.g., "PA" expanded to "Power Amplifier" by NVDA).

### Changed

- **SDR Settings** — description updated to clarify that the FTdx10 has no IF tap, and that an antenna-connected SDR will show absolute RF frequencies rather than a VFO-centred view.

---

## 2026-04-22 - v1.1.0

### Fixed

- **AF Gain slider** — no longer jumps back to its previous position after release. The slider now sends the CAT command directly to the radio instead of only updating internal state.

### Added

- **IF Shift zero-reset button** — a Zero button next to each VFO's IF Shift slider resets it to centre instantly.

### Changed

- **IF Width and IF Shift** values are now persisted across restarts and restored to the radio on startup.
- **Slider appearance** — Power, MIC Gain, and AF Gain sliders now use the native browser appearance for a cleaner, more consistent look.
- **Auto Notch / Man Notch dropdowns** widened so the full option text is visible without the dropdown arrow overlapping it.

---

## 2026-04-21 - v1.0.0

### Added

- **Band segment dropdown** — each VFO now has a Segment selector (CW / FT8 / SSB / RTTY)
  that tunes directly to the standard frequency for that segment on the current band.
  UK and USA band plans are selectable in Settings. 60m shows named channels.
  Last-used segment per band is remembered across sessions.
- **Noise Blanker (NB)** — ON/OFF control added to both VFO panels alongside NR.
- **Manual Notch frequency slider** — continuously adjustable 10–3200 Hz slider
  added below the Manual Notch on/off control for both VFOs.
- **Spectrum crosshair** — hover over the spectrum to see the exact RF frequency
  at the cursor position.

### Changed

- CAT initialisation sequence trimmed from ~100 commands to 43, reducing startup time.
- Band plan (UK/USA) setting added to the Settings page.

---

## 2026-04-17 - v0.9.0 RC1

This is a release candidate for what may be the final major release. Please test and report any issues via the [GitHub issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).

### Added

- **Spectrum display and waterfall** — real-time spectrum and scrolling waterfall via SDRplay RSP1 (or any SoapySDR-compatible device) connected to the FTdx101MP 9 MHz IF output.
  - Variable span: 250 kHz, 500 kHz, 1 MHz, or 2 MHz
  - Click on the spectrum to tune VFO A to that frequency
  - Mouse wheel over the spectrum tunes VFO A up/down in 1 kHz steps
  - Frequency axis labels track VFO A in real time
  - Centre frequency displayed at the top of the spectrum

### Changed

- Layout compacted throughout to fit on a single screen without scrolling
- Mic Gain slider moved alongside Power slider
- AF Gain slider moved alongside Roofing Filter for both VFO A and VFO B
- Copyright notice moved into the navigation bar
- Application buttons row and navigation bar made more compact

---

## 2026-04-10 - v0.7.7

### Changed

- Meter gauges repositioned above the VFO panels


## 2026-04-06 - v0.7.6

### Changed

- Minor fixes and improvements
- Ctrl + F goes to full screen, ESC to get back to normal
- Updated main page screenshot to reflect new VFO controls layout.

## 2026-04-06 - v0.7.5

### Added

- **VFO controls panel** — new two-column controls section alongside the band buttons for both VFO A and VFO B:
  - **AGC** — OFF / FAST / MID / SLOW / AUTO
  - **IPO/AMP** — IPO / AMP1 / AMP2
  - **ATT** (Attenuator) — OFF / 6 dB / 12 dB / 18 dB
  - **NR** (Noise Reduction) — OFF / NR1 / NR2
  - **Auto Notch** — OFF / ON
  - **Man Notch** (Manual Notch) — OFF / ON
- All six controls are **fully two-way**: changes made on the radio front panel are reflected in the app automatically via CAT AI mode.
- Control values are **persisted** and restored on startup.
- **Buy Me a Coffee** donate button added to the toolbar (PayPal).

### Changed

- Frequency display moved below the S-meter/band buttons row to free up horizontal space for the new controls panel.
- VFO controls layout uses a compact two-column grid with bold labels and values.
- Selects return to normal appearance immediately after a value is changed (no lingering highlight).

## 2026-04-06 - v0.7.4

### Changed

- Minor fixes and improvements


## 2026-04-05 - v0.7.2

### Changed

- Refactor frontend: consolidate SignalR handlers and add orchestrators layer
- Release script works


## 2026-04-01 - Major Rewrite Foundation

This release marks a near-complete rewrite of the application.

### Changed

- Front-end architecture migrated to ES module-based structure.
- Gauge rendering moved to class/factory modules for clearer extension points.
- UI behavior split into focused modules to reduce monolithic script complexity.

### Improved

- Clearer separation between CAT polling, UI rendering, and calibration logic.
- Better maintainability for adding new controls and gauges.
- Lower risk of regressions when updating individual UI features.

## 2026-04-03 - Meter and Calibration Updates

### Added

- New gauges: Compression, IDD, and VDD.
- Full multi-gauge calibration editor page with per-gauge cards.
- Per-gauge Save buttons in addition to global Save Calibration.
- TX control button on the Meter Calibration page.

### Changed

- Lower-row gauge order updated to: SWR, Power, Compression, ALC, Temp, IDD, VDD.
- Calibration schema normalized to use `Radio` point values consistently.
- Calibration storage routing now supports:
	- Development save target: `wwwroot/calibration.default.json`
	- User save target: `%APPDATA%\\MM5AGM\\FTdx101\\WebApp\\calibration.user.json`

### Fixed

- IDD meter polling corrected to dedicated CAT command path.
- Power display rounding now uses integer output (no decimal noise).
- Gauge title/value width stability improved to prevent label width jumping.
- Compression/ALC behavior aligned to TX state to reduce idle-mode jumping.
- AF Gain confirmation tolerance and timeout adjusted to reduce false revert alerts.


