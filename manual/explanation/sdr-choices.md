# Choosing an SDR

## Why two SDRplay RSPs instead of one RSPduo?

The dual-SDR support in YWC (v2.3.0+) is designed for two completely separate receivers — typically two SDRplay RSPs, one wired to each of the FTdx101MP/D's IF OUT sockets. You might assume an **RSPduo** (two tuners in one box) would be the natural pick. Three reasons it isn't:

1. **Bandwidth.** A single **RSP1B** can sample up to **10 MHz** of spectrum at once — wide enough to display the full 9 MHz IF in one shot if you wanted to. An RSPduo in dual-tuner mode is limited to roughly **2 MHz total shared** between its two tuners, so each side gets ~1 MHz at best.
2. **Cost.** At UK retail prices (mid-2026): RSPduo around **£240**, RSP1B around **£125**. Two RSP1Bs come in at roughly the same total cost as one RSPduo, with double the bandwidth and full independence.
3. **My own setup was "I had an old RSP1 sitting unused".** Adding a second SDR meant buying just one new RSP1B (£125) rather than a £240 RSPduo. That happens to be a common situation for hams who've upgraded their SDRplay receivers over the years — chances are there's an RSP1 or RSP2 in a drawer that can serve VFO B perfectly well.

If you already own an RSPduo it will still work. It is listed twice in the SDR device list — **SDRplay RSPduo (serial) — Tuner 1** and **— Tuner 2** — because the RSPduo has two separate antenna sockets, and I have to tell the SDRplay service which one to stream from before it will hand the device over. Pick the entry matching the socket the IF cable is plugged into: **Tuner 1** is the 50 Ω SMA socket, **Tuner 2** the second SMA socket (the Hi-Z port is not used). Set that entry as the VFO A SDR and leave VFO B as *(none)*. The dual-tuner mode that lets one RSPduo serve both VFOs is not yet implemented.

If the spectrum shows a flat ripple of noise that never follows the radio, the wrong tuner is selected — swap to the other entry.

## Why not use a £25 RTL-SDR dongle instead of an RSPplay?

RTL-SDR dongles are supported via SoapySDR and will function — but for a serious HF setup, an SDRplay RSP1B is a significant step up:

- **Bit depth:** RTL-SDR is 8-bit. The original SDRplay RSP1 is 12-bit (about 24 dB more dynamic range); the RSP1A, RSP1B and later are 14-bit (about 36 dB more). Weak signals next to a strong neighbour are far easier to see.
- **HF coverage:** Most RTL-SDR dongles need a separate upconverter to receive HF. RSPs cover 1 kHz to 2 GHz natively.
- **Front-end filtering:** RSPs have selectable bandpass filters; dongles have essentially none. With a kilowatt-class transmitter on the next band, a dongle will overload long before an RSP does.
- **Clock stability:** the RSP1A, RSP1B and later use a TCXO (the original RSP1 has a plain crystal, which the *SDR frequency trim* setting corrects). Cheap dongles drift visibly during warm-up — a spectrum centred on the 9 MHz IF will appear to slide sideways for the first ten minutes after power-on.

For casual VHF/UHF listening an RTL-SDR is fine. For a permanent HF-band-monitoring setup the RSP is the better tool.
