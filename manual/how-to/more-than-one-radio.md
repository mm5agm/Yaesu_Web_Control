# Use more than one radio

*Changed in v2.5.8-pre36.*

You can set up Yaesu Web Control for as many radios as you have, but **only one copy of Yaesu Web Control or Icom Web Control can run at a time**. With two running, two transmitters could be on at once, and that can destroy a radio.

Each radio can have a **profile**: its own settings, memories, logs and recordings. You start the program with the profile's name, as you do in WSJT-X.

!!! danger "Transmitting on one radio can destroy the receiver of another"
    Power from one radio can get into the others through their aerials, even when only one radio is connected to the PC. YWC and IWC can't detect or prevent that.

    - Never join two radios to one aerial with a plain T or splitter. Use a switch that disconnects the radio not in use, or a proper transmit/receive changeover unit.
    - Separate aerials close together can also pass enough power to do damage.
    - If you are not sure, disconnect the aerial from the radio you are not using.

## Add a radio

Leave your first radio as it is: with no name, everything stays where it has always been. On Windows, for each other radio:

1. Open **Settings**, on the PC that runs YWC, and find **Radios on this PC** on the **Overview** tab.
2. Type a name for the radio, for example *FT-991A*, and click **Add radio**. A shortcut called *Yaesu Web Control (FT-991A)* appears on the desktop.
3. Double-click the shortcut. YWC asks whether to close the copy that is running: see [Change to another radio](#change-to-another-radio).
4. The first time, a page asks what to copy from a radio you have already set up. Tick what you want and click **Copy and continue**, or click **Start with nothing**.
5. The setup wizard then asks for the radio and its port.

The name can have up to 40 letters, digits, spaces, hyphens, underscores and full stops. It is shown in the browser tab, in the icon by the clock and in the name of a backup file. **Restart** in Settings comes back to the same profile.

**Radios on this PC** also lists the radios you have set up, and makes a shortcut again if you have lost one. A new radio joins the list once it has been set up.

### What can be copied

Copying doesn't change the other radio's settings. These are ticked to start with:

- Callsign, locator and band plan
- DX spots and Reverse Beacon Network
- Loggers and other programs
- Colours, layout and screen choices, CW messages and button labels
- Voice control and accessibility
- Rotator

These are not, so tick them only if they suit the new radio:

- **Memories and memory banks**: some channels may not suit it.
- **CAT buttons**: commands differ between radios, and some may transmit. Check each one before you use it.

These are never copied:

- anything that belongs to one radio: its model, port and network address, sound devices, spectrum and meter settings, and its CW and RTTY setup;
- passwords, access from other computers and voice keyer messages;
- a high SWR stop that you have switched off. It is on for a new radio, at the SWR you chose for the other one.

!!! tip "If you start WSJT-X from YWC"
    Its command line is copied with **Loggers and other programs**. If it has a `--rig-name` in it, that is still the other radio's: change it in Settings.

If you close the page without choosing, YWC closes and nothing is saved. The page asks again next time.

### Without the shortcut button

On macOS and Linux, or to make your own shortcut, start YWC with `--rig-name=` and a name:

```
"C:\Program Files\MM5AGM\Yaesu Web Control\Yaesu_Web_Control.exe" --rig-name=FT-991A
```

Put quotes round a name with a space in it: `--rig-name="FTDX10 shack"`. `-r FT-991A` works too. You can add a page name as well, for example `--rig-name=FT-991A rtty-contest`.

### Where the files are

A profile's files are in a folder of their own beside the usual one: `%APPDATA%\MM5AGM\Yaesu Web Control - FT-991A`. Deleting a shortcut doesn't delete them.

## Change to another radio

1. Start the shortcut for the radio you want.
2. A red window warns you that another copy is running, and asks which one you want.
3. Click **Close it and start ...**. The running copy stops transmitting and closes, and then the new one starts. The old one's pages close too. If your browser won't let a page close itself, it says the app has closed, and you can close it yourself.

**Keep ...** leaves the running copy as it was, and opens its page if you don't already have it open. Closing the red window does the same.

It works the same way between Yaesu Web Control and Icom Web Control, and if you start the same radio twice.

Check that WSJT-X, your logger and your other programs are set for the radio you are about to use. YWC doesn't change them.

If the running copy doesn't close within 15 seconds, it is ended and you are told to **check that its radio isn't transmitting**. If it is an older version, or belongs to someone else signed in to the PC, YWC can't close it: close it yourself, with **Exit** on its icon by the clock.

## What this can't stop

- The aerial danger above: a radio that no program is using is still on its aerial.
- The radio's own microphone, key, foot switch and TUNE button, and VOX or break-in that is switched on in the radio.
- Another program connected straight to a radio on its own COM port.
- YWC or IWC on another PC or in Docker. **Containers can't see each other.**

There is a second safeguard. If two copies ever do have a radio connected at the same time, neither will transmit, and every page shows **RECEIVE ONLY: more than one radio is connected**. Close one of them. If YWC says it **couldn't check whether another radio is connected**, it won't transmit either: the message names a folder that YWC must be able to write to.

Some radios have a setting of their own that blocks transmitting. The manuals describe **TX Inhibit** on the IC-7300, IC-7300 MkII and IC-7610, **PTT Lock** on the IC-705, and **TX INHIBIT** on the FT-710 and FTX-1. See your radio's manual for where it is. YWC doesn't set it for you. I have tried only the IC-7300 MkII's, which Icom Web Control can set when it closes.

!!! note "What has been tried"
    Changing between copies, and copying settings to a new radio, on Windows with simulated radios. Not yet with real radios, and not on macOS or Linux.
