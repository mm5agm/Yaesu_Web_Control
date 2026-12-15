# How YWC works

## Three parts

1. **The host.** A small program on the PC the radio is plugged into. On Windows it sits in the system tray by the clock; on a Mac it's in the menu bar; on Linux and a Raspberry Pi it runs in Docker. It is the only thing that talks to the radio.
2. **The radio.** The host talks to it over the USB cable (or a serial cable on older radios) using the radio's CAT commands: it reads the frequency, mode and meters many times a second and sends your changes.
3. **The browser.** Every YWC page is a web page served by the host. Open it on the same PC, on a tablet, a phone or another computer on your network. Several browsers can be open at once and they all stay in step.

Turn the radio's dial and every open page follows within a fraction of a second. Click a key on a page and the radio follows.

## No internet needed

All three parts are on your own PC and network. YWC works on a shack computer that has never been online, and so does this manual, which is built into it. Only two things reach out to the internet, and neither is required: the DX cluster spot feed, which is off until you switch it on, and the check for a new version.

## Sharing the radio with other programs

The radio has one CAT port, and only one program can open it. So YWC opens it, and other programs talk to YWC instead of to the radio:

- **WSJT-X, JTDX, GridTracker and most loggers** use YWC's built-in Hamlib server (**NET rigctl**, port 4532), as if YWC were the radio.
- **N1MM Logger+** uses its own CAT port on YWC (4535).
- **Log4OM, HRD Logbook, N3FJP and DXKeeper** have their own connections, described on their how-to pages.

That is why the [how-to guides](../how-to/other-programs.md) ask you to point each program at YWC rather than at the radio's COM port.

## The spectrum

The radio's CAT can't send a full-speed spectrum, so YWC's spectrum and waterfall come from one of:

- an **SDR** on the radio's IF output (Windows only), one per receiver on an FTdx101;
- the **radio's own scope** over the USB lead (FT-710) or from a small board on the ACC socket (FTdx101MP and FTdx101D);
- the **Audio Waterfall**, from the radio's receive audio, which works on every radio.

See [Choosing an SDR](sdr-choices.md) and the [Spectrum display](../reference/spectrum.md) reference.

## What YWC won't do on its own

YWC never transmits by itself. It keys the radio only when you press a transmit control, or when a program you've connected (WSJT-X, a logger, a CW macro) asks it to.
