# The FTX-1

*New in v2.5.8-pre2.* I don't have an FTX-1, so this is built from its CAT manual. One owner has tried it on a real radio so far, and is still checking the VFO B S-meter. If you have one, please try it and say how it goes on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

## Setting it up

1. The radio needs **MAIN firmware 1.08 or later**. Earlier versions have no CAT control.
2. Connect the USB cable. The radio adds more than one COM port. Use the **Enhanced** one, which is the radio's **CAT-1** port.
3. In YWC's **Settings**, set **Radio Model** to **FTX-1**, **Serial Port** to the Enhanced port, and **Baud Rate** to the radio's **CAT-1 RATE**, which is 38400 unless you changed it.
4. Press **Test Connection**, then save.

Try transmitting into a dummy load first, at low power.

If you had been using YWC with the model set to FTdx10, change it to FTX-1.

## What works

- **Both receivers.** VFO A is MAIN and VFO B is SUB. Each has its own frequency, mode, S-meter, gains, width, shift, notch, noise blanker and noise reduction.
- **HF, 6 m, 2 m and 70 cm**, with band buttons for each.
- **Modes** include **C4FM-DN** and **C4FM-VW**.
- **Power.** With the SPA-1 amplifier, 5 to 100 W, and up to 50 W on 2 m and 70 cm. YWC asks the radio whether the amplifier is fitted. With the field head alone, it sends no more than 10 W, whatever the slider says.
- **Split** sets the transmitter to SUB.
- **Memories** can be imported from the radio.

## What's different on this radio

| Control | On the FTX-1 |
|---|---|
| Attenuator | On or off only |
| Preamp | AMP2 is for HF and 6 m. On 2 m and 70 cm there is one preamp, so YWC sends AMP1 |
| NB and NR level | 1 to 10. A higher setting is sent as 10 |
| Roofing filter, antenna selector, PA temperature | Not shown, because the radio has no CAT command for them |

## What doesn't work yet

- **Writing memories to the radio.** The button is hidden. Your radio's channels are never changed by YWC.
- **Saving the radio's menu and front panel settings to a file.**
- **The Audio Filter popout** (LCUT and HCUT). Its controls are greyed out.
- **Recording the radio's own voice messages from YWC.** Record them on the radio. For the messages kept on [this computer](../how-to/voice-keyer.md), set the mode's transmit audio source to USB on the radio yourself.

YWC sends the FTX-1 only the commands I've checked against its CAT manual. Owners have reported that a few commands can lock the radio up or key the wrong side, and YWC never sends those.

## What I'd like to know

- Do both frequencies and modes follow the radio, on HF and on 2 m or 70 cm?
- Do memories imported from 2 m and 70 cm have the right frequency?
- Does the power slider match the radio's own setting?
- Do the S-meters on MAIN and SUB both move?

If something is wrong, send the log from the **Diagnostics** page: [how to send a log](../how-to/send-a-log.md).
