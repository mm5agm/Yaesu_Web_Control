
# Yaesu Web Control

![Latest release](https://img.shields.io/badge/Latest%20release-v2.5.7-blue?style=flat-square)
![Downloads](https://img.shields.io/github/downloads/mm5agm/Yaesu_Web_Control/latest/Yaesu_Web_Control_Setup.exe?label=Downloads&style=flat-square)
![Licence](https://img.shields.io/badge/Licence-GPL--3.0-blue?style=flat-square)

Yaesu Web Control (YWC) runs a Yaesu HF transceiver from a browser on your PC, tablet or phone: frequency, mode, meters, a live spectrum and waterfall, CW, RTTY, DX spots and voice control. It is free and open source, and it runs on your own PC or Raspberry Pi with no account and no cloud service.

**[Download the latest installer](https://github.com/mm5agm/Yaesu_Web_Control/releases/latest)** | **[Quick start](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/quick-start.html)** | [User manual](https://mm5agm.co.uk/Yaesu_Web_Control/) | [Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) | [Website](https://mm5agm.co.uk) | [Facebook group](https://www.facebook.com/groups/yaesuicomwebcontrol)

![The Radio panel on an FTdx101MP, with an SDR spectrum and waterfall for Main and Sub](pictures/Radio_Panel.png)

## Why this application exists

I wrote YWC because I can't see the FTdx101MP's controls without using a magnifying glass. The Classic page was written specifically with partially sighted operators in mind, so that they can operate the radio with a screen reader and voice control. Everything else has grown from there.

![The Classic page: meters, the radio's screen over HDMI with its scope controls and each receiver's audio scope from the ACC board, a spectrum and waterfall for each receiver with the FT8 signals, and a card for each VFO](pictures/Classic.png)

## What it does

**Four views of the radio**

New to YWC? Start on the **Radio panel**, or on **Classic** if you use a screen reader or voice control. The other two are optional. The [Quick start](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/quick-start.html) takes you from install to the first page.

- **[Classic](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html)**: everything on one page, made for [NVDA and Windows Narrator](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html), with [voice control](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html), [spoken announcements](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#voice-announcements), High Contrast mode and labels you can rename in any language.
- **[Radio panel](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html)**: laid out like the front of the radio, with working keys, knobs and a main dial, in several themes.
- **[Experimental UI](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#experimental-ui)**: a workspace of dockable panels, by Fabio Valente (CR7CDC).
- **[RTTY Contest](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty-contest.html)**: only what a contest RTTY operator uses, on one screen. *Still being tested.*

**See the band**

- **[SDR spectrum and waterfall](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#sdr-spectrum-display)** from an SDR on the radio's IF output, one per receiver on an FTdx101. Spans run from 1 kHz to 2 MHz, the IF passband is drawn on the trace, and a click tunes to the signal. Please read the [SDR safety warning](#sdr-safety) first. **The FT-710 needs no SDR:** it can [send its own scope over the USB lead](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#ft-710-the-radios-own-scope-no-sdr-needed-experimental). **Nor does the FTdx101MP or FTdx101D:** a small ESP32-S3 board on the rear ACC socket [brings in the radio's own Main and Sub scope](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental), with **Refine** to settle the noise floor so weak signals stand out. *Experimental, and Windows only.*
- **[Sharp look](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html)** for every spectrum, the default: a crisp thin trace and a waterfall that shows far more. **Classic**, the smoothed trace, is a click away. The very faintest traces stand out a little better there, so try it when you're hunting weak DX.
- **[Radio Display](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html)**: the radio's own screen in the browser, captured from its DVI-D socket with an HDMI-to-USB stick. Click a signal to tune to it, and click the readouts and soft-buttons, with the radio's [scope controls](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#cat-scope-controls) beside it. By Fabio. Please read the [DVI-D safety warning](#dvi-d-safety) first, and set the radio's EXT MONITOR PIXEL menu to 800x600.
- **[DX spots](https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-spots-list)** on the spectrum, and a [watch list](https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-watch-panel) that alerts you when a callsign or prefix appears.

**Operate**

- **[CW Reader](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html)** prints the Morse in the radio's receive audio as text, with no extra hardware. On a strong, clean signal it is close to perfect. On a marginal one it prints plausible rubbish, and the status line says what it is actually hearing.
- **[CW Send](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html)**: type a line, press Enter, and the radio keys it. Only the CAT cable is needed.
- **[CW Paddle](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html)** sends from your own paddle when the radio is somewhere else, through a HaliKey MIDI or an ESP32-S3 board and three wires. *Still being tested.*
- **[RTTY tuner](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html)**: a crossed-ellipse tuning scope and text decode. RTTY is receive only: transmit from your logger, or from MMTTY.
- **[Remote Audio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html)**: receive audio in the browser's speakers, and the browser's microphone into the radio. By Fabio. For your own network or a VPN.
- **[FT8 Tiles](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html)**: work FT8 with one click per large tile, for a switch, eye gaze or voice. Made with and for Mike 2E0UMF.
- **[Loggers](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/other-programs.html)**: Log4OM, N1MM Logger+, Ham Radio Deluxe Logbook, N3FJP and DXKeeper follow the radio with no COM port splitter.
- **[Rotator](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/rotator.html)**: turn the beam from a bearing, a callsign or the [Spot Map](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spot-map.html), through a Yaesu GS-232 controller.
- **[Voice control](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html)**: hold the mic button and say the band, mode or frequency. Recognition runs locally, with no cloud service. Windows only.
- **[Memory banks](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html)** with ADIF import, **[pop-out windows](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#pop-out-windows)** for a second monitor, and **[WSJT-X, Log4OM, JTAlert and GridTracker](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/other-programs.html)** alongside.


![The Radio Display: the radio's TFT captured over HDMI, with the scope controls docked beside it. Open in their MULTI group are the Main and Sub audio scopes from the ACC board: the AF-FFT from 0 to 4 kHz above an audio waterfall of the FT8 signals.](pictures/Radio_Display_Docked.png)

## Release Notes

**v2.5.7 connects your logger and your rotator, and is safer to leave running.** Ham Radio Deluxe Logbook, N3FJP, DXKeeper and SpotCollector follow the radio with no COM port splitter. YWC turns a rotator through a GS-232 controller, and transmit turns itself off if the page goes away. A setup wizard gets you started, the Radio panel works with a screen reader, FT8 Tiles is in every menu, and there is a new user manual you can search.

[All of v2.5.7](RELEASE_HISTORY.md#2026-12-15---v257) | [Every earlier version](RELEASE_HISTORY.md) | [Installers](https://github.com/mm5agm/Yaesu_Web_Control/releases)

## Supported transceivers

| Transceiver | Power | Receivers | Notes |
|-------------|-------|-----------|-------|
| FTdx101MP | 200 W | Dual | All features supported |
| FTdx101D | 100 W | Dual | All features supported |
| FTdx10 | 100 W | Single | Two VFOs; no rear-panel IF output for spectrum |
| FT-710 | 100 W | Single | Two VFOs; no rear-panel IF output, but can show its own scope over USB with no SDR (experimental) |
| FTDX3000 | 100 W | Single | Two VFOs; no memory tag (MT) command |
| FTDX1200 | 100 W (25 W AM) | Single | New, built from the CAT manual, testers wanted; ANT 1 and 2, no IF output |
| FT-991A | 100 W (50 W on 2 m / 70 cm) | Single | HF + 6 m + 2 m + 70 cm; C4FM; new in v2.5.3 — built from the 991A's CAT manual and still being tested on a real radio |
| FTX-1 | 100 W (50 W on 2 m / 70 cm; 10 W with the field head alone) | Dual | HF + 6 m + 2 m + 70 cm; C4FM; needs MAIN firmware 1.08 or later. New in v2.5.8-pre2, built from the FTX-1's CAT manual and not yet tested on a real radio, testers wanted — see [the FTX-1 notes](https://mm5agm.co.uk/Yaesu_Web_Control/reference/ftx-1.html) |
| FT-847 | 100 W (50 W on 2 m / 70 cm) | Single | HF + 6 m + 2 m + 70 cm; its older CAT reaches frequency, mode, the S-meter and the power meter only, so YWC hides the other controls. New, built from the FT-847 manual and not yet tested on a real radio — see [the FT-847 notes](https://mm5agm.co.uk/Yaesu_Web_Control/reference/older-radios.html#the-ft-847) |
| FT-817 / FT-818 | 5 W (FT-818: 6 W) | Single | HF + 6 m + 2 m + 70 cm; the same older CAT as the FT-847: frequency, mode and meters only. New in v2.5.6-pre10, built from the manuals and not yet tested on a real radio — see [the FT-817, FT-818, FT-857 and FT-897 notes](https://mm5agm.co.uk/Yaesu_Web_Control/reference/older-radios.html#the-ft-817-ft-818-ft-857-and-ft-897) |
| FT-857 / FT-897 | 100 W (50 W on 2 m, 20 W on 70 cm) | Single | HF + 6 m + 2 m + 70 cm; the same older CAT: frequency, mode and meters only. New in v2.5.6-pre10, not yet tested on a real radio |
| FTDX5000MP | 200 W | Dual | New — available to test; power meter calibration still being refined |
| FTDX5000D | 200 W | Dual | New — available to test; power meter calibration still being refined |

I own and test on the **FTdx101MP**. The other models are built from Yaesu's published CAT documentation and confirmed by the people who own them.

**If your Yaesu isn't listed, I'll gladly add it, and all it takes from you is ordinary operating, not programming.** Use your radio normally with YWC and tell me what happens on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions). Now and then I may ask you to try a pre-release, or to send a log: the Diagnostics page has **Start fresh test log** and **Download test log** for that.

## Platforms

- **Windows 10/11:** the installer, with everything in it.
- **macOS:** a DMG for Apple Silicon or Intel, with no SDR spectrum or voice control. It isn't notarized, so the first time, right-click it and choose **Open**.
- **Linux and Raspberry Pi:** from source, or the Docker image `ghcr.io/mm5agm/yaesu_web_control`, with no SDR spectrum or voice control.

If the radio's ports don't appear, or Test Connection gets no reply, on Windows or macOS, install the [Silicon Labs CP210x driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and reboot. Linux already has it.

The full comparison is in [the manual](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/introduction.html), and build commands are in [docs/BUILDING.md](docs/BUILDING.md).

## ⚠️ Windows Security Warnings on First Install

The installer is not code-signed, so Windows and antivirus tools may warn about it or block it. It is built by GitHub Actions from the source in this repository, and the release page shows a SHA-256 digest for each file that you can compare with `Get-FileHash`.

- **Defender says "This program is dangerous":** a false positive. Open **Windows Security → Protection history**, click the entry and choose **Actions → Allow on device**, not just Restore. Then download again, or start YWC again.
- **Norton or another antivirus flags it:** the same false positive. Choose **Restore & Exclude**, or its equivalent.
- **"Windows protected your PC":** click **More info → Run anyway**.
- **"This app can't run on your PC":** that is Smart App Control, which has to be switched off.

These are one-time steps. The full detail is in [the manual](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#windows-installer).

## Safety

This software interacts with radio hardware. I have used only the official Yaesu CAT commands as per the manual, however, you use entirely at your own risk. Please read the licence. Always verify transmit frequencies, power levels, and settings before use.

### SDR safety

An SDR receiver's front end is **extremely sensitive** and can be **destroyed by even a small amount of TX RF**.

- **FTdx101MP / FTdx101D / FTDX3000** (have IF output): connect the SDR to the rear-panel **IF OUT** RCA socket only. This is an internal low-level signal — safe during TX. Do **not** connect to an antenna port.
- **FTdx10 / FT-710** (no IF output): if you connect an SDR to an antenna port you **must** disconnect it during TX, or use a dedicated receive-only antenna well away from your TX antenna, or fit a T/R relay or PIN-diode T/R switch in front of the SDR. Transmitting with the SDR coax wired directly to your TX antenna will damage the SDR.
- In all cases, an antenna physically close to your TX antenna can still couple enough RF into the SDR to damage it. When in doubt, disconnect.

YWC also shows this warning on the Settings page when an SDR is configured, and a more prominent danger banner appears if your selected radio is an FTdx10 or FT-710.

**Devices:** SDRplay RSP1 / RSP1A / RSP1B / RSP2 / RSPdx / RSPduo through the SDRplay API ([installed separately](https://www.sdrplay.com/downloads/)); RTL-SDR, Airspy and HackRF through the bundled SoapySDR drivers, which I have not tested myself. More in [the manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#sdr-spectrum-display).

### DVI-D safety

The DVI-D socket on these radios is not a standard-conforming HDMI source, and not every passive DVI-D-to-HDMI adapter is safe on every Yaesu: there are community investigations of damaged radios. YWC does not supply, protect or vouch for any cable or capture device, and the chain from the radio's socket to the PC is your responsibility. [An investigation by another radio amateur](https://www.youtube.com/watch?v=dtlziYEsXxE), on the M8KHC YouTube channel, is worth watching before you plug anything in, and the cable and stick I use on my own FTdx101MP are in [the manual](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html). They are not a guarantee for your radio. The same channel also has a [video of the feature in action](https://www.youtube.com/watch?v=1EY7m5e91TI).

## Privacy

Yaesu Web Control runs on your own PC and does not send your data anywhere. It makes only these network connections:

- Between your browser and the PC it runs on, on your own network, for the web interface.
- From your browser to GitHub (api.github.com), to see whether a newer release exists. It reads the release list; nothing about you or your station is sent. See [GitHub's privacy statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement).
- To a DX cluster, only if you turn DX spots on and enter a cluster yourself. It logs in with the callsign you enter, as every DX cluster requires.
- To hamqsl.com, only while a Propagation page is open, for N0NBH's solar and band-condition figures. YWC fetches them at most once an hour and sends nothing about you or your station.
- To hamqth.com or xmldata.qrz.com, only if you choose a callbook on the Callsign Lookup page and look a callsign up. YWC sends your callbook login and the callsign you looked up, and nothing else. The login is kept in a file on your PC and never shown back in the browser.

The QSO Recorder's recordings stay on your PC, in the Yaesu Web Control Recordings folder in your Music folder. They are never uploaded.

## Feedback and updates

I operate FT8 on an FTdx101MP with an SDRplay, so that's the combination that actually gets tested, and new features depend on what other operators ask for. If you use another mode, radio or SDR, or a tablet, even a one-line "works fine" or "this is annoying because..." on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions) tells me something I can't find out on my own.

YWC shows a banner the first time you run it after a new release ([the manual](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#top-bar)). To hear about one outside the app, choose **Watch**, **Custom**, **Releases** on [the repository page](https://github.com/mm5agm/Yaesu_Web_Control), or subscribe to [the releases feed](https://github.com/mm5agm/Yaesu_Web_Control/releases.atom). There's also a [Yaesu & Icom Web Control group on Facebook](https://www.facebook.com/groups/yaesuicomwebcontrol) for release news and tips. Problems are still best reported here on GitHub, where the details and logs stay together.

## Contributors

YWC is mostly my own work, but I'm grateful for the community contributions that have improved it:

- **Fabio Valente (CR7CDC)** — by now a good deal more than a contributor. The whole of **Radio Display** — HDMI capture of the radio's screen, the docked CAT scope controls, the Linux and Docker capture path — is his ([#97](https://github.com/mm5agm/Yaesu_Web_Control/pull/97), [#117](https://github.com/mm5agm/Yaesu_Web_Control/pull/117), [#120](https://github.com/mm5agm/Yaesu_Web_Control/pull/120)). So is **Remote Audio** ([#92](https://github.com/mm5agm/Yaesu_Web_Control/pull/92), [#112](https://github.com/mm5agm/Yaesu_Web_Control/pull/112)), and so is the entire **macOS / Linux / Docker** side — the CAT-only host, the macOS app and menu-bar item, the Dockerfile and multi-architecture image, and the release pipeline that builds them all. I did none of that; I tested it on a Raspberry Pi 3B ([#90](https://github.com/mm5agm/Yaesu_Web_Control/pull/90), [#133](https://github.com/mm5agm/Yaesu_Web_Control/pull/133), [#134](https://github.com/mm5agm/Yaesu_Web_Control/pull/134)). He also cut the CAT polling and persistence overhead and scaled the power meter to each radio's own rating ([#122](https://github.com/mm5agm/Yaesu_Web_Control/pull/122)), kept both VFO panels live on single-receiver radios ([#119](https://github.com/mm5agm/Yaesu_Web_Control/pull/119)), set up the daily `unstable` snapshot builds ([#115](https://github.com/mm5agm/Yaesu_Web_Control/pull/115)), and earlier contributed the keyboard transmit shortcut and split-mode fixes ([#79](https://github.com/mm5agm/Yaesu_Web_Control/pull/79)), FTdx10 roofing-filter support ([#80](https://github.com/mm5agm/Yaesu_Web_Control/pull/80)) and the single-receiver VFO routing fixes ([#81](https://github.com/mm5agm/Yaesu_Web_Control/pull/81)).
