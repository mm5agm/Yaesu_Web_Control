# FT-847, FT-817, FT-818, FT-857 and FT-897

## The FT-847

*New, and not yet tested on a real FT-847.* It was built from the FT-847 operating manual. If you have one, please try it and tell me on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

The FT-847 is older than the other radios here. Its CAT can set and read the main VFO's frequency and mode, read the S-meter and the power meter, and see whether the radio is transmitting. It can't read or set anything else: no AF or RF gain, AGC, filters, noise blanker, clarifier, split, power, keyer or memories over CAT. So when **Radio Model** is **FT-847**, YWC hides those controls on every page (Classic, Flex UI, the Radio panel and RTTY Contest) and shows only what works.

What still works in full is everything YWC does on the computer itself: the spectrum and waterfall from an SDR, the CW reader, the RTTY tuner, DX spots, voice control and YWC's own memories. **VFO B** is kept in YWC only, because the radio's sub VFO isn't on its CAT.

**Setting it up**

- Use the radio's **CAT** socket on the back, with a **null-modem** serial cable (or a USB serial adapter and a null-modem cable).
- Set **Baud Rate** in YWC to match the radio's **menu 37 (CAT RATE)**. The radio's default is 4800.
- YWC never raises DTR or RTS on the FT-847's port.
- YWC does not key the FT-847 over CAT. Key it as you do now, with your PTT switch, footswitch or VOX.

The FT-847 doesn't tell the computer when you turn the knob, so YWC asks it for the frequency and mode a few times a second. Some very early FT-847s don't answer these questions at all; if the frequency never appears in YWC, please say so on Discussions with your serial number.

## The FT-817, FT-818, FT-857 and FT-897

*New in v2.5.6-pre10, and not yet tested on a real radio.* They were built from the radios' operating manuals. If you have one, please try it and tell me on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

These radios use the same older CAT as the FT-847, so YWC treats them the same way: it sets and reads the frequency and mode, reads the S-meter and the power meter, and sees whether the radio is transmitting. Controls their CAT can't reach aren't shown at all: the receive knobs and keys (AGC, NB, ATT, IPO, DNR, notch and so on), the clarifier, the VFO keys (A▸B, A⇄B, SPLIT and the rest) and every meter except PO. You get VFO A and B on all four; see below. Pick **FT-817** (for the FT-817 and FT-817ND), **FT-818**, **FT-857** (for the FT-857 and FT-857D) or **FT-897** (for the FT-897 and FT-897D) as the **Radio Model**.

- **Data modes.** DATA, RTTY and PSK go out in the radio's **DIG** mode. Choose the kind of DIG mode (USER-U, USER-L, RTTY and so on) in the radio's own menu. DATA-FM goes out as **PKT**.
- **FM-N** is on the FT-857 and FT-897 only. On the FT-817 and FT-818, FM-N goes out as FM.
- **The meters** on these radios have fewer steps than the FT-847's, so the S-meter and power meter move in bigger jumps. On the FT-817 and FT-818, YWC reads the power the way Hamlib does, and the PO meter on the Radio page reads 0 to 5 W (FT-818: 0 to 6 W) instead of 0 to 200 W *(v2.5.6-pre24)*.
- **Power on the FT-857 and FT-897** *(v2.5.8-pre1)*. The PO meter starts from Hamlib's table for the FT-857, in which the radio's eight steps are 0 to 100 W. That is for HF and 6 m. The radio puts out less on 2 m and 70 cm for the same steps, so the watts read high there. If your meter reads wrong, put your own figures in on the [Calibration](../how-to/calibrate-meters.md) page.
- **FT-857 and FT-897: if YWC can't tell which VFO the radio is on.** Some of these radios may not show it. YWC checks the first time it swaps VFOs. If the radio doesn't show the swap, YWC swaps back and shows one VFO, labelled A, which is whichever VFO the radio is on. VFO B is then just a frequency YWC remembers.
- **Front-panel lock.** On these radios the CAT commands that switch CAT on and off on the FT-847 lock and unlock the front panel instead. YWC never sends them.
- **VFO A and B** *(FT-817 and FT-818 from v2.5.6-pre12; FT-857 and FT-897 from v2.5.8-pre1, not yet tested on a real radio)*. The radio's manual has no command that says which VFO it's on, but the radio keeps it in its own memory, and YWC reads it from there. Hamlib has read it the same way for years. So the Radio page shows **VFO-A** and **VFO-B**, and the **VFO A / B** key swaps between them, as the radio's own A/B key does. If you press A/B on the radio, YWC follows. The VFO the radio is on is live. The other one shows the frequency and mode it had when the radio was last on it, so YWC swaps to it and back once when it connects, to fill it in. The **Home** page shows both VFOs too, with a frame round the one the radio is on, and its **RX A / B** keys swap between them *(new in v2.5.6-pre26)*. A band key, frequency or mode for the VFO the radio isn't on swaps to that VFO, sets it and swaps back, as Hamlib does, so the radio stays on the VFO it was on *(new in v2.5.6-pre26)*. YWC never swaps while you're transmitting. YWC only ever reads the radio's memory; it never writes to it..

**Setting it up**

- **FT-817 and FT-818:** the CAT cable (a CT-62 or similar) goes in the **ACC** jack. Set **Baud Rate** in YWC to match **menu 14 (CAT RATE)**. The radio's default is 4800.
- **FT-857 and FT-897:** the CAT cable goes in the **CAT/LINEAR** jack. Set **Baud Rate** to match **menu 019 (CAT RATE)**, default 4800, and set **menu 020 (CAT/LIN/TUN)** to **CAT**.
- YWC never raises DTR or RTS on these radios' ports, and does not key them over CAT. Key them as you do now, with your PTT switch, footswitch or VOX.
- YWC doesn't switch these radios on or off.
