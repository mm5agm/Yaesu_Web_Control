# The FTX-1

*New in v2.5.8-pre2.* I don't have an FTX-1, so this is built from its CAT manual. One owner has tried it on a real radio so far. Frequencies, modes, width, noise blanker, noise reduction, memory import, the power slider, the CW keyer and the CW decoder all worked. The VFO B S-meter needs v2.5.8-pre10 or later, where the owner found that both S-meters match the radio's in dual receive. From v2.5.8-pre11 each VFO's [Filter Function Display](receive-transmit.md) shows its own receiver's signals: with SUB's RF gain turned right down, only VFO B's meter and displays go quiet. If you have one, please try it and say how it goes on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

## Setting it up

1. The radio needs **MAIN firmware 1.08 or later**. Earlier versions have no CAT control.
2. Connect the USB cable. The radio adds more than one COM port. Use the **Enhanced** one, which is the radio's **CAT-1** port.
3. In YWC's **Settings**, set **Radio Model** to **FTX-1**, **Serial Port** to the Enhanced port, and **Baud Rate** to the radio's **CAT-1 RATE**, which is 38400 unless you changed it.
4. Press **Test Connection**, then save.

Try transmitting into a dummy load first, at low power.

If you had been using YWC with the model set to FTdx10, change it to FTX-1.

## What works

- **Both receivers.** VFO A is MAIN and VFO B is SUB. Each has its own frequency, mode, S-meter, gains, width, shift, notch, noise blanker and noise reduction.
- **In single receive**, or with both sides on HF bands, VFO B's S-meter reads 0 and its graph stops, as on the radio.
- **HF, 6 m, 2 m and 70 cm**, with band buttons for each.
- **Modes** include **C4FM-DN** and **C4FM-VW**.
- **Power.** With the SPA-1 amplifier, 5 to 100 W, and up to 50 W on 2 m and 70 cm. YWC asks the radio whether the amplifier is fitted. With the field head alone, it sends no more than 10 W, whatever the slider says.
- **Changing between MAIN and SUB**, when the radio is in dual receive. The transmitter moves to the side you pick. See [MAIN, SUB and split](#main-sub-and-split).
- **Memories** can be imported from the radio.

## MAIN, SUB and split

!!! warning "Use v2.5.8-pre6 or later with an FTX-1"
    In v2.5.8-pre2 to pre5, changing between MAIN and SUB, or pressing Split, could make the radio start transmitting by itself.

Another program's author found, on a real FTX-1, that the radio can start transmitting by itself while its side or its split is being changed. So YWC is careful here:

- **In dual receive**, YWC changes the side and the transmitter together, in the order reported to be safe, so you never listen on SUB with the transmitter left on MAIN.
- **In single receive**, YWC doesn't change sides. It shows a message instead. Switch the radio to dual receive, or change sides on the radio.
- **Split is set on the radio only.** The Split keys in YWC are greyed out or not shown. If you set split on the radio, YWC shows it.
- **If the radio starts transmitting within a second and a half of YWC changing sides**, and you didn't ask for it, YWC tells it to stop.

I haven't been able to test this on a real FTX-1. Use a dummy load and low power the first time you change sides from YWC.

## What's different on this radio

| Control | On the FTX-1 |
|---|---|
| Attenuator | On or off only |
| Preamp | AMP2 is for HF and 6 m. On 2 m and 70 cm there is one preamp, so YWC sends AMP1 |
| NB and NR level | 1 to 10. A higher setting is sent as 10 |
| Roofing filter, antenna selector, PA temperature | Not shown, because the radio has no CAT command for them |

## What doesn't work yet

- **Setting split from YWC.** Set it on the radio.
- **Writing memories to the radio.** The button is hidden. Your radio's channels are never changed by YWC.
- **Saving the radio's menu and front panel settings to a file.**
- **The Audio Filter popout** (LCUT and HCUT). Its controls are greyed out.
- **Recording the radio's own voice messages from YWC.** Record them on the radio. For the messages kept on [this computer](../how-to/voice-keyer.md), set the mode's transmit audio source to USB on the radio yourself.

YWC sends the FTX-1 only the commands I've checked against its CAT manual. Owners have reported that a few commands can lock the radio up, or start it transmitting if they are sent in the wrong order. YWC leaves those out, or sends them only in the order that is reported to be safe.

## What I'd like to know

- Do both frequencies and modes follow the radio, on HF and on 2 m or 70 cm?
- Do memories imported from 2 m and 70 cm have the right frequency?
- Does the power slider match the radio's own setting?
- In dual receive, into a dummy load, does changing between MAIN and SUB in YWC work without the radio transmitting?

If something is wrong, send the log from the **Diagnostics** page: [how to send a log](../how-to/send-a-log.md).
