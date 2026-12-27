# Use more than one radio

*New in v2.5.8-pre34.*

You can run Yaesu Web Control and Icom Web Control on the same PC, each with its own radio. **Both can listen, but neither can transmit while both radios are connected.** Before this version nothing stopped both from transmitting.

You can run only one copy of YWC at a time, so for now this means one Yaesu and one Icom.

!!! danger "Transmitting on one radio can destroy the receiver of another"
    Power from one radio can get into the others through their aerials, even when only one radio is connected to the PC. YWC and IWC can't detect or prevent that.

    - Never join two radios to one aerial with a plain T or splitter. Use a switch that disconnects the radio not in use, or a proper transmit/receive changeover unit.
    - Separate aerials close together can also pass enough power to do damage.
    - If you are not sure, disconnect the aerial from the radio you are not using.

## What you see

While both radios are connected, every page in both apps shows a red box, **RECEIVE ONLY: more than one radio is connected**, with the name of the other radio. **Make this small** shrinks it to one line at the bottom. It comes back in full when you open a page or connect another radio.

Everything on receive works as usual in both apps.

These are refused, with a message saying why:

- TX, TUNE, and switching VOX on;
- CW text, CW memories and the CW paddle;
- voice messages and the Remote Audio microphone;
- transmit requests from WSJT-X and any other program that works through YWC.

If one radio is already transmitting when the second one connects, it is put back to receive.

## To transmit

1. Disconnect the radio in the other app, or close that app. To disconnect, click the **CI-V** light on the Radio page, or the green **Connected** button on the Classic page.
2. Check that the red box has gone.
3. Check that WSJT-X, your logger and your other programs are set for the radio you are about to use. YWC doesn't change them.

Connecting the second radio again makes both receive only again.

If YWC says it **couldn't check whether another radio is connected**, it won't transmit. The message names a folder that YWC must be able to write to.

## What this can't stop

- The radio's own microphone, key, foot switch and TUNE button.
- VOX or break-in that was already switched on in the radio.
- A program connected straight to a radio on its own COM port.
- A copy of YWC or IWC older than this feature.
- Radios on another PC, in Docker, or run by someone else signed in to the same PC.

Some radios have a setting of their own that blocks transmitting, which also covers some of these. The manuals describe **TX Inhibit** on the IC-7300, IC-7300 MkII and IC-7610, **PTT Lock** on the IC-705, and **TX INHIBIT** on the FT-710 and FTX-1. See your radio's manual for where it is. YWC doesn't set it for you, and I haven't tried any of them.

## WSJT-X and loggers

Both apps use the same port, 4532, for WSJT-X and other Hamlib programs, and only one can have it. **The app you start first gets it**, so WSJT-X works with that app's radio. If Icom Web Control has it, YWC tries again every 2 seconds and takes it once Icom Web Control closes.

!!! note "What has been tried"
    One copy of each app, with simulated radios. Not yet two real radios.
