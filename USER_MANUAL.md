# Yaesu Web Control — User Manual

> 🔍 **Searching this manual:** press **Ctrl + F** (Windows / Linux) or **⌘ + F** (Mac) to open your browser's find-in-page box. Type any term — a band name like "60m", a control like "Speech Processor", an error message you've hit — to jump straight to the relevant section.

## Table of Contents

1. [Introduction](#1-introduction)
2. [Installation](#2-installation)
   - 2.1 [Windows (installer)](#21-windows-installer)
   - 2.2 [macOS (DMG)](#22-macos-dmg)
   - 2.3 [Linux Docker (including Raspberry Pi)](#23-linux-docker-including-raspberry-pi)
   - 2.4 [USB serial driver (Windows / macOS / Linux)](#24-usb-serial-driver-windows--macos--linux)
3. [First-Time Setup](#3-first-time-setup)
   - 3.1 [Setup wizard](#31-setup-wizard)
   - 3.2 [Setting up by hand](#32-setting-up-by-hand)
4. [Starting the Application](#4-starting-the-application)
5. [Main Control Panel](#5-main-control-panel)
   - 5.1 [Top Bar](#51-top-bar)
   - 5.2 [Meters](#52-meters)
   - 5.3 [Power, Mic Gain and Speech Processor](#53-power-mic-gain-and-speech-processor)
   - 5.4 [Spectrum Display](#54-spectrum-display)
   - 5.5 [VFO Panels](#55-vfo-panels)
   - 5.6 [Frequency Display and Tuning](#56-frequency-display-and-tuning)
   - 5.7 [Receiver Controls](#57-receiver-controls)
   - 5.8 [IF Width, Audio Filter, IF Shift, and AF Gain](#58-if-width-audio-filter-if-shift-and-af-gain)
   - 5.9 [Band and Segment Selection](#59-band-and-segment-selection)
   - 5.10 [Transmit Controls](#510-transmit-controls)
   - 5.11 [VOX Panel](#511-vox-panel)
   - 5.12 [CW Keyer Panel](#512-cw-keyer-panel)
   - 5.13 [FM Repeater Panel](#513-fm-repeater-panel)
   - 5.14 [DX Watch Panel](#514-dx-watch-panel)
   - 5.15 [Memory Panel](#515-memory-panel)
   - 5.16 [Voice Announcements](#516-voice-announcements)
   - 5.17 [DX Spots List](#517-dx-spots-list)
   - 5.18 [Audio Filter popout](#518-audio-filter-popout)
   - 5.19 [VC Tune Preselector (FTdx101MP)](#519-vc-tune-preselector-ftdx101mp)
   - 5.20 [Radio Scope — the radio's own display (FTdx101MP/D and FTdx10)](#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)
   - 5.21 [Pop-out windows](#521-pop-out-windows)
   - 5.22 [Experimental UI](#522-experimental-ui)
   - 5.23 [Radio panel](#523-radio-panel)
   - 5.24 [RTTY Contest](#524-rtty-contest)
6. [Settings Page](#6-settings-page)
   - 6.1 [Radio Connection](#61-radio-connection)
   - 6.2 [Web Server Settings](#62-web-server-settings)
   - 6.3 [SDR Spectrum Display](#63-sdr-spectrum-display)
   - 6.4 [Roofing Filters](#64-roofing-filters)
   - 6.5 [CW Memory Messages](#65-cw-memory-messages-m1m5)
   - 6.6 [DX Cluster](#66-dx-cluster)
   - 6.7 [Backup &amp; Restore](#67-backup--restore)
   - 6.8 [Remote Audio](#68-remote-audio)
   - 6.9 [Radio Display](#69-radio-display)
   - 6.10 [CW Reader Mode](#610-cw-reader-mode)
   - 6.11 [Transmit alerts (high SWR, high ALC)](#611-transmit-alerts-high-swr-high-alc)
7. [Application Setup](#7-application-setup)
   - 7.1 [External App Buttons](#71-external-app-buttons)
   - 7.2 [WSJT-X UDP Settings](#72-wsjt-x-udp-settings)
8. [Radio Memories](#8-radio-memories)
   - 8.1 [Memories Editor](#81-memories-editor)
   - 8.2 [Importing from the Radio](#82-importing-from-the-radio)
   - 8.3 [Importing from ADIF](#83-importing-from-adif)
   - 8.4 [Exporting to the Radio](#84-exporting-to-the-radio)
   - 8.5 [Memory Banks](#85-memory-banks)
   - 8.6 [YWC Starter Bank](#86-ywc-starter-bank)
   - 8.7 [What about the radio's PRESET function?](#87-what-about-the-radios-preset-function)
9. [External Applications](#9-external-applications)
   - 9.1 [WSJT-X](#91-wsjt-x)
   - 9.2 [JTAlert](#92-jtalert)
   - 9.3 [Log4OM](#93-log4om)
   - 9.4 [GridTracker](#94-gridtracker)
   - 9.5 [N1MM Logger+](#95-n1mm-logger)
   - 9.6 [Spot Map (PSK Reporter)](#96-spot-map-psk-reporter)
   - 9.7 [Propagation](#97-propagation)
   - 9.8 [Callsign Lookup](#98-callsign-lookup)
   - 9.9 [QSO Recorder](#99-qso-recorder)
   - 9.10 [Rotator](#910-rotator)
   - 9.11 [Ham Radio Deluxe Logbook](#911-ham-radio-deluxe-logbook)
   - 9.12 [N3FJP Amateur Contact Log](#912-n3fjp-amateur-contact-log)
   - 9.13 [DXLab DXKeeper](#913-dxlab-dxkeeper)
10. [Meter Calibration](#10-meter-calibration)
    - 10.1 [Calibrating the S-Meter (receive)](#101-calibrating-the-s-meter-receive)
    - 10.2 [Calibrating the Power meter (transmit)](#102-calibrating-the-power-meter-transmit)
    - 10.3 [Other meters](#103-other-meters)
11. [Diagnostics](#11-diagnostics)
    - 11.1 [The log file, and sending me one](#111-the-log-file-and-sending-me-one)
12. [Using the App on a Tablet or Phone](#12-using-the-app-on-a-tablet-or-phone)
13. [Keyboard Shortcuts](#13-keyboard-shortcuts)
    - 13.1 [Global navigation shortcuts](#131-global-navigation-shortcuts)
    - 13.2 [Mode and passband](#132-mode-and-passband)
    - 13.3 [Spectrum, Radio Scope, and remote audio (conditional)](#133-spectrum-radio-scope-and-remote-audio-conditional)
    - 13.4 [Frequency display — digit editing](#134-frequency-display--digit-editing)
    - 13.5 [Frequency keypad and other existing keys](#135-frequency-keypad-and-other-existing-keys)
    - 13.6 [Browser zoom](#136-browser-zoom)
14. [Troubleshooting](#14-troubleshooting)
    - 14.1 [Reporting a bug](#141-reporting-a-bug)
    - 14.2 [Common problems](#142-common-problems)
15. [Frequently Asked Questions](#15-frequently-asked-questions)
    - 15.1 [WSJT-X has no TX audio in DATA modes](#151-wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode)
    - 15.2 [My RSP1 shows serial 0000000001 — is it broken?](#152-my-rsp1-shows-serial-number-0000000001--is-it-broken)
    - 15.3 [Why two SDRplay RSPs instead of one RSPduo?](#153-why-two-sdrplay-rsps-instead-of-one-rspduo)
    - 15.4 [Why not use an RTL-SDR dongle?](#154-why-not-use-a-25-rtl-sdr-dongle-instead-of-an-rspplay)
    - 15.5 [Why the 3-second delay when changing spectrum bandwidth?](#155-why-is-there-a-3-second-delay-when-i-change-the-spectrum-bandwidth)
    - 15.6 [Can I use VSPE / OmniRig / com0com?](#156-can-i-use-vspe-omnirig-com0com-or-a-similar-virtual-com-port-sharer)
    - 15.7 [What is the TX button for?](#157-what-is-the-tx-button-for-when-i-press-it-the-radio-goes-into-tx-mode-but-theres-no-audio-from-my-microphone)
    - 15.8 [Why was Alexa voice control dropped in favour of the built-in microphone?](#158-why-was-alexa-voice-control-dropped-in-favour-of-the-built-in-microphone-method)
    - 15.9 [WSJT-X is very slow to key the radio (long PTT / Tune delay)](#159-wsjt-x-is-very-slow-to-key-the-radio-1020-second-delay-on-ptt--tune)
    - 15.10 [What's different on macOS / Linux vs Windows?](#1510-whats-different-on-macos--linux-vs-windows)
    - 15.11 [Test Connection fails / CAT does not respond over USB](#1511-test-connection-fails--cat-does-not-respond-over-usb)
    - 15.12 [The Memories page shows a blank HTTP ERROR 400 when I press Save](#1512-the-memories-page-shows-a-blank-http-error-400-when-i-press-save)
16. [Accessibility and Screen Readers](#16-accessibility-and-screen-readers)
    - 16.1 [Making Everything Bigger](#161-making-everything-bigger)
    - 16.2 [Windows High Contrast Mode](#162-windows-high-contrast-mode)
    - 16.3 [Screen Reader Support](#163-screen-reader-support)
    - 16.4 [NVDA](#164-nvda)
    - 16.5 [Windows Narrator](#165-windows-narrator)
    - 16.6 [Customising Accessible Labels](#166-customising-screen-reader-labels)
    - 16.7 [Frequency tuning by keyboard or buttons](#167-frequency-tuning-by-keyboard-or-buttons)
17. [Voice Control](#17-voice-control)
    - 17.1 [What you can say](#171-what-you-can-say)
    - 17.2 [Enabling voice control](#172-enabling-voice-control)
    - 17.3 [Using the mic buttons](#173-using-the-mic-buttons)
    - 17.4 [Troubleshooting](#174-troubleshooting)
    - 17.5 [Privacy](#175-privacy)
    - 17.6 [Adding your own commands](#176-adding-your-own-commands)
    - 17.7 [More languages](#177-more-languages)
    - 17.8 [Voice Setup: test your words](#178-voice-setup-test-your-words)
18. [Remote Audio](#18-remote-audio)
    - 18.1 [Radio setup](#181-radio-setup)
    - 18.2 [YWC host setup](#182-ywc-host-setup)
    - 18.3 [HTTPS for remote browsers](#183-https-for-remote-browsers)
    - 18.4 [Operating](#184-operating)
    - 18.5 [Troubleshooting](#185-troubleshooting)
    - 18.6 [Audio codecs (Opus vs PCM16)](#186-audio-codecs-opus-vs-pcm16)
19. [Radio Display](#19-radio-display)
    - 19.1 [Hardware chain](#191-hardware-chain)
    - 19.2 [Electrical safety](#192-electrical-safety)
    - 19.3 [Settings and Index panel](#193-settings-and-index-panel)
    - 19.4 [CAT scope controls](#194-cat-scope-controls)
    - 19.5 [Raspberry Pi and Docker](#195-raspberry-pi-and-docker)
    - 19.6 [Troubleshooting](#196-troubleshooting)
20. [CW Reader](#20-cw-reader)
    - 20.1 [If CW is new to you](#201-if-cw-is-new-to-you)
    - 20.2 [What to expect from a machine reading Morse](#202-what-to-expect-from-a-machine-reading-morse)
    - 20.3 [Your first session, step by step](#203-your-first-session-step-by-step)
    - 20.4 [The panel controls](#204-the-panel-controls)
    - 20.5 [The Tune display](#205-the-tune-display)
    - 20.6 [Reader Mode](#206-reader-mode)
    - 20.7 [Transcripts](#207-transcripts)
    - 20.8 [Logging a QSO](#208-logging-a-qso)
    - 20.9 [Troubleshooting](#209-troubleshooting)
21. [CW Send](#21-cw-send)
    - 21.1 [Sending a line](#211-sending-a-line)
    - 21.2 [Practising without transmitting](#212-practising-without-transmitting)
    - 21.3 [What to actually send](#213-what-to-actually-send)
    - 21.4 [What the radio is actually doing](#214-what-the-radio-is-actually-doing)
    - 21.5 [Stopping](#215-stopping)
    - 21.6 [The panel](#216-the-panel)
    - 21.7 [Troubleshooting](#217-troubleshooting)
22. [RTTY](#22-rtty)
    - 22.1 [Reading the figure](#221-reading-the-figure)
    - 22.2 [Mark, Shift, Speed and Rev](#222-mark-shift-speed-and-rev)
    - 22.3 [Auto: working out what you are listening to](#223-auto-working-out-what-you-are-listening-to)
    - 22.4 [Your first session, step by step](#224-your-first-session-step-by-step)
    - 22.5 [Decoding the text](#225-decoding-the-text)
    - 22.6 [Sending](#226-sending)
    - 22.7 [Contest Mode: the tuner on its own](#227-contest-mode-the-tuner-on-its-own)
    - 22.8 [What the tuner changes on your radio](#228-what-the-tuner-changes-on-your-radio)
    - 22.9 [Troubleshooting](#229-troubleshooting)
23. [CW Paddle](#23-cw-paddle)
    - 23.1 [What you need](#231-what-you-need)
    - 23.2 [The HaliKey MIDI](#232-the-halikey-midi)
    - 23.3 [An ESP32-S3 board as the adapter](#233-an-esp32-s3-board-as-the-adapter)
    - 23.4 [Keyer and sidetone](#234-keyer-and-sidetone)
    - 23.5 [Keying the radio](#235-keying-the-radio)
    - 23.6 [Troubleshooting](#236-troubleshooting)
24. [FT8 Tiles](#24-ft8-tiles)
    - 24.1 [Setting up WSJT-Z](#241-setting-up-wsjt-z)
    - 24.2 [Using the tiles](#242-using-the-tiles)
    - 24.3 [Voice Access and switches](#243-voice-access-and-switches)
    - 24.4 [Troubleshooting](#244-troubleshooting)
25. [Voice Keyer](#25-voice-keyer)
    - 25.1 [Where the messages are kept](#251-where-the-messages-are-kept)
    - 25.2 [This computer: setting up the radio](#252-this-computer-setting-up-the-radio)
    - 25.3 [This computer: recording a message](#253-this-computer-recording-a-message)
    - 25.4 [This computer: sending a message](#254-this-computer-sending-a-message)
    - 25.5 [This computer: the sound device](#255-this-computer-the-sound-device)
    - 25.6 [This computer: checking the level](#256-this-computer-checking-the-level)
    - 25.7 [This computer: where the messages are kept](#257-this-computer-where-the-messages-are-kept)
    - 25.8 [The radio: its voice message memories](#258-the-radio-its-voice-message-memories)

---

![Yaesu Web Control main screen — the radio's own screen (Radio Display) beside the two SDR spectrum panels](pictures/DevelopScreen.png)

---

## 1. Introduction

Yaesu Web Control — **YWC** for short — is a web-based control panel for Yaesu HF transceivers.

The **shipped installer** is for **Windows 10/11 (64-bit)** and includes the full product: system-tray host, SDR spectrum, and Voice Control. **macOS** gets an unsigned DMG from the same Releases page (menu-bar host). **Linux** runs the same host from source or via Docker (x64 PCs and arm64 Raspberry Pi). Those platforms have everything except the SDR spectrum and Voice Control, including CAT control and Remote Audio. You can always open the browser UI from another device on your LAN (tablet, phone, another laptop) once the host is running.

### Platforms at a glance

| | Windows (installer) | macOS (DMG) | Linux Docker / from source |
|---|---|---|---|
| How you get it | GitHub Releases installer | GitHub Releases DMG (unsigned; Apple Silicon or Intel) | GHCR image `ghcr.io/mm5agm/yaesu_web_control`, or build with .NET 10 SDK |
| Host UI | System tray icon | Menu-bar status item | Console only (Docker / Linux from source) |
| CAT + web UI | Yes | Yes | Yes |
| SDR spectrum / waterfall | Yes | No | No |
| Voice Control (SAPI mic) | Yes | No | No |
| Radio Display (USB capture → MJPEG) | Yes | Yes | Yes (map `/dev/video*` in Docker) |
| Remote Audio (RX to browser, mic to radio) | Yes | Yes | Yes (Docker maps `/dev/snd`) |
| Voice *announcements* (browser TTS) | Yes | Yes | Yes |
| CW Reader ([§20](#20-cw-reader)) | Yes | Yes | Yes |
| CW Send ([§21](#21-cw-send)) | Yes | Yes | Yes |
| RTTY tuner and reader ([§22](#22-rtty)) | Yes | Yes | Yes |
| Launch WSJT-X / JTAlert / etc. from YWC | Yes (Windows paths) | Buttons exist but target Windows-style paths — run those apps yourself and point them at YWC's rigctld | Hidden in Docker, because a container can't start programs on your desktop *(new in v2.5.6-pre14)*. Run the apps on the host and point them at YWC ([§2.3](#23-linux-docker-including-raspberry-pi)). From source they need Linux paths |
| Serial port form | `COM3`, `COM4`, … | `/dev/cu.*` | `/dev/ttyUSB*` / `/dev/ttyACM*` (pass device into the container for Docker) |
| USB serial driver | **Windows / macOS:** if the radio's COM / `/dev/cu.*` ports are missing or CAT never answers, install [Silicon Labs CP210x VCP](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** ([§2.4](#24-usb-serial-driver-windows--macos--linux)). **Linux:** usually skip — the kernel already includes CP210x support. |
| Settings / logs folder | `%APPDATA%\MM5AGM\Yaesu Web Control\` | `~/.config/MM5AGM/Yaesu Web Control/` | Volume `./data/ywc` → `/data/MM5AGM/Yaesu Web Control/` (Docker); same `~/.config/…` path when run from source |
| Auto-exit when no browser | Default **on** | Default **on** (turn **off** for a headless shack) | Forced **off** in containers; default **on** from source |
| Opens a local browser on start | Yes | Yes | No (Docker); yes from source on a desktop |

> **No internet connection needed.** YWC reaches the radio over a serial cable, reads its own SDR hardware locally, and serves its own web page from your own PC, so the whole of it works on a shack computer that has never been online. Only two things reach out to the internet, and neither is required: the **DX cluster** spot feed (Section 6.6), which is off until you switch it on, and the **update check** that tells you when a new version is available. With no connection the cluster badge simply reads *Disconnected* and the update banner never appears. Everything else — meters, spectrum, tuning, WSJT-X and the rest — is entirely local.
>
> **This was not quite true up to and including v2.4.2, nor in the v2.4.3 pre-releases before pre4.** The page fetched three files — the meter-gauge library, the icon font and the library that carries live updates from the radio to the browser — from public servers on the internet instead of from your PC. Almost nobody noticed, because a browser that had loaded them once kept its own copy for a year afterwards. On a PC that had never been online they never arrived at all, and the page opened with no meters and no value that ever changed. All three now ship inside YWC. **If your shack PC has no internet, use v2.4.3-pre4 or later.**

Supported radios:

| Model | Power | Receivers |
|-------|-------|-----------|
| FTdx101MP | 200 W | Dual |
| FTdx101D | 100 W | Dual |
| FTDX3000 | 100 W | Single |
| FTdx10 | 100 W | Single |
| FT-710 | 100 W | Single |
| FT-991A | 100 W (50 W on 2 m and 70 cm) | Single |
| FT-847 | 100 W (50 W on 2 m and 70 cm) | Single (see below) |
| FT-817 / FT-818 | 5 W (FT-818: 6 W) | Single (see below) |
| FT-857 / FT-897 | 100 W (50 W on 2 m, 20 W on 70 cm) | Single (see below) |

The app runs as a small host process and is accessed through any web browser — on the same machine, a tablet, or any device on your home network.

The application was written for operators who want a large, clean, touchscreen-friendly display alongside their existing logging software, and for those who find the physical controls on the radio difficult to read or reach.

**Key features:**

- Large, readable frequency displays with digit-by-digit mouse-wheel tuning and an on-screen frequency keyboard
- Full dual-receiver control (VFO A and VFO B)
- Live S-meter, power, SWR, ALC, and compression meters (plus IDD and VDD on every model, and PA temperature on the FTdx101MP, FTdx101D and FTDX3000)
- Real-time two-way sync — changes on the radio front panel appear immediately in the app, and vice versa
- Band and segment selectors for fast QSY to CW, FT8, SSB, or RTTY
- **Per-band memory** for IF Width, IF Shift, and Mode — switching to a band automatically restores your preferred filter and mode for that band
- Full receive controls: AGC, IPO/AMP, Attenuator, NR, NB, Auto Notch, Manual Notch, **RF Gain**, **Squelch** (FM mode)
- CW keyer with speed, break-in, delay, **sidetone pitch**, and five programmable memory messages
- TX monitor on/off toggle and level control
- Radio memory channels — recall saved frequencies and modes at a click; save and load named memory banks for different operating scenarios (e.g. Daily, Contest)
- Optional real-time spectrum display and waterfall (**Windows host only** — requires an SDR connected to the 9 MHz IF output), with spans from 8 MHz down to 1 kHz and the receiver's IF passband drawn over the trace
- **CW Reader** — decodes the Morse the radio is receiving into text, with a one-click Reader Mode, transcripts and ADIF logging (see §20)
- **Radio Display** — the radio's own screen, captured from its DVI-D output and shown in the browser (Fabio Valente's work — see §19)
- **Remote Audio** — receive audio to the browser and your microphone back to the radio over the network (Fabio Valente's work — see §18)
- **DX cluster spots** overlaid on the spectrum when SDR is available; the DX Spots list works without an SDR
- **DX watch list** — get a popup alert and a beep when watched callsigns or prefixes appear in the cluster feed (e.g. `P29*` for a DXpedition); persisted across app restarts
- **TX timeout warning** — visible red banner + audible tone if TX has been on too long (configurable threshold), as a safety net against open mics, stuck PTTs and VOX false-triggers
- **Per-VFO status line** inside each VFO panel — at-a-glance summary of band, mode, frequency, power and split state, banner-coloured to match the receiver
- **Voice announcements** — optional spoken cues for band/mode/TX changes, DX alerts and TX timeout, using your browser's built-in text-to-speech (handy for partially sighted operators; works on any host OS)
- **Voice Control** — press-and-hold mic commands via Windows SAPI (**Windows host only**; see §17)
- Integration with WSJT-X, JTAlert, and Log4OM (launch buttons are Windows-oriented; rigctld works from any host so networked clients can connect)
- Built-in rigctld server so WSJT-X can control the radio through the app
- Four IARU band plans: Region 1 (Europe, Africa, Middle East), Region 2 (Americas), Region 3 (Asia-Pacific), and Japan (JARL)
- Full screen reader support — compatible with NVDA and Windows Narrator
- Windows High Contrast mode support for all gauge displays
- Customisable accessible labels (band names, meter names, control names) for any language

### The FT-847

*New, and not yet tested on a real FT-847.* It was built from the FT-847 operating manual. If you have one, please try it and tell me on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

The FT-847 is older than the other radios here. Its CAT can set and read the main VFO's frequency and mode, read the S-meter and the power meter, and see whether the radio is transmitting. It can't read or set anything else: no AF or RF gain, AGC, filters, noise blanker, clarifier, split, power, keyer or memories over CAT. So when **Radio Model** is **FT-847**, YWC hides those controls on every page (Classic, Flex UI, the Radio panel and RTTY Contest) and shows only what works.

What still works in full is everything YWC does on the computer itself: the spectrum and waterfall from an SDR, the CW reader, the RTTY tuner, DX spots, voice control and YWC's own memories. **VFO B** is kept in YWC only, because the radio's sub VFO isn't on its CAT.

**Setting it up**

- Use the radio's **CAT** socket on the back, with a **null-modem** serial cable (or a USB serial adapter and a null-modem cable).
- Set **Baud Rate** in YWC to match the radio's **menu 37 (CAT RATE)**. The radio's default is 4800.
- YWC never raises DTR or RTS on the FT-847's port.
- YWC does not key the FT-847 over CAT. Key it as you do now, with your PTT switch, footswitch or VOX.

The FT-847 doesn't tell the computer when you turn the knob, so YWC asks it for the frequency and mode a few times a second. Some very early FT-847s don't answer these questions at all; if the frequency never appears in YWC, please say so on Discussions with your serial number.

### The FT-817, FT-818, FT-857 and FT-897

*New in v2.5.6-pre10, and not yet tested on a real radio.* They were built from the radios' operating manuals. If you have one, please try it and tell me on the [Discussions tab](https://github.com/mm5agm/Yaesu_Web_Control/discussions).

These radios use the same older CAT as the FT-847, so YWC treats them the same way: it sets and reads the frequency and mode, reads the S-meter and the power meter, and sees whether the radio is transmitting. Controls their CAT can't reach aren't shown at all: the receive knobs and keys (AGC, NB, ATT, IPO, DNR, notch and so on), the clarifier, the VFO keys (A▸B, A⇄B, SPLIT and the rest) and every meter except PO. On the FT-857 and FT-897 the CAT can't read which VFO (A or B) the radio is on, so the Radio page shows one VFO, labelled A, and tunes whichever VFO the radio is on. YWC's own VFO B is just a frequency YWC remembers; it is never sent to the radio. The FT-817 and FT-818 get VFO A and B; see below. Pick **FT-817** (for the FT-817 and FT-817ND), **FT-818**, **FT-857** (for the FT-857 and FT-857D) or **FT-897** (for the FT-897 and FT-897D) as the **Radio Model**.

- **Data modes.** DATA, RTTY and PSK go out in the radio's **DIG** mode. Choose the kind of DIG mode (USER-U, USER-L, RTTY and so on) in the radio's own menu. DATA-FM goes out as **PKT**.
- **FM-N** is on the FT-857 and FT-897 only. On the FT-817 and FT-818, FM-N goes out as FM.
- **The meters** on these radios have fewer steps than the FT-847's, so the S-meter and power meter move in bigger jumps. On the FT-817 and FT-818, YWC reads the power the way Hamlib does, and the PO meter on the Radio page reads 0 to 5 W (FT-818: 0 to 6 W) instead of 0 to 200 W *(v2.5.6-pre24)*.
- **Front-panel lock.** On these radios the CAT commands that switch CAT on and off on the FT-847 lock and unlock the front panel instead. YWC never sends them.
- **VFO A and B on the FT-817 and FT-818** *(new in v2.5.6-pre12)*. The radio's manual has no command that says which VFO it's on, but the radio keeps it in its own memory, and YWC reads it from there. Hamlib has read it the same way for years. So the Radio page shows **VFO-A** and **VFO-B**, and the **VFO A / B** key swaps between them, as the radio's own A/B key does. If you press A/B on the radio, YWC follows. The VFO the radio is on is live. The other one shows the frequency and mode it had when the radio was last on it, so YWC swaps to it and back once when it connects, to fill it in. The **Home** page shows both VFOs too, with a frame round the one the radio is on, and its **RX A / B** keys swap between them *(new in v2.5.6-pre26)*. A band key, frequency or mode for the VFO the radio isn't on swaps to that VFO, sets it and swaps back, as Hamlib does, so the radio stays on the VFO it was on *(new in v2.5.6-pre26)*. YWC never swaps while you're transmitting. YWC only ever reads the radio's memory; it never writes to it. The FT-857 and FT-897 keep this in a different place, and some can't be read, so they still show one VFO.

**Setting it up**

- **FT-817 and FT-818:** the CAT cable (a CT-62 or similar) goes in the **ACC** jack. Set **Baud Rate** in YWC to match **menu 14 (CAT RATE)**. The radio's default is 4800.
- **FT-857 and FT-897:** the CAT cable goes in the **CAT/LINEAR** jack. Set **Baud Rate** to match **menu 019 (CAT RATE)**, default 4800, and set **menu 020 (CAT/LIN/TUN)** to **CAT**.
- YWC never raises DTR or RTS on these radios' ports, and does not key them over CAT. Key them as you do now, with your PTT switch, footswitch or VOX.
- YWC doesn't switch these radios on or off.

---

## 2. Installation

> **New to YWC?** The one-page [Quick start](QUICK_START.md) covers install, the radio menus, the setup wizard and which page to open first.

> **USB CAT tip:** if the radio's serial ports never appear, or **Test Connection** fails with no reply from the radio, install the Silicon Labs CP210x VCP driver on **Windows or macOS** and reboot — see [§2.4](#24-usb-serial-driver-windows--macos--linux). **Linux** users can normally skip this (CP210x is in the kernel).

### 2.1 Windows (installer)

1. Download the installer from the [GitHub Releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases).
2. Run the installer. .NET 10 is bundled — you do not need to install it separately.
3. A desktop shortcut and a Start Menu entry are created automatically.
4. The first time you run the app, Windows may show a **Smart App Control** or **Unknown Publisher** warning. Click **More info → Run anyway** to proceed. This warning appears because the installer is not signed with a commercial certificate.

If Device Manager never shows the radio's COM ports, or **Test Connection** fails later, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads), **reboot**, and try again ([§2.4](#24-usb-serial-driver-windows--macos--linux)).

This is the supported product build: tray icon, SDR spectrum, and Voice Control.

#### Windows security warnings

The installer is not code-signed (a signing certificate is a recurring cost I haven't taken on for a free program), so Windows and antivirus tools treat it as an unknown, newly downloaded executable and may warn about it or block it. This is expected — the installer is built by GitHub Actions directly from the source in this repository, and GitHub shows a SHA-256 digest beside each file on the release page — run `Get-FileHash Yaesu_Web_Control_Setup.exe` in PowerShell and the two should match. Follow whichever of these matches what you see:

**Microsoft Defender quarantines the download, or the installed program on first launch, and says "This program is dangerous and executes commands from an attacker"**
This is Defender's cloud/machine-learning classifier (the detection name ends in `!ml` — with v2.5.1 it was `Trojan:Win32/Wacatac.C!ml` on the installed `Yaesu_Web_Control.dll`, and it arrived with a definition update the day after release). It is a false positive that hits many unsigned .NET applications, it can appear on a build that scanned clean the day before, and the installer itself usually scans clean because the file it objects to is inside. To recover: open **Windows Security → Virus & threat protection → Protection history**, click the entry, choose **Actions → Allow on device**, then either download the installer again or simply start YWC again if it was the installed program that was taken. Choose *Allow*, not just *Restore* — Restore puts the file back but Defender may take it again at the next scan. Don't switch Defender off — allowing this one file is enough. If this happens to you, please post the detection name shown in Protection history in a Discussion; I report each one to Microsoft as a false positive, and that is what makes it stop happening for the next person.

**Norton (or other antivirus) flags the file as malware**
This is the same false positive, caused by the executable being unsigned and newly downloaded. In Norton, go to **Security → History**, find the quarantined file, and choose **Restore & Exclude** (or the equivalent Allow option in your antivirus).

**"Windows protected your PC" (SmartScreen) or an Unknown Publisher prompt when you run the installer**
Click **More info → Run anyway**.

**Right-click → Properties → Unblock**
Windows marks files downloaded from the internet as untrusted. Before running the installer, right-click the file, choose **Properties**, and if you see an **Unblock** checkbox at the bottom of the General tab, tick it and click OK.

**"This app can't run on your PC" — Smart App Control**
If Smart App Control is enabled it will block unsigned apps entirely. Go to **Settings → Privacy & Security → Windows Security → App & Browser Control → Smart App Control** and switch it to **Off**, then restart your PC and try again.

The screenshot below shows the Smart App Control setting:

![Smart App Control Screenshot](pictures/SmartAppControl.png)

These are one-time steps — once the app is installed you won't see them again.

### 2.2 macOS (DMG)

The macOS and Linux/Docker builds, and the release pipeline that produces them, are all Fabio Valente's (CR7CDC) work — I only tested the Docker image on a Raspberry Pi 3B.

macOS ships as an **unsigned** app (menu-bar status item; no SDR spectrum or Windows Voice Control). There is no Apple Developer ID / notarization — this is an open-source project and that licence costs money every year. Gatekeeper will warn the first time you open a download from the internet, the same way Windows warns about the unsigned installer.

1. Download the DMG that matches your Mac from the [GitHub Releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases):
   - Apple Silicon (M1 / M2 / M3 / …): `Yaesu_Web_Control_CAT_*_macos-arm64.dmg`
   - Intel: `Yaesu_Web_Control_CAT_*_macos-x64.dmg`
2. Open the DMG and drag **Yaesu Web Control** into **Applications**.
3. The first time you launch it, macOS Gatekeeper will block an unsigned app. Do one of the following:
   - **Right-click** (or Control-click) **Yaesu Web Control** in Applications → **Open** → **Open** again in the dialog, or
   - Try to open it normally, then open **System Settings → Privacy & Security**, scroll to the message about YWC being blocked, and click **Open Anyway**.
4. A menu-bar status item appears (Open / About / Open user data folder / Exit). The browser UI is at `http://localhost:8080` (or the port shown in the menu-bar tooltip). .NET is bundled — you do not need to install the SDK.

If `/dev/cu.usbserial-…` devices never appear, or **Test Connection** fails later, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads), **reboot**, allow the Driver Extension if prompted, and try again ([§2.4](#24-usb-serial-driver-windows--macos--linux)).

Set **Serial Port** to a `/dev/cu.*` device (see §3). SDR and Voice Control sections are hidden on this host.

#### Alternative: build from source (macOS / Linux)

If you prefer not to use the DMG, or you are on Linux without Docker, build the **`net10.0`** target with the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```bash
git clone https://github.com/mm5agm/Yaesu_Web_Control.git
cd Yaesu_Web_Control
dotnet run --project Yaesu_Web_Control.csproj --framework net10.0
```

Then open `http://localhost:8080` (or the port shown in the console / menu-bar tooltip on macOS).

- **macOS:** a menu-bar status item mirrors the Windows tray (Open / About / Open user data folder / Exit). Developers can also run `make dmg` on a Mac to produce the same unsigned DMG locally.
- **Linux:** the process runs as a console host — use Ctrl+C to stop, or disable auto-exit (Settings) and leave it running headless.
- Set **Serial Port** to a USB-serial device path (see §3). SDR and Voice Control sections are hidden on this host.

### 2.3 Linux Docker (including Raspberry Pi)

Like the macOS build, the Dockerfile, the multi-arch image and its build pipeline are Fabio Valente's (CR7CDC) work. The Raspberry Pi 3B is what I tested it on.

For an always-on host on an x64 PC or arm64 Pi, use the published multi-arch image (`linux/amd64` and `linux/arm64`) from the GitHub Container Registry, or build locally from the repo `Dockerfile` / `docker-compose.yml`.

**Image:** `ghcr.io/mm5agm/yaesu_web_control` — each release is tagged (e.g. `v2.4.2`, `v2.4.3-pre6`); `latest` tracks the newest **full** release only (not pre-releases).

On a **Linux** host you normally do **not** need Silicon Labs' CP210x package — support is already in the kernel. Plug the radio in, confirm a `/dev/ttyUSB*` or `/dev/ttyACM*` node appears, then clone or copy `docker-compose.yml` from the repo and run:

```bash
# Find the radio's USB-serial node on the host
ls /dev/ttyUSB* /dev/ttyACM*

export YWC_SERIAL_DEVICE=/dev/ttyUSB0   # adjust to match

# Optional — Remote Audio (radio USB codec via ALSA). Compose maps /dev/snd.
# Confirm GIDs if permission-denied: getent group dialout audio video
# export YWC_DIALOUT_GID=20
# export YWC_AUDIO_GID=29
# export YWC_VIDEO_GID=44   # Radio Display (UVC/V4L2); also set YWC_VIDEO_DEVICE=/dev/video0
# arecord -l && aplay -l   # find the Yaesu USB audio card on the host
# ls /dev/video*           # find HDMI capture / webcam nodes for Radio Display

# Prefer the published image (pin a release tag instead of :latest if you like)
docker compose pull
docker compose up -d

# Or rebuild from the Dockerfile on this machine:
# docker compose up -d --build
```

Open `http://<host>:8080`. If you open YWC by a DNS or NAS name rather than by IP address, the container's own hostname is its container ID, so add the host's name via the `AllowedHosts` environment variable in `docker-compose.yml` (semicolon-separated) or open YWC by IP address once and add it under **Settings → Network → Additional host names accepted**. Settings and logs persist under `./data/ywc` by default. The container entrypoint fixes ownership of that volume automatically (so a host-created `./data/ywc` does not need a manual `chown`). Auto-exit and local browser-open are disabled in the container. If the serial port is permission-denied, set `YWC_DIALOUT_GID` to the host `dialout` GID (`getent group dialout`). For Remote Audio, compose also maps `/dev/snd` and adds the host `audio` group (`YWC_AUDIO_GID`, often `29`); pick the radio USB codec in **Settings → Remote Audio**. For Radio Display, map `/dev/video*` (`YWC_VIDEO_DEVICE`) and the host `video` group (`YWC_VIDEO_GID`, often `44`); see [§19](#19-radio-display) and comments in `docker-compose.yml`.

**CW paddle keying in Docker.** Keying uses the radio's second USB port, the Standard port, as well as the CAT port, so the container needs that one too. In `docker-compose.yml`, uncomment the `YWC_KEY_DEVICE` line under `devices:` and set it to the port (`ls /dev/serial/by-id/` shows both: `if00` is the Enhanced port, which carries CAT, and `if01` the Standard port). Use the `/dev/serial/by-id/...` paths for both ports if you can: `ttyUSB` numbers can change when the radio is switched off and on, and the by-id names don't. If the container still loses the ports after a power-cycle, add `device_cgroup_rules: ["c 188:* rmw"]` to the `ywc:` service (188 is the major number of USB serial ports), as Fabio suggested. Paddle keying hasn't been tested on Linux yet, so watch the timing summary on the CW Paddle page.

**WSJT-X, GridTracker2 and loggers with Docker.** The buttons that start other programs are hidden in Docker *(new in v2.5.6-pre14)*. They'd try to start the program inside the container, which has no desktop and none of your programs. Start WSJT-X or JTDX, GridTracker2 and your logger from the desktop as usual, and point them at YWC: Hamlib **NET rigctl** on `<host>:4532` for rig control (publish port 4532 in `docker-compose.yml`), and UDP multicast `239.255.0.1` port 2237 for the decodes. Multicast doesn't pass through Docker's normal bridge network, so for the decodes run the container with `network_mode: host`: it's in `docker-compose.yml`, commented out, so uncomment that one line *(new in v2.5.6-pre25)*. In host mode YWC uses the host's own network, so 8080, 8443, rigctld on 4532 and the N1MM CAT port on 4535 are on the host's address with nothing to publish, and the `ports:` section is ignored. Glenn confirmed it works on Ubuntu ([#390](https://github.com/mm5agm/Yaesu_Web_Control/issues/390)). For N1MM on a Windows PC, also tick **Allow N1MM on another PC** ([§9.5](#95-n1mm-logger)).

**Two radios with Docker.** Run one container per radio, each with its own `container_name`, `YWC_DATA_DIR` and `YWC_SERIAL_DEVICE`. Only one of them can use host mode; give the other bridge ports that don't clash, for example `YWC_HTTP_PORT=8081`, `YWC_HTTPS_PORT=8444` and `"4533:4532"` for rigctld. The comments in `docker-compose.yml` show where.

**Updating to a new release.** Run `docker compose pull` and then `docker compose up -d`; your settings are kept. `docker compose down` and `up -d` on their own restart the version you already have. The new image appears a few minutes after the release is announced, once its build has finished, so if `pull` still gives you the old version, wait a little and pull again.

**Shortcuts for the Docker host (optional).** Mick, W8BE, has published a set of shell aliases for the Pi or Linux host: short commands to show the container's status, ports and logs, with the output in colour using the `grc` and `jq` tools. They are in [Discussion #219](https://github.com/mm5agm/Yaesu_Web_Control/discussions/219), with the files and how to install them, and Mick keeps them up to date there. They run on the host, not inside the image, so you need to install `grc` and `jq` yourself (`sudo apt install grc jq` on Raspberry Pi OS or Debian). Nothing in YWC depends on them.

### 2.4 USB serial driver (Windows / macOS / Linux)

Modern Yaesu HF radios (FTdx101, FTdx10, FT-710, and similar) talk CAT over USB through a built-in **Silicon Labs CP210x** USB-to-UART bridge. You only need Silicon Labs' official **CP210x Virtual COM Port (VCP)** package when the OS does not already present working ports — most often on a fresh **Windows** or **macOS** install after CAT or port discovery fails. **Linux** already includes a CP210x kernel module, so skip the Silicon Labs download there unless something is clearly broken.

**[CP210x USB to UART Bridge VCP Drivers (Silicon Labs downloads)](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads)**

| OS | What to do |
|---|---|
| **Windows** | If Device Manager never lists the radio's COM ports, or **Test Connection** opens the port but the radio never answers, download and install the Windows VCP package from that page, then **reboot**. |
| **macOS** | If `/dev/cu.usbserial-…` devices never appear, or CAT never answers, install the Macintosh VCP package from that page, then **reboot**. Allow the Driver Extension under System Settings if prompted. |
| **Linux** | **Skip the Silicon Labs package.** The in-kernel `cp210x` driver normally creates `/dev/ttyUSB*` (or similar) as soon as you plug the radio in. If ports are missing, check the cable, USB power, and that your user is in the `dialout` group — not a vendor VCP install. |

**After installing the Silicon Labs package (Windows / macOS), reboot the host.** Skipping the reboot is a common reason the port appears in the OS (or opens in YWC) but **Test Connection** fails with no reply from the radio.

Many of these radios expose **two** virtual ports on one USB cable:

- **Enhanced** — CAT (frequency, mode, meters). **This is the port YWC must use.**
- **Standard** — TX controls (PTT, CW keying, digital). Not for CAT.

On Windows, Device Manager labels them clearly. On macOS they show as two `/dev/cu.usbserial-…` devices — if Test Connection fails on one, try the other (and install the VCP driver + reboot only if neither works).

---

## 3. First-Time Setup

Before the app can communicate with your radio you need to tell it which serial port the radio is connected to and what baud rate to use.

### 3.1 Setup wizard

The first time YWC starts on a computer, the browser opens on the **setup wizard** (`/setup`). It asks one question at a time:

1. **Which radio?** Pick your model from the list.
2. **Which port?** The radio's CAT (Enhanced) port is listed first and marked **★**. The radio's other port is labelled *not for CAT*. If you have used YWC before, the port you saved is chosen; otherwise a single ★ port is chosen for you. Press **Refresh** after plugging the radio in.
3. **Which baud rate?** The wizard suggests the rate for your radio: 38400 on most, 4800 on the FT-847, FT-817, FT-818, FT-857 and FT-897. It must match the radio's **CAT RATE** menu.
4. **Test the connection.** Switch the radio on and press **Save and test**. This saves the radio, port and baud rate, reconnects, and asks the radio for its ID. Nothing is transmitted. If the test fails, press **Back** and try the other port or rate, or press **Next (skip the test)** to carry on and fix it later.
5. **Which band plan?** Region 1, 2, 3 or Japan.
6. **About you.** Your callsign and grid square, both optional. The DX cluster logs in with the callsign; the Spot Map, Callsign Lookup and Rotator pages use the grid square for distances and beam headings.
7. **What else do you want to use?** Tick boxes: FT8 with WSJT-X, DX spots, a logging program (Log4OM, N1MM Logger+), Remote Audio, a spectrum and waterfall, CW, voice control and the rotator. Leave them all unticked to finish now. Ticking one adds a short page for it: the settings that matter, saved when you press **Next**, the steps to do in the other program, and links to its page and its part of this manual. The spectrum, CW, voice and rotator pages only point you to the right place, because those need choices the wizard can't make for you. Nothing in the wizard transmits or turns the rotator. *About you and the tick boxes: new in v2.5.7-pre11.*

The last page shows what was saved, with a button to open the **Radio** page ([§5.23](#523-radio-panel)). That is the page to start on. If you use a screen reader or voice control, start on the Classic page instead ([§5](#5-main-control-panel)). The Experimental UI and RTTY Contest pages are optional. Everything else (audio, the DX cluster, the band scope and so on) is in **Settings**. You can run the wizard again at any time from the green **Setup wizard** tab at the start of the tabs on **Settings**, the tray icon's **Setup wizard** item, the link at the top of **Settings → Radio Connection**, or by going to `/setup`. If YWC can't open the radio's COM port when it starts (no port chosen, the wrong port, or another program has it), the browser opens on the wizard too, and the pages' **COM port error** message has a **Run the setup wizard** link. A radio that is switched off is different: the port works, so YWC opens Settings and you can switch the radio on from the power button. *Setup wizard on the tray and after a port error: new in v2.5.7-pre10.* If you change the radio model on a computer where YWC was already set up, the wizard asks you to restart YWC from its tray icon so every page uses the new radio. *New in v2.5.7-pre5.*

The radio steps save the radio model, serial port, baud rate and band plan. The steps below do the same job by hand in Settings.

### 3.2 Setting up by hand

**Required — radio connection:**

1. Open a browser and go to **http://localhost:8080**. If port 8080 was already in use (e.g. Plex, Jenkins, MiniTool ShadowMaker), YWC will have automatically picked the next free port from 8081–8089.
   - **Windows:** hover over the YWC tray icon by the clock to see the actual URL — or double-click the tray icon to open it.
   - **macOS:** use the menu-bar status item (Open), or check the console log.
   - **Linux / Docker:** use the URL printed at startup, or `http://<host>:8080` from another device on the LAN.
2. Click the **Settings** link in the navigation bar.
3. Set **Radio Model** to your transceiver: **FTdx101MP** (200 W, dual receiver), **FTdx101D** (100 W, dual receiver), **FTDX3000** (100 W, single receiver), **FTdx10** (100 W, single receiver), **FT-710** (100 W, single receiver), **FT-991A** (100 W, 50 W on 2 m and 70 cm, single receiver), **FT-847** (100 W, 50 W on 2 m and 70 cm, frequency, mode and meters only; see [The FT-847](#the-ft-847)), or **FT-817**, **FT-818**, **FT-857** or **FT-897** (frequency, mode and meters only; see [The FT-817, FT-818, FT-857 and FT-897](#the-ft-817-ft-818-ft-857-and-ft-897)).
4. Set **Serial Port** to the radio's **Enhanced** (CAT) virtual port — not the Standard / TX-control port if two appear:
   - The list shows each port with the name your computer gives it, so you can tell the radio from a keyer or another radio. The port that looks like a Yaesu's CAT port is marked **★ Yaesu CAT port (Enhanced)**, and a line under the box points to it. YWC only reads the names; it doesn't open any port to find out, and you still choose. If you pick the Standard port by mistake, the line under the box says so.
   - **Windows:** a COM port (e.g. `COM3`). Use **Diagnostics → Ports** or Device Manager (*Silicon Labs Dual CP210x… Enhanced COM Port*).
   - **macOS:** prefer a `/dev/cu.*` device (e.g. `ls /dev/cu.usbserial-*` in Terminal). Try the other `cu.usbserial-…` node if Test Connection fails.
   - **Linux / Docker:** `/dev/ttyUSB0`, `/dev/ttyACM0`, or a stable `/dev/serial/by-id/…` path. In Docker the path inside the container should match what you passed via `YWC_SERIAL_DEVICE`.
5. Set **Baud Rate** to match the radio's CAT baud rate. The factory default is **38400** on all supported radios. You can verify or change this on the radio under **Menu → CAT Rate**.
6. Select your **Band Plan**: Region 1 (Europe/Africa/Middle East), Region 2 (Americas), Region 3 (Asia-Pacific), or Japan.
7. If you run digital modes (FT8, FT4, RTTY, PSK) via USB audio, see the FAQ (§15) for a one-time radio menu change needed on the radio itself — it's not configurable from YWC.
8. On a headless macOS/Linux/Docker host, turn **off** **Automatically exit when no browser is connected** in Settings (Docker already forces this off) so closing the browser does not stop the CAT server.
9. Click **Save Settings**, then **Test Connection**. A green tick means the app is talking to the radio.

If you see a red cross, double-check the serial port (Enhanced vs Standard) and baud rate. On **Windows or macOS**, if the ports are missing or CAT still never answers, install the Silicon Labs CP210x VCP driver and reboot ([§2.4](#24-usb-serial-driver-windows--macos--linux)). On **Linux**, confirm your user (or the container's dialout group) can open the device — you normally do not need Silicon Labs' package. See [§15.11](#1511-test-connection-fails--cat-does-not-respond-over-usb).


**Optional — extras you can set up later in Settings:**

- **SDR spectrum display** (Section 6.3) — **Windows host only**; connect an SDR to your radio's 9 MHz IF output to get a live spectrum and waterfall.
- **DX cluster** (Section 6.6) — connect to a DX cluster server to overlay live DX spots on the spectrum (and populate the DX Spots list on any host).
- **CW memory messages** (Section 6.5) — pre-fill the M1–M5 CW keyer memories.
- **Roofing filters** (Section 6.4) — tell the app which optional roofing filters are fitted on your radio so the dropdown shows only the ones you actually have.
- **Voice Control** (Section 17) — **Windows host only**.

None of these are required for basic operation. Get the radio connection working first; come back for the extras when you want them.

---

## 4. Starting the Application

### Windows

Double-click the **Yaesu Web Control** shortcut on your desktop. The app starts in the background and — with **Open browser automatically on startup** enabled (the default) — your default browser opens to whichever port YWC managed to bind (usually `http://localhost:8080`, but YWC will fall back to 8081–8089 if 8080 was already in use). If you turned that setting off, use the tray icon’s **Open** action (or browse to the URL yourself). The very first time YWC starts on a computer, the browser opens on the **setup wizard** ([§3.1](#31-setup-wizard)), so you can choose your radio and its port before anything else. After that, YWC opens on the page you used last: Classic, Experimental, Radio or RTTY Contest. Classic until you open another. Pop-out windows don't count. A page named on the shortcut ([§5.24](#524-rtty-contest)) still wins. *New in v2.5.7-pre10.*

A small **YWC tray icon** appears in the Windows system tray (down by the clock, possibly under the **Show hidden icons ︿** arrow). The tray icon is your "the app is running" indicator and gives you a clean way to manage it without juggling Task Manager:

- **Hover** over the icon — a tooltip confirms the version and the actual URL (e.g. `http://localhost:8080` or `http://localhost:8081`). If you ever wonder which port YWC ended up on, this is the fastest way to check.
- **Double-click** the icon — opens YWC in your default browser (handy if you've closed all browser tabs and need to get back to the app).
- **Right-click** the icon — opens a menu:

| Menu item | What it does |
|---|---|
| Open Yaesu Web Control | Opens YWC in your default browser, on the page you used last. |
| Setup wizard | Opens the setup wizard ([§3.1](#31-setup-wizard)), to choose the radio, port, baud rate and band plan again. |
| About — version vX.Y.Z | Shows version, release date, and licence. The browser About page (top nav bar) has full details and a Copy diagnostics button. |
| Open user data folder | Opens `%APPDATA%\MM5AGM\Yaesu Web Control\` in File Explorer — handy for grabbing the backup zip after export, or inspecting/editing JSON files. |
| Exit Yaesu Web Control | Confirms then shuts the app down cleanly. If a front panel setting changed since your last save of the radio menu, it offers to save first. WSJT-X / Log4OM / JTAlert / GridTracker / Fldigi lose their CAT connection until you restart YWC. |

![YWC tray icon with right-click menu open, showing Open / About / Open user data folder / Exit](pictures/SystemTrayIcon.png)

### macOS

Launch **Yaesu Web Control** from Applications (DMG install — [§2.2](#22-macos-dmg)), or run `dotnet run --framework net10.0` from a source checkout. Either way Kestrel starts and a **menu-bar status item** offers the same Open / About / Open user data folder / Exit actions as the Windows tray. User data lives under `~/.config/MM5AGM/Yaesu Web Control/`. With **Open browser automatically on startup** enabled (default), the browser opens on a desktop Mac; if you turned it off (or it didn’t open), use the menu-bar **Open** item or browse to the URL yourself.

### Linux (from source)

Same host as macOS, but **no tray**. Watch the console for the listening URL, open a browser yourself, and stop with **Ctrl+C**. For a shack Pi that should stay up with no tabs open, disable **Automatically exit when no browser is connected** in Settings.

### Linux Docker

`docker compose up -d` keeps the container running. There is no tray and no auto-opened browser. Point any browser on the LAN at `http://<host>:8080`. Stop with `docker compose down`. Logs and `appsettings.user.json` are on the data volume.

If the radio is powered on and the serial connection is correct, a brief "Initialising…" overlay appears while the app reads the current radio state. After a few seconds the overlay disappears and all controls reflect the current state of the radio. This includes frequencies, mode, antenna, AGC, NB level, ATU state, VOX settings, FM repeater settings, CW keyer speed and break-in mode, IF width, IF shift, and more — no software defaults are applied.

**Closing the app:**

1. **Tray / menu-bar Exit** (Windows / macOS) — cleanest shutdown.
2. **Close YWC from the browser** — **Close YWC** in the Radio page's menu (under **EXIT**), in the Classic page's top bar, or the red button at the top right of the FT8 Tiles page opens a page with two big buttons: **Close YWC** and **Cancel**. Close YWC shuts the app down the same way as the tray's Exit, from any browser, including a tablet on the LAN, and frees the radio's COM port so another program (HRD, for example) can open it. If **Turn the radio off when Yaesu Web Control closes** is ticked in Settings, the page says the radio will switch off too. To start YWC again, use its desktop shortcut on the PC it runs on. In Docker the button is greyed out: use `docker compose down`.
3. **Close the browser and walk away** — when **Automatically exit when no browser is connected** is enabled (default on desktop hosts), YWC waits ~30 seconds then exits. Turn that setting **off** (or use Docker, which forces it off) to keep the CAT host running with no browser open.
4. **Force-quit** — Task Manager on Windows; Activity Monitor or Ctrl+C on macOS/Linux; `docker compose down` for containers. Use this only if something has hung.

**Accessing the app from another device:** If you set **Network Interface** to `0.0.0.0 (all interfaces)` in Settings (the default), the app is also accessible from any device on your local network. The Settings page shows the full URL for each network interface — bookmark one of these on your tablet or phone.

---

## 5. Main Control Panel

**Sliders and the mouse wheel.** Every slider on this page moves one step for each notch of the mouse wheel while the mouse is over it, with **Shift** held ten steps, for finer adjustment than dragging. Scrolling the page past a slider doesn't change it: if the page was scrolling a moment before, the wheel keeps scrolling the page. The sliders that set a transmit level (Power, MIC Gain, PROC Level, Mon level, the VOX sliders and the remote audio TX gain) only take the wheel after you click or tab to them, so a stray wheel can't raise the power.

### 5.1 Top Bar

The top bar contains navigation links, external application buttons, and the radio power button. The app name and current version number (e.g., **Yaesu Web Control v2.5.6**) are shown in the top-left corner.

**Update notification** — on startup the app silently checks the GitHub releases page for a newer version. If one is available, a small banner appears in the bottom-right corner listing what has changed, with a **Download** link that opens the releases page in your browser, and a **Dismiss** button. No banner appears if you are already on the newest version or if the internet is not available.

**What it offers you depends on which build you are running, and on nothing else.**

- **On a full release** — for example **v2.5.1** — the banner only ever tells you about another **full release**. Pre-releases are deliberately left out: if you want to try one you go and fetch it yourself from the [releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases), rather than being nudged towards a less-tested build while you're operating. There is no setting that changes this.
- **On a pre-release** — anything with a `-pre` in its name, such as **v2.5.2-pre6** — the banner also tells you about newer pre-releases, and marks them **Pre-release** so you can see what you are being offered. You chose to test, so leaving you on an old test build helps nobody; if you report something that three pre-releases ago fixed, neither of us finds out. When the finished version arrives you are offered that instead.

Either way the banner never offers you a nightly `unstable-` build, and dismissing it is remembered for that version.

**External app buttons** (WSJT-X, JTAlert, Log4OM, GridTracker, Fldigi) appear if they are enabled in Application Setup. The colour of each button indicates status:

| Colour | Meaning |
|--------|---------|
| Green | Application is running and connected |
| Yellow | Application is running but waiting for UDP data (WSJT-X only) |
| Red | Application is not running |

Click a button to launch the application. If it is already running, it is brought to the front.

The **WSJT-X** button also shows a red **TX** badge when WSJT-X is currently transmitting.

**POWER button** (top right) turns the radio on or off. The button is green when the radio is on and red when it is off.

**UTC clock** — a yellow `HH:MM:SS Z` clock sits just left of the Buy Me a Coffee button. Amateur radio operates on UTC for logging, contests and beacon schedules, so the time is always visible regardless of your PC's local time zone.

> **Where the time comes from.** The clock reads your **PC's system clock**, converted to UTC. There is no separate network time source — YWC trusts whatever Windows says the time is. Hovering the clock gives a one-line reminder; **clicking it** opens a popover with a full explanation and step-by-step instructions for verifying Windows time-sync.
>
> **Why this matters beyond just the clock display.** The same PC time is also used for:
>
> - The **Age** and **Time UTC** columns in the DX Spots list (§5.17)
> - The **15-minute spot age-out** (§5.4)
> - The **TX timeout warning** countdown (§5.10)
> - QSO timestamps in any external logger you're using (Log4OM, JTAlert)
>
> If the PC clock is wrong, all of those misbehave.
>
> **For users with constant internet**, Windows syncs against `time.windows.com` typically once a week or whenever the connection comes back. Your clock stays within a second of UTC without effort.
>
> **For users who operate offline a lot**, a typical PC clock drifts seconds-to-minutes per week. Fine for SSB casual logging, problematic for FT8 and contests. Re-sync whenever you reconnect to the internet (Windows Settings → Time & Language → Date & time → Sync now).

**Status line** — each VFO panel has its own compact one-line summary directly below the IF Width row, banner-coloured to match the panel (blue for VFO A, green for VFO B):

```
VFO A:  40m / USB / 7.100.000 / 100W
VFO B:  17m / USB / 18.110.000
```

The line shows the current band, mode and frequency, with transmit power appended on the VFO A line. When split mode is active the VFO A line ends with **SPLIT  RX** and the VFO B line ends with **TX**, making the transmit-vs-receive role obvious at a glance. The line updates live whenever any of these values change.

---

### 5.2 Meters

A scrollable row of meters is displayed above the VFO panels. The leftmost slots are the S-meter(s) (and their optional history strips — see below). To the right of the S-meter(s) come the transmit-related meters, which depend on your radio model:

**FTdx101MP, FTdx101D** — two S-meters (VFO A / MAIN and VFO B / SUB, each an independent physical receiver chain) plus seven TX meters:

| Meter | What it shows |
|-------|--------------|
| S-meter A | Receive signal strength on VFO A / MAIN — always live |
| S-meter B | Receive signal strength on VFO B / SUB — always live |
| SWR | Standing wave ratio on the antenna — only active during transmit |
| Power | Output power in watts — only active during transmit |
| Compression | Speech compression in dB — only active during transmit |
| ALC | Automatic Level Control voltage — only active during transmit |
| Temp | PA temperature in °C |
| IDD | PA drain current in amps |
| VDD | PA supply voltage in volts. The dial is 40–55 V on the FTdx101MP and FTDX5000, whose 200 W finals run from 50 V, and 10–16 V on the FTdx101D, FTDX3000, FTdx10, FT-710 and FT-991A, which run from 13.8 V |

> **Why the radio's own front-panel meter is stuck on COMP/SWR while YWC is running.** On the FTdx101MP and FTdx101D, the radio's documented CAT command for reading SWR directly returns stale or wrong values, so YWC works around it by repeatedly telling the radio to display Compression and SWR on its own meter and reading both at once — about twice a second, for as long as YWC is connected. This is what YWC needs to show you an accurate SWR reading, but it also means you can't pick a different meter pair from the radio's own front panel while YWC is running; whatever you select gets overridden within half a second. This is expected behaviour, not a fault — there's no radio-side setting that avoids it.

**FTDX3000** — single S-meter (VFO A) plus the same seven TX meters — FTDX3000 is a single-receiver radio, so there is no VFO B S-meter.

**FTdx10, FT-710** — single S-meter (VFO A) plus SWR, Power, Compression, ALC, IDD and VDD. There is no Temp meter, because neither radio has a temperature reading over CAT. Their IDD and VDD scales are not yet calibrated against a real radio; if yours reads wrong, the Meter Calibration page can correct it.

**FT-991A** - single S-meter (VFO A) plus SWR, Power, Compression, ALC, IDD and VDD. There is no Temp meter, because the FT-991A has no temperature reading over CAT.

All meters update in real time — about five times a second at the default 200 ms **Meter Poll Interval** (Settings → Radio Connection). Not everything is read on every cycle: the S-meter(s) and transmit state are, while PA temperature, VDD and the antenna selection are read every two seconds, because they change slowly and reading them costs bus time the meters need. Meters that only apply to transmit automatically read zero when the radio is receiving. The S-meter(s) are always live.

> **Reading the SWR meter above 3:1.** The SWR dial is marked 1.0 to 3.0, so the
> needle stops climbing once the SWR passes 3:1 — a 3:1 match and a 10:1 match
> park it in exactly the same place. When that happens the readout under the dial
> turns amber, shows the true ratio, and adds a **▲** marker: for example
> **SWR 5.4:1 ▲** means the needle is against the stop and the real figure is
> 5.4:1. Trust the number, not the needle position, whenever the marker is showing.
> A screen reader announces the same reading as "5.4:1 - off scale".

The meter scales are calibrated to show meaningful units rather than raw ADC values. See Section 10 (Meter Calibration) if you want to adjust the calibration for your specific radio. Both S-meter gauges share the same calibration table — there's no separate MAIN/SUB calibration.

**S-meter history strip.** A small 30-second strip-chart can be shown to the left of each S-meter gauge in the top meter row (one per VFO on dual-receiver radios). Click the **S-hist** button in the top toolbar to toggle both on or off together (off by default; the choice is remembered between sessions). Each strip shows three things at once:

- **Green line** — the actual S-meter trace over the last 30 seconds. Lets you see QSB fading patterns and brief interference spikes that the analog needle barely registered.
- **Yellow dashed line** — the peak hold for the window, useful for noting a station's actual peak signal during an over without staring at the needle.
- **Red dashed line** — the noise-floor reference (the 10th-percentile reading in the window). When the line jumps up suddenly, a noise source has switched on — often a useful diagnostic when QRM appears.

The vertical axis is calibrated in S-units (S1, S5, S9, S9+30, S9+60) using the same calibration table as the analog gauge. The horizontal axis runs from **-30s** on the left to **now** on the right. The strip is purely a visual aid — none of the information is sent to the radio.

**Hiding the meters.** The **Hide meters** button at the end of the toolbar under the meters folds the gauges away, so the space goes to the spectrum and VFO panels. Only the gauges go: the Power, MIC Gain and PROC controls and the toolbar itself move up and stay, and the button becomes **Show meters** to bring them back. The meters keep reading while they are hidden, so they are current the moment they come back. The choice is remembered by the browser, so each PC or tablet keeps its own.

---

### 5.3 Power, Mic Gain and Speech Processor

**Power slider** — Sets the transmit power from 5 W to 200 W (FTdx101MP, FTDX5000MP and FTDX5000D) or 5 W to 100 W (FTdx101D, FTDX3000, FTdx10, FT-710 and FT-991A). Drag the slider to set the desired power level. The current value is shown to the right of the slider. The Power meter beside it is scaled to the same figure, so full output always reads at the top of the dial whatever the radio.

The radio is the source of truth for RF Power. On connect, YWC reads the radio's current Power setting via the `PC;` CAT command and reflects whatever the radio reports — so if you change Power on the radio's front panel while YWC is closed, the new value appears in YWC when you reopen it. (Earlier versions overwrote the radio's setting with YWC's last-saved value on connect; that was incorrect and is fixed in v2.3.7.)

The slider snaps to 5 W steps for ease of dragging, but the numerical label shows the radio's **exact** value. If the radio is set to an odd value like 73 W or 91 W via the front-panel knob, the label reads `73 W` or `91 W` even though the slider visually sits at the nearest 5 W mark. Moving the slider yourself sends the chosen 5 W step to the radio, overwriting the odd value.

**MIC Gain / Data Out Gain slider** — Sets the microphone gain (0–100). When the radio is in a data mode (DATA-U, DATA-L, PSK, RTTY, or DATA-FM), the label changes to **Data Out Gain** automatically.

**PROC button** — Toggles the speech processor on and off. The button is amber when the processor is active and grey when off. The speech processor increases the average power of your transmitted audio, which can improve readability at the other end — particularly useful for SSB DX and pile-ups.

**PROC Level slider** — Sets the speech processor compression level (0–100). A typical starting point is around 50. Higher values increase average power further but can make the audio sound over-processed and harder to copy. Monitor the compression meter while speaking and aim for 6–10 dB of compression. Both the PROC on/off state and the level are saved and restored when the app restarts.

---

### 5.4 Spectrum Display

The spectrum display is only visible if an SDR device has been configured in Settings (**Windows host only** — see §6.3). It shows a real-time spectrum and scrolling waterfall of the band around the current VFO A frequency.

This panel is drawn by YWC from your SDR. It is not the radio's own scope, and nothing here changes what the radio is displaying. To drive the radio's screen instead — its span, waterfall or 3DSS, reference level — see §5.20. That needs no SDR at all, though seeing the radio's screen in the browser rather than looking at the rig needs the Radio Display capture hardware (§19).

**Span buttons** — Click **1k**, **2k**, **5k**, **10k**, **20k**, **50k**, **100k**, **200k**, **500k**, **1M**, **2M**, **5M** or **8M** to change the visible bandwidth. These are the FTdx101's own scope spans plus 2, 5 and 8 MHz, so the browser and the front panel speak the same language. The display recentres on the VFO. From **100k** down the change is instant — the SDR keeps running and only the slice it sends changes (see §6.3 for how); from **200k** up the SDR is retuned, which pauses that panel for a few seconds. For CW, **20k** shows a whole sub-band with each station a few pixels wide and easy to click; **1k** and **2k** show one station as a broad hump, which is what the radio's own scope shows at those spans too — a keyed carrier is not a needle at 7.6 Hz per bin. The **RX** button on the panel opens the SDR's receiver settings (see [§6.3](#63-sdr-spectrum-display)).

**Passband** — tick the **Passband** box (beside the span buttons) to draw the receiver's IF passband as a shaded band on the trace, with the amber dial marker inside it. Its width and position follow the radio's IF Width and IF Shift, so it shows exactly which slice of the band you are listening to, and it moves as you change either control. On the FTdx101 the marker sits at the station's true frequency — see the note on where signals are drawn in §6.3. In **DATA-L** and **DATA-U** the radio centres its filter on the **DATA SHIFT (SSB)** menu (FUNC → RADIO SETTING → MODE PSK/DATA, 1500 Hz by default) rather than on 1500 Hz, so on the FTdx101 YWC reads that menu from the radio each time a VFO goes into DATA-L or DATA-U, and the trace, the shaded passband and the Filter Function Display follow it. If you change DATA SHIFT while you are in a DATA mode, switch mode away and back to pick it up. The setting is remembered per VFO across browser reloads.

> **In RTTY-L and RTTY-U** the radio's RTTY filter sits on the two tones, not where an SSB filter would be, so the shaded band straddles the amber dial marker: the dial is the upper tone and the other is 170 Hz below it (at the default 170 Hz shift). A wide RTTY filter grows mostly away from the tones, the way the radio's own filter does. The filter display under the S-meter shows the same, centred on 2210 Hz audio (mark + half the shift) rather than 1500. This was measured on the FTdx101MP at the default **MARK 2125 / SHIFT 170** and **POLARITY RX NOR**; YWC reads your radio's MARK and SHIFT and follows them.

![Spectrum panel at a narrow span on the CW end of 20 m — the receiver's passband is shaded around the amber dial marker, and each CW station is a separate line](pictures/Spectrum_Passband.png)

**Click to tune** — Click anywhere on the spectrum **or the waterfall** to tune VFO A to that frequency. A click on a signal trail in the waterfall QSYs to the frequency of that column, which is the natural way to chase an interesting signal you can see slowly drifting down the screen. **The mode also changes automatically** to match the segment of the band you clicked into — CW below the digital sub-band, DATA-U around the FT8/FT4/RTTY watering holes, USB/LSB in the phone segment, FM at the top of 10m and on 2m/4m. If you click somewhere outside the recognised amateur bands the mode is left as-is. **You can turn the automatic mode change off** in **Settings → §6.1** (*Change mode automatically when tuning from the band plan*) — see the note below. In CW the click puts the station on your CW pitch, ready for the CW reader (§20) — see the note on where signals are drawn in §6.3.

> **Contest and off-band-plan operating — turning the mode change off.**
> The band plan is a convention, not a rule, and operators routinely work outside it:
> RTTY contests run well above 14.100, which the plan calls USB, and 40m SSB is used
> around 7.050, which the plan calls DATA-U. With the automatic change on, every click
> on the spectrum puts you back into the "right" mode, so selecting the mode you actually
> want only lasts until your next click.
>
> This is worth more than the annoyance it looks like. Your radio takes transmit audio
> from the **microphone** in SSB (`SSB MOD SOURCE` defaults to `MIC`) but from the
> **rear/USB port** in DATA (`DATA MOD SOURCE` defaults to `REAR`). So a mode change you
> did not ask for can quietly cut your data software out of the transmit path — and
> because receive audio is produced in every mode, you will not notice until you
> transmit and nothing goes out.
>
> Untick **Change mode automatically when tuning from the band plan** in
> **Settings → §6.1** and YWC leaves the mode entirely to you. Clicking the spectrum,
> clicking a DX spot row, and stepping through spots from the keyboard then tune only.
> Tuning offsets still follow the mode the radio is *actually* in, so a click on a RTTY
> signal lands where that mode needs it. In the radio's own **RTTY-L** the dial sits on the
> signal's mark tone, just as it sits on the signal in CW, so click the middle of the two
> tones and the dial goes to mark, ready for the radio's RTTY decoder. In **DATA-L**, the
> usual mode for AFSK RTTY where your software makes the tones, the dial is the suppressed
> carrier, so a click puts it above the signal with the two tones where your RTTY
> software is listening. YWC takes those tones from the **Mark**, **Shift** and **Rev** in
> the RTTY Tuner ([§22.2](#222-mark-shift-speed-and-rev)): 2125 Hz and 2295 Hz unless you change
> them, which is the default in most RTTY software. If your software uses a different
> mark, 1415 Hz for example, which puts the pair in the middle of the SSB passband, open
> the tuner once and type it into **Mark**. Every click after that uses it, whether the
> tuner is open or not. The radio's RTTY MARK menu plays no part in DATA-L, since your
> software makes the tones.
>
> Choosing a named segment (CW, FT8, SSB, RTTY) from a VFO’s band dropdown still sets
> that segment’s mode either way. That is a choice you made by name, not a mode guessed
> from a frequency.

**Drag to tune** — Hold the left button on the spectrum or the waterfall and slide sideways. The signals follow the pointer, so dragging right tunes down and dragging left tunes up, and the station you grabbed stays under the pointer as the display recentres. A press that moves only a few pixels is still an ordinary click-to-tune. A drag never changes the mode, even with the automatic mode change on. The dial lands on a 10 Hz boundary.

**Mouse wheel to tune** — Scroll the mouse wheel over the spectrum to tune that panel's VFO up or down by one **tuning step**. The step starts at 1 kHz and is remembered per VFO across browser reloads. Four things set it, and they all set the same thing:

- **The Step box** on the spectrum's control bar, beside Smooth — anything from 1 Hz to 10 MHz.
- **Right-click on the spectrum** for the same list as a pop-up menu, with the current step ticked. Escape or a click elsewhere closes it, and the arrow keys, Home and End move through it.
- **Click a digit in the frequency display** — the digit you pick becomes the wheel step, so clicking the 100 Hz digit gives you a 100 Hz wheel. This is usually the quickest route, because you are already pointing at the digit you want to work in. Every digit works, including the leftmost one: the display shows eight digits, so the coarsest step you can click is 10 MHz.
- **The Voice Nudge Step Size** for that VFO, from its dropdown or by voice. The wheel and the voice nudge share one step per VFO, so changing either moves the other — except at the top of the range: voice has no phrase for 1 MHz or 10 MHz, so picking either of those for the wheel leaves the voice nudge step where it was.

Every change is announced to screen readers. 1 Hz is now offered everywhere, including the voice nudge — Bruce VK2RT asked for it in [discussion #168](https://github.com/mm5agm/Yaesu_Web_Control/discussions/168), because 1 kHz is far too coarse for chasing RTTY. I have measured the FTdx101MP honouring a 1 Hz step set over CAT exactly, on both receivers; I have not measured the other models. Note that AM and FM bottom out at 10 Hz on the radio's own dial on every model, so a 1 Hz wheel step may not be honoured in those modes.

**Frequency crosshair** — Move the mouse over the spectrum to see the exact RF frequency at the cursor position displayed above the waterfall.

**Panel height** — the whole spectrum panel can be made taller. There are two ways, and they set the same thing:

- **The Height box** on the control bar, beside Passband — **50%**, **75%**, **100%**, **150%**, **200%** or **300%**, where 100% is the normal height (280 pixels). This is the one to use if you just want it bigger without fiddling, and it is always on screen however tall the panel has become.
- **The grip along the bottom of the panel** — a full-width strip with a dotted marker in the middle. Drag it down for more, up for less. Anything between 40 and 1000 pixels is allowed, so you are not limited to the six presets — when you drag to a size that is not one of them the Height box shows that size as a percentage, such as **137%**. **Double-click the grip** to go straight back to the default height.
- **At the short end the frequency scale drops out.** Below about 80 pixels there is no room for both the labels and the trace, so the labels go and the trace keeps the space — which is the point of a short panel. The Height box does not go that low; dragging the grip does, and at the 40-pixel floor the whole card is about 135 pixels tall, most of which is the title bar and the control bar above the trace.

  The grip also takes the keyboard. Tab to it (or click it once) and use **up and down arrows** to change the height 10 pixels at a time, **Shift** with them for 50, **Page Up / Page Down** for 100, and **Home** / **End** for the smallest and largest sizes. When you reach it with Tab, an amber outline shows it has the keyboard. It works with a finger on a tablet too.

The height is remembered per VFO across browser reloads, and A and B are independent, so you can run a tall VFO A and a short VFO B if that suits how you operate. The split between the trace and the waterfall (below) is kept as a proportion, so both grow together when you make the panel taller. Bruce VK2RT asked for this in [discussion #171](https://github.com/mm5agm/Yaesu_Web_Control/discussions/171).

> A very tall panel is more work for your browser to draw, because the waterfall has to be redrawn in full on every frame and there is simply more of it. On a desktop PC you will not notice. On a Raspberry Pi, or any low-powered machine, come down a size or two if the waterfall starts to stutter.

**Hiding the spectrum** - the **Hide spectrum** button above the spectrum panels folds the spectrum and waterfall away, leaving only the button, which becomes **Show spectrum**, and a note of what each SDR is doing (for example "VFO A: Live"). The choice is remembered by the browser. The spectrum also folds by itself while no SDR is streaming (still connecting, disconnected, or a driver missing), so a dead panel doesn't take up the page, and it comes back by itself when the SDR starts sending. Press **Show spectrum** while it is folded that way to open the panel and read the reason on it; that isn't remembered. With no SDR configured at all, the spectrum section doesn't show.

**Hiding the VFO panels** - the **VFOs** button beside the title of each spectrum panel ("Spectrum - VFO A") hides both VFO panels (VFO A and VFO B) and shows them again, so the page can be just the spectrum, for example alongside RTTY Tune in a contest. The arrow on it points up while the panels show and down while they are hidden. Nothing on the radio changes, and keyboard shortcuts and voice control still work while the panels are hidden. The choice is remembered by the browser. If no spectrum is showing (no SDR configured, the SDR has stopped, or the spectrum is folded) the VFO panels always show, so they can never be left hidden with no button to bring them back.

**Resize spectrum vs waterfall** — Hover the horizontal boundary between the spectrum trace (top) and the waterfall (bottom); the cursor becomes a vertical-resize arrow. Drag up to give the spectrum more vertical room — useful when you're hunting weak signals close to the noise floor. Drag down to give the waterfall more history. The ratio is remembered per VFO across browser reloads, so the next time you open YWC the panel is back the way you left it. Two short grey grip-bars at the centre of the boundary mark the handle; they turn cyan while you're dragging.

**Automatic noise floor** — you no longer set a floor level by hand. YWC tracks your band noise continuously and pins it near the bottom of the panel automatically, so the trace stays framed the same way whether the band is quiet or busy and whichever SDR you use. As conditions change the floor re-tracks on its own; there is no floor slider to chase.

**Range slider** — Sets the vertical scale of the spectrum trace as **dB of headroom above the auto-tracked noise floor**, from 5 dB up to 160 dB (default 60). Drag it **left** for a smaller range to make peaks taller — a zoom into weak signals sitting just above the noise. Drag it **right** for a larger range to flatten the trace and keep strong signals from clipping off the top. Because the floor is pinned automatically, the Range slider only decides how much of the scale sits above it. Set independently per VFO and remembered across browser reloads.

**Bright slider** — Brightens the **waterfall**, lifting weak signals up its colour scale so faint trails stand out. It does not touch the spectrum trace above — the trace auto-ranges (see Range slider), so Bright works purely on waterfall brightness. At its **Off** end the waterfall sits at a genuinely dark baseline, with the colours keyed to the auto-tracked noise floor so only real signals show colour; slide it up to bring the weakest trails out as far as you want. (This replaced the old **Gain** slider — once the trace scaled itself automatically, Gain only ever changed waterfall brightness, so it became a proper brightness control.) Set independently per VFO and remembered across browser reloads.

**Speed slider** — Controls how fast the waterfall scrolls, from **Full** speed down to **1/128**. Drag it left to slow the waterfall down if signal trails are scrolling past faster than you can read them; the spectrum trace above it keeps updating live regardless of this setting. Set independently per VFO and remembered across browser reloads.

**Look** — beside Smooth. **Sharp** (the default) draws the spectrum the way the audio waterfall does: a sharp thin line with no smoothing and no shading, and a black, blue, yellow, red and white waterfall whose colours cover the same levels as the trace, so a signal's colour matches its height. Smooth is greyed out in Sharp. **Classic** is the smoothed trace with a shaded area under it. **When to use Classic:** Sharp shows each signal crisply, and strong and medium signals stand out far more. Classic smooths the noise and keeps it nearly black, so the very faintest traces stand out a little better there. If you're hunting a weak DX station that could be in the noise, try Classic. Its smoothed trace is also calmer for watching SSB. Set per VFO and remembered across browser reloads. The Radio panel has the same choice in its SCOPE panel ([§5.23](#523-radio-panel)).

**Smooth slider** — Averages neighbouring FFT bins together to flatten the noise floor's bin-to-bin grass, from **Off** up to 8 bins either side (default 2). Drag it right for a calmer, smoother-looking floor; drag it left for peaks that keep their full height. **If you are working CW, set this to Off.** A CW signal is a single carrier occupying roughly one FFT bin, so averaging it against its neighbours costs it real amplitude — at the old default of 6 (a 13-bin window, about 3.2 kHz at a 250 kHz span) a CW station could be plainly visible in the waterfall and have no peak at all in the trace above it. SSB is wide enough not to suffer this. Set independently per VFO and remembered across browser reloads.

**DX cluster spots** — If you have configured a DX cluster server in Settings (see §6.6), incoming spots are overlaid as small yellow callsign labels along the top of the spectrum at each spot's frequency. Clicking on a spot (within a few pixels of its marker) tunes VFO A exactly to that frequency. Spots outside the current span are not drawn; spots older than the configured age (default 15 minutes) are removed automatically.

**How spots are filtered for display** — the spectrum panel shows any spot whose frequency falls inside the currently visible window (VFO A ± half the span). When you change band, VFO A moves and the spectrum recentres, so the visible spots change automatically to match the new band. There is no explicit band filter — just a "is this spot inside the visible window?" check. In practice this means you see only the current band, because amateur bands have large gaps between them. If you zoom out to a 2 MHz span you'd technically see a wider chunk, but adjacent bands rarely overlap that window.

The cluster feed itself is not band-filtered by YWC — spots arrive for every band the cluster carries. They are all kept client-side; only the ones inside the visible window get drawn. To reduce traffic at the source (for example, to receive only 20 m and 40 m spots), add a line like `set/filter band 20 or band 40` to **Settings → DX Cluster → Post-login commands**. That filter runs on the cluster server and cuts down on spots before they reach YWC.

On crowded bands (the lower end of 20m on a contest weekend, for example) labels are stacked across up to five rows to avoid overlap. If even five rows can't fit everything in a tight cluster of nearby frequencies, **the app drops the spots that don't fit rather than letting labels overlap and become illegible**. The dropped spots are still in the underlying spot list — they just aren't drawn. Zooming the spectrum to a narrower span (e.g. 250k or 500k) spreads spots out and reveals the ones that were hidden.

**Decluttering with the watch list** — if cluster traffic is making the spectrum unreadable, open the DX Watch popup (§5.14) and tick **Show only watched callsigns**. Every yellow (non-watched) spot disappears from the spectrum and the DX Spots list, leaving only the red watched-list matches. Toast / beep / voice alerts still fire as normal on watched spots; the toggle only changes what's drawn. Untick to bring all spots back. Setting is remembered per browser.

**Band-plan markers** — small cyan tick marks at the bottom of the spectrum show the standard activity frequencies for the currently visible band: CW, FT8, RTTY, SSB DX window etc. The exact frequencies come from your selected IARU region (§6.1 Band Plan). The markers update automatically as you change band or zoom the spectrum; only segments whose frequency falls inside the visible window are drawn. Where two markers would overlap (e.g. FT8 at 14.074 and RTTY at 14.080 — only 6 kHz apart), the labels stack vertically so both remain readable. They're a quick orientation aid — especially helpful when visiting an unfamiliar band — and they don't interact with anything; nothing happens if you click them.

**Band-edge guard rails** — dashed red vertical lines drawn at the lower and upper edges of every amateur band that falls inside the visible window. They make it immediately obvious when you've tuned outside the amateur allocation (e.g. clicking 14.396 MHz on the spectrum lands you above the 20m upper edge at 14.350 — the red line is right there, telling you why no DX cluster spots are appearing and why the mode hasn't auto-changed). The edges use the worldwide amateur envelopes (the broadest limits across all regions), so a Region 1 operator may see a guard rail slightly beyond their own legal limit on a few bands — never the other way round.

A status badge in the spectrum panel shows the current SDR state: **No SDR**, **Connecting…**, **Live**, or **Disconnected**.

A second small badge in the **top-right corner of the spectrum canvas** shows the DX cluster connection state — green for *connected*, amber for *connecting*, red for *disconnected*, grey for *off*. See Section 6.6 for cluster setup and troubleshooting.

---

### 5.5 VFO Panels

There are two VFO panels side by side:

- **VFO A** (blue border) — the main receiver, present on all supported radios.
- **VFO B** (green border) — on the FTdx101MP and FTdx101D this is a fully independent sub-receiver. On single-receiver radios (**FTdx10, FT-710, FTDX3000, FT-991A**) there is only one physical receiver chain inside the radio, so VFO B is a frequency / mode memory slot through which the single receiver is steered.

Both VFO panels stay full colour and fully editable on every supported radio — including single-receiver models (FTdx10, FT-710, FTDX3000, FT-991A). On those radios the toolbar **RX** / **TX** selectors show which VFO is receiving and transmitting; you can still set the other VFO's frequency, mode, and controls without swapping first. On **dual-receiver radios** (FTdx101MP / FTdx101D) an amber ring marks which band (MAIN / SUB) the main tuning knob currently controls.

**S-meter location — not in the VFO panels.** From v2.3.9 the S-meter(s) and their 30-second history strips live in the **top meter row** (just below the toolbar), not inside the VFO A / VFO B panels.

On **dual-receiver radios** (FTdx101MP / FTdx101D) there are **two** S-meter gauges side by side — VFO A / MAIN first, then VFO B / SUB — each with its own history strip, since MAIN and SUB are independent physical receiver chains with their own calibrated S-meter (`SM0;` and `SM1;` respectively). On **single-receiver radios** (FTdx10 / FT-710 / FTDX3000 / FT-991A) there is only **one** S-meter gauge, since there's only one physical receiver.

**Antenna selector visibility:** the per-VFO antenna dropdown is hidden on radios with a single antenna jack (**FTdx10, FT-991A**) since there is nothing to select between. Radios with multiple antenna jacks (FTdx101MP, FTdx101D, FT-710, FTDX3000) keep the selector.

Both panels have identical controls — changing a control on either panel writes to the radio.

**VFO-B toggle** — the **VFO-B** button in the toolbar shows or hides the VFO B panel. The last state is remembered across sessions.

**Clarifier strip** — the strip under the VFO panels holds the clarifier (RIT/XIT): which VFO it applies to, OFF / RX / TX / RX+TX, and the offset. Its **Hide** button at the right-hand end folds the controls away and leaves only the word **Clarifier** and a **Show** button. Hiding it changes nothing on the radio, and the choice is remembered by the browser.

**A↔B Swap** — the **A↔B** button in the toolbar swaps the frequencies and modes between VFO A and VFO B in one click. Available on all supported radios.

**B→A Copy** — the **B→A** button copies VFO B's frequency and mode into VFO A. **VFO B is left unchanged.** This is the right control to use when you want to transmit on VFO B's settings without enabling split — after the copy, VFO A holds the same frequency and mode as VFO B and the radio transmits normally on VFO A. Different from swap (which exchanges both VFOs), and different from split (which leaves the VFOs alone but uses VFO B as the TX frequency only while in RX/TX mode).

**A→B Copy** — the **A→B** button is the mirror operation: copies VFO A's frequency and mode into VFO B with VFO A left unchanged. Useful for seeding VFO B from your current operating frequency before nudging one of the two (e.g. to set up split manually).

**Split** — enables split operation: VFO A is the receive frequency, VFO B is the transmit frequency. The button turns red and shows **Split ON** when active. Pressing it again turns split off. **No frequencies are changed** — whatever VFO B is currently set to becomes the TX frequency. Use this button whenever you want to transmit on a different frequency from your receive frequency, including cross-band split (e.g. listening on 20m, transmitting on 6m) or any arbitrary TX offset.

**+5k (Quick Split)** — a DX pile-up convenience button. It always sets VFO B to **VFO A + 5 kHz** and enables split in one click. Use this when a DX station says "listening 5 up". It is not a general-purpose split button — it will overwrite whatever VFO B was set to. For any split scenario other than +5 kHz, set VFO B to the desired TX frequency first and then press **Split**.

> **Example — cross-band split (6m TX, 20m RX):**
> 1. Tune VFO A to your 20m listening frequency
> 2. Tune VFO B to your 6m transmit frequency
> 3. Press **Split** — you are now receiving on 20m and transmitting on 6m
> 4. Do **not** press +5k, as that would move VFO B back to 20m + 5 kHz

**RX / TX VFO selectors (single-receiver radios only).** On the single-receiver radios (**FTdx10, FT-710, FTDX3000, FT-991A**) a pair of small selectors — **RX [A│B]** and **TX [A│B]** — sits next to the Split and +5k buttons. They let you choose the receive VFO and the transmit VFO **independently**, instead of being limited to the fixed "VFO A receives, VFO B transmits" that the Split button gives. There is no separate split toggle here — **split is derived automatically: you are in split whenever the RX and TX VFOs are different.** That makes all four combinations available directly:

| RX | TX | Result |
|----|----|--------|
| A | A | Normal — receive and transmit on VFO A |
| A | B | Standard split (the same as the Split button) |
| B | A | Reverse split — receive on B, transmit on A |
| B | B | Normal — receive and transmit on VFO B |

**On the FT-991A, RX B is greyed out.** The FT-991A has no CAT command to move its receiver to VFO B, so only the two rows with RX on A are available from YWC. To listen on VFO B's frequency, press **A↔B** in YWC to swap the two frequencies, or press **A/B** on the radio. TX A and TX B both work.

The currently selected **RX** button is filled **green** (receiving); the selected **TX** button is filled **red** (transmitting) — the same colour convention as the radio's front panel. Unselected buttons stay outlined. The selectors follow the radio live, so if you change the receive or transmit VFO at the rig the buttons update to match.

These selectors are **not shown on the dual-receiver FtdX101MP / FtdX101D**, where VFO A and VFO B are two independent physical receivers. On those radios you choose the operating (receive) band by clicking a VFO panel's header, and the transmit VFO follows the **Split** button — see §5.5 above and §5.10 Transmit Controls.

---

### 5.6 Frequency Display and Tuning

The frequency display shows the current VFO frequency in MHz to 1 Hz resolution (e.g., **14.074.000**).

**Digit tuning with the mouse wheel:**

1. Click on any digit in the frequency display. The selected digit is highlighted.
2. Roll the mouse wheel up to increase that digit, or down to decrease it.
3. Carry-over is automatic — for example, scrolling 9 → 0 on the kHz digit also increments the 10 kHz digit.
4. The radio tunes **live as you scroll** — the frequency is sent several times a second so the rig tracks the display in real time, and the final position is always sent when you stop.
5. Click anywhere outside the frequency display to deselect.

**Clicking a digit also sets the spectrum wheel step.** Whichever digit you select becomes the step the mouse wheel uses over that VFO's spectrum panel — click the 10 Hz digit and the spectrum tunes in 10 Hz. The step is latched when you click, so it survives deselecting. See §5.4 for the other three ways to set it.

**▲ / ▼ step buttons** — small up/down buttons appear below the frequency display (always on a tablet or phone, and on any device when *Show frequency arrow buttons* is enabled in Settings for accessibility). Tap a digit to select it, then press **▲** / **▼** to step it. **Press and hold to repeat**, and the radio tunes live as it steps — it now tracks each step in real time rather than only jumping to the final value when you release.

---

**On-screen frequency keyboard:**

A numeric entry button (**⑁**) appears to the right of the **MHz** label on each VFO panel. Click or tap it to open a floating on-screen number pad for typing in a frequency directly.

The keyboard pre-fills with the current VFO frequency when it opens. The display shows the frequency as **XX.YYYYYY MHz** with the current digit position highlighted in blue.

You can enter digits by clicking the on-screen buttons **or by typing on your physical keyboard** — whichever is more convenient.

| Key | Action |
|-----|--------|
| **0–9** | Enter a digit at the cursor position and advance the cursor one place to the right |
| **.** | Decimal point: the digits typed so far are the megahertz, and the rest is zeroed. Type **3 . 6 3** for 3.630 MHz, or **1 4 . 0 7 4** for 14.074 MHz |
| **000** | Zero the last three digits (the hertz) |
| **◀ / ▶** | Move the cursor left or right without changing any digit |
| **⌫** | Zero the digit at the cursor and move the cursor left |
| **CLR** | Reset all digits to zero |
| **↵ Enter** | Validate and send the frequency to the radio, then close the keyboard |
| **✕** (title bar) | Close the keyboard without changing the frequency |
| **Esc** | Close the keyboard without changing the frequency |

The same actions are available from the physical keyboard: digit keys type digits; **.** or **,** is the decimal point; **← →** move the cursor; **Backspace** zeros the current digit; **Delete** clears all digits; **Enter** sends the frequency; **Esc** closes the keyboard.

If you enter a frequency outside the radio's range (0.030–75.000 MHz) an error message appears and the frequency is not sent.

**Moving and resizing the keyboard:** Drag the title bar to move the keyboard anywhere on screen (touch drag is also supported on tablets). Drag the bottom-right corner to resize it. The position and size are saved automatically and restored the next time you open the keyboard.

All keys have accessible labels for screen readers.

---

### 5.7 Receiver Controls

Each VFO panel has a row of dropdowns for the main receiver settings. All are two-way — if you change a setting on the radio's front panel, the dropdown updates automatically.

**Mode** — Select the operating mode:
LSB, USB, CW-U, CW-L, FM, FM-N, AM, AM-N, RTTY-L, RTTY-U, DATA-L, DATA-U, DATA-FM, DATA-FM-N, PSK

**Antenna** — Select the antenna connector: ANT 1, ANT 2, ANT 3.

Your antenna choice is **remembered per band per VFO**. Set Ant 1 on 20 m and Ant 2 on 6 m once, and switching between those bands later automatically restores the right antenna without you having to click again. VFO A and VFO B have independent memories — useful on FTdx101MP/D where Main and Sub can listen on different antennas at the same time, and on single-receiver radios where you might want different defaults depending on whether you're using VFO B as a scratch slot.

Existing installs auto-populate empty slots on the next startup with whatever the radio currently has, so you don't need to manually click through every band to seed it.

**Roofing Filter** — Select the roofing filter bandwidth: 12 kHz, 3 kHz, 1.2 kHz, 600 Hz, 300 Hz

Selecting a narrower roofing filter can change the IF Width as well. If IF Width is at 4.0 kHz and you drop the roofing filter from 12 kHz to 3 kHz, the radio itself pulls IF Width down to 3.0 kHz at that moment, and the IF Width dropdown and the Filter Function Display follow — the radio's own screen shows the same change. That is the radio's doing, not the app's: the app only sends the roofing filter command and reads the result back. It is a one-off adjustment, not a limit: you can widen IF Width again afterwards (3.5 kHz behind a 3 kHz roofing filter is allowed, and the roofing filter then does the real narrowing — see the Filter Function Display below), and going back to 12 kHz does not restore the width the narrower filter took away.

**Control column** (the two-column grid of dropdowns to the right):

| Control | Options |
|---------|---------|
| AGC | OFF, FAST, MID, SLOW, AUTO |
| IPO/AMP | IPO, AMP1, AMP2 |
| ATT | OFF, 6 dB, 12 dB, 18 dB |
| DNR | OFF, ON |
| NB | OFF, ON |
| NB Level | 1–20 (noise blanker depth; only relevant when NB is ON) |
| Auto Notch | OFF, ON |
| Man Notch | OFF, ON |
| Notch Hz | Slider 10–3200 Hz (only relevant when Man Notch is ON) |
| RF Gain | Slider 0–255. Controls the RF preamplifier gain. At 255 (maximum) sensitivity is highest; reducing RF Gain is useful when a strong nearby signal is causing overload that AGC and IPO cannot handle. |
| Squelch | Slider 0–255. Only shown when the VFO is in FM or FM-N mode. 0 = squelch fully open (hear everything); higher values cut off weaker signals. |

All of these settings are read from the radio when the app connects.

**Filter Function Display** — A compact display positioned alongside the band buttons, between the band button column and the receiver controls column. It draws the shape of the active DSP filter passband from the radio's current IF Width, IF Shift and notch/contour settings, labels the roofing filter, and fills the passband with the receiver's audio spectrum.

![The Filter Function Display in DATA-U at a 3 kHz IF Width on 20 m, with the FT8 stations filling the passband from edge to edge and the roofing filter named in the corner](pictures/Filter_Function_Display.png)

It is drawn the way the radio draws its own: across a fixed audio span of 0–4 kHz, with the passband where it really sits, so a 600 Hz SSB filter is a narrow slot a third of the way across and a 3 kHz one nearly fills the box — put the two side by side and they match. The difference is that this one has frequency labels along the bottom edge, which the radio's does not. (Versions up to 2.5.2 zoomed the axis to fit the passband instead, so the trapezium always filled the panel whatever the width; that mode is still in the code should it ever be wanted back.) The span only stretches when a passband would run past it — AM at 9 kHz, or a wide CW filter about a low pitch.

The trapezium is the DSP filter — the IF Width setting — and it grows and shrinks with that setting alone, as on the radio. The roofing filter is a separate, earlier filter, and where it is narrower than the IF Width you see it in the bars instead: a 300 Hz roofing filter behind a 2.9 kHz IF Width draws as a narrow hump of band noise in the middle of a wide trapezium, with a much lower floor either side, which is exactly what the radio's own display shows. Earlier versions clamped the trapezium to the roofing width, which was reasonable while the bars were not real; now that they are, it hid that hump.

- The **red-bordered trapezoid** represents the active **DSP filter passband** (the IF Width setting). The sloped sides reflect the filter roll-off characteristic at the passband edges.
- **Green bars** inside the trapezoid are the spectrum of the receiver's audio — what the filter is actually passing, the same thing the radio's own filter display draws. YWC gets that audio from the radio's USB sound device: set **Radio RX device** under **Settings → Remote Audio** (§18.2) and the bars appear; remote audio itself does not need to be switched on, and nothing is played anywhere. The host analyses the audio and sends the result to every open main page about twelve times a second; the USB device is opened only while a main page is showing and released when the last one closes. If Remote Audio *is* playing in the browser, the bars come from that instead, with slightly less delay. A switch on the same Settings card, **Show the radio's RX audio in the Filter Function Display**, turns the feed off if you would rather not have the device open. With no RX device set the trapezoid is drawn empty. Earlier versions filled it with a moving pattern that was not derived from any signal at all; that has been removed, because it looked exactly like received signal and it was described here as if it were.
- A **"Roof Nk" label** in the top-right corner shows the currently selected roofing filter (e.g. "Roof 3k", "Roof 12k", "Roof 600"). The trapezium does not change with it, so the label is how you see which roofing filter is in circuit — and, when it is narrower than the IF Width, the bars show its effect as described above.
- **Passband width** reflects the current IF Width setting.
- **Passband position** shifts left or right as the IF Shift slider is adjusted — the display updates live while dragging the slider. Where the passband sits in SSB was measured on my FTdx101MP with the audio feed above, one width at a time: widths of 850 Hz and below are centred on 1500 Hz, the IF centre (300 Hz is roughly 1350–1650 Hz), and the wider settings narrow in from the 3 kHz default with about a third taken off the low side and two-thirds off the high (2.4 kHz is roughly 300–2700 Hz). Earlier versions drew every SSB width starting at 300 Hz and growing upward, which put the trapezium in the wrong place at everything but 3 kHz — and, once the bars were real, put the signal outside it. In CW the passband is centred on your CW pitch for the narrow widths, measured the same way; once a width is too wide to sit centred on the pitch (from about 800 Hz with a 700 Hz pitch) its low edge stops at about 250 Hz and it grows upward from there, so a 3.5 kHz CW filter fills the display much as the radio's own draws it. Earlier versions centred every CW width on the pitch, which sent the wide ones off the left of the display.
- A **white downward arrow** appears on the top edge of the passband when the Contour filter is active, indicating the contour centre frequency. It moves as the contour frequency slider is adjusted.
- A **dark vertical bar** marks the Manual Notch frequency while Man Notch is on, and a **cyan wedge** marks the APF peak while APF is on (CW). Both sit at the frequency the radio is set to, so they move with the IF Shift slider along with the rest of the passband.
- The display updates automatically whenever any filter parameter changes, whether adjusted from the browser or from the radio's front panel.

---

### 5.8 IF Width, Audio Filter, IF Shift, and AF Gain

**IF Width** — Sets the DSP filter bandwidth.

The IF Width dropdown is **mode-aware**: the SH command code sent to the radio is the same in every mode, but the resulting bandwidth differs per mode. In SSB code 8 gives 1650 Hz; in CW the same code gives 400 Hz. The dropdown labels are rebuilt automatically when you change mode so they show the actual bandwidth the radio will use.

- **SSB modes** (LSB, USB) show the wide SSB widths — from 300 Hz up to around 3.2 kHz (4 kHz on FTdx10/FT-710).
- **CW, RTTY, PSK and DATA modes** (DATA-L, DATA-U) show the narrow widths — from 50 Hz up to 3 kHz or so. DATA uses this set because the radio does: in DATA, code 13 is 1.2 kHz, not the SSB set's 2.3 kHz. Earlier versions labelled DATA with the SSB widths, so picking "2.4 kHz" in DATA-U actually gave you 1.4 kHz. For FT8 and other wide data modes, pick **3.0 kHz** or wider.
- **AM and FM modes** hide the IF Width dropdown — the SH command does not apply in those modes (the radio uses fixed filters, or a separate narrow/wide mode toggle).

The first entry in the dropdown ("Default") is the radio's mode-dependent default, which varies by the selected roofing filter. The current width is read from the radio on connect; selecting a new value sends it immediately.

Selecting a roofing filter narrower than the current IF Width makes the radio reduce the IF Width to match, and the dropdown updates to show the new value — see the Roofing Filter note in [§5.7](#57-receiver-controls).

**Audio Filter button** — Opens the **Audio Filter** popout dialog for this VFO, where you can adjust the per-mode LCUT FREQ, LCUT SLOPE, HCUT FREQ and HCUT SLOPE. See [§5.18](#518-audio-filter-popout) for the full description. Replaces the IF Low Cut dropdown that was in this row in v2.3.9 and earlier — that control was sending a CAT command no current Yaesu HF radio actually supports, so it was a no-op. The new Audio Filter popout uses EX menu commands that the radio honours.

> **About the FTdx101 "4 kHz" firmware update** — Yaesu's 2023 firmware release notes mention *"Increased RX IF Band WIDTH up to 4000 Hz"* for SSB, CW, RTTY, PSK and DATA. This is **not** an extension of the IF Width dropdown's range. The FTdx101's IF DSP filter (SH command) still tops out at 3.2 kHz in SSB and 3.0 kHz in CW — the dropdown values in this app are correct and match the Yaesu CAT manual.
>
> What the firmware *did* extend is **HCUT** — the audio high-cut filter that shapes audio inside the IF passband. HCUT now goes up to 4000 Hz (was 3000 Hz). You can now adjust HCUT directly from YWC's **Audio Filter** popout (§5.18) — no need to dig through the radio's own touch-screen menu.

**IF Shift** — Shifts the passband centre ±1000 Hz in 20 Hz steps. Drag the slider or use the keyboard arrow keys. The current offset is shown next to the slider.

**Zero button** — Resets IF Shift to 0 Hz instantly.

IF Shift is persisted and restored on startup.

**AF Gain** — Sets the audio output level (0–255). Drag the slider and release to send the new value to the radio.

---

### 5.9 Band and Segment Selection

**Band buttons** — Click a band button (160m, 80m, 40m, etc.) to switch the VFO to that band. The radio tunes to the last-used frequency on that band. You can also navigate between band buttons with the keyboard: **Tab** moves focus into the band group, then the **left/right arrow keys** move between bands and activate the selected one immediately.

Available bands depend on your band plan setting:

| Band Plan | Bands |
|-----------|-------|
| IARU Region 1 (Europe, Africa, Middle East) | 160m, 80m, 60m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m, **4m** |
| IARU Region 2 (Americas) | 160m, 80m, 60m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m |
| IARU Region 3 (Asia-Pacific) | 160m, 80m, 60m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m |
| Japan (JARL) | 160m, 80m, 40m, 30m, 20m, 17m, 15m, 12m, 10m, 6m |

Region 1 is the only plan that includes the 4m (70 MHz) band. Japan has no 60m secondary allocation.

With **Radio Model** set to **FT-991A**, every plan also has **2m** and **70cm** buttons, and the 4m button is never shown, because the FT-991A has no 4 m band. On 2 m and 70 cm the power slider stops at 50 W, which is the radio's own maximum there.

**Segment dropdown** — After selecting a band, a dropdown appears above the frequency display showing common operating segments for that band. Select a segment to jump directly to its standard frequency and set the appropriate mode:

| Segment | Example (20m) | Mode set |
|---------|--------------|---------|
| CW | 14.025 MHz | CW-U |
| FT8 | 14.074 MHz | DATA-U |
| SSB | 14.150 MHz | USB |
| RTTY | 14.080 MHz | RTTY-L |

RTTY is RTTY-L on every band, including above 10 MHz. On the FTdx101 the dial sits on the upper tone in RTTY-U as well, so in RTTY-U the radio's own decoder reads normal amateur RTTY with mark and space swapped and prints rubbish.

On **2 m** and **70 cm** the segments are CW, FT8, SSB and FM, at your region's calling frequencies: in Region 1 SSB 144.300 / 432.200 and FM 145.500 / 433.500, in Region 2 SSB 144.200 / 432.100 and FM 146.520 / 446.000, in Region 3 (VK as the reference) SSB 144.100 / 432.100 and FM 146.500 / 439.000. Japan has CW and FM (145.00 / 433.00) only for now. If your country uses other spots, edit `bandplan.default.json` in the install folder. *(New in v2.5.6-pre15.)*

The last segment you used on each band is remembered, so when you return to a band the dropdown re-selects your previous segment.

**Auto-sync to current frequency** — the Segment dropdown also follows your actual tuning. When you change frequency by any means (clicking the spectrum, turning the radio's front-panel knob, typing on the on-screen frequency keyboard), the dropdown updates to show the segment that contains your new frequency. If you tune into a gap between segments (e.g. 14.150 — between FT8 at 14.074 and SSB at 14.225 on 20m), the dropdown shows the closest segment at or below your frequency. This keeps the dropdown's display honest — it always tells you where you actually are, not where you last clicked.

**Per-band IF and mode memory** — When you switch away from a band the app saves the current IF Width, IF Shift, and Mode for that band. When you return to the band those settings are automatically restored on the radio. This means, for example, you can have a 500 Hz CW filter on 40m and a 2.4 kHz SSB filter on 20m and the app will switch between them as you change bands. Settings are saved per-VFO (VFO A and VFO B are independent) and persist between sessions.

**60m — Region 1 and Region 3:** Shows FT8 (5.357 MHz) and USB (5.362 MHz) segments, covering the WRC-15 secondary allocation (5351.5–5366.5 kHz). Access to 60m varies by country within these regions.

**60m — Region 2 (Americas):** Shows the five FCC-designated channels (5.331, 5.347, 5.357, 5.372, 5.404 MHz).

**60m — Japan:** No 60m secondary allocation; the 60m band does not appear for the Japan plan.

**Quick Memory Bank (Store / Recall / V/M)** — on their own row below the band buttons, labelled **QMB**, are three Quick Memory Bank buttons. The QMB is the radio's own scratch memory stack, separate from the labelled memory channels in the Memory Panel (§5.15) — think of it as a quick "put this frequency somewhere I can jump back to" without naming or saving anything.

- **Store** writes the current VFO frequency and mode to the next QMB slot (the same as pressing and holding the front-panel **[QMB]** key).
- **Recall** steps into the QMB and moves to a stored slot; the radio's display shows **QMB**. Pressing Recall again steps to the next stored slot, exactly like short-pressing the front-panel **[QMB]** key.
- **V/M** leaves QMB mode and returns to normal VFO tuning (the front-panel **[V/M]** key).

![The QMB row on the main control panel — the three buttons Store, Recall and V/M sit on their own row labelled QMB, directly below the Filter Function Display and its Save to Mem button](pictures/QMB_Button_Placement.png)

Recall is *modal* — once the radio is in QMB mode it stays there until you press **V/M**, so the V/M button is how you get back out without touching the rig. This matters most if you operate entirely from the browser. The radio sends no confirmation back over CAT for these three actions, so the radio's own display (showing **QMB** or not) is the thing to watch. The QMB buttons only appear for radio models that support it.

---

### 5.10 Transmit Controls

**TX button** — Appears on whichever VFO is currently the transmit VFO. Click to start transmitting; click again to return to receive. The button turns red and the label changes to **TX** while transmitting.

**Radio POWER button** — Turns the radio on or off. The button shows green (on) or red (off).

**Connect button** — Manually connects or disconnects the CAT serial link to the radio. The button reflects the actual serial port state when the page loads:

- **Connected** (green) — the serial port is open and the radio is communicating
- **Disconnected** (red) — the serial port is closed or the radio is not responding

The button updates automatically — if the radio is powered off or stops responding, it switches to red/Disconnected within a few seconds without any action needed.

Pressing it to disconnect closes the COM port, so another program can open it while YWC is disconnected; press it again to reconnect. While the radio is transmitting, the link is left open, so the radio is never left keyed with nothing talking to it.

Click the button to toggle the connection. While connecting, it briefly shows "Connecting…". On reconnect the app re-reads all radio settings so the controls reflect the current radio state. Useful if the radio was powered on after the app started, or after a USB cable was unplugged and re-plugged.

**ATU button** — Controls the radio's automatic antenna tuner. The button matches the Yaesu front-panel TUNE button's behaviour: short tap and long press do different things.

- **Short tap** toggles the ATU between **ATU On** (green) and **ATU Off** (grey). On = the tuner network is engaged in the signal path; Off = bypassed.
- **Long press (≥500 ms)** starts the radio's auto-tune cycle. The button turns red and shows **Tuning…** while the radio searches for a low-SWR match — typically 2-7 seconds. When tuning completes the button returns to **ATU On** automatically. Tap the red button during a running tune to stop it early. **Because the tune cycle didn't complete, the ATU is left bypassed (Off)** — the radio doesn't retain partial tuning data, so to find a match you'd need to long-press again for a fresh cycle.

**Tune button** — Next to the ATU button is a separate **Tune** button that starts the same auto-tune cycle with a single plain click. I added it because the long-press gesture on the ATU button isn't reachable by keyboard, screen reader, or voice — this button is. It has its own label and `aria-label` so a screen reader announces it, it takes keyboard focus in the normal tab order, and it's driven by the "tune antenna" voice command (see [§17.1](#171-what-you-can-say)). Click it and it turns red and reads **Stop** while a cycle runs; click the red **Stop** to cancel the cycle early, exactly as tapping the red ATU button does. Because the Yaesu `AC` command reports its tuning field as a fixed value, the radio never tells the app when a cycle has finished on its own — so the Stop state is timed on the app's side and clears itself shortly after a normal cycle would have completed.

On single-receiver radios (FTdx10, FT-710, FTDX3000) the radio firmware stores the ATU on/off state per VFO. Swapping the active VFO via the **A↔B** button updates YWC's ATU display to match whichever VFO is now active — even if the on/off settings differ between the two. The radio has only one physical tuner, but it remembers per-VFO which setting to apply.

Only applies to radios fitted with an internal or external ATU.

**Mon button** — Toggles the TX monitor (sidetone) on and off. The button is amber when the monitor is active and grey when off. Click to toggle.

**Mon level slider** — Sets the TX monitor volume (0–100). Controls how much of the transmitted audio you hear in the headphones during TX. Drag and release to apply. Both the on/off state and the level are read from the radio when the app connects.

**TX timeout warning** — If the radio has been transmitting continuously for longer than a configurable threshold (default **120 seconds**), a red banner appears across the top of the page reading *"TX has been ON for more than N seconds — check your microphone, keyer or VOX!"* and a tone beeps every three seconds until the warning is cleared. The warning triggers regardless of how TX was started (app button, hardware PTT, VOX, CAT) and automatically clears the moment the radio returns to receive.

Click **Dismiss** on the banner to silence it without stopping TX (useful for a long deliberate transmission). Click **Change timeout…** to set a different threshold (5–3600 seconds); the new value is remembered between sessions for that browser. The warning exists as a safety net against open mics, stuck PTTs and VOX false-triggers — it doesn't stop the transmission itself.

**VOX button** — Opens the **VOX Settings** panel. The button shows **VOX: On** (green) or **VOX: Off** (grey) based on the current VOX state.

**CW button** — Opens the **CW Keyer** panel. See Section 5.12.

**FM Rep button** — Opens the **FM Repeater** panel. See Section 5.13.

All three panels can be open at the same time and can be dragged anywhere on screen by their title bar.

![VOX, CW Keyer and FM Repeater panels open simultaneously](pictures/Screen%20popups.png)

**MIC Gain** — Drag the slider to set the microphone gain (0–100). The value is sent to the radio as you release.

**PROC** — Speech processor toggle. Shows **Proc On** (green) or **Proc Off** (grey).

**PROC Level** — Speech processor level slider (0–100).

---

### 5.11 VOX Panel

Click the **VOX** button to open the VOX pop-up panel.

| Control | Description |
|---------|-------------|
| VOX toggle | Enables or disables VOX. Shows **VOX: On** (green) or **VOX: Off** (grey) |
| Gain | VOX sensitivity (0–100). Higher values trigger TX more easily |
| Delay | VOX hang time (0–2500 ms). Time TX stays active after audio stops |
| Anti-VOX | Anti-VOX level (0–100). Suppresses the receiver audio from triggering VOX |

![VOX panel showing Gain, Delay and Anti-VOX sliders](pictures/Vox-Control.png)

Close the panel by clicking the **×** button in its title bar. Drag the title bar to reposition the panel anywhere on screen. Its position is remembered between sessions.

---

### 5.12 CW Keyer Panel

Click the **CW** button to open the CW Keyer pop-up panel.

| Control | Description |
|---------|-------------|
| Speed | Keyer speed in WPM (4–60) |
| ZIN | CW Auto Zero In. One click sends the Yaesu `ZI` command; the radio nudges the VFO so the received CW signal sits exactly at your configured CW pitch (set via the Pitch control). Much faster than chasing the signal with the VFO knob. Targets whichever VFO is currently active on dual-receiver radios. **Also available as a per-VFO ZIN button in each VFO panel's header** — handy for Search-and-Pounce operating when you don't want to open the popout for every signal. The per-VFO buttons target their specific VFO regardless of which is currently focused. |
| Break-in | **Off** (keyer only), **Semi** (semi break-in), or **Full** (QSK full break-in). **Full** is offered on the FTdx101MP/D and the FT-991A only for now. On the other models it's set in the radio's own menu (CW BK-IN TYPE), and YWC shows Semi whichever type the radio uses |
| Delay | Semi break-in delay, 30–3000 ms: how long the radio stays on transmit after the last element before it drops back to receive. The radio holds only certain steps (30, 50, 100, 150, 200, 250 ms, then every 100 ms), so the slider moves to the nearest one when you let go. Only relevant in Semi mode |
| Pitch | CW sidetone pitch frequency (300–1050 Hz in 10 Hz steps). Also sets the CW receive offset so the radio zero-beats at this tone. Read from the radio on connect. |
| M1–M5 buttons | Sends the corresponding memory message. See **Sending a memory message** below — there is more to it than it looks. |

**CW memory messages** are configured on the **Settings** page (see Section 6.5). Each message can be up to 50 characters, which is the radio’s own keyer-memory limit. Use `{CALL}` as a placeholder for your callsign and it is filled in when the message is sent.

#### Sending a memory message

Click **M1**–**M5** and that message is sent. Four things about it are worth knowing before you use it on the air.

**Break-in decides whether it goes out.** With Break-in set to **Semi** or **Full**, the message is transmitted. With Break-in **Off**, the radio plays it to the monitor only and no RF leaves the set — which is exactly how Yaesu suggests you check what is in a memory. The status line under the buttons always tells you which of the two happened, in those words, so you are never guessing. If you cannot see the BK-IN indicator on the radio, that line is your confirmation.

**Turn the monitor up if you want to hear it.** Playing to the monitor is silent if the monitor level is down. The radio’s MONI control sets that.

**A message cannot be stopped once it has started.** This is the radio, not the app: the FTdx101 CAT command set has no command that stops a CW message playback, and I measured every candidate on the air before writing this — including the one that looked like it worked and did not. While a message is playing the other M buttons are disabled, and pressing the playing one tells you it has to finish. The practical answer is to keep messages short, and the status line tells you what you have let yourself in for: it works out the length from the message and the radio’s keyer speed and says “about 7 seconds” as it starts. A full 50-character message runs about half a minute at 20 wpm, and that is half a minute you cannot take back.

**YWC writes the message into the radio’s own keyer memory.** The five messages live in YWC’s settings on the PC; the radio holds five of its own. When you press M3, YWC reads the radio’s keyer memory 3, and if it does not already match, overwrites it with YWC’s M3 text before playing it. **So if you have programmed the radio’s keyer memories from the front panel, YWC will replace them with its own.** It only ever touches the slot whose button you pressed, and it does not write when the text already agrees — but if your front-panel memories matter to you, set YWC’s five to the same text.

![CW Keyer panel with Speed, Break-in, Delay, Pitch and M1–M5 memory buttons](pictures/CW-Keyer.png)

Close the panel by clicking the **×** button in its title bar. Drag the title bar to reposition the panel anywhere on screen. Its position is remembered between sessions.

To read incoming Morse rather than send it, use the **CW Read** button on the main toolbar — see [§20 CW Reader](#20-cw-reader). To send from the keyboard rather than from five fixed memories, use **CW Send** — see [§21 CW Send](#21-cw-send). Be aware that CW Send borrows **M5** as its scratch memory while a line goes out and puts your text back afterwards.

**New to CW?** The controls above assume words — pitch, break-in, zero beat, APF — that are explained in [§20.1](#201-if-cw-is-new-to-you), along with which ones you set once and then leave alone. Setting **Break-in** to **Off** here turns the whole CW side of YWC into a practice rig that transmits nothing at all; [§21.2](#212-practising-without-transmitting) is what to do with that.

---

### 5.13 FM Repeater Panel

Click the **FM Rep** button to open the FM Repeater pop-up panel. These settings apply when using FM mode.

| Control | Description |
|---------|-------------|
| Shift | **None**, **Positive** (+), **Negative** (−), or **Split** |
| Offset | Repeater offset in kHz. Common values: 600 kHz (2m), 1600 kHz (70cm) |
| CTCSS Mode | **Off**, **Encoder**, **Decoder**, or **Encoder + Decoder** |
| CTCSS Tone | Select the required CTCSS sub-tone from the standard set (67.0 Hz – 254.1 Hz) |
| Apply button | Sends all FM repeater settings to the radio in one operation |

![FM Repeater panel showing Shift, Offset, CTCSS Mode and CTCSS Tone controls](pictures/FM-Repeater.png)

Close the panel by clicking the **×** button in its title bar. Drag the title bar to reposition the panel anywhere on screen. Its position is remembered between sessions.

---

### 5.14 DX Watch Panel

Click the **DX Watch** button on the toolbar to open the watched-callsign panel. This is where you tell the app which callsigns or callsign prefixes you want to be alerted on when they show up in the DX cluster feed.

Use it for chasing a particular DXpedition (`P29VR`), staying on top of a contest call (`G4ABC/P`), or watching a whole prefix run (`VK*` for any Australian station).

![DX Watch panel — add and remove callsigns or prefixes to alert on](pictures/DX-Watch.png)

**Adding a watched call:**

1. Type the callsign or prefix in the input field (e.g. `G4ABC` or `VK*`).
2. Click **Add** or press Enter.
3. The entry appears in the list below.

**Removing a watched call:**

Click the red **×** to the right of any entry. The entry is removed immediately and the change is persisted.

**Wildcard matching:**

- Plain callsign — exact match, case-insensitive (`G4ABC` matches only `G4ABC`)
- Trailing `*` — prefix match (`G4*` matches `G4ABC`, `G4XYZ`, `G4ABC/P`, etc.)

**Show only watched callsigns.** Below the input field is a toggle labelled **Show only watched callsigns**. When ticked, the spectrum overlay and the DX Spots list (§5.17) hide every spot that doesn't match an entry in your watch list — useful on a busy band where dozens of yellow labels make the spectrum hard to read. The watched spots remain visible (still drawn in red on the spectrum), and toast/beep alerts still fire as normal. Untick to bring all spots back. The setting is remembered per browser.

**What happens when a watched call is spotted:**

- A small red **alert toast** appears with the callsign, frequency, spotter and any comment from the spot. The toast fades after about 8 seconds. **Click the toast to QSY VFO A directly to that frequency.**
- A short two-tone **beep** plays (only after you've interacted with the page — browsers block audio until the user has clicked something on the page first).
- On the spectrum panel, the watched callsign is drawn in **bright red** instead of the usual yellow, so you can see it at a glance.

![DX Alert toast — shown when a watched callsign appears in the cluster feed](pictures/DX-Alert-PopUp.png)

**Moving the alert toast.** The toast appears in the bottom-right of the page by default, but you can **drag it anywhere on screen** by pressing and holding on it and moving the mouse. The new position is remembered between sessions, so the next alert appears in the same place. (Click without dragging still QSYs as normal — the app distinguishes the two by checking whether the pointer actually moved by more than a few pixels.)

The list of watched calls is saved across app restarts in your user settings file. You don't need to re-enter it after a reboot. Close the watch panel with the **×** button in its title bar; drag the title bar to reposition the panel anywhere on screen — the position is remembered between sessions.

---

### 5.15 Memory Panel

The **Mem** button in the toolbar (bold black text) opens a floating memory panel showing all your saved memory channels as clickable tiles. Each tile shows the label, frequency, and mode. **Click a tile to QSY VFO A to that frequency** — and any of the memory's saved advanced settings (mode, AGC, NB, NR, power, IF Width, IF Shift, antenna, roofing filter) are sent to the radio at the same time. Fields that aren't set in the memory are left as-is on the radio.

![Floating memory panel with the Banks dropdown open — tile grid on the left, banks list on the right, plus the four Load-from-Rig / Save-to-Rig action buttons across the top](pictures/Memories_Floating_Panel.png)

The panel is non-modal — it stays open while you use the rest of the app. Drag the title bar to reposition it anywhere on screen. Its position is remembered between sessions. Press **Esc** to close it.

**The toolbar at the top of the floating panel** carries the four rig-transfer actions and the Banks dropdown:

![Floating memory panel toolbar — Load from Rig (Replace all / Add new), Save to Rig (Replace all / Add new), and Banks dropdown](pictures/Memories_Banks_Bar.png)

**Right-click any tile** to get a context menu with **Recall**, **Rename**, **Change Mode** and **Delete** — quick edits without having to open the full editor:

![Right-click context menu on a memory tile showing Recall, Rename, Change Mode and Delete options](pictures/Memories_Tile_Closeup.png)

**Save to Mem button** — A **Save to Mem** button sits directly below the Filter Function Display on both the VFO A and VFO B panels. Click it to save the current VFO frequency, mode and all advanced settings as a new memory. A label input box appears — type a name (up to 12 characters) and press Enter or click Save. The new memory appears immediately in the floating panel.

![The Save to Mem button on a VFO panel, directly below the Filter Function Display and above the QMB row](pictures/QMB_Button_Placement.png)

**Banks dropdown** — a **Banks** dropdown sits in the floating panel's toolbar alongside the Save to Rig buttons. The first entry is always **📥 YWC Starter Bank (built-in)** — the bundled set of common watering-hole memories shipped with the app (§8.5). Below that, any banks you've saved yourself appear (§8.4). Select any entry to switch — the memory list is replaced with that bank's contents and the tiles refresh automatically. The dropdown resets to its placeholder after loading.

For full memory management — editing labels and frequencies, reordering, importing from and exporting to the radio, and memory banks — see Section 8.

---

### 5.16 Voice Announcements

> **Where's the on/off toggle?** It is **not** on the Settings page. The master switch for voice announcements lives in the **Voice** dialog — click the **Voice** button in the main-page toolbar (in the same row as **DX Watch** and **DX Spots**) and untick **Enable voice announcements** to turn them off (or tick to turn them on). The dialog also has the voice picker, rate, volume, per-category toggles and a Test button.
>
> Not the same as **Voice Control** (§17): voice *announcements* are the app **speaking to you** (band changes, mode changes, DX alerts), while voice *control* is **you speaking to the app** (press-and-hold mic button to issue commands). They are independent features with separate on/off switches.

Voice announcements make the app speak when key things change — useful for partially sighted operators, or for anyone who wants to be told what the radio is doing without having to look at the screen.

The feature uses your browser's built-in text-to-speech engine (Web Speech API), so any SAPI 5 voices already installed on Windows are available in the Voice picker.

> **If you use a screen reader (NVDA, JAWS, etc.) leave this OFF.** The app already announces important events via standard `aria-live` regions which your screen reader picks up — turning on the Voice panel as well would give you double announcements.

**Controls in the panel:**

| Control | Description |
|---------|-------------|
| Enable voice announcements | Master on/off. When off, nothing is spoken |
| Voice | Pick which TTS voice to use — populated from your OS |
| Rate | Speech rate, 0.5×–2.0× normal speed |
| Volume | Speech volume, 0–100% |
| Test voice | Speak a sample phrase — use this to confirm your voice and rate are right |
| Stop talking | Cancel any in-progress speech immediately |

**What's announced (each can be toggled separately):**

- **Band changes** — "forty metres" when you change band on VFO A
- **Mode changes** — "upper sideband", "C W upper", "data lower", etc.
- **TX / RX state** — "transmit" when you key up, "receive" when you stop. Not spoken while the transmit VFO is in CW: with break-in the radio keys on and off with the Morse itself, and the announcements would talk across it
- **Manual frequency entry** — confirmation after typing a frequency on the on-screen keyboard
- **DX watched-callsign alerts** — spelled-out callsign and frequency when a watched call appears in the DX cluster feed (in addition to the existing toast + beep)
- **TX timeout warning** — "Warning. Transmit timeout. Check microphone."

**Initial load is silent.** When you open the app the current band, mode and frequency are loaded from the radio's state but **not** spoken — the first announcement for each category fires on the next *change*. So opening the app doesn't read out the whole state.

**Multiple announcements are queued in order.** A single band-button press often triggers several changes back-to-back — the band changes, then the per-band saved mode and IF settings are restored. The app speaks each enabled announcement in full before moving on to the next, so you'll hear (for example) "forty metres" followed shortly by "upper sideband" rather than one cutting the other off. Use **Stop talking** to clear the queue immediately if you've heard enough.

**Persistence.** All settings (master enable, voice name, rate, volume, category checkboxes) are saved to localStorage per browser. Different devices remember their own preferences.

**Position.** The panel is draggable like the other popups (VOX, CW, FM Repeater, DX Watch) and its on-screen position is remembered between sessions.

---

### 5.17 DX Spots List

Click the **DX Spots** button on the toolbar to open a list of DX cluster spots filtered to the current band. This complements the spectrum overlay — and unlike the overlay, it works **whether or not you have an SDR connected**.

| Column | What it shows |
|---|---|
| Callsign | The spotted station. Watched callsigns (from §5.14) appear in **bright red**. |
| Freq kHz | Spot frequency in kHz |
| Mode | Mode parsed from the comment (FT8, CW, SSB, RTTY, etc.) or inferred from the frequency segment if not in the comment |
| Time UTC | Absolute time the spot was received, in `HH:MM` UTC |
| Age | Relative age — "<1m", "3m", "12m" |
| Spotter | The station that reported the spot |
| Comment | Free-text comment from the spotter |

**Click any row** to QSY VFO A to that spot's frequency **and switch mode**. If the spot says its mode (CW, SSB, FT8, RTTY and so on, in the mode column or the comment), that mode is used; SSB means LSB below 10 MHz (USB on 60 m) and USB above. Otherwise the mode comes from the band-plan segment the frequency falls into (FT8 → DATA-U, CW → CW-U, phone segments → USB or LSB as appropriate, etc.); in Region 2 that includes the US CW-only segments such as 7.100–7.125 MHz. This matches the click-to-tune behaviour on the spectrum panel — so clicking an FT8 spot from a phone segment flips the radio to DATA-U in one step rather than leaving you on the wrong mode. It also obeys the same **Settings → §6.1** switch: with *Change mode automatically when tuning from the band plan* unticked, clicking a spot tunes without touching the mode (§5.4).

**Click any column header** to sort by that column; click again to reverse the sort direction. The current sort is shown by a ▲ or ▼ next to the column name.

![DX Spots list filtered to the current band — the default view](pictures/DX-Spots-Single-Band.png)

**All bands toggle** — by default the list filters to spots on your current band (so changing band changes what you see). Tick **All bands** in the title bar to see every spot in the buffer regardless of frequency — useful when chasing a rare DXpedition wherever it pops up.

![DX Spots list with the All bands toggle on — shows spots from every band](pictures/DX-Spots-All-Bands.png)

**Watch-list filter** — the DX Spots list also honours the **Show only watched callsigns** toggle in the DX Watch popup (§5.14). When that toggle is ticked, the list hides every spot whose callsign doesn't match the watch list. The count at the top of the panel reflects the filtered view ("3 shown / 78 total"), so it's obvious how aggressively the list is being filtered. The two toggles — All bands and Show only watched — combine orthogonally: e.g. with both on, you'd see only your watched callsigns across every band in the cluster.

**Why this is useful alongside the spectrum overlay:**

- The spectrum overlay drops callsign labels on crowded bands (§5.4). The list shows them all.
- The list shows comments, spotter info and exact time — the overlay only has room for the callsign.
- The list is fully accessible to screen readers; canvas-rendered text in the overlay is not.

**In a window of its own.** The **↗** button in the list's title bar opens it in a separate window, which can go on a second monitor ([§5.21](#521-pop-out-windows)). The window starts with every spot the cluster already has and keeps up as new ones arrive, follows VFO A's band, and keeps the same sort, **All bands** and **Show only watched callsigns** choices. Clicking a row tunes VFO A just as it does in the main page. **Reattach** puts the list back.
- On phones and tablets, tapping a list row is easier than tapping a tiny spectrum label.

**Age-out** — spots older than the configured age (default 15 min, set in Settings → DX Cluster) are dropped automatically. The list re-renders every 30 seconds to remove stale rows even when no new spots arrive.

**Position and persistence** — drag the title bar to move the panel anywhere on screen. Panel position, size, sort column, sort direction, and the All bands setting are all saved per browser so the panel returns to where you left it next session.

**Empty state** — if you see "No spots on this band", either no spots are in the buffer yet (cluster just connected, give it a few seconds), or the DX cluster feature isn't configured at all (see §6.6). In that second case the empty panel also offers a **Set up the DX cluster** button: it opens a small box with the host, port and callsign fields on it, saves them, and connects within about fifteen seconds — so you don't have to leave the Home page and go hunting for §6.6 to get your first spots.

---

### 5.18 Audio Filter popout

The **Audio Filter** button on each VFO panel (where the old "IF Low Cut" dropdown used to be) opens a popout dialog for adjusting the receive audio passband shape for the VFO's current mode.

Four controls in each dialog:

| Control | What it does |
|---|---|
| **LCUT FREQ** | Low-cut filter frequency. OFF, or 100 Hz – 1 kHz in 50 Hz steps. Sliders show Hz; tick **Off** to disable the filter entirely. |
| **LCUT SLOPE** | Toggle button: **6 dB/oct** (gentle) or **18 dB/oct** (steep). |
| **HCUT FREQ** | High-cut filter frequency. OFF, or 700 Hz – 4 kHz in 50 Hz steps. |
| **HCUT SLOPE** | Toggle button: **6 dB/oct** or **18 dB/oct**. |

**Per-mode storage.** The radio internally remembers a separate set of four values for each mode class — SSB, AM, FM, PSK/DATA, RTTY, CW. Switching mode automatically restores that mode's stored values; the dialog re-queries when the mode changes and the sliders jump to the new mode's settings. So you can have (for example) LCUT 200 Hz / HCUT 2.7 kHz for SSB and LCUT 500 Hz / HCUT 1 kHz for CW, and the radio swaps them in and out automatically as you change mode.

**FTdx101 dual-receiver — both VFOs at once.** On the FTdx101 family you can open both VFO A's and VFO B's Audio Filter dialogs simultaneously; each opens with one click of its own button and can be dragged anywhere on screen, with positions remembered independently. When both VFOs happen to be in the same mode class, the dialogs show a small note ("VFO B is also in SSB — these settings affect both VFOs") because the radio shares the values between the two receivers for the same mode.

**In a window of its own.** The **↗** button in the dialog's title bar opens that VFO's Audio Filter in a separate window, which can go on a second monitor ([§5.21](#521-pop-out-windows)). VFO A and VFO B each have their own window. The window re-reads the radio when its VFO changes mode, just as the dialog does, and **Reattach** puts it back in the main page.

The radio doesn't tell YWC when you change these settings on its own menu, so the dialog and the window read them again whenever you click on them or come back to their window. A change made at the radio shows up as soon as you look at the panel again.

**Replaces the old IF Low Cut dropdown.** The dropdown that was there in v2.3.9 sent a CAT command (`SL`) that turned out not to exist on any of YWC's supported radios — so it was a phantom control that *looked* like it was doing something but never actually reached the radio. The Audio Filter popout uses the radio's `EX` (menu) command path, which all five supported radios honour, so the values you set actually take effect on the audio.

**Per-radio support.** Per-mode CAT availability varies:

- **FTdx101MP / D**, **FTdx10**, **FT-710** — full support for all four controls in every mode.
- **FTDX3000** — full support except RTTY LCUT SLOPE (the radio's CAT menu doesn't expose it; the corresponding control is greyed out).
- **FT-991A** — full support in SSB / AM / DATA / RTTY / CW. In FM mode the radio doesn't expose any of the four via CAT, so all controls are greyed out.

When a control is greyed out for the current mode + radio combination, the explanation is that the radio's CAT command set simply doesn't include that setting for that mode — you'd need to set it on the radio's front-panel menu instead (if it's adjustable there at all).

**How the writes are confirmed.** Each slider change reads the value back from the radio after writing, so the on-screen value reflects what the radio actually stored — not just what YWC sent. This catches the rare cases where the radio clamps or refuses a value.

---

### 5.19 VC Tune Preselector (FTdx101MP)

Some FTdx101MP units have an optional **VC Tune** preselector fitted to the MAIN and/or SUB receiver. The preselector improves strong-signal performance and selectivity on crowded bands. When supported, a **VC Tune** button and a row of controls appear in each VFO panel header.

**When VC Tune appears in YWC.** The controls are shown only when both of the following are true:

- The radio model is **FTdx101MP** (VC Tune is not fitted to any other supported model).
- The hardware revision reports a hardware ID that supports VT CAT commands. YWC checks this automatically on startup by reading the radio's `ID;` response.

**Hardware limitation — some FTdx101MP units do not support VT CAT.** Yaesu produced the FTdx101MP in more than one hardware revision. Not all revisions expose VC Tune over CAT. On units with hardware ID **0682**, all `VT VCT` CAT commands are rejected with a `?;?;` error, even on fully up-to-date firmware (MAIN V01-28 / DISPLAY V01-51 / DSP V01-20). On these units the VC Tune controls are **hidden entirely** — the physical preselector is unaffected and continues to work normally from the radio's front panel.

**VC Tune controls (when present):**

| Control | Description |
|---------|-------------|
| **VC Tune** button | Toggles the preselector on or off. Turns amber when the preselector is active. |
| **Default** | Sends the auto-tune command — the radio tunes the preselector capacitor to the current frequency automatically. |
| **−** / **+** | Steps the preselector capacitor down or up by the selected step size. |
| Step size | Dropdown 1–9. Controls how many capacitor steps each − / + click moves. |
| **Center** | Centers the preselector capacitor at its midpoint. |
| P5 reading | The raw preselector meter value reported by the radio after the last command. |

All changes are confirmed by reading the radio's state back after each command, so the displayed state always reflects what the radio actually has.

**If the VC Tune controls do not appear on your FTdx101MP,** your unit's hardware revision is likely not in the supported list. Check the radio firmware and hardware revision via the front-panel menu and raise a report on the [GitHub Issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues) if you believe your hardware should be able to support VT CAT.

---

### 5.20 Radio Scope — the radio's own display (FTdx101MP/D and FTdx10)

**This is not the spectrum panel in §5.4.** The two are easy to confuse, so it is worth being clear about which is which:

| | §5.4 Spectrum Display | §5.20 Radio Scope |
|---|---|---|
| What you see | A spectrum YWC draws in the browser | The radio's own screen, unchanged |
| Where the data comes from | An SDR on the rear-panel IF output | The radio's internal scope |
| What the controls change | What YWC draws | What the **radio** displays |
| Extra hardware | SDR required | See [§19](#19-radio-display) |

The **Radio Scope** card sits above the spectrum panels and is collapsed by default, because these controls reach into the radio rather than into the app. Click the header to expand it. It appears when Radio Display is **off** on radios that support CAT scope control — **FTdx101MP/D** and **FTdx10**. See [§19.4](#194-cat-scope-controls) when Radio Display is on (the same controls dock beside the video by default, or float when the column is hidden). On the **FTdx101MP/D** and **FTdx10**, the captured Radio Display picture itself is also clickable in MONO W/F (tune, and cycle the on-screen readouts and soft-buttons over CAT). The **FT-710** is not.

When you expand the card it reads the current settings from the radio, so it opens showing what the radio is actually doing rather than a set of defaults.

#### The controls

**Band (MAIN / SUB)** — chooses which of the radio's two scopes you are looking at and adjusting. The radio always displays the scope of whichever band it is operating, so "show me the SUB scope" and "make SUB the operating band" are the same request — this button does both, exactly as clicking the VFO A or VFO B panel header does. The rest of the controls then follow the band automatically.

**Span** — 1k, 2k, 5k, 10k, 20k, 50k, 100k, 200k, 500k, 1M.

**Display** — **W/F** (waterfall) or **3DSS**, the radio's three-dimensional spectrum stream display.

**Placement** — **Center** keeps the scope centred on your operating frequency; **Cursor** moves the marker within a fixed window; **Fix** pins the window to the band regardless of where you tune.

**Size** — **L** / **N** / **S**. The size of the spectrum pane: **L** is the biggest spectrum and the smallest waterfall, **S** the other way about, and the marker strip stays inside the spectrum in all three (measured on the FTdx101MP and the FTdx10). Waterfall modes only; 3DSS has no size variants, so the buttons grey out when you select it rather than disappearing and reflowing the row. The FT-710 has **Expand** / **Normal** instead.

**Hold** — freezes the trace so you can study it. Click again to resume.

**Peak** — **LV1**–**LV5**. Peak hold on the radio's own scope: LV1 fades fastest, LV5 holds signal peaks longest.

**Marker** — shows or hides the frequency marker.

**Color** — palette **1**–**11** for the waterfall / 3DSS. On **FTdx101MP/D** only, **NB Col** is a second palette drawn across the roofing-filter passband (R.FIL), with Off / On.

**Level** — the scope reference level, −30 to +30 dB in 0.5 dB steps.

**MULTI** — collapsed by default. Expand it if you use the radio's MULTI layout (scope + oscilloscope + AF-FFT). There is no CAT command to turn MULTI on, so press it on the TFT first; then **AF-FFT** ATT (0 / 10 / 20 dB) and **OSC** ATT / timebase apply. YWC remembers whether you left the group open.

**Audio scope (FTdx101MP/D and FTdx10 with the ACC board)** — with the [ACC board](#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental) plugged into the PC that runs YWC, the MULTI group also shows the radio's own audio scope for **Main** and **Sub**: the AF-FFT from 0 to 4 kHz, and under it an audio waterfall made from the AF-FFT. The waterfall shows about 16 seconds, so a whole FT8 cycle fits: each station is a stripe, and the gaps between cycles are dark lines across it. Its colours follow the signals, so the noise stays dark. Tick **Oscilloscope in place of the waterfall** for the radio's oscilloscope instead; YWC remembers your choice. The line under them shows the attenuators and timebase. The radio has one setting of each for both receivers, so changing one changes both. The audio scope is taken before AF GAIN, so turning the volume down doesn't change it. YWC only reads the board while the group is open and on screen, and lets it go when you close it. The audio scope is there only when the ACC scope is the source for at least one spectrum (Settings → spectrum source): with an SDR on both, MULTI doesn't show it. Main and Sub appear once the board sends its first frames; if the board isn't plugged in or is lost, they hide again and the line says why. On an FTdx10, which has one receiver, there is only **Main** *(new in v2.5.6-pre16)*. Its line shows the attenuators and timebase too, which Eugene YO9VA found in the FTdx10's frames *(new in v2.5.6-pre17)*.

![The MULTI group with the ACC board's audio scope on FT8: Main on 14,074 kHz on the left and Sub on 18,100 kHz on the right, each AF-FFT above its audio waterfall, where the stations are stripes and the gaps between cycles are dark lines across](pictures/acc-audio-scope.png)

**For the best audio scope, turn the AGC on and open the filter.** With the AGC off, the oscilloscope fills its box on a busy band and the AF-FFT shows less: on FT8, the tones stood 42–63 steps above the floor with the AGC off and 71–77 with it on. SLOW was best, by a little. The AF-FFT shows only what the receive filter lets through, so set the width to 4000 Hz to see the whole 0–4 kHz. The measurements are in [Getting the best picture](https://github.com/mm5agm/Yaesu_ACC_Spectrum/blob/main/docs/best-picture.md#5-for-the-audio-scope-turn-the-agc-on-and-open-the-filter).

> I've checked the audio scope on my FTdx101MP on receive, with test tones on Main and Sub. The radio sends it whatever its own screen shows: it came through with the radio's scope in MONO, with MULTI not showing.

**AUDIO (the radio's USB audio, with mode guesses)** *(new in v2.5.6-pre5, for testing)* — the **AUDIO** group under MULTI shows a waterfall of the radio's USB receive audio: the same audio WSJT-X decodes, from 0 to 4 kHz. It needs no ACC board, only the radio's **RX device** set in Settings > Remote Audio. A spectrum line sits above the waterfall, which shows about 17 seconds. The bins are 5.9 Hz wide, so FT8's tones and Piccolo's 20 Hz comb show as separate lines. Both use a fixed scale in dBFS, marked every 20 dB on the line, so you can see the level: with the aerial out, the radio's hiss sits low and dark, and a live band comes up higher. **REF** under the waterfall sets the top of the scale (−30 dB to start, the bottom 60 dB lower) in 5 dB steps: press **+** if it all looks too bright, **−** if it's too dim. Where signals sit depends on the radio's USB audio output level. Each browser remembers its REF *(new in v2.5.6-pre7)*. The waterfall shows only what gets through the radio's IF filter: at RTTY widths of 300–500 Hz you see that one slice and nothing else, so open **WIDTH** to 2.4 or 3 kHz to see the band. When the width is under 1 kHz the line under the waterfall says so *(new in v2.5.6-pre7)*. The [ACC scope](#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental) doesn't have this limit, because it looks at the band before the IF filter.

Over each signal is a label saying what mode it looks like, and the list under the waterfall gives each signal's frequencies and the reason for the guess. YWC looks at the last 32 seconds and updates the guesses every 2 seconds. The first guesses come after 16 seconds, once a whole FT8 cycle has been heard. It can name:

- **FT8** and **FT4**, by their bursts on the 15 s and 7.5 s clock. On a busy band the signals run together into one wide block, so YWC looks for the quiet at the end of each cycle instead: the block is labelled "many FT8 signals" when enough of it goes quiet in the last second of every 15 s cycle. Your PC clock or a station may be up to a second out.
- **RTTY**, by two tones 85, 170, 200, 425, 450 or 850 Hz apart
- **CW**, keyed, and **Carrier**, steady
- **PSK31**, **PSK63** and **PSK125**, by their width
- **Piccolo** (6 or 12 tones 20 Hz apart), **MFSK16** (16 tones 15.6 Hz apart), and **Olivia** or **Contestia** (tones 31.25 or 62.5 Hz apart)
- **Voice?**, for anything 300 Hz wide or more that's none of these
- **Multi-tone**, for evenly spaced tones that match none of the modes above, and **Unknown** for the rest

Nothing is labelled past the edge of the radio's receive filter, where the noise drops away.

**Every radio: the Audio Waterfall page** *(new in v2.5.6-pre5)* — the AUDIO group is only on the radios with a CAT scope, but the same waterfall is on a page of its own for every radio: click **Audio Waterfall** in the menu bar (or in the **MENU** on the Radio and RTTY Contest pages), or open `/audio-waterfall`. On the RTTY Contest page, **AUDIO** on the POP OUT bar opens it in a window of its own *(new in v2.5.6-pre6)*. On the Radio page, **AUDIO** beside **SCOPE** in the corner of the waterfall does the same *(new in v2.5.6-pre13)*. It needs only the radio's **RX device** set in Settings > Remote Audio.

**Click a signal to tune to it** *(new in v2.5.6-pre5)* — click a signal in the waterfall or the spectrum line and YWC moves the dial so the signal sits on the dashed orange line.

- In RTTY, DATA and SSB the orange line is the RTTY tuner's mark-space midpoint: 2210 Hz with the usual 2125 Hz mark and 170 Hz shift. Change the mark or shift in the RTTY tuner and the line follows.
- In CW it's your CW pitch, and the signal lands on it.
- A click on or within 25 Hz of a bracketed signal takes the middle of the bracket, so an RTTY pair lands centred on the line even if you click one of its tones.
- It works in LSB, USB, CW-L, CW-U, RTTY-L, RTTY-U, DATA-L and DATA-U. In other modes the status line says so in amber and the dial is left alone.
- It moves the VFO you're listening to: VFO A, or VFO B on a single-receiver radio when B is in use.
- **Moving the VFO moves your transmit frequency too**, unless you're working split. That's what you want for search and pounce, not when you're running a frequency.
- YWC never transmits from here, and it won't move the dial while the radio is transmitting.

A label with **?** is a guess. When WSJT-X has decoded something at a signal's frequency in the last 30 seconds, the label is green and has no **?**, because WSJT-X knows. The guesses come from measuring the signal, not from decoding it, so they can be wrong, especially on weak or fading signals and where two signals overlap. If the group says why it can't start, the reason is the same as the Remote Audio bar would give: usually no RX device set. YWC only listens while the group is open and on screen.

> On the air the guesses have only been tried on a busy 20 m FT8 band so far, where they read FT8. The other modes have only been tested with made-up signals.

#### Two behaviours that look like bugs and are not

**The span button can change on its own when you switch display mode.** The radio stores a *separate span for each display mode*. I confirmed this over ten consecutive mode changes: W/F held 20 kHz and 3DSS held 1 MHz, each returning reliably. So the highlight moving is the radio reporting its own setting, and YWC deliberately does not "correct" it — re-sending the old span would overwrite a choice you made.

**Changes you make at the radio appear in the browser.** Turn the SPAN knob on the front panel and the highlighted button follows within a moment, with no need to collapse and reopen the card. The radio announces front-panel scope changes over CAT (`SS` is in the auto-information list on both FTdx101 and FTdx10) and YWC listens for them. It does not announce changes YWC itself made, which is correct — those are already repainted from the command's own read-back.

#### What cannot be controlled from here

**Mono / Multi.** Yaesu exposes no CAT command for it on any supported model, so it stays a front-panel control. This is a limit of the radio, not of YWC. Expand the **MULTI** group in this card for AF-FFT and oscilloscope ATT / timebase once MULTI is already showing on the TFT.

**FT-710** has the scope command in its manual, but nobody has run the write probe on real hardware yet, so it stays switched off rather than shipped on the strength of a document. If you own one and would like to help confirm it, please say so on the [GitHub Issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).

#### Per-radio differences

**FTdx101MP/D** — every setting in this card was measured on real hardware before it shipped. Two receivers: **MAIN / SUB** band selector, narrow-band colour (**NB Col**), and **Hold** (freeze the trace).

**FTdx10** — single receiver (no MAIN/SUB row, no **NB Col** — the CAT manual fixes those parameters at zero). **Hold** was confirmed on an FTdx10 — it freezes the TFT over CAT (`SS` P2=8), same as the '101. Front-panel scope changes follow the same CAT auto-information path as the 101.

**FT-710** — the command list genuinely stops one sub-command short (no scope **Hold**), and it names scope sizes **Expand / Normal** rather than L / N / S. The card stays hidden until someone has probed writes on that radio.

#### Screen reader use

Every button and the level slider carry labels that screen readers announce, and all of them can be renamed through the Accessibility Labels editor (§16.6) if the defaults do not suit you.

### 5.21 Pop-out windows

A panel on the main page can be dragged around and resized, but it can't leave the browser window it's in. The CW Reader, CW Send and the RTTY Tuner open across the top of the window the first time, and after that where you last dragged them. If that place is now off the window, because you have changed the browser's zoom or moved to a smaller screen, the panel is brought back into view when it opens. To put one on a second monitor, open it in a window of its own. At the moment the **CW Reader** ([§20](#20-cw-reader)), **CW Send** ([§21](#21-cw-send)), the **RTTY Tuner** ([§22](#22-rtty)), each VFO's **Audio Filter** ([§5.18](#518-audio-filter-popout)) and the **DX Spots** list ([§5.17](#517-dx-spots-list)) can do this. Radio Display ([§19](#19-radio-display)) and Remote Audio already open their own windows in the same way.

- **To pop a panel out**, press the **↗** button in its title bar. The panel closes in the main page and opens in its own window. Its button on the main page changes to show that it's popped out, for example **CW Read (pop-out)**, and pressing that button brings the window to the front instead of opening a second copy.
- **To put it back**, press **Reattach** in the pop-out window. The window closes and the panel opens in the main page again. The CW Reader, CW Send and the RTTY Tuner come back at the size you left the window, as far as the main window has room. Closing the window with **×** also works, but leaves the panel closed.
- **To resize a pop-out**, drag the window's edges or corners, as with any window. The grip in the bottom-right corner that the panel has on the main page isn't there in a pop-out window, because the window does the resizing itself.
- **Size and position are remembered.** The next time you pop the panel out, YWC asks the browser for the same size and place, whatever the browser's zoom is set to. The first time, the CW Reader opens at a quarter of the screen (half its width by half its height), so it is a useful size on a large monitor as well as a small one.
- **Second monitor.** The first time, the window opens on the same monitor as the main page, so drag it across. Chrome and Edge only let a page put a window on a *different* monitor if you give it permission to place windows, so on a computer with more than one monitor the pop-out window shows a bar asking for it. Press **Allow**, then **Allow** again when the browser asks, and the window should reopen on the monitor you left it on. Press **Not now** and the bar doesn't come back; the window then reopens on the main page's monitor and you drag it across each time. Firefox doesn't ask, and places the window itself.
- **It goes behind the main page.** On the same monitor, clicking or scrolling the main page brings the main page to the front and covers the pop-out window, as with any two windows. A browser can't keep a window on top, so the pop-out is at its best on a second monitor. Press the panel's button on the main page, for example **CW Read (pop-out)**, to bring it back to the front, or use **Alt+Tab**.
- **A blocked pop-up.** If your browser blocks the window, YWC says so. Allow pop-ups for YWC's address (usually `http://localhost:8080`) and press **↗** again.
- **Reloading the main page** while a panel is popped out is fine. The main page still knows the window is open.
- **Pop-out windows belong to this computer.** A tablet or a second PC using YWC at the same time keeps its own panels and doesn't see your pop-out.

### 5.22 Experimental UI

**Experimental UI** in the top bar opens a second way of working the radio, at `http://localhost:8080/flexui`. It was written by Fabio Valente (CR7CDC). The Classic page described in the rest of §5 is unchanged; you can go back to it with **Classic Home** in the Experimental UI's top bar, and both can be open in different tabs at once.

The Experimental UI is a dark workspace made of panels: **VFO A**, **VFO B**, **VFO Actions**, **Buttons**, **Levels**, **Linear Meters**, **Clarifier**, **Spectrum A**, **Spectrum B**, **Radio Display**, **Radio Scope** and **Remote Audio**. They control the radio exactly as the Classic page does; what is different is how they are laid out.

- **Arranging panels.** Drag a panel by its tab to move it. Drop it on the edge of another panel to dock it beside it, or in the middle to put the two together as tabs. Drag the dividers between panels to resize them.
- **Popping a panel out.** The **Popout selected tab** button at the right of a panel's tab bar moves the panel into a window of its own, which you can put on another screen. It works there just as it did in the main page, and resizing the window resizes the panel. Close the window to bring the panel back into the main page. It comes back as a tab, but not always in the place it left; **Reset Layout** puts every panel back in its usual place.
- **Spectrum Look.** Spectrum A and Spectrum B have **Look** beside Smooth, as on the Classic page: **Classic** or **Sharp**.
- **Showing and hiding panels.** The **Panels** menu in the toolbar shows or hides each one, so a panel you have closed can be brought back.
- **UI size.** The **Size** box (Extra small to Large) changes the size of the text and controls without moving the panels.
- **Layouts.** The layouts menu in the toolbar, which shows the name of the layout in use, holds named arrangements. **Save current as…** saves what is on screen under a name, and **Manage layouts…** renames or deletes them. Layouts are saved in YWC itself, not in the browser, so another browser or PC using the same YWC sees the same list. Once a named layout is chosen, changes to it are saved as you make them. **Default** is the built-in arrangement and is never overwritten: changes made to it are kept by this browser only, until you save them under a name.
- **Reset layout** puts the panels back where the Default arrangement has them.
- **Active VFO.** On the FTdx101MP and FTdx101D, click a VFO's tab (**VFO A** or **VFO B**) to make that VFO the active (MAIN/SUB) band, as clicking the VFO's heading does on the Classic page. The active VFO's tab is marked with a dot.
- **RX and TX.** On the single-receiver radios (FTdx10, FT-710, FTDX3000, FT-991A), the **RX A/B** and **TX A/B** buttons in the toolbar choose the receive and transmit VFOs separately; split is on whenever they are different. The FTdx101MP and FTdx101D don't show them: there, **Split** in the **VFO Actions** panel moves transmit to VFO B, as on the Classic page. On the FT-991A, **RX B** is greyed out because the radio can't choose its receive VFO over CAT; use Swap A/B instead.

It is called experimental for a reason. It is a separate copy of the page's code, so a fix made to the Classic page doesn't reach it automatically and the two can behave a little differently. If something works on the Classic page and not here, please report it and say which page you were on.

### 5.23 Radio panel

**Radio** in the top bar, on both the Classic page and the Experimental UI, opens a third way of working the radio, at `http://localhost:8080/radio`. It is laid out like the front of a transceiver: the meter and the keys down the left, a screen in the middle with the VFOs, the spectrum and the band and mode keys, the main dial on the right, and a row of knobs along the bottom. The **Classic**, **Experimental** and **Radio** buttons in its top strip move between the three, and they can all be open in different tabs at once.

![The Radio panel in the Dark console theme on an FTdx101MP: the meter and keys on the left, MAIN and SUB VFOs above the radio's own screen in the middle, the main dial on the right and the knobs along the bottom](pictures/Radio_Dark_Console.png)

Everything on it works the radio: the keys, the knobs, the main dial and the windows opened from the keys under the meter. The few things that are not built yet say **Comes in a later build** when you press them.

**The screen.**

- **MAIN · VFO-A** on the left and **SUB · VFO-B** on the right show each VFO's frequency, mode, IF width, AGC, and anything switched on such as IPO, ATT, NB, DNR, DNF or NOTCH. On the FTdx101MP and FTdx101D, SUB has its own small S-meter bar as well. **SPLIT** appears beside MAIN when split is on. Chips along the bottom of each box show the antenna (**ANT**), the roofing filter (**ROOF**) and the band segment (**SEG**), where the radio has them, and clicking one gives a list to change it. **ENT** opens a keypad for typing in a frequency.
- **The spectrum** shows the SDR for each VFO that has one ([§5.4](#54-spectrum-display)), with the passband shaded, the band edges and band-plan marks, the frequency along the bottom and DX cluster spots ([§5.17](#517-dx-spots-list)) marked on it. **OUT OF BAND** appears when the dial is outside the band. With two SDRs, the **Main**, **Sub** and **Both** tabs choose which you see; **Both** stacks them and outlines the selected receiver's one. With no SDR set up, it says so.
  - **Click** to tune there, or turn the **mouse wheel** to tune one step a notch. A thin line and a readout follow the mouse and show exactly the frequency a click would send. While the dial moves under a still mouse, the readout keeps showing the frequency now under it. In RTTY the readout also shows **→ dial**, because the dial is set half the shift away from where you click, so that the signal lands in the middle of the filter ([§22](#22-rtty)).
  - **Shift+click** drops a marker; Shift+click on it again to clear it. Markers are not saved.
  - **Why the passband is not centred on the dial.** The dial shows the carrier frequency, not the middle of what you hear. In **USB** and **DATA-U** the radio passes the band just above the dial, so the shading starts 100 Hz above the dial and runs upward for the IF width. On 14.074 with a 4 kHz width it covers roughly 14.0741 to 14.0781, which is where the FT8 signals are, and a signal 1,500 Hz above the dial comes out of the speaker as a 1,500 Hz tone. **LSB** and **DATA-L** are the mirror image, with the shading just below the dial. On the FTdx101, **DATA-U** and **DATA-L** are shaded around the radio's **DATA SHIFT** menu (1500 Hz by default) above or below the dial, because that is where the radio centres its DATA filter; a narrow DATA filter is a narrow band 1500 Hz from the dial, not one beside it. **CW**, **AM** and **FM** are shaded evenly either side of the dial. The 100 Hz gap is drawn as the usual low edge of a voice filter, not read from the radio. The span (5 kHz, 10 kHz and so on) is the width of the whole display, not the passband.
  - In the waterfall's bottom-left corner are the **span** list, **REFINE** (only for the ACC scope, [§6.3](#63-sdr-spectrum-display)), **HOLD**, and **SCOPE**, which sets the look, range, speed, brightness, smoothing and passband shading.
  - **AUDIO**, at the end of that row, opens the Audio Waterfall ([§5.20](#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)) in a window of its own: the radio's receive audio, 0 to 4 kHz, with a guess at each signal's mode. It's a quick way to see how wide a signal really is. Click a signal there to tune to it. The key lights while the window is open; click it again, or **CLOSE** in the window, to close it. It needs the radio's **RX device** set in Settings > Remote Audio. *New in v2.5.6-pre13.*
  - **Look** in the SCOPE panel picks how the spectrum is drawn. **Sharp** (the default) draws it the way the audio waterfall does: a sharp thin line with no smoothing and no shading, dB labels up the left side, and a black, blue, yellow, red and white waterfall whose colours cover the same levels as the trace, so a signal's colour matches its height. Smooth is greyed out in Sharp. **Classic** is a smoothed trace with a shaded area under it. **When to use Classic:** Sharp shows each signal crisply, and strong and medium signals stand out far more. Classic smooths the noise and keeps it nearly black, so the very faintest traces stand out a little better there. If you're hunting a weak DX station that could be in the noise, try Classic. Its smoothed trace is also calmer for watching SSB. Each spectrum keeps its own Look, and the browser remembers it.
  - The **⇱** key opens the spectrum in a browser window of its own, for a second screen. It works as the spectrum on the panel does: **click** to tune there, and turn the **mouse wheel** to move the dial by the panel's **STEP** a notch. The line and readout follow the mouse there too, with **→ dial** in RTTY.
- **Radio screen.** The **SDR / Radio screen** switch in the corner of the waterfall swaps the spectrum for the picture of the radio's own display, the same one the Radio Display panel shows ([§19](#19-radio-display)). It needs a capture device chosen in **Settings → Radio Display** first. The picture is stretched to fill the box, so it is a little wider than on the radio. It works as it does on the Radio Display page: click the radio's spectrum to tune there, click the readouts along the ANT…AGC row to change them, and click the meters to choose which TX meters the radio shows. Hold the mouse over a digit of the radio's frequency, and a box appears round it; the mouse wheel then moves that digit up or down. On the RTTY and PSK decode screen the meters, the frequency and the ANT…AGC row still work; the rest of the picture is not clickable there. The **⧉** key in the top right corner of the Radio screen puts it in a window of its own, and the board goes back to the SDR spectrum, so you can see both at once (on two screens, or side by side). The board then says the Radio screen is in its own window; **BRING BACK** returns it to the board and closes the window. Closing the window, or its own **Reattach** key, does the same. **POP OUT** in the SCOPE window does the same as ⧉.
- **The top strip** has lamps for the connection to the radio (**CAT**), the SDR and the DX cluster: green is working, amber is connecting, red is a fault. **SDR** only shows the state of the spectrum's source; the spectrum itself is in the middle of the panel, and the source is chosen in Settings ([§6.3](#63-sdr-spectrum-display)). **Click CAT** to disconnect from the radio, and again to connect, as **Connect** does on the Classic page; while it is disconnected YWC lets go of the COM port, so another program can use it. Beside the lamps are WSJT-X's transmit state and a UTC clock. **F** fills the screen with the panel; Esc goes back. **MENU**, at the right-hand end, drops down YWC's other pages: Settings, Application Setup, Memories, Labels, Meter Calibration and Diagnostics, then the User Manual and About. Each opens in a new tab, so the panel keeps running behind it. Click elsewhere or press Esc to close the list without choosing.

**Changing things in the VFO boxes.** Click the mode, the IF width or the AGC in a VFO box to get a list, and click one to change it; click anywhere else or press Esc to close the list. The width list only offers the widths for the mode that VFO is in, and there is none in AM or FM. Click IPO, ATT, NB and the other words in a box to switch them, as their keys do. Hold the mouse over a digit of either frequency and turn the mouse wheel to move that digit up or down: the big digits move in kHz steps and the small ones in Hz. On radios with one receiver, only the VFO the radio is on can be changed this way; the other one is shown but cannot be changed from its box.

**The selected receiver.** One VFO is outlined and tagged **SELECTED**. That is the receiver the radio is on (MAIN or SUB on the FTdx101MP and FTdx101D), and it is the one the panel works on: the meter needle, the mode keys and the keys down the left all show it, and a press changes it. **Click the other VFO**, or press **MAIN/SUB** (**VFO A/B** on radios with one receiver), to select it. That changes the radio over, as clicking a VFO's heading does on the Classic page. If you change it on the radio itself, the outline follows.

**The main dial and the knobs.** Turn the mouse wheel over a knob, or drag it round, to turn it.

- **The main dial** tunes the selected receiver one step at a time. On the FTdx101MP and FTdx101D the outer ring tunes MAIN and the inner knob tunes SUB, as on the radio. The **−** and **+** keys under it tune down or up by one step, landing on a whole step as a radio's dial does. Press **STEP** to go through 10 Hz, 50 Hz, 100 Hz, 500 Hz, 1 kHz, 5 kHz and 10 kHz; this browser remembers it.

  Dragged, the dial behaves like a weighted knob. Turned slowly, each tenth of a turn is one step, so fine tuning is exact. Spin it faster than about one and a half turns a second and each step goes further, up to eight times as far at four turns a second. Let go while spinning fast and it runs on for a moment, slowing down; click it, or turn the mouse wheel over it, to stop it. After a slow turn it stops dead, and it never runs on while the radio is transmitting. The mouse wheel is always one step a notch. The idea comes from the tuning dial in Brian Clark's IC-7300-Scope. *New in v2.5.4.*
- Each receiver has **AF/RF·SQL** (inner AF gain, outer RF gain), **SHIFT/WIDTH** and **NOTCH/CONT**.
- **MIC/PROC**: the inner knob is the mic gain. The outer ring is the speech processor level or, while the processor is off, the AMC output level.
- **POWER/MONI**: the inner knob is the RF power, the outer ring the monitor level. **SPEED/PITCH** is the CW keyer speed and pitch.
- **The clarifier knob** sets the clarifier offset. **RX** and **TX** beside it switch the clarifier on and off, and **CLR** sets the offset back to zero without switching it off.

**The keys.** Each key's light shows whether that function is on for the selected receiver, and the small text under some of them shows the setting.

- **IPO** steps through IPO, AMP1 and AMP2. **ATT** steps through off, 6, 12 and 18 dB.
- **AGC** steps through FAST, MID, SLOW, AUTO and OFF. With AGC off the S-meter sits at zero and the receiver can sound deaf, so if signals vanish check that the key does not say OFF.
- **NB**, **DNR**, **DNF**, **NOTCH**, **CONT**, **APF** and **PROC** switch on and off. CONT and APF keep the frequency they were last set to. **MONI** switches the monitor on and off; it does not transmit.
- **TUNE** starts the ATU tuning, which makes the radio transmit a carrier, so it needs two presses. The first lights it and shows **AGAIN** under it; press it again within four seconds to tune, or leave it and it goes out. While the radio tunes, the key shows **STOP**, and pressing it then stops the tune, so leave it alone until the radio has finished. It is the same TUNE as the one in the **TX SETUP** window, and either one shows what the other is doing.
- **VOX** switches VOX on and off, as **VOX ON** and **VOX OFF** in the **TX SETUP** window do. While it is lit, your microphone keys the transmitter. Its gain and delay are in TX SETUP, described below.
- **A▸B**, **B▸A**, **A⇄B** and **SPLIT** copy, swap and split the VFOs. **Q.SPLIT** puts VFO B above VFO A by the Q.SPLIT step set in the radio's menu, and turns split on. **TX A** and **TX B** choose which VFO transmits; they do not transmit.
- **V/M** switches between VFO and memory. **M▸VFO** copies the radio's current memory channel into the selected receiver. **VFO▸M** writes VFO A over the radio's own current memory channel: the first press names the channel under the key, such as **RADIO M001?**, and a second press within four seconds writes it; if the channel has changed in between, nothing is written. It writes to the radio's memory, not to YWC's memories in the **MEMORIES** window. **QMB STO** stores a quick memory and **QMB RCL** recalls one, stepping on to the next each time it is pressed. **M.STORE** saves the selected receiver into one of YWC's memory banks ([§8.5](#85-memory-banks)): press it, and a list of your banks drops down under it; click a bank, and the frequency, mode and the rest of the receiver's setup go on the end of it. The key then shows the bank's name for a few seconds. The bank does not have to be loaded first. If it is the bank you have loaded, the memory appears in your memories straight away as well. **The memories in use now**, at the bottom of the list, adds it to those instead, as Classic's **Save to Mem** does. Press M.STORE again or Esc to close the list without saving.

**Bands and modes.** The band keys under the spectrum change band on the selected receiver, and the mode keys change its mode; the lit mode key is the one it is in.

**The meter.** On receive, the needle shows the selected receiver's S-meter. On transmit, the **PO**, **SWR**, **ALC**, **COMP** and **IDD** buttons under it choose what the lower scale and the needle show, with **VDD** and **TEMP** as well on the radios that have them.

**The windows.** The keys under the meter open windows on top of the panel. Drag a window by its title bar and resize it from its corner. Each part of a window can be closed (**×**), or torn off into a window of its own and put back into its group again. A key is lit while anything it opened is showing, torn-off parts included; press it then to close them all at once. Press it again and they all come back, anything you closed with **×** too, and torn-off parts come back torn off. A window opened in a browser window of its own with **⇱** stays open. Where each window was, and which were open, is remembered by this browser.

- **CW** (switches to CW-U): the keyer, the memory keyer, the CW Reader ([§20](#20-cw-reader)) and CW Send ([§21](#21-cw-send)). In the keyer, turn the mouse wheel over **SPEED** or **PITCH** to step it as the − and + keys do, and click **BREAK-IN** to step it OFF → SEMI → FULL. A SEMI or FULL change made on the radio shows within a couple of seconds. **MEMORIES** has the five memory keys, M1 to M5, with their messages and **SAVE**. They are the same messages as the Classic page's CW Keyer ([§5.12](#512-cw-keyer-panel)), and the line under them says whether a memory went on the air or only to the monitor.
- **RTTY** (switches to RTTY-L): the RTTY tuner and reader ([§22](#22-rtty)). Its send part only explains that this radio can't send RTTY text over CAT.
- **MEMORIES**: YWC's own memories ([§8](#8-radio-memories)), not the radio's channels. **CHANNELS** shows the memories you have now; click one to tune there. **SAVE MAIN** and **SAVE SUB** (**SAVE VFO-A** and **SAVE VFO-B** on radios with one receiver) add a receiver to them, as **M.STORE** does, and **EDIT…** opens the Memories page. In **BANK**, choose a bank, then **LOAD** replaces the memories you have now with it, and **SAVE TO BANK** writes the memories you have now over it. Both take two presses. To put the receiver into a bank, **M.STORE** is quicker: press it and click the bank. The built-in starter bank can be loaded but not saved over; to make a new bank, use **Save As…** on the Memories page ([§8.5](#85-memory-banks)).
- **DX**: the DX spots list and the watch list ([§5.17](#517-dx-spots-list)).
- **METERS**: all the meters, and the S-meter history.
- **AUDIO**: Remote Audio ([§18](#18-remote-audio)).
- **SCOPE**: the radio's own scope over CAT ([§5.20](#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)), and the Radio screen picture.
- **RX SETUP**: the audio filter ([§5.18](#518-audio-filter-popout)), IF shift and notch, the squelch, NB and DNR levels, and the FM repeater settings.
- **TX SETUP**: VOX on and off, with its gain, delay and anti-VOX. A **TX TIMEOUT**, which puts up a warning banner once you have been transmitting for longer than the limit you set; it only warns and does not unkey the radio, and **DISMISS** clears it. The **ATU**, with **ATU ON** and **THRU**. **TUNE** there makes the radio transmit a carrier, so it asks for a second press, as the TUNE key on the left does.

**The mode opens the CW and RTTY windows too.** Changing the selected receiver to CW (CW-U or CW-L) opens the CW window, and changing it to RTTY (RTTY-L or RTTY-U) opens the RTTY window, whether the change comes from a mode key, the radio's own controls or a voice command. Changing to any other mode closes the window again, so pressing **USB** while the RTTY window is open closes it and changes the mode. Pieces torn off into windows of their own, and a window opened with **⇱**, are left as they are.

The CW Keyer, Memories, Reader and Send, the RTTY tuner and the DX spots each have a **⇱** key that opens them in a browser window of their own. Unlike a window on the panel, that one can go on another screen, so the CW panels can each sit on a different monitor. In the CW and RTTY windows, **⇱ WINDOW** in the title bar does the same for the whole window; a popped-out CW window keeps a **⇱** on each panel. **REATTACH**, or closing the window with **×**, puts a panel back where it came from. Only three things in the windows make the radio transmit, and each is marked in red: the Remote Audio TX key, CW Send's Send key and keyer memories, and the ATU's TUNE. The TUNE key on the left of the panel is the fourth.

**Theme and size.** The two boxes at the right of the top strip choose the colours and the size. **Dark console** is the usual look; **Night (red)**, **Silver classic**, **Daylight**, **Green display** and **High contrast** are the others, and **Match computer** follows Windows' light or dark setting. **Fit** makes the whole panel fit the window; the percentages fix its size and let you scroll. Or drag the grip in the panel's bottom-right corner to any size; the size box then lists it as a percentage and keeps it. Both are remembered by this browser, so a tablet and a PC can each have their own.

![The Radio panel in the Night (red) theme, for operating in the dark](pictures/Radio_Night_Console.png)

![The Radio panel in the Silver classic theme](pictures/Radio_Silver_Classic.png)

The Radio panel has none of the screen-reader or voice-control work of the Classic page, and no launch buttons for WSJT-X or other programs. Those stay on the Classic page.

---

### 5.24 RTTY Contest

*New in v2.5.4, and still being tested.*

![The RTTY Contest screen on the German weather station DDK9: the spectrum over the waterfall with the two tones, the RTTY tuner docked at the side with a sharp cross at Mark 2448, Shift 450, 50 baud, reversed, and decoded text giving the callsign, the frequencies and a gale warning for the German Bight](pictures/RTTY_DDK9_RTTY_Contest.png)

*The German weather station DDK9 on 10.1008 MHz. The decoded text is the station giving its callsign and frequencies, then a gale warning.*

**RTTY Contest** has only what a contest RTTY operator uses, on one screen: the frequency, the spectrum over the waterfall, and the RTTY tuner docked at the side. Pick it from **Views** on the Radio panel ([§5.23](#523-radio-panel)), or go to `http://localhost:8080/rtty-contest`. **VIEWS**, next to the RTTY CONTEST title, goes back to the other GUIs. **MENU**, beside it, has the same pages as the Radio panel's MENU (Settings, Application Setup, Memories, Labels, Meter Calibration, Diagnostics, the User Manual and About), each in a new tab, so the contest page keeps running behind it.

While it is open, its tuner keeps the radio in the mode chosen in **MODE** (below). CW Reader Mode can't switch the radio to CW while the page is open, so close it, or use another GUI, for CW.

**The top strip**

- **The frequency** of the receiver on screen. Click it to type a frequency: `14.08` and `14080` and `14080000` all mean 14.080 MHz. Enter tunes there and Esc leaves it as it was. Hold the mouse over a digit and turn the wheel to move that digit up or down, as on the Radio panel.
- **MODE** is a list of RTTY-L, RTTY-U, DATA-L and DATA-U: DATA-L for AFSK, where your RTTY software makes the tones. A pick is kept (it is the same setting as **RTTY mode** in Settings), the tuner holds the radio in it, and the band keys use it. A mode outside the four, CW say, shows as itself in amber, so you can see at a glance that the radio isn't in RTTY: open the list to pick one. Then the tuner's **MARK / SHIFT**, then **RX** or **TX**.
- **Meters:** S, and PO, SWR and ALC while transmitting. **METERS** hides or shows them.
- **Main / Sub** chooses which receiver's spectrum is on screen, where there are two SDRs. The strip follows it. **BANDS** (below) can hide SUB.
- **DX SPOTS** switches the spot tags on the spectrum on and off. A tag sits at the frequency the spot gave on the cluster.
- **SPOTS** opens the DX spots list in a window of its own, the same window as the DX Spots pop-out on Classic. It shows the band you are on, or all bands with **All bands** ticked, so you can check whether a station has been spotted while the tags are off. Click a spot there to tune to it. The key is lit while the window is open; click it then to bring the window to the front. *New in v2.5.5, as Bruce VK2RT asked.*
- **SPAN** is a list in the label at the top of the spectrum, beside the frequency, and sets the SDR's span. As well as the radio's own spans it has **15 kHz** between 10 and 20, and **30 kHz** and **40 kHz** to fill the jump from 20 to 50. They are on the Radio panel and in Settings too, but not on Classic's span buttons. The FTdx101's own scope has none of the three, so an ACC scope panel leaves them out of the list.
- **REFINE**, beside SPAN, appears when the spectrum is the FTdx101's own scope from its ACC socket. It is how much the radio's frames are averaged before they are drawn, from **RAW** to **5**; see **Refine** in [§6.3](#63-sdr-spectrum-display).
- **LAYOUT** saves and recalls named layouts (below).
- **The theme list**, beside LAYOUT, is this page's colour theme, the same themes as the Radio panel. Until you pick one here the page follows the Radio panel's theme; once you have, the two are separate. The page's windows follow it, and it is kept in this browser, not in a layout. *New in v2.5.4.*

**The band keys**

Under the strip is a row of band keys for MAIN, and on the FTdx101MP and FTdx101D one for SUB. A key tunes that receiver to the RTTY part of the band and puts it in the mode chosen in **MODE**. The spot comes from your band plan's RTTY segment where it has one. Where it doesn't, the keys use 1.838, 10.140, 18.105, 24.925 and 50.300 MHz. The band plan the other GUIs use is not changed. **60 m and 4 m** (and **2 m** and **70 cm** on the FT-991A) have no RTTY spot here: their keys go to the radio's own band memory, as the band keys on the other GUIs do, and then to that mode. The key for the band each receiver is on is lit, however you got there.

**BANDS**, in the scope row, opens a box with a tick for each band key on each row, and a **Show SUB** tick. Untick the bands you don't work and their keys go. Hiding SUB takes away its tab and its band row, and puts the page back on MAIN. The choices are kept in this browser; they are not part of a layout.

**MEM**, next to BANDS, opens a list of your memories, the same ones the Memories page keeps. Click one to tune the receiver on screen, MAIN or SUB, to it. The memory that receiver is on is lit. The list stays open while you work, so you can hop between your spots. **EDIT** opens the Memories page in a new tab, to add, change or delete them; the list catches up when you come back. **×**, Escape or MEM again closes it. With more memories than fit on the screen, the list scrolls, all 99 if you have them. *New in v2.5.4, as Bruce VK2RT asked.*

**A set of memories just for the contest.** MEM lists the memories you have loaded, so keep your contest spots in a bank of their own ([§8.5](#85-memory-banks)). On the Memories page, save the memories you use every day as a bank first (say *Everyday*). Then make the list just your contest spots and save that as another (say *RTTY Contest*). Load *RTTY Contest* before the contest and *Everyday* after it. Loading a bank replaces the memories you have now, which is why the everyday ones are saved first.

**The scope row**

- **REF** moves the bottom of the trace up or down from the noise floor. **AUTO** lets the floor follow the noise; off, it stays where it is.
- **RANGE** is how many dB the trace covers. **FIT** sets it so the strongest signal of the last few seconds just fits, as does a double-click on the bar between the spectrum and the waterfall.
- **WF BRIGHT** brightens the waterfall, so weak signals show up more. **+** and **−** go in 6 dB steps from **OFF** to +60. The spectrum trace is not changed. It is kept for each receiver, as REF and RANGE are, and the waterfall windows follow it. It works like **Bright** in the Radio panel's SCOPE box, but is kept separately. *New in v2.5.5, as Bruce VK2RT asked.*
- **WF ON TOP** puts the waterfall above the spectrum.
- **CLASSIC** / **SHARP** shows the spectrum look and switches it. **SHARP** (lit, the default) draws the spectrum the way the audio waterfall does: a thin line with no smoothing and no shading, and the audio waterfall's colours spread over the same levels as the trace. **CLASSIC** is the filled trace; the faintest traces in the noise stand out a little better there, so try it when hunting weak DX. One setting for the page, both receivers.
- **FIXED** holds the spectrum still while the dial moves. Click a signal and only the passband and the dial line move, so the stations stay where you saw them. The spectrum moves on only when the passband goes past the edge of the screen, or you change the span or the band. Tuning past an edge turns the page: the next stretch of band comes up with the passband near the opposite edge, so tuning up the band carries on from left to right. A jump of more than a screen width, such as a band change or a typed frequency, centres the passband instead. With an SDR on the radio's IF the picture is filled to both edges. Off, the spectrum is centred as described under Tuning.
- **STEP** is how far one notch of the mouse wheel moves the dial over the spectrum, 1 Hz to 1 kHz.
- **TRACE** is how thick the spectrum's line is: 0.5, 0.8 (the start), 1.2 or 2.
- **BANDS** chooses the band keys and whether SUB shows (above).
- **MEM** lists your memories, to tune to one (above).
- **POP OUT** opens the spectrum, the waterfall, or both, in a window of their own.
- **AUDIO**, on the same bar, opens the Audio Waterfall ([§5.20](#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)) in a window of its own: the radio's receive audio with a guess at each signal's mode. Click a signal there to tune it onto the orange line. The key lights while the window is open; click it again, or **CLOSE** in the window, to close it. Layouts remember it like the other windows. *New in v2.5.6-pre6.*

**Tuning**

Click a signal on the spectrum or on the waterfall to tune to it. The **arrows** at the left and right edges of the spectrum (of the waterfall, with WF ON TOP) move the dial down or up by one span, to look along the band a screen at a time. The page never changes the mode when you click, whatever the band plan says about that part of the band. In RTTY the dial goes where the tuner's Mark and Shift put the signal in the middle of the filter. With AFSK in DATA-L and the software on Mark 1415 / 170, a click puts the dial 1500 Hz above the signal, and the mark lands on 1415. In DATA-U a click puts the dial below the signal instead.

In **DATA-L** and **DATA-U** the spectrum is centred on the middle of the DATA passband, not on the dial, so the signal you are reading is in the middle of the screen at any span. The dial line is drawn where the dial is, off to one side (to the right in DATA-L), or not at all at a span too narrow to reach it. A fine line marks the middle of the orange band, the radio's DATA SHIFT from the dial: with the Mark at 1415 and the Shift at 170, as MMTTY has them, a signal is tuned in when its two traces sit either side of that line. It goes with the passband shading. In RTTY-L, RTTY-U and every other mode the spectrum is centred on the dial. *New in v2.5.4.*

**The tuner**

The RTTY tuner ([§22](#22-rtty)) is docked at the right, as in Contest Mode ([§22.7](#227-contest-mode-the-tuner-on-its-own)). The keys on its bar:

- **DECODE** puts the decoded text in the tuning dial's place, under the tuner, and starts the decoder. The key then reads **VFO WHEEL**: press it to put the dial back, which stops the decoder. The text box has its own **POP OUT** (see *The tuning dial* below for how the two windows behave).
- **RTTY TUNER** moves the tuner into a window of its own, the same window every GUI pops its tuner out to. It sits under the **POP OUT** keys for the spectrum and waterfall, and goes with them. While it is out, the key goes and a note keeps the tuner's place; **Reattach** in the window puts it back.
- **ON TOP** puts it in a small window that stays above other programs, such as your logger, where the browser allows it (Chrome and Edge do).

The docked tuner starts small, 300 px wide; its grabs make it bigger. Under it is a box with the three controls a contest operator reaches for most:

- **PWR**, 5 W to the radio's maximum.
- **WIDTH**, the radio's IF widths for the mode (greyed in AM and FM).
- **SHIFT**, IF shift from -1000 to +1000 Hz in 20 Hz steps. Double-click it to centre it.

WIDTH and SHIFT follow the receiver on screen. A slider writes to the radio when you let go of it, or a moment after the last notch of the mouse wheel over it.

**PWR is kept for each band.** Set it on a band and a band key puts it back the next time you go to that band. *New in v2.5.4.*

**WIDTH is kept for each band.** A width you set on MAIN in your RTTY mode (the one chosen with MODE) is kept for the band you set it on, and stays kept after YWC restarts. A band key puts it back each time you go to that band, and the tuner uses it instead of the width it would work out ([§22.8](#228-what-the-tuner-changes-on-your-radio)). Closing the tuner leaves it as you set it. On a band where you haven't set one, an SH command in your RTTY setup gives the width; with no SH there, the tuner works it out. **CAT SET** forgets the widths kept on every band. While a band key is changing band, WIDTH shows the width it ends on, not the ones the radio passes through on the way. *New in v2.5.4.*

**The tuning dial.** Under those controls is the Radio panel's tuning dial, made smaller, in a box headed **VFO WHEEL**. Both parts tune the receiver on screen: the outer ring in big steps and the inner knob in small ones. Turn the mouse wheel over a part, or drag it round. Pick each part's step in the lists beside the dial, **OUTER** (100 Hz to start with) and **INNER** (10 Hz). The steps are kept in this browser. Dragged fast it speeds up, and runs on when let go mid-spin, as the Radio panel's dial does (section 5.23). The box reaches down to the bottom of the window. *New in v2.5.4.*

**MONI**, under PWR in the box below the tuner, switches the radio's monitor on and off and sets its level, so you can keep your own transmit audio quieter than the receiver and never wonder which you are hearing. It doesn't transmit. Your choice is kept in this browser: MONI is on each time the page opens unless you turned it off, and the level you last set is put back. Both are also put back after your RTTY setup is sent, by a band key or CAT SET, so an ML command in the setup doesn't undo them. The radio has one monitor, for MAIN and SUB alike. It stays on the page while the tuner is in a window of its own, as PWR does. *New in v2.5.4, as Bruce VK2RT asked.*

The dial and the decoded text share that place, one at a time: **DECODE** on the tuner's bar shows the text, and **VFO WHEEL** shows the dial again. Each has its own **POP OUT**, so either can go to a window of its own, on another monitor if you like, and the other then has the place to itself. A window stays out whichever is showing on the page. While it is out, its box on the page has no POP OUT, just a note saying where it went: putting it back is done from the window. **DOCK** in the dial's window, or **Reattach** in the text's, puts it back on the page if its place is showing there; if the other one is showing, it just closes the window. The decoder runs while the text is showing, on the page or in its window. *New in v2.5.4, as Bruce VK2RT asked.*

**AUTO**, at the end of the WIDTH row, is lit while the tuner works the width out itself, and dark while a width you set is kept; hold the mouse over it to see which width and band. Press it to go back to the band's starting width on the band MAIN is on: the width kept for that band is forgotten and, if your RTTY setup in Settings has an SH command, that width goes back on straight away. With no SH in the setup, the tuner sizes the filter again straight away if it is open, and closing it puts back the width from before it opened. Setting WIDTH by hand while the tuner is open keeps a width again. AUTO is only for MAIN, because the tuner only sets MAIN. *New in v2.5.4.*

**Your RTTY setup**

If you keep a string of CAT commands that set the radio up for RTTY (filters, DNR, the scope, menu items), paste it into **RTTY setup** on the Settings page under **RTTY Tuner**. A **CAT SET** key then appears next to MENU on RTTY Contest, and sends it to the radio: the lines for every band, then the ones for the band on screen. It also forgets the widths kept on each band, so every band goes back to the setup's width. The key shows **SENT**, or **NOT SENT** with the reason when you hold the mouse over it. Empty the box and save, and the key goes when you come back to RTTY Contest. *New in v2.5.4.*

- Commands end with `;`, as in the radio's CAT manual. They can be on one line or several.
- A line that starts with a band and a colon is sent only on that band, after the lines with no band, which are sent on every band:

  ```
  NR00;MD08;SH0010;RF02;
  20m: FA014090000;
  40m: FA007040000;
  ```

- **Send it when a band key on RTTY Contest is pressed**, under the box, sends it after each band key, with that band's lines.
- **Nothing that can transmit or write over what you keep in the radio is sent.** TX, MX, VX, KY, KM, PB, LM, AC, AM, BM, MW, MT, QI and PS are refused. One of them anywhere refuses the whole setup, so the radio is never left half set up. Nothing is sent while you are transmitting.

**Starting on RTTY Contest**

YWC can open on RTTY Contest instead of the page it usually opens. Add `rtty-contest` to the end of the shortcut's **Target**:

```
"C:\Program Files\MM5AGM\Yaesu Web Control\Yaesu_Web_Control.exe" rtty-contest
```

The other names are `radio`, `classic`, `experimental` and `settings`. If YWC is already running, the shortcut opens that page in a new tab. With a name given the page opens even when **Open browser automatically on startup** is off. *New in v2.5.4.*

**Sizes, windows and layouts**

Drag the right edge, the bottom edge or the bottom-right corner of the spectrum, or of the docked tuner, to size it. A box you haven't sized fills the room it has. Each part that pops out leaves the page, and comes back with **DOCK** (or **Reattach**) in its window, or when its window closes.

**LAYOUT** saves all of this by name, on the computer running YWC: the sizes, the choices above, which parts are in windows of their own, and where each window is. Recalling a layout puts every window back where it was, so each can go on its own monitor. If the browser blocks some of the windows, a bar says so with a key for each: one click opens one window.

## 6. Settings Page

Access Settings from the navigation bar or by clicking the settings icon. Changes take effect only after clicking **Save Settings**.

**The Settings window.** Click **Settings** in the menu bar and the settings open in a window of their own, the way **File > Settings...** does in WSJT-X. Click **Settings** again and the window comes to the front, with anything you've typed still there. If your browser blocks the window, or you Ctrl-click the link, Settings opens in the main window as before.

A row of tabs along the top groups the settings: **Overview**, **Radio**, **Audio & SDR**, **Programs & Spots**, **CW & RTTY**, **Voice & Accessibility**, **Network** and **Backup**. Click a tab to see just that group, with its sections open. **All settings** shows the whole page in one list, as it was before the tabs. The arrow keys move between tabs too. **Save Settings**, **Test Connection** and **Close** stay at the bottom of the window as you scroll.

The window remembers the last tab you used, and an address such as `/Settings#tab-radio` opens a tab directly. **Save Settings** always saves every setting, whichever tab is showing. A search looks in every tab, and choosing a result opens the tab that holds it. **Overview** also has links to the other setup pages: Application Setup (WSJT-X UDP, FT8 Tiles, program buttons), Accessibility Labels, Meter Calibration and Diagnostics. These open in the main window.

![The Settings window, with the Radio tab chosen](pictures/Settings_Tabs.png)

**Finding a setting.** The search box at the top of the page finds a setting by its name, by words in its help text, or by a word you might try for it, such as *debug* or *PTT*. Matching settings are listed under the box and the sections with no match are hidden while you search. Choose a result to open its section and jump to it; press Esc to clear the search and put the page back as it was. Each setting also has its own link, such as `/Settings#detailed-logging` added to your YWC address, which you can bookmark or send to someone.

At the top of the page, the **Network Access URLs** card lists the addresses you can use to reach YWC from this PC and from other devices on the LAN; the **Current Configuration** card on the right shows a one-line summary of what YWC is using right now (radio model, serial port, baud rate, network interface, web port, SDR device). The web port shown here is whichever port YWC actually managed to bind — usually 8080 but possibly 8081–8089 if 8080 was already in use on your PC.

![Top of the Settings page — Network Access URLs and Current Configuration cards](pictures/Settings_Network_Config.png)

#### Changes that need a full app restart

Most settings take effect the moment you click **Save Settings**. A few — radio model, network interface, and HTTP port — need a full YWC restart to apply cleanly because they affect how the app is bound to the operating system, or because they change what the server renders into the HTML of every open browser tab. When you change one of these, the Settings page shows a yellow **"Restart Yaesu Web Control to apply your changes"** banner above the rest of the page with a one-click **Restart Now** button:

> **Docker / Pi bind mounts:** if you hand-edit `appsettings.user.json` on the host while YWC is running in Docker (or on a Pi with a bind-mounted data directory), the in-process settings cache may not invalidate until you restart the container/host — `FileSystemWatcher` often does not fire reliably across bind mounts. Prefer saving from the Settings page, or restart after editing the file by hand.

![Restart Required banner — appears above the rest of the page when a setting that needs a restart is changed; the Restart Now button stops and restarts YWC](pictures/Settings_Restart_Required.png)

Clicking **Restart Now** stops YWC and (when running as the installed exe) automatically relaunches it. The browser briefly shows a "Yaesu Web Control has stopped" overlay during the restart; just reload the tab once YWC is back. When running from source via `dotnet run`, the auto-relaunch is skipped — you'll need to start `dotnet run` again manually.

### 6.1 Radio Connection

| Setting | Description |
|---------|-------------|
| Radio Model | **FTdx101MP** (200 W, dual RX), **FTdx101D** (100 W, dual RX), **FTDX3000** (100 W, single RX), **FTdx10** (100 W, single RX), **FT-710** (100 W, single RX), **FT-991A** (100 W, 50 W on 2 m / 70 cm, single RX), **FT-847** (100 W, 50 W on 2 m / 70 cm; frequency, mode and meters only), or **FT-817**, **FT-818**, **FT-857** or **FT-897** (frequency, mode and meters only) |
| Serial Port | Path to the radio's **Enhanced** (CAT) USB/serial port. The list names each port and marks the one that looks like a Yaesu CAT port with ★. **Windows:** `COM3`, `COM4`, … (Device Manager: *Enhanced COM Port*). **macOS:** `/dev/cu.usbserial-…` (prefer `cu.*` over `tty.*`). **Linux / Docker:** `/dev/ttyUSB0`, `/dev/ttyACM0`, or `/dev/serial/by-id/…`. If ports are missing or CAT never answers on Windows/macOS, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and reboot — [§2.4](#24-usb-serial-driver-windows--macos--linux). Linux can normally skip that. |
| Baud Rate | Must match the radio's CAT Rate setting. Default: 38400 |
| Turn the radio off when Yaesu Web Control closes | Off by default. Switches the radio off when YWC closes, whether you choose **Exit** from the tray icon or YWC exits by itself after the last browser has gone. **Restart Now** leaves the radio on. YWC always switches the radio on when it starts, so you don't need a setting for that. *New in v2.5.4.* |
| Meter Poll Interval (ms) | Minimum cycle period for CAT meter polls (delay between cycle starts). Default: **200** ms. Valid range: 50–1000. The next cycle starts after this interval minus the time the previous cycle took, so the setting is a target period rather than a raw wait after each poll. Lower values give a faster S-meter update rate but increase CAT bus traffic — if you share the port with WSJT-X or rigctld, reducing this below ~100 ms raises the chance of collisions where both programs try to read the bus at the same time. Raise it (e.g. to 500) if you see erratic readings or CAT timeouts when running digital modes. |
| Band Plan | **IARU Region 1** (Europe, Africa, Middle East — includes 4m), **IARU Region 2** (Americas), **IARU Region 3** (Asia-Pacific), or **Japan** (JARL). Affects which bands and segment frequencies are shown. UK is Region 1; USA, Canada, and South America are Region 2; Australia, New Zealand, and most of Asia (except Japan) are Region 3. |
| Change mode automatically when tuning from the band plan | On by default. Clicking the spectrum or a DX spot also sets the mode the band plan gives for that frequency. Turn it **off** for contest or off-band-plan work — RTTY above 14.100 and 40m SSB around 7.050 both fight the automatic change, and an unwanted change can move transmit audio from your data software to the microphone. Picking a named segment from a VFO band dropdown still sets that segment's mode either way. See §5.4. |

The [setup wizard](#31-setup-wizard) sets the radio model, serial port, baud rate and band plan one step at a time. After changing the serial port or baud rate here, click **Test Connection** to verify the radio responds. A green tick confirms success.

> **Running WSJT-X / FT8 via USB audio?** Your radio needs **REAR SELECT = USB** in its menu before it'll transmit digital audio from a PC. This is a one-time radio setup — see FAQ §15 for the menu numbers per radio.

---

### 6.2 Web Server Settings

| Setting | Description |
|---------|-------------|
| Network Interface | `localhost` (this PC only) or `0.0.0.0` (all interfaces, including LAN). Choose `0.0.0.0` to access the app from a tablet or phone |
| HTTP port | Port Kestrel listens on (default **8080**; if busy, YWC tries 8081–8089 at startup). Changing this needs a restart. |
| Additional host names accepted | Names, beyond `localhost`, this PC's own name (with any domain suffix, e.g. `.local`, `.lan`, `.ts.net`), and the certificate names, that a browser may use in the address bar (one per line), e.g. a DDNS name, a NAS name for a Docker host, or a reverse proxy's public name. Any other name in `Host` is refused (HTTP 400) to block DNS rebinding; an IP address is always accepted. A reverse proxy must pass the original `Host` (for nginx, `proxy_set_header Host $http_host;`). Applies without a restart |
| Open browser automatically on startup | When **on** (default), YWC opens your default browser to the control panel after the web server starts. Turn **off** to start quietly — open the UI from the system tray / menu bar, or browse to the URL yourself. Tray/menu **Open** still works when this is off. **Docker never auto-opens** a browser. |
| Automatically exit when no browser is connected | When **on** (default on desktop hosts), YWC exits ~30 seconds after the last heartbeating browser tab closes. Turn **off** for a headless shack / always-on Pi so closing the browser does not stop CAT. **Docker always keeps the host running** regardless of this checkbox. |
| Enable HTTPS | Optional TLS listener (default port **8443**) using a YWC-generated self-signed certificate. Required for **remote microphone** access (browsers block `getUserMedia` on plain `http://` except localhost). See [§18 Remote Audio](#18-remote-audio). |
| HTTPS port | Port for the HTTPS listener when enabled (default **8443**). HTTP continues on the HTTP port (dual-listen). Restart required. |
| Certificate SAN hostnames / IPs | Extra names/IPs embedded in the self-signed cert (e.g. WireGuard IP). Always includes `localhost`. |
| Generate self-signed certificate | Writes `https.pfx` under the YWC user-data folder. Overwrites any existing cert. **Restart YWC** after generating if HTTPS is enabled. |

> **Note:** After changing the network interface, HTTP/HTTPS port, or HTTPS enable flag, save settings and restart the application.

The Settings page also shows the full URL for each detected network interface so you can bookmark the correct address on your tablet.

---

### 6.3 SDR Spectrum Display

> **Windows host only.** The SDR spectrum settings and live display are part of the Windows product build. On macOS / Linux / Docker the Settings section is hidden and spectrum panels do not start — CAT control and the rest of the UI still work.

The spectrum display requires an SDR receiver. On the FTdx101MP, FTdx101D, and FTDX3000 the SDR is connected to the radio's 9 MHz IF output (rear panel RCA socket labelled **IF OUT**), giving a VFO-centred panoramic view of the band. The FTdx10 and FT-710 do not have an IF output — see the warning below.

> ## ⚠️ Safety — read before connecting an SDR
>
> SDR receivers have a very sensitive front end. **Even a small amount of TX RF can permanently damage or destroy them.** Treat the SDR like a precision RX-only instrument, not a piece of TX hardware.
>
> **If your radio has an IF output (FTdx101MP / FTdx101D / FTDX3000):**
> Connect the SDR only to the rear-panel **IF OUT** RCA socket. This is an internal low-level signal, safe to leave connected during TX. **Never** connect the SDR to an antenna port on a radio with IF out — you don't need to, and you'll regret it.
>
> **If your radio has no IF output (FTdx10 / FT-710):**
> The SDR must connect to an antenna port. Transmitting with the SDR's coax wired into your TX antenna **will damage the SDR**. You must do one of:
> - **Disconnect the SDR coax before every TX.** Crude but reliable. Easy to forget.
> - **Use a dedicated receive-only antenna**, physically separated from your TX antenna by as much distance as you can manage. Even a few metres of vertical separation helps; opposite ends of the garden is better.
> - **Fit a T/R relay or PIN-diode T/R switch** between your antenna and the SDR. The relay is keyed by the radio's PTT line so the SDR is automatically disconnected the moment you transmit. This is the standard professional solution; several ham-radio suppliers sell ready-built T/R switch units rated for the SDR's power-handling requirements.
>
> **Always remember:** an antenna physically close to your TX antenna can still couple enough RF into the SDR to damage it, even if it's not directly connected. The further apart, the safer.
>
> YWC also displays this warning on the Settings page whenever you have an SDR configured, and a more prominent danger banner if your selected radio is an FTdx10 or FT-710 (since those users are obliged to connect to an antenna):

![SDR safety warnings on the Settings page when an FTdx10 is selected — the red banner appears only for FTdx10 and FT-710 (no IF tap); the yellow notice appears for all radios reminding the operator that the IF Frequency setting has no effect when connecting to an antenna](pictures/Settings_SDR_Warning.png)

**Spectrum view depends on connection point:**
- **IF output** (FTdx101 / FTDX3000) — VFO-centred panoramic view of the band you're tuned to, regardless of where on the band you tune. The **SDR centre frequency** settings tell YWC where each SDR is tuned. On the FTdx101 series the two IF OUT sockets are on different frequencies — MAIN is 9.005 MHz, SUB is 8.900 MHz — so the VFO A and VFO B SDRs need different values (see the table below). I measured this on my own FTdx101MP; before this split a single shared setting left the VFO B spectrum showing a slice of band 100 kHz above the SUB dial.
- **Antenna port** (FTdx10 / FT-710) — absolute RF frequencies from the connected antenna. The SDR centre frequency settings have no effect. The Settings page shows a reminder of this when FTdx10 or FT-710 is selected.

**Where signals are drawn (FTdx101 series).** The IF OUT socket is not at the SDR's centre — MAIN is 9.005 MHz against a 9.000 MHz SDR — and the radio also slides its IF a little with the IF width, IF shift and CW pitch. Until September 2026 YWC ignored both, so every signal was drawn 5–7 kHz from where it really was, and clicking on a peak tuned you *near* it rather than *onto* it. The panel now corrects for both, using the filter settings it already knows, so a signal is drawn at its true frequency and a click lands on it. Two things follow from that:

- The **amber dial marker is a few kHz left of the canvas centre**, not on it. The centre of the canvas is where the SDR is looking; the dial is where the radio is tuned. That is correct, not a fault.
- In **CW**, clicking a peak puts the station on your CW pitch straight away, which is where the CW reader (§20) is listening. I checked this with the decoder rather than by ear: a 40 m signal clicked on the spectrum came out at 738 Hz against a 700 Hz pitch.

I measured all of this on my own FTdx101MP. Other models are drawn dial-at-centre as before, because I have no measurements for them — if you have an FTdx10 or FT-710 with an SDR on the antenna port this does not apply to you at all, and on an FTDX3000 IF tap the offset is unknown.

**Supported hardware:**
- **SDRplay RSP1 and RSP series** — requires the [SDRplay API v3](https://www.sdrplay.com/downloads/) to be installed separately
- **RTL-SDR, Airspy, HackRF** — drivers are included in the app installer; no separate installation needed

**Setting up the SDR (FTdx101MP / FTdx101D / FTDX3000):**

1. Connect the SDR to the 9 MHz IF output using an RCA-to-SMA adapter and a short coax cable.
2. Go to Settings and click **Scan** in the SDR section.
3. Detected devices appear in the dropdown. Select your device.
4. Set the **SDR centre frequency** — `9000000` for the VFO A SDR on IF OUT (MAIN), and `8895000` for a VFO B SDR on IF OUT (SUB). Both sit 5 kHz below the actual IF so the SDR's centre notch stays off the dial.
5. **Sample Rate**: 2M (2,000,000 Hz) is recommended and gives a 2 MHz span. This is only the starting span — the buttons on each panel change it.
6. **FFT Size**: 1024 is recommended. This applies to the spans above 100 kHz; at the 5M and 8M spans a larger size such as 16384 gives finer bins.
7. Click **Save Settings**.

The spectrum panel appears on the main page when a device is saved. If you want to remove the spectrum display, click **Disable/Clear** in the SDR settings section.

| SDR Setting | Recommended Value |
|-------------|------------------|
| SDR centre frequency, VFO A | 9,000,000 Hz (FTdx101MP, FTdx101D, FTDX3000) — no effect on FTdx10 or FT-710 |
| SDR centre frequency, VFO B | 8,895,000 Hz (FTdx101MP, FTdx101D — IF OUT (SUB) is 8.900 MHz) |
| Sample Rate | 2,000,000 (2M) |
| FFT Size | 1024 |
| SDR frequency trim, VFO A / VFO B | 0 — unless a steady carrier sits beside the dial line at a 1 kHz span; see *SDR frequency trim* below |

#### Dual SDR — one per VFO *(v2.3.0 and later)*

If you have two SDRs (typically two SDRplay RSPs) and a dual-receiver radio (FTdx101MP / FTdx101D), you can wire one SDR to the **IF OUT MAIN** RCA socket (VFO A) and the other to **IF OUT SUB** (VFO B). The Settings page then offers two device dropdowns — **VFO A SDR** and **VFO B SDR** — so YWC knows which physical device serves which VFO. Click **Scan** once; both dropdowns are populated from the same scan. Pick the SDR for each slot, save, and the main page will show two spectrum panels stacked vertically (one for each VFO).

If you only have one SDR, set it in the **VFO A SDR** slot and leave **VFO B SDR** as *(none)*. The main page will show only the VFO A panel exactly as in single-SDR setups before v2.3.0.

One SDR can only feed one VFO. If you pick the same source for both slots, both lists go red with *A and B can't use the same source*, a warning shows under them, and Settings won't save until you change one of them. On an FTdx101 with the ACC scope, choose **ACC scope, Main** for VFO A and **ACC scope, Sub** for VFO B (an FTdx10 has only ACC scope, Main, for VFO A). Saved that way, whichever VFO opened the SDR first kept it, and the other panel showed *SDR device unavailable*.

> **Note on SDRplay devices specifically:** the SDRplay API service only allows one device per host process. YWC works around this by launching a separate background process (`Yaesu_Sdr_Worker.exe`) for each SDR you configure — you'll see them in Task Manager when YWC is streaming. They start and stop automatically; no user action needed. See [docs/decisions/0001-dual-sdr-architecture.md](docs/decisions/0001-dual-sdr-architecture.md) on GitHub if you're curious about the why.

> **If YWC can't find your SDRplay device:** YWC needs to be able to load `sdrplay_api.dll` from the SDRplay install folder. For a standard install at `C:\Program Files\SDRplay\API\x64\sdrplay_api.dll` this just works — YWC auto-detects the path on startup. If you installed SDRplay to a non-standard location and your Windows `PATH` doesn't include its `x64` folder, YWC may fail to find the DLL.
>
> A new **SDRplay install path** field on the Settings page (in the same SDR Spectrum Display section as the IF Frequency) lets you point YWC explicitly at your SDRplay API folder. Leave it blank for auto-detect — the field shows the auto-detected path in green below it (or an amber warning if nothing was found), with a one-click **Use this path** link to fill the field, and a **Browse…** button that opens a native Windows folder picker.
>
> The Browse… picker opens on the same PC running YWC; if you're operating from a tablet over the LAN, the picker can't appear on your screen and you'll be told to come to the YWC host PC (or type the path into the field manually).

When both VFOs have an SDR, the main control panel gains two small toggle groups above the spectrum panels:

- **VFO A / VFO B / Both** — quickly hide one panel without changing settings.
- **Stacked / Side by side** — choose whether the two panels stack vertically (taller, more vertical detail per panel) or sit side by side (each at half-width, both visible at once with less scrolling).

Both choices are remembered across page reloads via your browser's local storage. Click the spectrum on panel A to tune **VFO A**; click panel B to tune **VFO B** — each panel addresses its own receiver.

**Stacked layout** — each panel uses the full width of the page, with a deeper waterfall trail per VFO. Best for spotting weak signals or studying the noise floor on one band while keeping an eye on the other:

![Stacked dual-spectrum layout — VFO A on top streaming live, VFO B below frozen with a HOLD banner in the top-left corner (Hold button yellow, status badge yellow 'Hold'). Holds are per-VFO so one panel can be frozen for study while the other keeps streaming.](pictures/Spectrum_Stacked.png)

**Side-by-side layout** — both spectra share the page width 50/50, giving you both bands on screen at once without scrolling. Better for working two bands simultaneously (e.g. SSB on VFO A, FT8 on VFO B):

![Side-by-side dual-spectrum layout — VFO A on the left streaming live, VFO B on the right frozen with a HOLD banner. Same independence as the stacked layout; only the geometry differs.](pictures/Spectrum_Side_By_Side.png)

> **Both screenshots above show the Hold feature in action.** VFO A is streaming live with the green "Live" status badge; VFO B is frozen — its Hold button is filled yellow, its status badge says "Hold" in yellow, and a small `HOLD` banner sits in the top-left corner of the frozen canvas. Click the Hold button again to resume.

#### Updating the band plan without a YWC release

From v2.3.0 the band plan data (activity-centre markers like CW / FT8 / SSB, plus the red band-edge guard rails) lives in a JSON file alongside YWC's install folder:

```
<YWC install folder>\wwwroot\bandplan.default.json
```

If a regulator (RSGB, FCC, JARL, etc.) tweaks a band plan and the change is important to you, download an updated copy of `bandplan.default.json` from the YWC GitHub release page and drop it in over the existing file. Restart YWC and the new values take effect — no need to wait for a full app release. The hardcoded JS defaults shipped inside the app are used as a fallback in case the JSON file is missing or corrupt, so a botched edit can't permanently break anything; just delete the file and YWC reverts to the built-in defaults.

#### Hold — freeze the spectrum at the current frame

Each panel header has a **Hold** button. Click it to freeze that VFO's spectrum + waterfall at the last received frame. While held the panel ignores incoming SDR data, the header badge changes to a yellow **Hold** indicator, and a small `HOLD` banner appears in the top-left of the canvas. Click **Hold** again to resume live streaming.

Useful for studying a fleeting signal without it scrolling off the waterfall, or grabbing a screenshot of a particular moment. Each panel holds independently — you can hold VFO A while VFO B keeps streaming.

#### Persistent cursor — bookmark a frequency

**Shift-click** anywhere on a spectrum panel to drop a persistent cyan cursor at that frequency. The cursor stays visible as you tune around with normal clicks, so you can mark a station you want to come back to. The frequency is shown in a small boxed label near the cursor.

To remove the cursor, **Shift-click on or near it** (within ~10 pixels). Each panel has its own cursor — VFO A and VFO B can each be marking different frequencies.

#### Independent span per VFO

Each spectrum panel header has its own **1k / 2k / 5k / 10k / 20k / 50k / 100k / 200k / 500k / 1M / 2M / 5M / 8M** span buttons — the FTdx101's own scope list plus 2, 5 and 8 MHz. Set VFO A to **2M** for a wide overview of the calling band and VFO B to **20k** zoomed in on the QSO you're working — both at the same time, independently. A change on one panel never touches the other.

The Settings page Sample Rate dropdown still exists but now acts as a "reset both VFOs to this default" control. Use it to set a starting point; use the per-panel buttons to diverge from there. It only acts when you change it: saving Settings with it left alone keeps each VFO's own rate.

**How the narrow spans work.** An RSP cannot be run at 1 kHz, and it should not be: the narrower the hardware rate, the slower the display. So from **100k** down the SDR stays at a fixed 125 kHz and the worker runs a 16,384-point FFT (the default) — 7.6 Hz per bin — over it, then sends the browser only the bins under the span you asked for. Stepping between 1k and 100k is therefore instant: nothing is retuned, the trace never blanks, and the frame rate stays the same at every span. Above 100k the SDR is retuned to the tightest rate that covers the span (250 kHz for 200k and 6 MHz for 5M; 500k, 1M, 2M and 10M are the stream itself) and that VFO's panel pauses for a few seconds — see below.

**The window is cut around the dial, not around the SDR's centre.** On the FTdx101 the dial sits at the IF OUT frequency plus a slide the radio applies for the current mode, IF width, IF shift and CW pitch — 1.4 kHz for CW with a 3.5 kHz filter and a 700 Hz pitch. At a 1 kHz span, ignoring that would leave the dial off the screen entirely, so the worker centres its window on the slid frequency and moves it the moment you change the filter, shift or pitch. The FTdx10 and FT-710 have no measured slide and are cut around the IF OUT itself.

**At 1k and 2k a CW station is a hump, not a needle.** A keyed carrier has keying sidebands, and at 7.6 Hz per bin they spread across tens of pixels. The radio's own scope at its 1k span shows exactly the same shape. If you want to see individual stations as clickable lines, **20k** is the span for that.

#### The 5 MHz and 8 MHz spans

**5M** and **8M** show a much wider stretch than the other spans. The SDRplay API has no low-IF setting this wide, so they always run in **zero-IF**: the tuner's own DC offset sits at the centre of the span. At 8M the edges of the span are the edges of the SDR's 8 MHz analogue filter, so levels there read low.

| Span | ADC rate | ADC resolution (RSP1A/1B) | IF | Analogue filter | IQ rate to the FFT |
|---|---|---|---|---|---|
| 1k - 100k | 2 MS/s | 14 bit | 450 kHz | 200 kHz | 125 kS/s |
| 200k | 2 MS/s | 14 bit | 450 kHz | 300 kHz | 250 kS/s |
| 500k | 2 MS/s | 14 bit | 450 kHz | 600 kHz | 500 kS/s |
| 1M | 8 MS/s | 12 bit | 2.048 MHz | 5 MHz | 1 MS/s |
| 2M | 8 MS/s | 12 bit | 2.048 MHz | 5 MHz | 2 MS/s |
| 5M | 6 MS/s | 14 bit | zero | 5 MHz | 6 MS/s |
| 8M | 8 MS/s | 12 bit | zero | 8 MHz | 8 MS/s |

The span is what is shown; the filter sets how much of it is received at full level.

#### Receiver settings — the RX button

Each spectrum drawn from an SDR has an **RX** button, in every view. It opens a small panel for that SDR. An ACC scope or FT-710 scope panel has no RX button. **Gain**, **Correction** and **Device** appear for SDRplay receivers only; the **FFT** settings work with any SDR. The IF mode is chosen from the span (table above).

- **Gain** — **Mode**: **Guard** (the default) holds the gain and reduces it while the SDR reports an overload, then brings it back; **Fixed** never moves it; **AGC** hands the IF gain to the SDRplay API. **GR dB** is the IF gain reduction, 20 to 59 (default 40); in AGC it is where the AGC starts. **LNA state** is the front-end step, a number and not decibels (default 0); the highest state depends on the receiver and the frequency, and the slider stops there.
- **Correction (API)** — the SDRplay API's own **DC offset** and **IQ imbalance** correction, both on by default.
- **FFT (both SDRs)** — **Window** (Hann, the default; Hamming; Blackman-Harris, which keeps a strong carrier from lifting the floor around it) and **Average ms** (0 to 5000, default 100) apply at once. **Length >100k** is the same setting as **FFT Size** in Settings, and **Length ≤100k** is the FFT of the zoomed spans (default 16384, 7.6 Hz per bin; 65536 gives 1.9 Hz). Changing either length restarts the SDRs.
- **Device** — **Accepted** lines are settings the SDRplay API took without an error; **Reported** is what the API itself reports (gain reductions, overload); **Measured** is counted by YWC (the sample rate arriving and the blocks dropped).

A setting the SDRplay API refuses is not saved: the panel shows the error and goes back to the value in use.

#### Spur suppression

Receivers and radios put a few lines of their own into the spectrum. **Settings → Spur suppression profiles (display only)** removes known ones. Each VFO has a list of **SDR** profiles and a list of **Radio** profiles; tick the ones that match your equipment. None is ticked by default. Only the picture changes: the raw samples are untouched.

Two profiles come with YWC:

- **RSP1B (`sdrplay-rsp1b`)** — the RSP1B's 72 MHz clock harmonic and its image at the 1M, 2M, 6M, 8M and 10M spans. Three tuning-dependent lines (`4fc - 208 MHz` in low-IF at the 1M and 2M spans, `3fc - 138 MHz` in low-IF at the 2M span, and `4fc - 208.2 MHz` in low-IF at the 500k span only) are offered when the SDR is tuned between 69.35 and 69.55 MHz, and one in zero-IF (`8fc - 464 MHz`, 2 MHz ADC) at the 1M and 2M spans between 66.24 and 66.36 MHz. Measured on an RSP1B; leave it off for other receivers.
- **FT-991A (`yaesu-ft991a`)** — for an FT-991A with the SDR on its 69.450 MHz IF: the FM second local oscillator (69.000 MHz, present in every mode), and the first local oscillator, which moves with the VFO and is on screen only when the VFO is below about half the span. The second of these is removed in USB, LSB, DATA-U, CW, AM, FM and C4FM. Its position follows the radio's mode, IF SHIFT and menu 064; the **IF OUT offsets** in Settings correct the display and do not move it.

**Your own profiles.** A profile is a small JSON file that lists lines: a fixed RF or baseband frequency, a mixing product `a × tuned frequency + b`, an I/Q image, or a radio's local oscillator, each with the span, IF, tuned range or mode it applies to. **Export** a built-in profile to get a template, edit it, and use **Import profile JSON**. YWC keeps them in `%APPDATA%\MM5AGM\Yaesu Web Control\spur-profiles` (one file per profile, at most 64 profiles of 64 KB). A file with an error is skipped and the reason is listed under the profiles, an unknown field counts as an error so that a misspelt name is reported instead of ignored, and a change takes effect at once, without a restart.

A line is removed only while it is there: where nothing stands out from the noise at the line, the picture is left alone, and on the longest FFTs, which search more bins, a line has to stand out further before it is taken out. A real signal exactly on one of these lines is removed with it. A strong line may be reduced rather than gone: on an FT-991A with an RSP1B, in DATA-U and LSB, the first-oscillator line fell by 35 to 41 dB and could still be seen. After you retune or change mode a line can show again for a moment while it is found.

#### Free the SDR when the last browser closes

YWC normally keeps the SDR open for as long as YWC itself is running, whether or not a browser is showing the spectrum. That suits most stations, but it means no other SDR program can open the device while YWC is up. Tick **Free the SDR when the last browser closes** (Settings, SDR section; off by default) and YWC lets go of the SDR 3 seconds after the last browser tab or pop-out closes, then opens it again as soon as a browser comes back. The 3 seconds is there so that moving between YWC's own pages doesn't restart the SDR. The panel takes a few seconds to come back when you reopen the browser, just as it does at startup.

This is separate from **Automatically exit when no browser is connected**, which stops YWC altogether 30 seconds after the last browser closes.

#### SDR frequency trim

At the wide spans an SDR whose crystal is a few ppm out draws every signal a pixel or so from where it belongs and you will never notice. At **1k** the same error is a fifth of the screen. My original RSP1 (VFO B) is 5 ppm out — a steady carrier sat 44 Hz above the dial line while the same carrier on the RSP1B (VFO A, which has a TCXO) sat on it.

To check yours: tune to a steady carrier — a broadcast station or a beacon — so it is on the dial and you hear it zero-beat, select **1k**, and see whether the peak sits under the amber line. If it does not, go to **Settings → SDR frequency trim (Hz)** and enter a value for that SDR: **a peak above the dial needs a negative trim, a peak below it a positive one**, roughly as many hertz as the peak is from the line. Save, let the SDR restart, and look again. Mine is −44 for VFO B and 0 for VFO A. The trim moves only where the SDR is tuned; nothing else in the display changes, so a trim that is wrong just moves the peak the other way and you correct it. Leave it at 0 unless you see the offset.

#### Two SDRs at 1 MHz and above: use separate USB ports

At 1M and 2M the RSP1 runs its converter at 8 MHz and moves about 24 MB/s over USB; at 500k and below it is about 6 MB/s. Two RSPs at 1 MHz or above, plus the radio's own USB (CAT and the USB AUDIO CODEC that Remote Audio and the CW Reader listen to), all on **one** USB hub is more than a USB 2.0 link carries, and the first thing to suffer is the audio — it stutters. I measured this on 2026-09-12: two RSPs at 1M on a shared hub stuttered the radio's audio at 8–12 % CPU; the same two at 1M on separate ports on the PC were clean. The 5M and 8M spans run the converter at 6 and 8 MHz and send every sample over USB; two SDRs at those spans have not been tried. If the audio breaks up when you pick a wide span, that is the cause. Put each SDR on its own PC port, or at least keep the radio's USB cable off the hub the SDRs share.

#### Why two SDRs — and why two RSP1Bs rather than one RSPduo

YWC's dual-SDR support is designed for two completely separate receivers — typically two SDRplay RSPs. If you have an FTdx101MP or FTdx101D, both the **MAIN** and **SUB** receivers have their own rear-panel IF OUT sockets — connect one SDR to each and YWC can show both VFOs at once.

You might assume an SDRplay **RSPduo** (two tuners in one box) would be the natural pick. In practice I run two separate **RSP1Bs**, and recommend that for new YWC dual-SDR setups, for three reasons:

1. **Bandwidth.** The RSPduo in dual-tuner mode is limited to roughly **2 MHz total** shared between its two tuners. Two separate RSP1Bs each give you the full chip bandwidth, up to the 10M span.
2. **Cost.** Two RSP1Bs at typical retail prices are only marginally more expensive than one RSPduo.
3. **Independence.** If one RSP misbehaves, YWC's worker for that side restarts independently. With an RSPduo a glitch can take both tuners out at once.

If you already own an RSPduo, you can still use it. It appears twice in the SDR device list — **Tuner 1** and **Tuner 2** — and you pick the entry matching the socket the IF cable is plugged into (Tuner 1 is the 50 Ω SMA socket; Tuner 2 is the other SMA socket, not the Hi-Z port). Set that entry as the VFO A SDR and leave the VFO B slot empty; the other tuner remains available for other software. The dual-tuner mode that lets one RSPduo serve both VFOs is not yet implemented.

#### Why an SDRplay RSP, not a cheap RTL-SDR dongle?

RTL-SDR dongles are supported via the SoapySDR driver path and will function — but for a serious HF-watching setup an RSPplay RSP is a significant step up:

- **Bit depth.** RTL-SDR is 8-bit. The original SDRplay RSP1 is 12-bit, about 24 dB more dynamic range; the RSP1A, RSP1B and later are 14-bit, about 36 dB more. Either way, weak signals next to a strong neighbour are far easier to see.
- **HF coverage.** Most RTL-SDR dongles need a separate upconverter to receive HF. RSPs cover 1 kHz to 2 GHz natively.
- **Front-end filtering.** RSPs have selectable bandpass filters; dongles have essentially none. With a kilowatt-class transmitter on the next band, a dongle overloads long before an RSP does.
- **Clock stability.** The RSP1A, RSP1B and later use a TCXO; cheap dongles drift visibly during warm-up — the spectrum centred on a 9 MHz IF will appear to slide sideways for the first ten minutes after power-on. (The original RSP1 has a plain crystal — mine is 5 ppm out, which the *SDR frequency trim* setting above corrects.)

My full bench testing has been against the SDRplay path. RTL-SDR users are welcome to experiment and report back.

#### Why is there a brief pause when I change the span?

Only spans of **200k and above** change the SDR's sample rate; from 100k down the SDR keeps running and the change is instant. When a span change does cross a rate (e.g. 100k → 200k, or 500k → 2M) that panel visibly freezes for about **three seconds** before resuming at the new bandwidth. The header badge says "Connecting…" during that window.

The delay is **hardware**, not software. Changing the sample rate means YWC asks the SDR worker process to close the device, reopen it at the new rate, and restart streaming. The SDRplay API takes roughly a second to release a device cleanly and another second or so to reinitialise it. Only the SDR whose span you changed restarts; the other panel carries on.

YWC keeps the previous spectrum frame visible during the pause rather than blanking out the canvas — the brief frozen image is intentional, not a glitch. It returns to live data as soon as the new sample rate is running.

#### FT-710: the radio's own scope, no SDR needed *(experimental)*

The FT-710 has no IF output, but it can send its own spectrum scope to the computer over the same USB lead as CAT. YWC can show that scope in the spectrum panel, so you need no SDR, no splitter and no T/R switch, and nothing is at risk when you transmit.

> I don't own an FT-710. One owner has checked it on his radio on receive: signals land at their true frequency at every span, and the panel follows the span set on the radio. It has **not yet been checked while transmitting**. If you try it, please tell me in [Discussion #187](https://github.com/mm5agm/Yaesu_Web_Control/discussions/187).

**Setting it up (Windows only):**

1. On the radio, set menu item **SCU-LAN10** (EX 03-01-26) to **ON**. You don't need an SCU-LAN10 unit; this switch makes the radio's scope data appear on USB.
2. Install FTDI's **D2XX driver** from [ftdichip.com](https://ftdichip.com/drivers/d2xx-drivers/).
3. Download **LibFT4222** for Windows from [ftdichip.com](https://ftdichip.com/software-examples/ft4222h-software-examples/) and copy **LibFT4222-64.dll** into the Yaesu Web Control program folder. YWC can't include these two FTDI files because they are closed source. If either is missing, the spectrum panel tells you so.
4. In **Settings → SDR Spectrum Display**, with the radio model set to FT-710 and saved, press **Scan** under **SDR Devices** and choose **FT-710 internal scope** as the SDR for VFO A. Save.
5. On the radio, put the scope in a **CENTER** mode (3DSS CENTER, or waterfall CENTER). In CURSOR or FIX mode the panel shows a message instead of a waterfall, because YWC can't tell where those modes put the picture. YWC never changes the radio's scope mode itself.
6. On the radio, set **SCOPE CTR** to **CARRIER POINT** for now. On **FILTER**, RTTY, PSK and FM stay centred on the dial, but USB and LSB have not been confirmed on a radio yet.

**What's different from an SDR:**

- **The span is the radio's.** Change it on the radio. The span buttons are hidden for this panel, and the width follows the radio within about a second.
- **The panel follows VFO A.**
- **The first connection can be slow.** Opening the radio's USB scope for the first time after power-on can take a while. If it hasn't opened after 20 seconds, YWC tries again.

#### FTdx101: the radio's own scope from its ACC socket *(experimental)*

The FTdx101MP and FTdx101D send their own Main and Sub scope out of the rear **ACC** socket, and the FTdx10 sends its Main scope the same way *(the FTdx10 is new in v2.5.6-pre16, thanks to [Eugene YO9VA](https://github.com/Eugen68), who worked out its frames on his own radio)*. A small board I built, the **ACC board** (an ESP32-S3), passes that to the computer over USB. YWC can show it in the spectrum panels, so you don't need an SDR, a splitter or a T/R switch, and nothing is at risk when you transmit. The board, its wiring and its firmware are in [Yaesu_ACC_Spectrum](https://github.com/mm5agm/Yaesu_ACC_Spectrum).

> I've checked this on my FTdx101MP on receive: Main's signals land at their true frequency, and the span buttons change the radio's scope span. I haven't checked it while transmitting yet. I don't have an FTdx10: its frames are decoded from Eugene's captures, and YWC on an FTdx10 is waiting for someone to try it. Please say how it goes.

**Setting it up:**

1. Build and wire the ACC board as described in [Yaesu_ACC_Spectrum](https://github.com/mm5agm/Yaesu_ACC_Spectrum), and plug its socket marked **USB** into the PC that runs YWC. **ACC Spectrum Viewer**, from the same place, checks the wiring.
2. Close ACC Spectrum Viewer and ACC Firmware Flasher. Only one program can have the board at a time.
3. In **Settings → SDR Spectrum Display**, with the radio model set to FTdx101MP, FTdx101D or FTdx10 and saved, press **Scan** under **SDR Devices**. Then open the **VFO A SDR** list and choose **ACC scope, Main**, and on an FTdx101, in the **VFO B SDR** list choose **ACC scope, Sub**. The FTdx10 has one receiver, so it has no ACC scope, Sub: leave VFO B at (none) or give it an SDR. Save. Each spectrum then says where it comes from: **Spectrum — VFO A · ACC scope** on Classic and Experimental, **MAIN · ACC SCOPE** on the Radio panel, its pop-out spectrum and RTTY Contest.

YWC finds the board by itself. It only looks at the board's own kind of USB port (Espressif, USB ID 303A), so it never opens the radio's CAT ports.

**What's different from an SDR:**

- **The span is the radio's.** The span buttons set the radio's scope span over CAT, for that panel's receiver, as the Scope window does. If you change it on the radio, the panel follows at once. The radio has no 15 kHz, 30 kHz, 40 kHz or 2 MHz span, so the SPAN list on the Radio panel, its pop-out spectrum and RTTY Contest leaves them out, and any such button does nothing on this panel.
- **CENTER, CURSOR and FIX all work.** Each frame from the radio says where its picture sits.
- **One board feeds both panels.** YWC lets go of the board when no panel is using it.
- **The audio scope comes too.** The radio's AF-FFT for Main and Sub, with an audio waterfall or the oscilloscope under it, is in the **MULTI** group of the Radio Scope controls, while the ACC scope is the source for a spectrum and the board is sending. See [§5.20](#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10).
- **Refine.** Each frame from the radio is a separate snapshot, 25 a second, and its noise floor is rough. YWC draws a refined trace: each point averaged over the last few frames, so the floor settles into a thin line and weak signals stand up out of it. The **Refine** slider, beside Bright on a panel showing the ACC scope, sets how much, from **Raw** (the frames exactly as the radio sends them) to **5**. Higher is calmer but slower to follow a signal that comes and goes; the default, **3**, adds about a quarter of a second before a new signal reaches full height, and **5** about half a second. Tuning doesn't smear the trace, because the average moves with the dial; a new span or a big jump starts it again. Each panel has its own setting, and it is kept in YWC, so every view and browser sees the same trace. On the Radio panel, its pop-out spectrum and RTTY Contest the same setting is a **REFINE** list beside **SPAN**. An SDR's spectrum is averaged already, so Refine only appears on a panel showing the ACC scope.
  On 20 m FT8 I measured how far signals stand out of the floor's roughness: about 2½ times as far with Refine at 3 as raw.
- **Set the radio's scope Level.** The ACC scope sends the radio's own display, after its scope **Level**, so too low a Level sits the noise floor on the bottom of the radio's scale and weak signals there are lost. It looks just like a quiet band. When that happens the panel's label says **LEVEL too low**; raise Level on the radio, or in the Radio Scope panel (§5.20), until it goes. On an FTdx101MP, +23.5 kept the floor clear on every band from 160 m to 10 m, and +05 didn't on 160 m or 10 m. The radio keeps Level **for each band**, so set it on every band you use. If strong signals reach the top of the scale the label says **LEVEL too high**. The radio's PEAK and SPEED settings make no difference to the ACC scope.
- **If the panel says nothing is coming from the radio,** the board is connected but the radio isn't sending. Check that the radio is switched on, that ACC pins 11 and 12 are linked so it streams, and that ground (ACC pin 2) is connected. ACC Spectrum Viewer's wiring check shows which wire is missing.

---

### 6.4 Roofing Filters

Select which optional roofing filters are fitted to your radio. The app uses this list to show only the installed filters in the Roofing Filter dropdown on the main page. FTdx101MP comes fully loaded; FTdx101D, FTdx10, and FTDX3000 allow optional filter selection.

Only the boxes for the radio model chosen above are live — the other models' boxes are greyed out and ignored when you save. Before v2.5.2-pre4 a box belonging to a hidden model could still be submitted, which is why unticking 300 Hz on an FTdx101D did not stick ([#156](https://github.com/mm5agm/Yaesu_Web_Control/issues/156)), and an FTdx10's 300 Hz tick was never saved at all.

---

### 6.5 CW Memory Messages (M1–M5)

Enter up to five CW message memories. These are available from the CW Keyer panel (see Section 5.12) via the M1–M5 buttons.

- Maximum 50 characters per message (the radio’s keyer-memory limit)
- Messages are saved in application settings and persist between sessions
- Use the M1–M5 buttons in the CW panel to send a message
- `{CALL}` is replaced with your callsign — the same one the DX cluster login uses
- Sending a message **overwrites the matching keyer memory in the radio**, so the radio’s own M1–M5 end up holding whatever you type here (see Section 5.12)
- Keep them short. A message cannot be stopped once it is sending — the radio has no command for it
- **CW Send** ([§21](#21-cw-send)) uses slot 5 as its scratch memory: while a typed line is going out the radio’s M5 holds a piece of that line, and your M5 text is written back when it finishes

**Example messages:**

| Slot | Default message |
|------|----------------|
| M1 | CQ CQ DE {CALL} |
| M2 | TU 73 |
| M3 | QRZ? |
| M4 | UR 5NN |
| M5 | DE {CALL} |

Note: `{CALL}` is a reminder placeholder — the radio's KY command does not perform variable substitution. Replace `{CALL}` with your actual callsign.

Those five defaults are close to a complete CW contact between them: M1 calls, M3 asks who is calling, M4 gives the report, M2 closes. Fill in your own callsign and you can work someone with four buttons and one typed line — see [§21.3](#213-what-to-actually-send) for how a QSO fits together.

---

### 6.6 DX Cluster

Connect to a DX cluster server to overlay live DX spots on the SDR spectrum display. Spots appear as small yellow callsign labels at each spot's frequency on the spectrum panel; clicking a spot tunes VFO A exactly to that frequency. See Section 5.4 for how the overlay behaves on crowded bands.

There is **no default cluster server** — pick one you have access to. The connection is only made when you tick the **Enable** switch below.

This is one of only two parts of YWC that need an **internet connection** (the other is the update check). On a shack PC with no internet, leave the **Enable** switch off — if you switch it on anyway, nothing breaks: the status badge sits at *Disconnected* and YWC keeps retrying quietly in the background. Nothing else in the app is affected.

| Setting | Description |
|---------|-------------|
| Enable DX cluster connection | Master on/off. When off, no connection is made and no spots are received |
| Cluster host | Hostname or IP of the DX cluster, e.g. `dxspider.co.uk` |
| Port | TCP port. Most clusters use 7300, 23, or 8000 |
| Login callsign | Your amateur callsign — sent to the cluster when it prompts for login. Most clusters require a valid licensed call |
| Password | Only for clusters that ask for one after the callsign. Leave blank otherwise. It is sent in plain text, like every telnet cluster login, so don't reuse a password from anywhere else. **Test cluster connection** sends it too. Once saved, the box stays empty and shows **Saved**: leave it blank to keep the password, type a new one to replace it, or tick **Clear saved password**. It is kept in its own file, never in settings exports, backups or logs. |
| Spot age-off (minutes) | Spots older than this are removed automatically. Typical 15–30 minutes |
| Post-login commands | DXSpider commands to send after the callsign is accepted (one per line). See subsection below. |

**Common cluster servers** (the app does not endorse any particular one — these are starting points; cluster servers come and go, so if one stops responding try another):

- `dxspider.co.uk` port 7300 (DXSpider, UK — G6NHU-2 in Essex, RBN-fed, low latency from the UK)
- `ei7mre.ath.cx` port 7300 (DXSpider, Ireland)
- `cluster.f1led.fr` port 7300 (DXSpider, France)
- `dxfun.com` port 8000 (DXSpider, Spain)
- `ve7cc.net` port 23 (AR-Cluster, Canada — globally connected, higher latency but very stable)

**Post-login commands** — many DXSpider clusters ask you to set your location and other details once you've logged in. Rather than typing those commands into the cluster on every connect, list them in this textarea (one per line) and the app sends them automatically each time. Lines beginning with `#` are ignored, and a leading `/` is stripped (so you can paste DXSpider help syntax verbatim).

Common things to put in this textarea:

```
set/qra YOUR-GRID         # your Maidenhead grid square, e.g. AB12CD — improves your spot list
set/name YOUR-NAME        # your name as it appears to other users
set/skimmer               # enable RBN/Skimmer spots on clusters that have an RBN feed (e.g. G6NHU-2)
set/filter ...            # whatever spot filters you prefer
```

Use your own callsign, grid square and name. The cluster uses these details to identify you.

The app uses a generous parser that accepts spot lines from AR-Cluster, CC-Cluster, and DXSpider format servers. The cluster connection sends the configured callsign 1.5 seconds after the TCP socket opens — this handles servers whose login prompt has no newline (which would otherwise cause our reader to hang silently).

**Test cluster connection** *(v2.2.2 and later)* — a yellow **Test cluster connection** button appears below the Post-login commands textarea. Click it and the app opens a TCP connection to the host/port/callsign you've typed into the form (**without** saving them first), sends your callsign, reads about ten seconds of output, then shows the full transcript in a popup so you can see exactly what the cluster said back. Use it to verify a new cluster before committing to it, to confirm a working cluster is still up after a network change, or to diagnose a connection problem.

![Successful Test cluster connection against dxspider.co.uk:7300 — the modal shows the full login transcript including the cluster's welcome banner, and the button below has turned solid green with the "Cluster connection successful" label](pictures/Settings_Test_Cluster.png)

Outcomes:

- 🟢 **Green button + "Cluster connection successful"** — the cluster accepted the connection and sent data. Safe to Save Settings.
- 🟡 **Yellow button stays, red error in the popup** — connection failed. The popup's status line explains why: *host unreachable* (DNS or firewall), *connection refused* (host alive but nothing on that port), or *connected but no data within 10 seconds* (port answered but isn't speaking the cluster protocol — probably wrong port).

The button resets to yellow on every click, so retesting after editing the host gives a fresh visual cue rather than carrying over a stale result.

**Status badge on the spectrum panel** — top-right corner of the spectrum canvas shows the live cluster connection state:

- 🟢 green **DX: connected** — connected and receiving
- 🟡 amber **DX: connecting** — opening the TCP socket
- 🔴 red **DX: disconnected** — connection dropped or initial connect failed
- ⚫ grey **DX: off** — feature disabled or settings incomplete

If the badge stays red, hit `http://localhost:8080/api/dxcluster/status` in a browser — the `detail` field shows the underlying error message (e.g. "No such host is known").

**Diagnostic log** — every line received from the cluster is written to:

```
%APPDATA%\MM5AGM\Yaesu Web Control\dx-cluster.log
```

The file is rewritten on each new connection so it never grows large. Open it in any text editor to see the raw protocol exchange — useful for troubleshooting or just to watch what the cluster is sending. There is also an HTTP endpoint `http://localhost:8080/api/dxcluster/recent` that returns the last 100 lines as plain text in a browser.

If the connection drops, the app reconnects automatically after 15 seconds. Disabling the toggle in Settings stops reconnection attempts.

> **Note on registering to send spots:** Most clusters accept connections from any callsign for *receiving* spots, but require a one-off email registration before they accept spots you upload (the cluster will tell you the address). YWC only receives spots — it does not send any — so you can ignore that prompt.

---

### 6.7 Backup & Restore

**Two different saves.** The Settings page has two ways to save, and they save different things:

| | Backup & Restore | Radio Menu |
|---|---|---|
| **What it saves** | YWC's own settings: COM port, band plan, memories, DX cluster, per-band memory and the rest | The radio's own menu settings: what you see when you press **FUNC** and touch **MENU** on the radio. Also the front panel settings (RF GAIN, AGC, IPO, NB, MIC GAIN, PROC, RF POWER and the rest) |
| **Where those settings live** | On this PC, in `%APPDATA%\MM5AGM\Yaesu Web Control` | Inside the radio |
| **Button** | **Export full backup** | **Save radio menu to file** |
| **File** | `ywc-backup-YYYYMMDD-HHMMSS.zip`, in `%APPDATA%\MM5AGM\Yaesu Web Control\Backups` | `YWC radio menu <model> <date> <time>.ini`, in `%APPDATA%\MM5AGM\Yaesu Web Control\Radio menus` |
| **Open it with** | Unzip it; the files inside are JSON | Notepad, or any text editor |
| **Putting it back** | **Import this one** or **Import from another file…**, then restart YWC | **Load this one** or **Load from another file…**, then tick what to send |
| **Changing one setting** | Change it on the Settings page | **Change radio settings…**, pick the new value, then send |
| **Does it change the radio?** | No | Saving reads the radio, and switches the mode to read the front panel settings, then puts it back. Loading changes only the items you tick |

Use **Backup & Restore** to move YWC to a new PC or undo a change to YWC's settings. Use **Radio Menu** to keep a record of how the radio itself is set up, for example before a factory reset or a firmware update, or to keep one file for contesting and another for everyday use. Neither save includes the other: the backup zip has no radio menu settings in it, and the radio menu file has none of YWC's settings.

#### Backup & Restore

At the bottom of the Settings page (below the Save Settings button) are two buttons for exporting and importing your complete YWC user data as a **single zip file**. This rolls up everything you've customised across the app into one file:

| File in the zip | What it contains |
|---|---|
| `appsettings.user.json` | Radio model, COM port, baud rate, band plan, SDR settings, DX cluster login and watch list, CW memory messages, external app paths, per-band Width/Shift/Mode/Antenna memory, RF Gain, Squelch, antenna selections |
| `memories.json` | Your radio memory channels (with all advanced fields) |
| `memory-banks.json` | Saved memory banks (named sets) |
| `calibration.user.json` | Meter calibration overrides (if you've adjusted any meter scales) |
| `labels.user.json` | Accessible-label customisations (if you've translated or renamed any controls) |

Plus a small `README.txt` recording when the backup was taken and which YWC version produced it.

**Live radio state** (current frequency, mode, etc.) is deliberately **not** backed up — that's transient state that resets to whatever the radio reports the next time you connect.

**Export full backup**

Click **Export full backup** to save a single file named `ywc-backup-YYYYMMDD-HHMMSS.zip` in `%APPDATA%\MM5AGM\Yaesu Web Control\Backups`. The page shows where it went. **Open that folder** opens it in Explorer on the PC that runs YWC, and **Download a copy** fetches the zip to the browser you are using, which helps when that is another PC. Copy it somewhere safe as well — OneDrive, a USB stick, or your shack laptop — because a backup on the same PC is lost with that PC. Re-export occasionally as your setup evolves.

**Saved backups and Import this one**

Under the buttons, **Saved backups** lists every zip in the `Backups` folder, newest first, with the date it was saved and its size. Press **Import this one** beside the one you want and confirm the replacement. YWC reads it straight from the folder, so you don't have to find the folder in a file picker.

**Import from another file…** is for a zip kept somewhere else, such as a USB stick or one copied from another PC. Pick the zip and confirm the replacement.

Either way, each replaced file is preserved as a `.bak` in `%APPDATA%\MM5AGM\Yaesu Web Control\` so you can recover if the import causes problems. If anything goes wrong mid-import, every file written so far is rolled back automatically.

**You must restart YWC after importing.** Most services (radio connection, DX cluster, SDR streaming, rigctld server) only read their files at startup, so changes only take full effect after a restart. The app displays a reminder when the import completes.

**Typical use cases:**

- **New PC** — install YWC, copy your exported zip across, import. You're up and running in under a minute with all bands, memories and DX watch list intact.
- **Before a Windows rebuild or major update** — export, then re-import after the rebuild.
- **Sharing setup with a friend** — export and email them the file. They get a working starting point (though they'll want to change the callsign and possibly the COM port).
- **Experimenting safely** — export before trying something risky; import the file to revert if it goes wrong.

The files inside the zip are plain JSON; you can extract and inspect or hand-edit them if needed. They live at `%APPDATA%\MM5AGM\Yaesu Web Control\` and are also accessible directly without going through the export.

#### Radio Menu

**Change radio settings…**

The quickest way to change one of the radio's menu items is **Change radio settings…** in the **Radio Menu** section. YWC reads every item from the radio, a few seconds, and lists them, grouped as the radio's menu is, each with its value now:

- Pick a new value from the item's list. Every list holds only the settings the radio offers. **CONTEST NUMBER** has too many settings for a list, so type the number instead; if it is not one the radio takes, the Note column says so and nothing can be sent.
- **MY CALL** is a box to type in: up to 12 letters, numbers and symbols, except `;`.
- Type in **Find an item** to show only matching items, for example `MIC` or `AGC`. Tick **Show only what I have changed** to check your changes before sending.
- Each changed item is highlighted and its Note says what it was. **Undo my changes** puts them all back. Items marked **TX** change how or when the radio transmits.
- The CAT rate, time-out and RTS items are shown but cannot be changed here, because a wrong one would cut YWC off from the radio.

**Nothing is sent until you press Send my changes to the radio** and confirm the list. YWC sends each change, reads it back, and shows **Sent and read back** or what went wrong. Then it saves a new radio menu file (below), so you have a record of the radio after the change. **Read the radio again** refreshes the list, for example after changing something on the radio itself.

**Save radio menu to file**

Click **Save radio menu to file** in the **Radio Menu** section of the Settings page. YWC reads every item of the radio's menu, 150 to 300 items depending on the model, then the front panel settings (below), and writes the file. It takes about 15 seconds. Available for the FTdx101MP, FTdx101D, FTDX10, FT-710 and FT-991A. The FTDX10, FT-710 and FT-991A are new and need testers: if you have one, please try it and tell us on GitHub how it went. The FT-991A menu is numbered 001 to 153, so its file shows three-digit menu numbers.

The file goes in `%APPDATA%\MM5AGM\Yaesu Web Control\Radio menus`, with YWC's other files, on the PC that runs YWC. The page shows the full path after each save, and **Open that folder** opens it in Explorer. If you use YWC from a browser on another PC, pick the file under **Saved files** and click **Download a copy** to get it on that PC.

The file is grouped the way the radio's menu is. Each line shows the item and its value as the radio's screen shows it. After the `;` come the EX menu number and what the radio answered:

```ini
[CW SETTING > MODE CW]
CW WAVE SHAPE = 6 ms                     ; 020113 = 1  [TX]

[DISPLAY SETTING > DISPLAY]
MY CALL = MM5AGM                         ; 040101 = MM5AGM
MY CALL TIME = 1 s                       ; 040102 = 01
```

- **`[TX]`** marks items that change how or when the radio transmits. Load leaves these unticked.
- **`(no answer)`** means the radio did not reply for that item, usually because it does not apply to the radio's current setup.
- Save as many files as you like and rename them for how you use the radio, for example `YWC radio menu contest.ini`.

**Front panel settings.** Many settings are not in the radio's menu but on its knobs and buttons. YWC saves all of them except the volume (AF GAIN) and the frequency, for the main band. The radio keeps them in four ways, and YWC saves each the way the radio keeps it:

| Kept | Settings | Saved |
|---|---|---|
| Once for the radio | RF GAIN, SQUELCH, NB LEVEL, APF FREQ, KEY SPEED, KEY PITCH, BREAK-IN DELAY, VOX DELAY, ANTI VOX | once |
| Per band | IPO, ATT, NB, NR, NR LEVEL | for the band you are on |
| Per band and mode | AGC, NAR, WIDTH, DNF (not FM), NOTCH, NOTCH FREQ, CONTOUR, CONTOUR FREQ, APF (CW only) | for the band you are on, in each mode |
| Per mode | MIC GAIN (not CW or RTTY, which have no mic), AMC LEVEL, PROC, PROC LEVEL, MIC EQ, RF POWER, MONITOR, MONITOR LEVEL, VOX GAIN, BREAK-IN and KEYER (CW only) | in each mode |

WIDTH is saved as the radio's step number (0 to 23; 0 to 21 on the FT-991A, where 0 is the mode's default width), because what each step means depends on the mode. The modes are LSB, USB, CW-U, CW-L, AM, FM, DATA-L, DATA-U, RTTY-L, RTTY-U and PSK (no PSK on the FT-991A). The FT-710 saves the same front panel settings as the FTdx101. The FT-991A has no AMC LEVEL or ANTI VOX command, its ATT is OFF/ON, and its BREAK-IN DELAY, VOX DELAY and VOX GAIN are menu items, so they are saved with the menu instead. On the FT-991A, 2m and 70cm are bands of their own. To save the per-band settings for another band, go to that band and save again, to another file if you like. The settings go at the end of the file: those kept once or per band in `[Front panel]`, then one section per mode:

```ini
[Front panel]
RF GAIN = 255                            ; RG0 = 255
IPO (20m) = AMP 1                        ; PA0 = 1 @ 20m

[Front panel > USB]
AGC (20m) = SLOW                         ; GT0 = 3 @ 20m
MIC GAIN = 50                            ; MG = 050  [TX]
PROC = OFF                               ; PR0 = 0  [TX]
RF POWER = 100 W                         ; PC = 100  [TX]
```

To read them, YWC switches the main band through those modes, a few seconds, and then puts it back in the mode it was in. Nothing else changes. YWC never changes mode while the radio transmits: if you are transmitting, it does not start, and if transmit starts part way through, it stops and puts the mode back when the radio returns to receive. Don't transmit from WSJT-X or another program while it saves. Saving otherwise only reads the radio.

**Reminder to save.** When YWC starts and the radio is connected, a banner at the top of the page asks you to save if:

- there is no saved file for this radio yet;
- your newest file is 30 days old or more;
- a front panel setting is not what your newest file holds, in the mode and on the band you are on now, for example *Mic gain changed from 50 to 0 in USB* or *Preamp changed from AMP 1 to IPO on 20m* (the message spells each setting out in words, such as *Squelch* and *Automatic gain control*; the file keeps the radio's own names);
- your newest file was saved by an older YWC and has no front panel settings.

**Save now** saves straight away, exactly like the button above. **Not now** hides the banner until YWC starts again. For the 30-day and changed reminders it also waits a week; if there is no save at all, YWC asks again at the next start. The same line shows under **Save radio menu to file** whenever it applies. To check, YWC reads only the mode, the band and the settings there: it never changes mode or sets anything. Changes made in the radio's own menu are not checked, which is why the 30-day reminder is there.

**Asking when you close YWC.** If a front panel setting is not what your newest file holds, in the mode you are in or in any mode where you changed a setting while YWC was running, closing YWC asks first. The **Close YWC** page shows what changed and adds a green **Save and close** button: it saves, then closes. **Close YWC** closes without saving and **Cancel** keeps YWC running. The tray's **Exit Yaesu Web Control** asks the same: **Yes** saves then stops, **No** stops without saving, **Cancel** keeps YWC running. A setting you change and then change back is not a change. YWC can't ask when Windows shuts down, or when you close the console window or the browser tab, so close YWC from the tray or the Close YWC page if you want to be asked.

**Loading a file**

Pick a file from **Saved files** and click **Load this one**, or click **Load from another file…** to pick a file from anywhere else, such as one a friend emailed you. YWC reads the radio again and shows a table of what would change: the item, its value on the radio now, and its value in the file. **Nothing is sent at this point.**

- Items that would change have a tick box. Items marked **TX** start unticked; tick them only if you want them.
- Items already the same are hidden. Tick **Show items that are already the same** to see them.
- Items that cannot be loaded say why in the Note column, for example a value the radio does not offer.
- **232C RATE, 232C TIME OUT TIMER, CAT RATE, CAT TIME OUT TIMER and CAT RTS are never loaded.** A wrong one would cut YWC off from the radio. Change them on the radio if you need to.
- Front panel settings show with their mode and band, for example **MIC GAIN (USB)** or **AGC (USB, 20m)**. Those that change how the radio transmits are marked **TX** and start unticked; receive settings such as AGC and NB start ticked. A setting saved for another band is skipped, with a note. To compare them, YWC switches modes the same way as when saving and puts your mode back; it sets nothing until you send.
- A file saved by an older YWC has no front panel settings. It still loads the menu as before, and a note says to save a new file to include them.

Press **Send ticked items to the radio** and confirm. YWC sends each ticked item, reads it back, and shows **Sent and read back** or what went wrong. Ticked front panel settings are set one mode at a time, and then the radio goes back to the mode it was in.

**Editing the file.** You can change a value in Notepad before loading it. Change the text after `=`, as the radio's screen would show it, and leave the part after `;` alone. For example, to turn on the first band of the processor-on equaliser at 300 Hz:

```ini
P PRMTRC EQ1 FREQ = 300 Hz               ; 030312 = 00  [TX]
```

The value after `=` is what counts; the number after `;` is only used when you have not changed the value. Capitals, spaces and a leading `+` do not matter, and you can leave the unit off (`300` works as well as `300 Hz`). The value must be one the radio offers: `ON` is not, because this item's settings are OFF and 100 to 700 Hz. If you type something the radio does not offer, the Note column says so and lists what the item takes. MY CALL takes up to 12 letters, numbers and symbols, except `;`.

A file saved from an FTdx101MP can be loaded into an FTdx101D, and the other way round. YWC warns you, and any power setting above the D's 100 W is refused. An FTDX10 menu is different: the same menu number is a different item. So menu items in a file from an FTdx101 are never loaded into an FTDX10, or the other way round. The preview lists them as not loaded. Front panel settings that suit the radio still load, and any power above the FTDX10's 100 W is refused. The FT-710 and FT-991A menus are their own too, so menu items only load into the same model.

---

### 6.8 Remote Audio

**Settings → Remote Audio** enables in-browser send/receive audio between a remote operator and the radio’s USB sound devices on the YWC host (an alternative to Mumble/SonoBus for remote SSB over LAN or VPN).

| Setting | Description |
|---------|-------------|
| Enable remote audio | Opt-in. When off, no audio devices are opened and the Index bar is hidden. |
| Radio RX device (capture) | The sound **from** the radio: what you **hear** in the browser. The radio's USB cable carries sound as well as CAT, and Windows sees it as a sound card called **USB AUDIO CODEC**; pick its recording side, usually `Line (USB AUDIO  CODEC)` or `Microphone (USB AUDIO  CODEC)`, or a name you gave it. When YWC can see that a sound card sits inside your Yaesu (on the same USB hub as its COM ports), it marks it **★** and a green line under the box points to it; it never chooses for you *(new in v2.5.6)*. Other names that look like a USB codec, such as an Icom's or a capture box, are marked 📻. **Required** when remote audio is enabled. If you use neither Remote Audio nor the RX audio in the filter display, leave it empty. On Windows only **WASAPI** devices are listed, so the same codec is not repeated. |
| Radio TX device (playback) | The sound going **to** the radio: your browser microphone. Pick the same sound card's playback side, usually `Speakers (USB AUDIO  CODEC)`, marked **★** like the RX one. **Required** when enabled. Do **not** pick your PC speakers or headphones: that plays the browser mic into the room and never reaches the radio. |
| RX / TX gain | Software gain in the bridge (0.05–4). Adjusted live via **Mic & Gain** on the Index Remote Audio bar (or inline on the pop-out) — not on the Settings page. |
| Audio codec | Chosen on the Index **Mic & Gain** dialog or the pop-out (not a host setting). **Opus** (default) compresses speech to ~32 kb/s per direction; **PCM16** is uncompressed ~768 kb/s. See [§18.6](#186-audio-codecs-opus-vs-pcm16). |

Also configure **HTTPS** under [§6.2](#62-web-server-settings) if you will use a remote browser (not localhost). Full setup steps are in [§18 Remote Audio](#18-remote-audio).

On the Index **Remote Audio** bar, **Pop out** opens a small dedicated window that owns the audio session. Use this before opening Settings (or any other page) so RX/TX keep running — navigating away from Home otherwise closes the in-page session. While audio is in the pop-out, Home still shows status/levels/mutes, and the filter-scope FFT on Home stays live. Only one audio session is allowed at a time; handing off briefly reconnects.

---

### 6.9 Radio Display

**Settings → Radio Display** (or the **Radio Display** page of the Setup Wizard) turns the feature on, chooses your HDMI capture dongle once, and sets **Start the picture automatically**. You only have one dongle, so you no longer pick it on each page. Auto start is on by default: when a page shows the Radio Display and the dongle is plugged in, the picture starts by itself. The Radio Display is on the **Classic**, **Experimental** and **Radio** pages (not RTTY Contest), and each has a **Pop out** button that opens it in a window of its own, which you can put on another monitor. Capture size, frame rate, image quality and **Start / Stop** stay on the panel. Full setup and electrical-safety notes are in [§19 Radio Display](#19-radio-display).

| Setting | Description |
|---------|-------------|
| Enable radio display | Opt-in. When off, capture stays closed and the Index panel is hidden. |
| Capture device | Your HDMI capture dongle, often called **USB Video**. Not a webcam. **Refresh** asks Windows for the list again (it declines while the picture is running). |
| Start the picture automatically | On by default. One setting for every page and browser; the **Auto** box on the panel changes the same setting. |

On the panel: set **15 / 30 / 60 fps** (rates above what the stick can do are hidden), Fit/Fill, Fullscreen, Pop out / **Reattach**, or Close. If the dongle is unplugged, the badge stays **Disconnected** until you plug it back in and click **Start** — YWC does not reopen whatever camera now sits at the old index. **Auto** and reloading the page do not bypass that halt; only **Start** or choosing a different device in Settings clears it. On Windows YWC remembers the dongle itself, not its place in the list, so two dongles of the same model (one per radio, say) each keep their own radio across a replug, as long as each goes back into the same USB socket. Moving a dongle to a different socket means choosing it again in Settings. If the chosen dongle is not plugged in when the stream starts, the badge reads **Not connected**, and the picture comes up when you plug it in.

> **Why the device list in Settings needs a Refresh at all.** Loading the page lists the names of your capture devices and nothing else. Finding out which sizes and frame rates a stick actually supports means opening it, and a capture stick does not survive being opened while something already has it open — the whole application disappears, with no error and nothing in the log. So **Refresh** beside the device list in Settings is the one place YWC asks, it is yours to press, and it declines while the stream is running. Press it after plugging a stick in, or when you want the size and frame-rate lists filled in for a device you have not used yet.

On **FTdx10** and **FTdx101MP/D**, **Controls** on the video bar opens a dialog to drive the radio’s own scope (span, 3DSS, Center/Cursor/Fix, FFT speed, Level, Peak, Marker, Color, AF-FFT/OSC). HDMI capture is still one-way — clicks never reach the radio’s touchscreen. On the **FTdx101MP/D**, YWC also maps clicks on the captured MONO W/F picture itself to CAT (tune, cycle ANT/ATT/IPO/R.FIL/AGC, and the CURSOR/SPAN/3DSS/HOLD soft-buttons). The **FTdx10** overlay is the same idea: ATT/IPO/R.FIL/AGC, click-to-tune, and CURSOR/3DSS/SPAN/SPEED (no ANT — one jack; MULTI and EXPAND have no CAT command on either radio). **FT-710** has neither the overlay nor CAT scope **Controls**. See [§19.4](#194-cat-scope-controls).

---

### 6.10 CW Reader Mode

These two settings decide what the **Reader Mode** button on the CW reader does to your radio. Nothing here changes the radio on its own — the settings only take effect when you press that button, and pressing **Stop** puts your own settings back. The reader itself is described in [§20 CW Reader](#20-cw-reader).

| Setting | Description |
|---------|-------------|
| Reader Mode filter width | The IF width Reader Mode asks for: 50, 100, 150, 200, 250, 300, 400 or 500 Hz. Default **250 Hz**. Your radio does not necessarily have that exact filter — YWC picks the nearest width your model actually offers, and on a tie it picks the **wider** one, because a filter narrower than you asked for can push the CW note outside the passband and lose a signal you could hear perfectly well. If YWC has no filter table for your model it leaves the filter alone rather than guessing. |
| Use APF in Reader Mode | Default **on**. Turns the Audio Peak Filter on at your current APF frequency while Reader Mode is active. APF narrows the audio still further around the CW note, which is exactly what the decoder wants; some operators find it rings, so it can be turned off here. |

I have set the default to 250 Hz because that is what fixed it on my own bench. My FTdx101MP's built-in decoder could not read a signal I could copy by ear with the filters wide open, and was still poor at 600 Hz. What a decoder is fed matters more than how it decodes, and a 2.4 kHz filter full of adjacent signals will defeat any decoder there is.

---

### 6.11 Transmit alerts (high SWR, high ALC)

A large red box at the top of the page when you transmit into a high SWR, or overdrive a data mode. It is there for the times when another program is keying the radio (N1MM, WSJT-X, a logger) and you are not watching the meters. It shows on every Yaesu Web Control page and pop-out window, whichever program put the radio into transmit, as long as one of those pages is open.

While the reading is over your limit the box pulses and shows the reading. When it drops back, or you stop transmitting, the box stays with the peak and the time, so you can still see what happened if you were looking away. **Dismiss** closes it in every open tab; the next high reading opens a new one. An alert you don't dismiss goes by itself after five minutes. Each alert is also written to the log as a warning.

Yaesu Web Control only reads the meters. It never stops the transmission or changes the power: what to do about the alert is up to you.

| Setting | Description |
|---------|-------------|
| Show transmit alerts | Default **on**. Turns both alerts off together. |
| SWR alert above | Default **2.5 : 1**, from 1.5 to 5.0. In every mode. YWC reads the SWR meter through your meter calibration ([§10](#10-meter-calibration)), so the figure in the box is the one on the SWR gauge. |
| Alert on high ALC in DATA and PSK modes | Default **on**. Only in DATA-L, DATA-U, DATA-FM and PSK, where the PC's audio drives the radio and ALC means the audio is too high. Not in RTTY (the radio's FSK keys it, there is no audio), and not in SSB, where some ALC on voice peaks is normal. |
| ALC alert above | Default **50%** of the meter, from 10 to 100. For a clean data signal, turn the audio from the PC down until the ALC barely moves. |

The reading has to stay over the limit for 0.4 seconds before the box appears, so the brief kick an amplifier or tuner can give at the start of a transmission doesn't set it off.

---

## 7. Application Setup

Open Application Setup from **Settings**: it is a tile on the **Overview** tab of the Settings window. This page configures the external application buttons and the WSJT-X UDP connection.

> **Windows-oriented.** The launch buttons run executables on the machine hosting YWC. On macOS/Linux the defaults are Windows paths — either leave the buttons hidden or point them at apps installed on that host. You can still run WSJT-X (etc.) on another PC and connect via YWC's **rigctld** server over the LAN.

### 7.1 External App Buttons

Up to five buttons can appear in the top bar to launch external applications. For each button you can set:

- **Show / Hide** — whether the button appears on the main page
- **Button Name** — the label shown on the button (e.g., "WSJT-X")
- **Command Line** — the full path to the executable, including any arguments

Default command lines:

| App | Default |
|-----|---------|
| WSJT-X | `C:\WSJT\wsjtx\bin\wsjtx.exe --rig-name=WebApp` |
| JTAlert | `C:\HamApps\JTAlert\JTAlert.exe` |
| Log4OM | `"C:\Program Files (x86)\Log4OM 2\Log4OM.exe"` |
| GridTracker | `"C:\Program Files\GridTracker2\GridTracker2.exe"` |
| Fldigi | `"C:\Program Files\Fldigi-4.2.11\fldigi.exe"` (version may differ) |

Adjust these to match where you have installed each program. GridTracker and Fldigi are **off by default** — tick the **Show** box for each once you've installed it and confirmed the command line is correct. The Fldigi button was added in v2.4.0 at the request of Bill W1WRH ([#52](https://github.com/mm5agm/Yaesu_Web_Control/issues/52)); the process detection uses the `fldigi.exe` task-manager name.

#### Path quoting — important

YWC parses each command-line entry into two parts: the **path to the executable** and any **arguments** to pass to it.

- If your **path contains spaces** (anything under `C:\Program Files`, `C:\Program Files (x86)`, etc.), the path **must be wrapped in double quotes** so YWC knows where the path ends and arguments begin.
- If your path has no spaces, quotes are optional.
- Anything after the closing quote (or, for unquoted paths, after the first space) is passed to the program as command-line arguments.

Examples:

| Entry | What gets launched |
|-------|--------------------|
| `C:\HamApps\JTAlert\JTAlert.exe` | `JTAlert.exe` with no arguments — no spaces in path, no quotes needed |
| `"C:\Program Files (x86)\HamApps\JTAlertV2\JTAlertV2.exe" /wsjtx` | `JTAlertV2.exe` with the argument `/wsjtx` — path has spaces so the quotes are required; everything after the closing quote is passed as arguments |
| `C:\Program Files (x86)\HamApps\JTAlertV2\JTAlertV2.exe /wsjtx` | Will **fail to launch** — without quotes, YWC takes everything up to the first space (`C:\Program`) as the path |
| `"C:\Program Files (x86)\Log4OM 2\Log4OM.exe"` | `Log4OM.exe` with no arguments — quotes required because the path contains spaces |

The four defaults above already follow this rule. If you've upgraded from an earlier release that allowed unquoted paths with spaces, YWC will automatically add the quotes the first time it reads your settings, so existing setups continue to work. If you add command-line arguments later, double-check that the quotes still surround **only the path**, not the whole string.

---

### 7.2 WSJT-X UDP Settings

| Setting | Default | Description |
|---------|---------|-------------|
| UDP Address | 239.255.0.1 | Multicast address WSJT-X sends status packets to |
| UDP Port | 2237 | UDP port number |

These must match WSJT-X's **Settings → Reporting → UDP Server** settings. See Section 9.1 for full WSJT-X setup instructions.

---

## 8. Radio Memories

There are two separate sets of memories, and it helps to keep them apart:

- **The radio's own memory channels** — the ones you see on the front panel. The radios YWC supports have **99** of them (channels 001–099). YWC only touches these when you press Import or Export (§8.2, §8.4).
- **YWC's memories** — a list the app keeps on your PC in `memories.json`, independent of the radio. It holds up to **1,000** memories, each with a label and, if you want, the full receiver setup (§8.1). Recall any of them at a click from the floating Mem panel (see Section 5.15).

So a full import from the radio fills 99 of YWC's 1,000, and you can keep adding your own beside them. This section is about YWC's list.

### 8.1 Memories Editor

Access the full memories editor from **Memories** in the navigation bar.

![The full Memories editor page — Memory Banks bar at the top, Radio Channels bar, ADIF import card, advanced-fields toggle, and the editable memory table](pictures/Memories_Editor_Page.png)

The editor shows all your saved memories in a table. For each memory you can edit:

| Field | Description |
|-------|-------------|
| Label | Name shown on the memory tile (up to 12 characters) |
| Frequency (MHz) | Frequency in MHz, e.g. 14.074 |
| Mode | Operating mode (LSB, USB, CW-U, DATA-U, FM, etc.) |
| Clarifier (Hz) | Clarifier offset in Hz |
| RX Clar | Whether the RX clarifier is enabled |
| TX Clar | Whether the TX clarifier is enabled |

**Advanced fields** — tick the **Show advanced fields** toggle at the top of the editor to reveal extra columns:

| Field | Description |
|-------|-------------|
| Ant | Antenna selector (1, 2, 3) |
| IF Width | The SH command code for the desired filter width |
| IF Shift | IF shift in Hz, range −1000 to +1000 |
| Roofing | Roofing filter code (e.g. 7 = 3 kHz on FTdx101). Ignored on FTdx10/FT-710 |
| NB | Noise blanker on/off |
| NB Lvl | Noise blanker level, 1–20 |
| NR | Digital noise reduction (Off / On) |
| AGC | AGC mode (Off / Fast / Mid / Slow / Auto) |
| Power | Transmit power in watts |
| Notes | Free-text notes, up to 100 characters |

**Each advanced field is applied on recall only if you have set a value.** Leave any field blank and the radio's current value for that setting is left alone. This means you can save a memory that only changes frequency and mode (the simple use case), or one that fully configures the radio (e.g. "20m FT8" with antenna 2, IF Width 8, DNR on, 50 W, AGC Auto).

> **Important:** Advanced fields are **app-side only**. They are stored in `memories.json` on your PC but the radio's own memory channels (used by the Import/Export buttons) cannot hold these fields. Exporting to the radio writes only label, frequency, mode, and clarifier values.

Click **Save** to save all changes. Click **Add Memory** to append a blank row. Click the **trash** icon on any row to delete that memory.

**Putting the list in order.** The order of the rows in the editor is the order everywhere else: the Mem panel tiles on the main page, and the order memories go to the radio (§8.4 - **Export to Radio** writes the first 99 in list order, so if your list is longer than the radio this is how you choose which 99 it gets). Two ways to change it:

- Click the **Label**, **Frequency** or **Mode** column heading to sort the whole list by that column; click it again to reverse the sort. Sorting by Mode keeps each mode's memories in frequency order.
- The three buttons at the right of each row move that memory **to the top**, **up one** or **down one**.

Either way the row numbers change as you go and the message above the table says what you did - and reminds you that the new order is only kept when you press **Save**. Reload without saving and the list goes back to how it was.

> **If Save gave you a blank page reading `HTTP ERROR 400`** on a version before the fix for [discussion #167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167): that was a limit in the web framework, not anything you did. The page sends every memory in one form, twenty fields per row, and the framework refused any form with more than 1,024 fields - which worked out at 52 memories, so anyone who had imported a reasonably full radio could not save a single label change. The limit now allows 1,000 memories. If you still see it on a current version, reload the page and press Save again: a page left open for a very long time can show the same error for a different reason, and a reload cures that one.

The **Pop Out** button opens the Memories page in a new browser tab — useful if you want to edit memories on a second monitor while the main control panel is open in the first.

**Save to Mem button** — When you click "Save to Mem" on a VFO panel, the app captures the **full live state** of that VFO at the moment you clicked it: frequency, mode, antenna, IF width and shift, roofing, NB/NR/AGC, and power. The memory is added with all advanced fields populated. Edit the label later from the Memories page.

---

### 8.2 Importing from the Radio

The radio's built-in memory channels can be read into the app using the **Import** buttons at the top of the Memories page.

| Button | What it does |
|--------|-------------|
| **Import (Replace)** | Reads channels 001–099 from the radio and replaces ALL app memories with what is found. Your existing app memories are lost. |
| **Import (Add)** | Reads channels 001–099 from the radio and adds them to your existing app memories without deleting anything. |

Import reads up to 99 channels and takes up to 30 seconds. A progress indicator is shown while it runs. Channels that are empty on the radio are skipped automatically. Once it has finished, reload the page to see the imported channels in the table; you can then edit their labels and save as normal (before the fix for [discussion #167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167), Save failed outright once the table held more than about fifty memories - see §8.1).

> **Note:** Importing does not affect the radio — it only reads from it.

---

### 8.3 Importing from ADIF

If you already keep a list of favourite frequencies in Log4OM (or any other logger that exports ADIF), you can bring them into YWC as memories without retyping. On the Memories page there is an **ADIF import** card with a single **Import from ADIF…** button.

![The ADIF import card on the Memories page](pictures/Memories_ADIF_Import.png)

**What gets imported.** YWC reads every QSO record in the file and creates one memory per **unique combination** of frequency and mode. So if you've logged a thousand QSOs on 14.074 MHz FT8, you get just one memory called "14.074 DATA-U" — not a thousand duplicates.

**How modes are translated.** ADIF stores modes as a flat list (FT8, FT4, CW, SSB, RTTY, USB, LSB, AM, FM, etc.) but doesn't always specify upper/lower sideband for CW, RTTY or digital modes. YWC picks the convention most operators use:

| ADIF mode | YWC mode |
|---|---|
| USB / LSB / AM / FM | same |
| CW | CW-U |
| RTTY | RTTY-L |
| FT8 / FT4 / PSK / PSK31 / JT65 / JT9 / JS8 / MFSK / DATA / DIGITALVOICE | DATA-U |
| anything else | USB |

If a record has no frequency it's skipped silently — most loggers always include FREQ, but some legacy ADIF dumps don't.

**Duplicates are skipped.** Each new memory gets a label like `14.074 DATA-U` (frequency in MHz to three decimal places, then the mode). Before saving, YWC checks the existing memory list — if a memory with the same label already exists, the import skips it. This means **re-importing the same ADIF file is safe**: nothing is duplicated.

**Advanced fields are not imported.** ADIF doesn't carry IF Width, AGC, NB level, power, antenna selection, etc. Imported memories leave those fields empty, so recalling one of them tunes the radio and sets the mode but otherwise leaves the radio's current settings untouched. You can edit imported memories afterwards to add advanced fields if you want.

**Typical use case:** export your last six months of QSOs from Log4OM as ADIF, import here, get a memory bank of every frequency you've actually used recently — great as a starting point for a new contest list or as a personal "watering holes I care about" set.

---

### 8.4 Exporting to the Radio

| Button | What it does |
|--------|-------------|
| **Export to Radio** | Writes your app memories to the radio starting at channel 001, overwriting ALL existing radio channels. |
| **Export to Radio (Add)** | Scans the radio for empty channels and writes your app memories into those slots only. Existing radio channels are not touched. |

> **Warning:** Export to Radio (Replace) overwrites all 99 radio memory channels. Make sure you have imported or backed up anything you want to keep first.

The radio has only 99 channels and YWC can hold 1,000 memories, so if your list is longer than the radio, **Export to Radio** writes the first 99 in list order and stops; **Export to Radio (Add)** fills whatever empty channels it found and reports how many memories had no room. To choose which 99 go, put them at the top of the list first - sort by a column heading or use the row buttons (§8.1) - and press **Save** before you export.

---

### 8.5 Memory Banks

Memory banks let you save the current memory list under a name and reload it later. This is useful if you use different sets of memories for different operating scenarios — for example a "Daily" bank for regular operating and a "Contest" bank with contest-specific frequencies.

The **Memory Banks** bar appears at the top of the Memories page.

**Saving a bank:**

1. Set up your memories as you want them (add, edit, import from radio, etc.) and click **Save** on the editor form.
2. Click **Save As…** in the Memory Banks bar.
3. Type a name for the bank (e.g. "Contest") and click OK.
4. If a bank with that name already exists, you are asked to confirm overwrite.

The bank is saved immediately. Your current working memories are unchanged.

**Loading a bank:**

1. Select a bank from the dropdown.
2. Click **Load**.
3. Confirm the prompt — the current memory list is replaced with the bank contents and the page reloads.

**Deleting a bank:**

1. Select the bank from the dropdown.
2. Click **Delete** and confirm.

Deleting a bank does not affect your current working memories.

Banks are stored in `%APPDATA%\MM5AGM\Yaesu Web Control\memory-banks.json` and are not affected by importing from or exporting to the radio.

A bank holds every field of every memory, advanced fields included. Before the fix on 2026-09-20 loading a bank kept only label, frequency, mode and the clarifier settings, so the antenna, IF width and shift, roofing, NB, NR, AGC, power and notes captured by **Save to Mem** were quietly dropped every time a bank was loaded. A bank saved with an older version still has those fields in the file - they were saved, just not loaded - so loading it again with the current version brings them back.

---

### 8.6 YWC Starter Bank

YWC ships with a built-in **starter bank** of common watering-hole memories — pre-populated, region-aware, and ready to load with one click. New users get a useful set of memories without having to type in every FT8 frequency by hand; experienced users can pick and choose which entries to keep.

![Floating Mem panel with the YWC Starter Bank loaded — every common watering-hole frequency for the current region in one bank](pictures/Memories_Starter_Bank_Loaded.png)

**What's in it (typical entry counts vary slightly per region):**

- FT8 calling frequencies on every band from 160m to 6m (plus 4m in Region 1)
- FT4 calling frequencies for all bands where FT4 is active
- 60m channels — five fixed USA channels for Region 2, or the WRC-15 secondary allocation for Region 1
- SSB DX windows and general SSB calling — region-specific (Region 1 uses 14.195 for DX, Region 2 uses 14.230, etc.)
- CW DX windows on every band
- RTTY centres
- The NCDXF/IBP beacon sub-band on 10m
- 10m FM (29.600) and 6m SSB

Each entry has sensible defaults for AGC, NB, NR, and power — for example, FT8 entries set AGC to **Slow**, NB **off**, NR **off**, Power **25 W**. SSB entries use AGC **Mid** and 100 W; CW uses AGC **Fast**. Radio-specific fields (IF Width, IF Shift, Roofing filter, Antenna selection) are deliberately left blank so your existing per-band memory and your own preferences take effect.

**Loading the starter bank.** The starter bank appears as a permanent entry at the top of the **Banks** dropdown — labelled **📥 YWC Starter Bank (built-in)** — both on the main page (in the floating Mem panel) and on the full Memories editor page. Loading it works exactly like any other Memory Bank (§8.4): selecting it loads the bank's contents into your working memory list, replacing whatever is there. The new entries then appear in the Mem panel as clickable tiles — click any tile to QSY VFO A to that frequency with all its saved settings, or use the Memories editor to change labels, edit fields, delete entries you don't want, etc.

On the **Memories editor page** a confirmation dialog appears before the load (same as for other banks). On the **floating Mem panel** the load happens immediately on dropdown change (also the same as for other banks).

**The built-in starter bank cannot be deleted** — its **Delete** button on the Memories editor is greyed out when the starter bank is selected. If you accidentally delete some of its entries from your working memories, just select the starter bank again from the dropdown and reload — your missing entries come back. (Any other customisations you've made since the previous load are replaced too, so save your work as a named bank with **Save As…** first if you want to preserve it.)

**Region awareness** — the starter bank entry shows the same name regardless of region, but the data loaded depends on the Band Plan in **Settings → §6.1**. Setting it to Region 1 loads `starter-bank-region1.json` (40 entries including 4 m), Region 2 loads the Americas bank with the five USA 60m channels, and so on. To switch regions, change the Band Plan in Settings, click **Save Settings**, then return to the Memories page or Mem panel and reload the starter bank — you'll get the new region's data.

**Editing freely** — once a starter entry is in your memory list, it's just an ordinary memory. Edit the label, change the power, add notes, delete it — anything you can do with a Save-to-Mem memory you can do with a starter entry. The starter bank file itself is read-only and shipped with the app, so your edits never affect what other users see; you can always click **Add Missing** to restore the original entry if you change your mind.

**Where the files live** — the starter banks are in `wwwroot/data/starter-bank-*.json` inside the install folder. They're plain JSON; if you want to look at the source data or contribute corrections, the format is one object per entry with frequency in Hz, mode, and the same advanced-field set the in-app memories use.

**Splitting the starter bank into themed banks.** The full starter bank is a mixed bag — FT8, SSB, CW, RTTY, FM and beacons all in one list. If you'd rather have **separate banks per mode** so you can load just FT8 frequencies on a contest weekend, or just CW for a quiet evening, click **Create themed banks…** on the Memory Banks bar. YWC reads the current region's starter bank and writes the contents out as up to six named banks:

![Create themed banks confirmation dialog — names the six banks that will be created (FT8 / FT4 / CW / SSB / RTTY / FM) and confirms existing banks of the same name are left alone](pictures/Memories_Create_Themed_Banks_Dialog.png)

| Bank | Contains |
|---|---|
| **FT8** | Every entry whose label includes "FT8" — typically 1.840 / 3.573 / 5.357 / 7.074 / 10.136 / 14.074 / 18.100 / 21.074 / 24.915 / 28.074 / 50.313 MHz, plus 70.154 MHz in Region 1 |
| **FT4** | Every "FT4" entry on the bands where FT4 is active |
| **CW** | Every entry whose mode is CW-U or CW-L (the band-edge CW DX windows, plus the 10m beacons sub-band) |
| **SSB** | Every USB/LSB entry that isn't already in FT8/FT4 (i.e. the voice SSB calling and DX windows) |
| **RTTY** | Every RTTY-L / RTTY-U entry |
| **FM** | Every FM entry (typically 10m FM at 29.600 MHz) |

Themes that come out empty for your region are quietly skipped. If any of the themed names clash with banks you've already created (e.g. you've hand-built your own "FT8" bank), YWC asks before overwriting them — say "no" and your custom bank is left alone.

Once created, these banks appear in the **Banks** dropdown just like any user-saved bank. Loading "FT8" replaces your working memories with the FT8 entries; loading "SSB" replaces them with the SSB entries; etc. You can edit, rename, or delete them like any other bank, and re-running **Create themed banks…** is safe — it won't touch anything that already exists unless you tell it to.

---

### 8.7 What about the radio's PRESET function?

PRESET is a Yaesu feature that loads a **factory-defined operating profile** for a given mode (FT8, SSB, CW, RTTY, DATA-USB, AM, FM). It varies enormously across the supported radios — both in scope and in how invasive it is.

**FTdx101MP / FTdx101D — full locked PRESET**

When PRESET is active, the radio applies a Yaesu-designed configuration *and locks you out of changing parts of it*. The screen shows e.g. "PRESET FT8" at the top.

| Mode | What it forces |
|---|---|
| **FT8** | MIC GAIN = 0, PROC OFF, fixed WIDTH/SHIFT, AGC SLOW, NB/DNR OFF, ALC locked out, fixed RF GAIN |
| **SSB** | MIC GAIN set to Yaesu's recommended value, PROC level fixed, EQ locked, WIDTH/SHIFT defaults |
| **CW** | Narrow WIDTH, SHIFT centred, AGC FAST, NB/DNR OFF |

While PRESET is on:
- Some controls become inactive on the touch panel
- Some items disappear from the MULTI menu entirely
- Your normal saved settings are overridden, not lost — turning PRESET off restores them
- The behaviour catches a lot of operators out, who think the radio is broken when actually PRESET is on

To turn PRESET off on these radios: press **MODE**, scroll past the normal mode list, select **PRESET OFF** (or **DEFAULT**). MIC GAIN, WIDTH, SHIFT, PROC, EQ and the full MULTI menu return.

**FTdx10 — simplified PRESET (mini-preset)**

A much lighter version. PRESET on the FTdx10 does **not** lock the MULTI menu, does **not** hide controls, and overrides far fewer parameters. Mostly it sets MIC GAIN = 0, PROC OFF, and a fixed WIDTH. Think of it as a one-click "safe FT8 setup" rather than the FTdx101's full locked profile.

**FT-710 and FTDX3000 — no PRESET function at all.**

---

**Yaesu Web Control does not duplicate the PRESET function in the app, and here's why:**

- The per-VFO memories with **Advanced fields** (§8.1) do everything PRESET does and more — *without* locking the radio. You can save a memory channel labelled "20m FT8" with the exact antenna, IF width, IF shift, NR, NB, AGC and power settings you want, and recall it with one click from the floating Mem panel. PRESET only stores per-mode templates; memories store per-frequency-and-mode-and-everything-else.
- **Per-band memory** (§5.9) automatically remembers your IF Width, IF Shift and Mode for each band, so switching from 40m CW back to 20m SSB restores your filter and mode without any explicit recall.
- PRESET is a hardware function on the radio — one menu away on the radios that have it. The app doesn't need to reinvent it.
- The behaviour varies so much across radios (full lock-out vs mini-preset vs absent) that anything app-level would be inconsistent and unpredictable.

If you want a "one click for FT8" workflow in the app, the recommended approach is: tune to your favourite FT8 frequency on the radio, set all your preferred settings, click **Save to Mem** on the VFO panel, then optionally edit the label and notes from the Memories page. Next time, click that memory tile in the floating Mem panel and you're back exactly where you left off — and without PRESET's lock-outs.

**Tip if your radio "suddenly behaves wrong" (FTdx101MP/D):** check the top of the radio's display for the word PRESET. If you see it, that's almost certainly the cause — turn it off using the MODE menu as described above. This is one of the most common "broken radio" mysteries reported by FTdx101 owners.

---

## 9. External Applications

### 9.1 WSJT-X

The app integrates with WSJT-X in two ways:

1. **CAT control via rigctld** — the app runs a rigctld-compatible server on TCP port 4532. WSJT-X connects to this to control the radio (frequency, mode, PTT). If another program has port 4532 when YWC starts, YWC tries again every 2 seconds, and the log names the program holding the port. **Settings → WSJT-X and loggers (rigctld)** shows whether YWC is listening and how many programs are connected *(new in v2.5.6-pre46)*. If WSJT-X says **Rig failure** or "connection refused", look there first.
2. **UDP status sync** — WSJT-X sends status packets (frequency, mode, TX state) to the app via UDP. The app uses these to keep VFO A in sync.

**Chasing CW or SSB with WSJT-X open** *(new in v2.5.7-pre18)*: tune away as you like, with a spot click, a band button or the knob. You don't need to close WSJT-X or set its Mode to None. YWC copies WSJT-X's frequency to the radio only when you change it in WSJT-X, not while WSJT-X is still catching up with the radio. When WSJT-X asks for a data mode (PKTUSB) while the radio is more than 5 kHz from where WSJT-X last tuned it, YWC keeps your mode, and the log says so. Change band in WSJT-X, or tune back near its frequency, and the data mode comes back as before. Other programs on the rigctld port, such as Log4OM setting CW for a spot, are not affected.

**Configuring WSJT-X for use with this app:**

The default command line (`--rig-name=WebApp`) causes WSJT-X to use a separate configuration profile called "WebApp". You must configure this profile once:

1. Launch WSJT-X from the app's button (so it starts in the WebApp profile).
2. In WSJT-X, go to **File → Settings**.

**Radio tab:**
- Rig: **Hamlib NET rigctl**
- Network Server: `localhost:4532`
- PTT Method: **CAT**
- Split Operation: **Fake It**
- Click **Test CAT** — it should show green.
- Click OK.

![WSJT-X Radio tab settings](pictures/WSJT-X_Radio.png)

**Audio tab:**
- Input: your radio's USB codec, for example **Line (USB AUDIO CODEC)** on the FTdx101. Channel: **Mono** suits most radios. Pick **Left** or **Right** if your radio puts a different receiver on each channel.
- Output: **Speakers (USB AUDIO CODEC)**, channel **Both**.
- Click OK.

Don't skip this tab. A new WebApp profile starts on your PC's default sound devices, so WSJT-X plays its transmit audio through your PC speakers, and the radio keys up with no power.

**Reporting tab:**
- UDP Server: `239.255.0.1`
- UDP Server port: `2237`
- Outgoing Interfaces: `loopback_0` (or leave blank for all interfaces)
- Multicast TTL: `1`
- Tick: **Accept UDP requests**, **Notify on accepted UDP request**
- Click OK.

![WSJT-X Reporting tab settings](pictures/WSJT-X_Reporting_UDP.png)

These settings are saved in the WebApp profile and used every time WSJT-X is launched from the app button.

> **Important:** If you already use WSJT-X with a direct serial connection to the radio, the `--rig-name=WebApp` keeps those settings separate. Your normal WSJT-X profile is not affected.

**If you do not want a separate profile**, remove `--rig-name=WebApp` from the WSJT-X command line in Application Setup. WSJT-X will then use its default configuration — make sure that configuration points to rigctld on port 4532.

---

### 9.2 JTAlert

JTAlert monitors WSJT-X activity and displays alerts for callsigns of interest. It can also send QSO data to Log4OM via UDP multicast.

The JTAlert button in the top bar launches JTAlert and shows green when it is running.

**Configuring JTAlert to log to Log4OM:**

In JTAlert, go to **Settings → Logging → Log4OM V2** and set:

- **Enable Log4OM V2 Logging:** ticked
- **Send WSJT-X DX Call to Log4OM:** ticked
- **IP Address:** `127.0.0.1`
- **ADif_MESSAGE Port:** `2236`
- **Control Port:** `2241`
- **Log Type:** *Use SQLite File Log* (or whichever matches your Log4OM database)

![JTAlert Log4OM V2 settings](pictures/JTAlert_Settings_For_Log4OM.png)

---

### 9.3 Log4OM

Log4OM can receive QSO data from WSJT-X and JTAlert via UDP multicast, log QSOs with the correct frequency automatically, and show the radio's live frequency and mode through YWC's rigctld bridge.

**Do not use Omni-rig.** Yaesu Web Control owns the serial port. If Omni-rig is also configured for the same radio it will conflict with the app and one will fail.

**Live frequency in Log4OM (since v2.5.6-pre19):** with the Hamlib settings in Step 3, Log4OM's **CAT Status** goes green and its frequency and mode follow the radio. Before v2.5.6-pre19 it stayed **OFFLINE**: Log4OM asks rigctld in Hamlib's *extended* format (`;V ?`, then `+\get_vfo_info VFOA` and `VFOB` every 0.6 s), and YWC answered those with an error, so Log4OM gave up. If yours still says OFFLINE, update YWC and restart Log4OM. Only VFO A can be tuned from Log4OM; it can read VFO B. ([#387](https://github.com/mm5agm/Yaesu_Web_Control/issues/387), [#18](https://github.com/mm5agm/Yaesu_Web_Control/issues/18))

![Log4OM Hamlib settings (taken before v2.5.6-pre19, so CAT Status still shows OFFLINE)](pictures/Log4OM_Hamlib.png)

**Workaround — getting a live frequency in Log4OM (raised by Bill, W1WRH; confirmed and documented by Jacek, SP3L):**

> Since v2.5.6-pre19 you don't need this for a live frequency: the rigctld settings in Step 3 give one. It's kept here for anyone already running it with OmniRig.

If you specifically want Log4OM's own live frequency readout — for example when you're logging SSB by hand rather than through WSJT-X — there is a setup that gives *every* program, Log4OM included, a live, synchronised frequency. It sidesteps the rigctld path above entirely and instead uses **VSPE** (Virtual Serial Port Emulator) to split the radio's real COM port into two virtual ports: one for YWC and one for OmniRig. Neither application touches the physical port directly — the splitter feeds both.

The step-by-step below was contributed by Jacek (SP3L) and confirmed working on an FTdx10.

**1. Find your radio's Enhanced COM port.** Open Windows **Device Manager** and note the port numbers your radio is using. You want the **Enhanced** COM port — COM7 in this example.

![Windows Device Manager showing the radio's Enhanced COM port number](pictures/VSPE_01_Device_Manager.png)

**2. Open VSPE.** If you haven't purchased the full licence, you'll see this window — click **[Continue (with limitations)]**.

![VSPE unregistered-licence window with the Continue (with limitations) button](pictures/VSPE_02_Licence_Window.png)

You'll then see the main VSPE window.

![VSPE main window](pictures/VSPE_03_Main_Window.png)

**3. Create a new device.** Click the fifth icon, **[Create new device…]** (a plug with a red asterisk). In the New Device window, select **Virtual Splitter** from the drop-down and give it any title you like.

![VSPE New Device window with Virtual Splitter selected from the drop-down](pictures/VSPE_04_New_Device.png)

**4. Open the splitter settings.** Click **[Next]** to reach the Virtual Splitter — Device Settings window.

![VSPE Virtual Splitter Device Settings window](pictures/VSPE_05_Device_Settings.png)

**5. Point the splitter at your radio's Enhanced COM port.** Select the COM port equal to your radio's Enhanced COM port (COM7 here) and check that the speed shown below it is correct. Adjust it with the **[Settings…]** button if needed.

![VSPE settings — selecting the radio's Enhanced COM port as the splitter source](pictures/VSPE_06_Select_COM_Port.png)

**6. Set the correct speed.** The default for the FTdx10 is **38400** — click the speed value (which may show 115200) and pick **[38400]** from the drop-down. Match this to your own radio's CAT baud rate. Press **[OK]**.

![VSPE speed drop-down set to 38400](pictures/VSPE_07_Speed_Setting.png)

Optionally press **[Test]** — you should see a success pop-up. Press **[OK]** to return.

![VSPE Test success pop-up](pictures/VSPE_08_Test_Popup.png)

**7. Add at least two virtual ports.** Back in the Device Settings window, pick a port number from the drop-down for VSPE to create and click **[Add virtual port]**. Add **at least two** — in this example virtual ports 1 and 2.

![VSPE adding two virtual ports off the splitter](pictures/VSPE_09_Add_Virtual_Ports.png)

**8. Finish.** Click **[Finish]** to return to the main window. Both virtual ports are now active.

![VSPE main window showing both virtual ports active](pictures/VSPE_10_Both_Ports_Active.png)

You can confirm they exist in Device Manager.

![Windows Device Manager showing the two new VSPE virtual ports](pictures/VSPE_11_Device_Manager_Check.png)

**9. Point your applications at the virtual ports.** Set **YWC to use one** of the virtual ports and configure **OmniRig (for Log4OM) to use the other**. **Do not use the original Enhanced COM port in any application.** With that in place, a frequency change in any program is reflected in all of them, and Log4OM shows a live frequency.

> **VSPE must be running before you start YWC and OmniRig.**

A few honest caveats:

- This is a **user-contributed setup, not one I formally test against** — see §15.6 for why virtual-port sharers (VSPE, OmniRig) aren't officially supported. It's confirmed working on an FTdx10; results on other hardware may vary.
- It runs contrary to the "do not use OmniRig" note above. That note holds when OmniRig and YWC each try to open the *physical* port and fight over it; here the VSPE **splitter** is what makes sharing possible, because each application gets its own dedicated virtual port and neither touches the physical one.
- Watch the **baud rate** — VSPE doesn't always forward port settings through to the physical port, so make sure every app in the chain (and the radio) agree on the same rate (see §15.6).

To make this concrete, here is the full logging chain end-to-end. At the end of a QSO, WSJT-X pops up its **Log QSO** confirmation dialog with all the QSO details (callsign, mode, band, grid, reports, start/end times) — clicking OK is the only manual step the operator takes:

![WSJT-X Log QSO confirmation dialog — the single click that kicks off the chain that ends with the QSO in Log4OM](pictures/Log4OM_Confirm_Log.png)

Once confirmed, the QSO immediately appears **in progress** in Log4OM. (This screenshot is from before v2.5.6-pre19, so the CAT indicator top-left is a red OFFLINE; the QSO panel is filled from the ADIF stream either way.)

![Log4OM showing a QSO in progress with CAT OFFLINE — proof the ADIF logging path works independently of the missing live freq display](pictures/Log4OM_QSO_in_progress.png)

And here's the **same QSO after it's logged**, appearing at the top of the Recent QSOs list with the correct frequency, band and mode populated — no manual entry, despite CAT OFFLINE:

![Log4OM showing the QSO landed in the Recent QSOs list with all fields populated correctly](pictures/Log4OM_Final_Logged.png)

Open the logged QSO for editing and **every field is captured** — callsign, name, band, mode, exact frequency (18101.222 kHz here), grid square, country, ITU/CQ zones, DXCC entity, QSO start/end times and signal reports. Nothing has to be typed by hand:

![Log4OM Edit QSO dialog showing every field populated from the ADIF stream — frequency, band, mode, grid, country, ITU/CQ, DXCC, timestamps and reports all captured automatically](pictures/Log4OM_Shows_All_Logging_Fields_Filled_In.png)

#### Step 1 — UDP inbound connections

Go to **Software Integration → Connections** and select the **UDP** tab. Add two UDP INBOUND connections. When both are configured the list should look like this:

![Log4OM Connections screen showing two UDP inbound entries — WSJT-X on port 2237 and JTALERT on port 2236](pictures/Log4OM_UDP_Inbound.png)

**For WSJT-X** (receives QSO data directly from WSJT-X):
- Connection name: `WSJT-X`
- Port: `2237`
- Service type: **JT_MESSAGE**
- Multicast: **ticked**
- Multicast source IP: `239.255.0.1`
- Parameters: SAVE_NEW_QSO, USE_EXTERNAL_DATA, UPLOAD_QSO, UPDATE_CQ_ITUZONE

![Log4OM UDP Inbound detail for WSJT-X](pictures/Log4OM_WSJT-X_UDP_Inbound.png)

**For JTAlert** (receives QSO data from JTAlert):
- Connection name: `JTALERT`
- Port: `2236`
- Service type: **JT_MESSAGE**
- Multicast: **ticked**
- Multicast source IP: `239.255.0.1`
- Parameters: SAVE_NEW_QSO, USE_EXTERNAL_DATA, UPLOAD_QSO, UPDATE_CQ_ITUZONE

![Log4OM UDP Inbound detail for JTAlert](pictures/Log4OM_UDP_Inbound_JTALERT.png)

#### Step 2 — Remote control

Still in the Connections screen, select the **Remote Control** tab and set:

- **Remote control port:** `2241`
- **Enable remote control:** ticked
- **Send to specific IP address/port:** `127.0.0.1`

This allows JTAlert to exchange control messages with Log4OM bidirectionally.

![Log4OM Remote Control settings](pictures/Log4OM_Remote_Control.png)

**Click a spot, and its call goes into Log4OM** *(new in v2.5.7-pre8)*. With Remote control enabled as above, YWC can fill Log4OM's callsign box for you. In YWC's **Settings, Programs, Log4OM**, switch on **Send a clicked spot's call to Log4OM** (address `127.0.0.1` and port `2241` unless Log4OM is on another PC), then Save. Now clicking a spot in the DX Spots list, on any spectrum or waterfall, or a callsign in the CW Reader tunes the radio and puts the call in Log4OM. Log4OM already follows the frequency and mode through rigctld (Step 3), so it shows the station, frequency and mode together. The mode changes to suit the spot as long as **Change mode automatically when tuning from the band plan** is on in YWC's Settings (it is by default). Not the Spot Map: for FT8, WSJT-X gives Log4OM the call. If you typed a callsign into Log4OM by hand, Log4OM keeps it and ignores the click, so clear the box first. **Check connection** says "listening, no answer" unless **Enable data output through UDP** is ticked in Log4OM; that's normal. Asked for by Rick W2JAZ.

#### Step 3 — CAT interface (Hamlib)

Configure Log4OM's CAT interface to point at YWC's rigctld bridge. This shows the live radio frequency and mode in Log4OM (v2.5.6-pre19 or later).

Go to **Hardware Configuration → CAT interface → Settings**:

- CAT Engine: **Hamlib**

![Log4OM CAT Management — Settings tab with CAT Engine set to Hamlib](pictures/Log4OM_Cat_Management.png)

Then switch to the **Hamlib** tab inside CAT Management and set:

- **RIG Model:** *Hamlib NET rigctl Stable*
- **Network connected radio:** ticked
- **VFO MODE (supports dual VFO):** ticked
- **Connect to active HAMLIB instance:** ticked
- **ADDRESS:** `127.0.0.1`
- **Port:** `4532`

(See `Log4OM_Hamlib.png` above for what this panel looks like.)

#### Step 4 — ADIF Output (so QSOs reach Log4OM)

The WSJT-X → Log4OM logging path uses the ADIF auto-export file. Go to **User Configuration → ADIF Functions → ADIF Output** and set:

- **Enable ADIF output:** ticked
- **ADIF file:** the path WSJT-X / GridTracker write to (default `Documents\LOG4OM2\auto_export.adi`)

Log4OM watches this file and imports new QSOs as they're appended.

![Log4OM ADIF Functions Output — note the warning about a 1–2 minute random delay before the file is written](pictures/Log4OM_ADIF_Functions_Output.png)

> **Tip — the 1–2 minute write delay is normal.** Log4OM intentionally delays writing the ADIF output so you can edit or remove a misclicked QSO before it leaves Log4OM. This is documented in the yellow notice in the screenshot. Don't panic if a QSO you just logged isn't in the ADIF file *immediately* — give it up to two minutes.

#### Startup order

Always start applications in this order:

1. **Yaesu Web Control** (must be running before anything connects to rigctld)
2. **WSJT-X**
3. **JTAlert**
4. **Log4OM**
5. **GridTracker** (if used)

---

### 9.4 GridTracker

GridTracker is a separate desktop app that draws a live world map of WSJT-X grid contacts and worked-stations data. It is **not** a web app — it runs as its own window — but YWC will launch it for you and show whether it's currently running.

**Setup:**

1. Install GridTracker 2 from [gridtracker.org](https://gridtracker.org/) (the v2 Electron rewrite has a single Windows installer — the older v1 with MariaDB is no longer required).
2. In YWC, open **Application Setup**.
3. In the **Application 4** card, set the **Command Line** to your installed path (default: `C:\Program Files\GridTracker2\GridTracker2.exe`).
4. Tick **Show** and click **Save**.
5. A **GridTracker** button appears in the top bar. Green = running, red = not running. Click it to launch.

**How it works with WSJT-X:** GridTracker reads WSJT-X's UDP feed independently — YWC doesn't forward anything to it. Make sure WSJT-X is set to **multicast** UDP (default `239.255.0.1:2237`) so YWC, JTAlert, and GridTracker can all subscribe to the same feed at once. If WSJT-X is set to unicast (`127.0.0.1:2237`), only one of the three apps will receive packets — this is a WSJT-X limitation, not a YWC one.

**No CAT integration is needed.** GridTracker is a passive listener; it doesn't talk to the radio at all. YWC still controls the radio, WSJT-X still drives QSOs, and GridTracker just paints the picture.

**GridTracker General settings** — the **Receive UDP Messages** block on the top-left of the General tab should be set to multicast `239.255.0.1` on port `2237`, matching WSJT-X.

![GridTracker General settings — multicast 239.255.0.1, port 2237 matching WSJT-X](pictures/Gridtracker_General_Settings.png)

**GridTracker Logging settings** — the **Logging** tab shows where GridTracker forwards finished QSOs. The default *App Log(s)* feed (`wsjtx_log.adi`) is enough for the WSJT-X → Log4OM ADIF path documented in §9.3 — no additional logger needs to be configured here unless you also want GridTracker to push QSOs to QRZ, ClubLog, HRDLOG, etc.

![GridTracker Logging tab](pictures/Gridtracker_Logging.png)

---

### 9.5 N1MM Logger+

*New in v2.5.6-pre21, for testing. Off unless you turn it on.*

N1MM Logger+ wants a CAT port of its own, and Yaesu Web Control already has the radio's COM port. So Yaesu Web Control offers N1MM a **TCP CAT port** instead: N1MM connects to it as if it were the radio, and Yaesu Web Control passes N1MM's commands to the radio and its answers back. No port splitter or virtual COM port is needed.

**In Yaesu Web Control:** open **Settings**, then **N1MM Logger+**. Tick **Turn on the CAT port for N1MM** and click **Save Settings**. The port is **4535** unless you change it. It starts within a few seconds, with no restart.

**In N1MM:** open **Config, Configure Ports, Mode Control, Winkey, etc.** On the **Hardware** tab, on the radio's line:

- **Port**: **TCP**.
- **Radio**: your radio's own model, for example **FTDX101D** for an FTdx101MP or D.
- **IP Addr:Port**: `127.0.0.1:4535`.

**What N1MM can do:** whatever it can do with the radio on its own COM port, transmit included (N1MM keys the radio by CAT, as with a splitter). Yaesu Web Control never sends N1MM's voice-memory or transmit commands itself. Two safety nets: if N1MM's connection drops while it has the radio keyed, or it holds transmit for over 3 minutes, Yaesu Web Control sends receive.

**Start Yaesu Web Control first**, then N1MM. N1MM connects to the CAT port when it starts, and Yaesu Web Control opens the port a few seconds after it starts, before the radio is even connected. If N1MM was already running, close it and start it again.

**CW macros:** N1MM keys CW itself on the radio's second (Standard) COM port, not through the CAT port. In Configure Ports give that port its own line with **CW/Other** ticked, and in its **Set** window choose the pin for CW (usually **RTS**, with **DTR** for PTT). Then set the radio's **PC KEYING** (in the radio's CW menu) to the same pin. If the macros key PTT but send no CW, PC KEYING is on the other pin.

**Click a call, and N1MM has it** *(new in v2.5.6-pre53)*: in a contest, N1MM users pick calls from the band map: a click puts the call in the call-frame above the callsign box, and a double-click puts it in the callsign box. Now a call you click in the CW Reader goes to N1MM's band map too, one key press from the callsign box. N1MM takes no callsign from other programs, but it does take spots, the way it takes them from CW Skimmer. So Yaesu Web Control can run a small spot feed for N1MM:

1. In Yaesu Web Control, **Settings**, **N1MM Logger+**, tick **Turn on the spot feed for N1MM** and click **Save Settings**. The port is **7373** unless you change it.
2. In N1MM, open the **Telnet** window and go to its **Clusters** tab. Click **Edit Favorites** and add `127.0.0.1:7373`, the host and port separated by a colon, as you would add `127.0.0.1:7300` for CW Skimmer. Put your callsign in **Logon with**. Choose `127.0.0.1:7373` from the list and click **Connect**. The Telnet window shows *Hello* with your call, and then the spots.
3. In the **CW Reader**, click a callsign. It goes to N1MM as a spot on the radio's frequency and mode, and the reader's status line says **Sent DL1ABC to N1MM**. It's in N1MM's band map, and as the radio is on its frequency, N1MM puts it in the call-frame just above the callsign box. Press the **space bar** to pull it into the callsign box. From there it's the same as any spot in the band map.

The calls are only clickable while the spot feed is on, and nothing is ever sent without your click. N1MM's Telnet window connects to one cluster at a time, so with **Pass on the DX cluster's spots too** ticked, the spots from the DX cluster in Settings ([§6.6](#66-dx-cluster)) come through the feed as well. Untick it if you don't use YWC's DX cluster. The feed only sends text to N1MM: it never touches the radio. **Allow N1MM on another PC** opens the spot feed to the network too: in N1MM use this PC's address instead of `127.0.0.1`.

If a spot shows in N1MM's Telnet window greyed out, N1MM's own filters stopped it: check the **Filters** and **Bands/Modes** tabs of the Telnet window (for example **Show only spots that are in call history**, or a mode or spot origin filter).

**Notes:**

- **Auto information stays on.** Yaesu Web Control needs the radio's auto information to hear frequency changes, so N1MM's AI commands aren't passed on, and N1MM is told AI is off. N1MM polls, as it does by default.
- **Keying on the Standard port.** N1MM keys CW and FSK with DTR and RTS on the radio's second (Standard) COM port. Yaesu Web Control only opens that port while it is keying CW itself (the CW Send and CW Paddle pages), so otherwise N1MM can open it.
- **N1MM on another PC:** tick **Allow N1MM on another PC**, and in N1MM use this PC's address instead of `127.0.0.1`. Leave it off otherwise, since any PC on your network could then control the radio.
- **The five-byte CAT radios** (FT-847, FT-817, FT-818, FT-857, FT-897) don't get the port: their CAT isn't the text that N1MM sends to the newer radios.
- If N1MM sends something that isn't Yaesu CAT, the log says so once. Check that N1MM's Radio is your Yaesu model.

### 9.6 Spot Map (PSK Reporter)

*New in v2.5.6-pre41.*

The Spot Map shows who hears you, and who you hear, on a world map and in a list, live from [PSK Reporter](https://pskreporter.info). It is made for a second monitor. Open it from **Spot Map** in the Radio page menu (under **RECEIVE**), or in the Classic page's menu bar; it opens in a new window.

![The Spot Map: a dark world map with the grey line shaded and Maidenhead grid squares, stations coloured for CQ, calling you, in QSO and 73 sent, lines back to your location, a Best DX box, the Bands panel, and a list of callsigns with band, SNR, distance and UTC time](pictures/Spot_Map.png)

**Your callsign and grid** come from WSJT-X (or WS, JTDX) over the UDP link in [9.1](#91-wsjt-x), so there is nothing to set up. If WSJT-X isn't running, the page asks for them once and remembers them in that browser. **Change callsign** at the top changes them. If you start WSJT-X after opening the page, or change its callsign, the page follows within 15 seconds.

**Your program must send spots to PSK Reporter.** In WSJT-X that is **Settings, Reporting, Enable PSK Reporter Spotting**. The map can show only what PSK Reporter has been told.

**The map:**

- **Orange**: stations that heard you. **Blue**: stations you heard. **Yellow**: you. Stations you decoded can also take a colour for what they are doing (below). **Colours** at the top changes any of them.
- Each station shows once, at its latest spot, with a line from you. Spots from the last 3 minutes are drawn bigger.
- **Short or long path** (*new in v2.5.7-pre1*): each line follows the great circle, the way a signal really travels, so on the flat map it curves. **Path** at the top draws them the **Short** way round the Earth (the start) or the **Long** way. PSK Reporter doesn't say which way a signal went, so pick the one you think it took. With **Long**, the tooltip also gives the long path distance; the list and Best DX stay short path.
- Hold the mouse over a dot for the callsign, band, mode, SNR and how long ago.
- **The grey line** (*new in v2.5.6-pre49*): the night side of the Earth is shaded, with a thin yellow line where the sun is rising or setting. Grey-line paths often open up along it. The ☀ marks where the sun is overhead. It moves with the time, and **Grey line** at the top hides or shows it.
- **States and provinces** (*new in v2.5.6-pre52*): zoom in and the borders of the US states, Canadian provinces, Australian states and the regions of Russia, Brazil, China, India, Indonesia and South Africa appear, with their abbreviations (TX, ON, NSW), then their full names as you zoom in further. **States** at the top hides or shows them.
- **Grid squares** (*new in v2.5.6-pre52*): **Grid** at the top shows the Maidenhead grid: fields (FN, IO) on the whole map, squares (FN31) as you zoom in, then subsquares (FN31pr) when zoomed right in. It starts off; the page remembers your choice.
- **One whole world** (*new in v2.5.6-pre50*): the map opens with exactly one world across the window, centred on you, and keeps it fitted when you resize the window or the right-hand side. On a very wide window, such as a wide second monitor, it zooms out a little so that everything from Svalbard down to Cape Horn fits top to bottom, so South Africa, Australia and South America are never cut off (*v2.5.6-pre52*). The map then repeats at the left and right edges, spots included. The mouse wheel and the **+** and **−** buttons zoom in small steps. Pan or zoom, and the page opens on that view next time. **World** at the top brings back the whole world.
- **No spots yet** (*new in v2.5.6-pre52*): while the page waits for the first spots, a notice on the map says so and why it can take a few minutes: stations that hear you send their spots to PSK Reporter in batches, usually every 5 minutes, and PSK Reporter allows one history query every 5 minutes, so **Heard me** loads first and **I heard** about 5 minutes later. If PSK Reporter has nothing for your callsign in the last 24 hours, the notice says that too, instead of leaving an empty world. Spots appear as soon as they arrive: **Heard me** when someone hears you transmit, **I heard** as soon as WSJT-X decodes a station whose grid is known (see **How quickly spots appear** below). PSK Reporter's history sometimes runs behind: it may know when you were last heard but send no spots. If it gives that time, the notice shows it.

**The list** (right-hand side): **Who**, **Band**, **SNR**, **Distance** and **Time UTC**, newest first. Click a column heading to sort by it, and again to reverse it. Click a row to go to that station on the map. **List** at the top hides or shows it.

**Best DX** (top of the right-hand side, *new in v2.5.6-pre49*): your furthest station each way, the one that heard you and the one you heard, with band, time and distance. It follows **Last** and a band picked in the band panel. Click one to go to it on the map. **Best DX** at the top hides or shows it. It needs your grid square, from WSJT-X or typed in.

**The band panel** (above the list, *new in v2.5.6-pre48*): how many stations heard you, and how many you heard, on each band, over the **Last** time you picked. The orange and blue bars make the busiest band easy to spot. A station heard on two bands counts on both, so the bands can add up to more than the totals at the top. Click a band to show only that band on the map, in the list and in the totals; click it again, or **All bands**, to see every band. **Bands** at the top hides or shows the panel.

Drag the bar between the map and the right-hand side to resize them.

**At the top:** the **UTC clock** (*new in v2.5.6-pre49*) shows the time from your PC's clock. **Show** picks both kinds, or only one. **Last** picks how far back (5 minutes to 24 hours). **Path** picks short or long path. **km**/**miles** sets the distance units. All of these are remembered.

**How quickly spots appear** (*new in v2.5.6-pre52*):

- **I heard: within seconds.** YWC gets every decode from WSJT-X (or WS, JTDX) over the UDP link, so a station you decode goes on the map a second or two after the end of the period, without waiting for PSK Reporter. The top bar counts them, for example "WSJT-X decodes: 12". YWC needs the station's grid square to place it on the map. A station sends its grid in its CQ ("CQ K1ABC FN42") or in its first reply to someone ("W9XYZ K1ABC FN42"), and YWC remembers it. A station heard only in the middle of a QSO ("W9XYZ K1ABC -10") goes on straight away at an **approximate position**: the middle of its country, worked out from the callsign (JY4CH goes in the middle of Jordan). It is drawn as a **hollow, dashed ring** with a dashed line, its tooltip says "approximate position (from the callsign)", and the list shows its distance with a **~** in front. As soon as its real grid is known, from a PSK Reporter spot (for example, if it also heard you) or when YWC hears its grid later, it moves there and turns into a normal dot. Approximate stations never count for **Best DX**, because the middle of a big country says little about how far the signal went. This works only when the callsign comes from WSJT-X, not when you typed one in.
- **Heard me: in bursts, every few minutes.** Only PSK Reporter knows who heard you. Each station that hears you sends its spots to PSK Reporter in a batch, usually every 5 minutes, and the live feed passes them on within seconds. So orange dots arrive in bursts, with quiet gaps of a minute or more. That's normal, and pskreporter.info and other sites have the same delay.
- **Why another site can look faster.** Some sites, such as HamSpots, also take your decodes straight from your PC (through JTAlert or their own uploader) and mark them separately: HamSpots shows them as **S** and PSK Reporter's spots as **P**. Their **P** spots are as late as YWC's.
- **Only the WSJT modes are instant.** The instant "I heard" comes from WSJT-X's decodes: FT8, FT4 and the other WSJT modes. CW, RTTY and PSK31 spots reach the map only through PSK Reporter, from programs such as fldigi and CW skimmers that report to it, with the same batch delay. YWC's own CW and RTTY decoders don't add anything to the map, because a CW or RTTY signal doesn't say where the station is.
- With **Last** set to 5 minutes, the map thins out just before each burst. 15 minutes gives a steadier picture.

**What each station is doing** (*new in v2.5.6-pre52*): a station you decoded takes a colour for its last message, for 2 minutes after it. Then it goes back to blue.

| Colour | Shown as | Its last message |
|---|---|---|
| Yellow | **CQ** | CQ or QRZ: free to call |
| White | **Calling you** | your callsign is in it |
| Grey | **In QSO** | a QSO with someone else: wait for its 73 |
| Turquoise | **73 sent** | RR73, RRR or 73: free to call |

The list shows a short tag after the callsign (**CQ**, **You**, **QSO**, **73**), and the tooltip says who it is working, for example "In QSO with DL1ABC", so nothing depends on the colour alone. This needs WSJT-X (or WS, JTDX) connected over the UDP link; PSK Reporter doesn't say what a station was doing.

**Colours** (*new in v2.5.6-pre52*): click **Colours** at the top to change the colour of any kind of spot. Your colours are kept in that browser. **Standard colours** puts them back. All six colours are always listed. The four for what decoded stations are doing (calling CQ, calling you, in a QSO, sent 73) only show on the map when your callsign comes from WSJT-X; until then the box says so. The standard colours were picked to stay apart for people with red-green or blue-yellow colour blindness, as well as for normal sight.

**Calling a station** (*new in v2.5.6-pre52*): **double-click** a station you decoded, on the map or in the list, to call it straight away. A single click opens its popup with a **Call** button, which does the same. Either way, it does the same as double-clicking that station's last decode in WSJT-X's Band Activity: WSJT-X sets up the QSO and, if **Enable Tx** is on (or its settings turn it on), **starts transmitting** on the next period. If the station is **In QSO**, the button says "Call anyway": it's better manners to wait for its 73. A double-click calls an In QSO station too, so check its colour first. WSJT-X can answer only a decode still in its Band Activity window, and YWC won't send a call for a decode older than 30 minutes. If WSJT-X doesn't start calling, double-click the station in WSJT-X instead. Stations seen only through PSK Reporter have no Call button.

**Propagation and Lookup on the map** (*new in v2.5.7-pre6*): **Propagation** and **Lookup** at the top open those pages ([9.7](#97-propagation), [9.8](#98-callsign-lookup)) in a panel over the map, so they no longer need windows of their own. Drag a panel by its title to move it, and drag its bottom right corner to resize it. **Close** hides it. **Pop out** moves it to a window of its own, for another monitor; **Back to Spot Map** in that window puts it back in the panel. The page remembers which panels were open and where.

**Station details** (*new in v2.5.7-pre6*): **right-click** a station, on the map, in the list or in Best DX, and the **Lookup** panel opens with that station looked up: name, QTH, grid, distance and beam heading. If Lookup is popped out, its window looks the station up and comes to the front.

**Rotator setup** (*new in v2.5.7-pre6*): **Rotator setup** at the top opens the **Rotator** tab of Settings, to choose the rotator's COM port ([9.10](#910-rotator)). Once a rotator is set up, click a station for the **Turn rotator** buttons.

**Notes:**

- **History:** when the page opens it loads the last 24 hours. PSK Reporter allows one query about every 5 minutes, so "heard me" loads at once and "I heard" about 5½ minutes later.
- The page needs the internet for the map and the spots. It never touches the radio itself. The **Call** button asks WSJT-X to answer a station, and WSJT-X may then transmit.
- Data from PSK Reporter by Philip Gladstone. Live spots come from mqtt.pskreporter.info, run by Tom Fanning M0LTE.

### 9.7 Propagation

*New in v2.5.7-pre5.*

The Propagation page shows the solar and band-condition figures from N0NBH's free feed at [hamqsl.com](https://www.hamqsl.com/solar.html), the numbers behind the familiar solar banner. It is made for a second monitor or a quick look. Open it from **Propagation** at the top of the **Spot Map** ([9.6](#96-spot-map-psk-reporter)); it opens in a panel over the map, and **Pop out** moves it to a window of its own. (*v2.5.7-pre6: it is no longer in the Radio page menu or the Classic menu bar.*)

**The figures table** shows each figure, its value now, and a few words on what it means:

- **Solar flux (SFI)**: higher is better for the high bands. Under 80, 10 m and 12 m are mostly closed; over 170, 10 m and even 6 m F2 are possible.
- **K index** and **A index**: how disturbed the Earth's magnetic field is. Low is quiet; a K of 5 or more is a storm (G1 to G5), which hurts HF, especially on polar paths.
- **X-ray**: the sun's X-ray class. An M or X flare can black out HF on the daylit side for minutes to hours.
- **Sunspots**, **Solar wind** (km/s), **Bz** (nT; strongly southward, below −5, makes storms likelier) and **Noise** (N0NBH's estimate of the band noise, in S units).
- **MUF**, when the feed has a figure.

**HF band conditions** gives N0NBH's Good, Fair or Poor for each group of bands, by day and by night. **VHF** says whether aurora or sporadic E is open. These are N0NBH's estimate for the whole world, not for your path, so treat them as a guide. The words are always written out as well as coloured.

**How fresh it is:** the line under the title gives the time N0NBH updated the figures and when YWC fetched them. N0NBH updates the feed every few hours. YWC fetches it at most once an hour, however many windows are open, and the page checks for new figures every 15 minutes. **Refresh** at the bottom asks again straight away, but you still get the hour-old copy until the hour is up.

**Notes:**

- The PC running YWC needs the internet. If it can't reach hamqsl.com, the page says so, keeps showing the last figures it had, and tries again.
- The page never touches the radio.
- Figures by Paul Herrman N0NBH, hamqsl.com.

### 9.8 Callsign Lookup

*New in v2.5.7-pre5.*

The Callsign Lookup page tells you who a station is and where to point the beam. Open it from **Lookup** at the top of the **Spot Map** ([9.6](#96-spot-map-psk-reporter)); it opens in a panel over the map, and **Pop out** moves it to a window of its own. **Right-click** a station on the Spot Map to look it up straight away. (*v2.5.7-pre6: it is no longer in the Radio page menu or the Classic menu bar.*)

Type a callsign and press **Look up** (or Enter). You always get, with no account and no internet:

- the **country**, from the callsign's prefix (AD1C's cty.dat, the same table the Spot Map uses);
- the **distance** and the **beam heading**, short path and long path, from your grid square.

With a callbook set up you also get the operator's **name**, **QTH**, state and county, **grid square**, **CQ and ITU zones**, **QSL via**, and whether they use **LoTW** and **eQSL**. The distance and heading then use the station's own grid instead of the middle of its country, and the page says which it used. Street addresses, e-mail addresses and photos are left out on purpose.

The last ten callsigns you looked up are listed under the box; click one to look it up again. Another page can open a lookup straight away with `/lookup?call=G4ABC`.

**Setting up a callbook:** open **Callbook login** at the bottom of the page. Choose **HamQTH** or **QRZ.com**, type your user name and password for that site, and press **Save and test**. The page says whether the callbook accepted the login.

- **HamQTH** is free: sign up at [hamqth.com](https://www.hamqth.com/).
- **QRZ.com** gives the full record only with its XML Logbook Data subscription. Without one it gives only the name and country, and the page says so.
- To change only the callbook or the user name, leave the password blank: the saved one is kept for the same callbook and user. Choose **None** to stop using a callbook; that forgets the login.

**Your grid** (also under **Callbook login**) is where the distance and heading are measured from. If you leave it blank, YWC uses the grid from WSJT-X if it is running, or the station you typed on the Spot Map.

**Notes:**

- The login is kept on this PC in a file of its own (callsign-lookup.json in YWC's settings folder) and is only ever sent to the callbook you chose. The page never shows the password again.
- Each answer is kept for a day, so looking the same station up twice asks the callbook once. YWC asks the callbook one question at a time.
- If the PC can't reach the callbook, the page says so and still shows the country, distance and heading.
- The page never touches the radio.

### 9.9 QSO Recorder

*New in v2.5.7-pre5.*

The QSO Recorder records what the radio receives to .wav files on this PC. Open it from **QSO Recorder** in the Radio page menu (under **RECEIVE**), or **Recorder** in the Classic page's menu bar; it opens in a new window.

Type the other station's call in **Their call** if you like, and press **Record**. The page shows the time so far and the received audio level. Press **Stop** when the QSO is over.

- The level bar should sit in the middle, marked **good**. **quiet** or **no audio** means the radio's USB audio level is too low or the audio isn't reaching the PC; **clipping** means it is too loud. The radio's USB audio output level sets it, the same level WSJT-X uses.
- It records the radio's USB audio, so like the Audio Waterfall it needs the radio's **RX device** set in Settings > Remote Audio ([§6.8](#68-remote-audio)). If it isn't, the page says so when you press Record. The Audio Waterfall and WSJT-X can run while you record.
- It records only what you receive, never your own transmit audio.

Each file is named from when it started, the frequency, the mode and the call, for example `2026-12-03_143205Z_14.205MHz_USB_G4ABC.wav`. A call with a slash is saved with a dash (EA8-G4ABC), because file names can't hold a slash.

Your recordings are listed under the Record button, newest first. Play one in the page, **Download** it, or **Delete** it: click **Delete**, then click again within four seconds to make sure. The recording in progress can be played but not deleted.

**Notes:**

- The files are in **Music\Yaesu Web Control Recordings**, shown at the bottom of the page. They stay on this PC.
- A recording stops by itself after 2 hours, or if the disk fills.
- When the folder passes 5 GB, YWC deletes the oldest recordings when you start a new one. Move any you want to keep somewhere else.
- The files are mono, 48 kHz, 16-bit: about 5.5 MB a minute.
- Another page can fill in the call with `/recorder?call=G4ABC`.

### 9.10 Rotator

*New in v2.5.7-pre5. Tested by Rick W2JAZ on a Yaesu G-800DXA (2026-12-06).*

The Rotator page shows where your beam points and turns it, through a **Yaesu GS-232A or GS-232B** rotator controller on a COM port, or a box that copies one (ERC and many other rotator interfaces). Open it from **Rotator** in the Radio page menu (under **SETUP**, *moved in v2.5.7-pre6*), or **Rotator** in the Classic page's menu bar; it opens in a new window.

**Setting it up:** open **Settings** and its **Rotator** tab (*new in v2.5.7-pre6*), or press **Rotator setup** on the Spot Map, or the **Settings, Rotator** link under **Setup** on the Rotator page. Choose the controller's **COM port** and **baud rate** (GS-232 is usually 9600) and press **Save rotator port**. It saves at once; you don't need **Save Settings**. Close PSTRotator, HRD Rotator or any other program using that port first. The radio's own CAT port is greyed out and can't be chosen. Then type **Your grid** under **Setup** on the Rotator page, for headings to a callsign; it is shared with the Callsign Lookup page.

Saving only reads the heading. **The rotator turns only when you press a Turn button**, or when you call a station with **Turn the beam when I call a station** ticked (below).

- The compass shows the beam heading as a white needle, and where it is turning to as a dashed orange line. The heading is read once a second.
- **Turn to**: type a bearing (0-359, or a compass point such as NE) and press **Turn**, or press one of the eight compass point buttons.
- **STOP** (or the Esc key anywhere on the page) stops the rotator at once.
- **Point at a station**: type a callsign and press **Find heading**. The page shows the country and distance, and two buttons: **short path** and **long path**. Press one to turn. With a callbook set up ([§9.8](#98-callsign-lookup)) the heading uses the station's own grid; without one, the middle of its country.

Once a rotator is set up:

- The Callsign Lookup page has **Turn rotator** and **Long path** buttons on each result.
- Each DX spot in the DX Spots list has a small compass button beside the callsign. It opens the Rotator page with that station's headings; press short or long path there to turn.
- On the **Spot Map**, click a station's dot for **Turn rotator** and **Long path** buttons. Its hover text shows the beam heading, short and long path, with or without a rotator.
- Click any empty part of the Spot Map for the same buttons, with the heading to that spot on the map. Use it for a station that isn't on the map, or to aim at the right part of a big country when a station only has an approximate position (a dashed ring).
- **Turn the beam when I call a station** *(new in v2.5.7-pre8)*: a tick box in **Settings, Rotator**, off by default. When it's ticked, calling a station from the Spot Map (a double-click on the map or in the list, or the popup's **Call** button) turns the beam to the short-path heading once the call has gone to WSJT-X. The status line says "Turning the beam to N° X." A single click never turns it.

**Notes:**

- YWC sends only three GS-232 commands: **C** (read the heading), **M** (turn to a heading) and **S** (stop).
- The port and baud rate are kept in rotator.json in YWC's settings folder. Choose **None** to turn rotator control off and free the port.
- *(New in v2.5.7-pre18)* YWC's log says when the controller stops answering or the port can't be opened, and when it answers again. If the Rotator page stops showing a heading, look there: usually another program (ACL's rotor control, HRD Rotator, PSTRotator) has taken the COM port.
- If the controller doesn't answer, the page says so: check it is switched on, the cable, and the baud rate.
- On a 450° rotator, a heading in the overlap is shown as the compass heading it points at.
- Another page can open the Rotator page for a station with `/rotator?call=G4ABC`. It shows the headings; it never turns by itself.

### 9.11 Ham Radio Deluxe Logbook

*New in v2.5.7-pre14, for testing. Off unless you turn it on.*

HRD Logbook doesn't talk to the radio itself: it asks **HRD Rig Control**, through Rig Control's network port (7809). Rig Control needs the radio's COM port, and Yaesu Web Control already has it. So Yaesu Web Control can answer on that port in Rig Control's place. HRD Logbook then shows the radio's frequency and mode, and a spot you double-click in its DX cluster pane tunes the radio. No port splitter or virtual COM port is needed, and Rig Control isn't used.

**In Yaesu Web Control:** open **Settings**, then **Ham Radio Deluxe Logbook**. Tick **Turn on the port for HRD Logbook** and click **Save Settings**. The port is **7809**, Rig Control's own, unless you change it. It starts within a few seconds, with no restart. You can also tick it in the setup wizard, on the **A logging program** page.

**In HRD:** close HRD Rig Control (it would take port 7809 first, and the YWC log then says the port is busy). Start Yaesu Web Control, then HRD Logbook. Logbook looks for Rig Control on this PC, at `localhost` port 7809, and finds Yaesu Web Control there. These are Logbook's defaults, on the **Connection** tab of its Radio pane settings (Address `localhost`, Port 7809, **Automatically connect** ticked). If Logbook doesn't connect, check those three.

**What HRD Logbook can do through this port:**

- Read the radio's name, VFO A and B frequencies and mode.
- Set the frequency (a clicked spot) and the mode.

That's all. The port has no buttons, sliders or transmit: if HRD asks to press a button (TX, Tune or anything else), it's refused and the log says so. Anything else it asks that Yaesu Web Control doesn't know gets an empty answer, and the log lists each one once. If something you expect doesn't work, send the log so the missing command can be added.

**Logging WSJT-X contacts in HRD Logbook:** WSJT-X keeps using Yaesu Web Control's rigctld port ([§9.1](#91-wsjt-x)) for the radio. For logging, HRD Logbook can take WSJT-X's logged contacts over UDP:

1. In WSJT-X, **File, Settings, Reporting**, under **Secondary UDP Server**, tick **Enable logged contact ADIF broadcast**, server `127.0.0.1`, port `2333`.
2. In HRD Logbook, open its **QSO Forwarding** settings and, under **UDP Receive**, tick the N1MM Logger+ broadcasts option on port `2333`.

That route doesn't involve Yaesu Web Control at all.

**Notes:**

- **HRD Logbook on another PC:** tick **Allow HRD Logbook on another PC**, and in Logbook use this PC's address instead of `localhost`. Leave it off otherwise.
- The five-byte CAT radios (FT-847, FT-817, FT-818, FT-857, FT-897) work too: Yaesu Web Control translates for them, as it does for WSJT-X.
- Other programs that speak HRD's protocol may connect too, with the same limits: frequency and mode only.

### 9.12 N3FJP Amateur Contact Log

*New in v2.5.7-pre15, for testing. Off unless you turn it on.*

N3FJP's Amateur Contact Log (ACL) talks to a radio only through a COM port, which Yaesu Web Control already has. But ACL also has a TCP API, and a program connected to it can tell ACL the radio's frequency and mode as if ACL had read them itself. Yaesu Web Control does that. ACL then shows the radio's frequency, band and mode, and a DX spot you click in ACL tunes the radio. N3FJP's contest loggers have the same API, so they should work the same way.

**In N3FJP:** open **Settings, Application Program Interface** and tick **TCP API Enabled** (top half of the form). Its port is **1100** unless you change it. Leave ACL's own rig interface off: it would try to open the radio's COM port.

**In Yaesu Web Control:** open **Settings**, then **N3FJP Amateur Contact Log**. Tick **Connect to N3FJP** and click **Save Settings**. The address is `127.0.0.1` (ACL on this PC) and the port 1100. You can also tick it in the setup wizard, on the **A logging program** page. Start the two in either order: while ACL is closed, Yaesu Web Control tries again every few seconds, and the Settings section shows whether it's connected.

**What goes each way:**

- To ACL: VFO A's frequency and mode, at once when either changes, and again every 10 seconds. Modes go as ACL names them: USB, LSB, CW, AM, FM, RTTY, and DIG for the DATA modes and PSK.
- From ACL: a frequency, when you click a spot or type a frequency. Yaesu Web Control tunes VFO A there. The mode isn't changed.
- To ACL's log: each QSO you log in WSJT-X *(new in v2.5.7-pre18)*. WSJT-X sends its logged QSOs to YWC over UDP (the Reporting tab settings in [§9.1](#91-wsjt-x)), and YWC adds each one to ACL's log, which shows it in the recent contacts. On by default: untick **Send WSJT-X QSOs to N3FJP** if JTAlert, GridTracker or another program already logs them, or each QSO goes in twice. The log says "sent the WSJT-X QSO with ..." for each one.

That's all. Nothing from ACL can transmit or change any other setting. Everything else ACL sends is written to the log, once of each kind, so if something you expect doesn't work, send the log.

**Notes:**

- **ACL on another PC:** put that PC's address in **N3FJP's address**. ACL is the server here, so nothing needs opening on this PC.
- WSJT-X can keep using the rigctld port ([§9.1](#91-wsjt-x)) at the same time.

### 9.13 DXLab DXKeeper

*(new in v2.5.7-pre19)*

DXLab's logger, DXKeeper, normally gets WSJT-X's QSOs through JTAlert or by listening to WSJT-X itself. YWC is the program listening to WSJT-X ([§9.1](#91-wsjt-x)), so YWC passes each QSO you log in WSJT-X on to DXKeeper. It uses DXKeeper's documented TCP port, the same way JTAlert and other programs log to it. DXKeeper fills in what WSJT-X doesn't send (country, zones, name) as it does for a QSO you type in its Capture window, and uploads it to LoTW, eQSL, Club Log or QRZ if DXKeeper is set to.

**In DXKeeper:** open **Configuration, Defaults** and look at the **Network Service** panel. DXKeeper listens on the base port + 1, so **52001** with the default base port 52000. Nothing needs turning on there.

**In Yaesu Web Control:** open **Settings**, then **DXLab DXKeeper**. Tick **Send WSJT-X QSOs to DXKeeper** and click **Save Settings**. The address is `127.0.0.1` (DXKeeper on this PC) and the port 52001; if you changed DXLab's base port, use that + 1. You can also tick it in the setup wizard, on the **A logging program** page.

Start the two in either order. If DXKeeper is closed when a QSO arrives, YWC keeps it (up to 50) and tries again every few seconds, and the Settings section says so. Each QSO logged writes "logged the WSJT-X QSO with ..." to the log.

**What this doesn't do:** DXKeeper and SpotCollector get the radio's frequency and mode from DXLab Commander, and a spot clicked in SpotCollector tunes the radio through Commander. YWC can't stand in for Commander yet, so those don't work with YWC holding the radio's COM port. Logging does.

**Notes:**

- Untick it if JTAlert, GridTracker or another program already logs your WSJT-X QSOs to DXKeeper, or each QSO goes in twice.
- **DXKeeper on another PC:** put that PC's address in **DXKeeper's address**. DXKeeper is the server, so nothing needs opening on this PC.

---

## 10. Meter Calibration

The calibration page lets you adjust the scale of each meter gauge to match your radio's actual output. This is useful if the meter readings seem inaccurate.

Open calibration from **Settings**: **Meter Calibration** is a tile on the **Overview** tab of the Settings window.

![The Meter Calibration page — one panel per meter, each with its table of raw-to-display calibration points](pictures/Calibration.png)

**How calibration works:**

Each meter has a table of calibration points. Each point maps a **raw value** (the number the radio sends) to a **display value** (what is shown on the gauge).

For example, the S-meter might have points like:
- Raw 0 → S0
- Raw 120 → S9
- Raw 200 → S9+20dB

The gauge interpolates between points to produce smooth readings.

> **Important — where each number comes from.** The gauges and value badges on the calibration page (the needle, the **Power Out X.XW** badge, the S-unit label, and so on) are the app's *output*: it produces them by running the raw value through the **current** calibration curve. They are **not** the numbers you record. To make a calibration point you pair two things:
>
> - the **raw value** — read from the **`Raw:`** indicator on the page (the number the radio sends, before any calibration); and
> - the **true value** — read from the **radio's own meter or display** (or an external reference, such as a wattmeter into a dummy load).
>
> Copying the page's own gauge reading back into the table calibrates the app against itself and achieves nothing. Always take the true value from the radio, never from YWC's gauge.

**Editing calibration:**

1. To add a point: click **Add Point**, then enter the raw and display values.
2. To delete a point: click the **×** button next to it.
3. To test: click the **TX** button on the calibration page to transmit a test signal and watch the meters respond in real time.
4. Click **Save Calibration** when finished.
5. Click **Reload From File** to discard unsaved changes.

Calibration is saved to `%APPDATA%\MM5AGM\Yaesu Web Control\calibration.user.json`.

**Per-model defaults (v2.3.0 and later):** YWC now ships separate default calibration tables for each supported radio (`calibration.default.FTdx101MP.json`, `…FTdx10.json`, etc.) in the installation folder. On first launch your `calibration.user.json` is created by copying the default for whichever radio you have configured. As of v2.3.0 the only model with measured calibration data is the FTdx101MP; the other models ship with placeholder copies of that table. If you calibrate your own radio (especially S-Meter) and would like to help, please share your `calibration.user.json` on [Discussion #30](https://github.com/mm5agm/Yaesu_Web_Control/discussions/30) — submissions are averaged and shipped as proper per-model defaults in future releases.

> **Changing radio model later:** if you switch to a different radio in Settings, your existing calibration is **not** automatically reset to the new model's defaults — your custom values stay in place. If you want a fresh start tuned for the new radio, open the **Meter Calibration** page and click the **Reset to Defaults** button. It rebuilds your calibration from the shipped defaults for whichever radio you currently have configured.

### 10.1 Calibrating the S-Meter (receive)

The shipped default is measured on a specific FTdx101MP. Your individual radio may differ by 1–3 S-units. Here is how to calibrate it against your own rig without needing test equipment.

**Before you start — three things to check:**

1. **RF/SQL knob mode must be set to "RF" — not "SQL".** On the FTdx101MP/D, the dual-purpose RF/SQL knob can be switched to act as either RF Gain or Squelch. The S-meter responds to **RF Gain** (which actually attenuates the received signal); it does NOT respond to SQL (which only changes the audio-gating threshold). Many Yaesus briefly show the squelch level on the meter while you turn it in SQL mode — that looks like an S-meter change but isn't. **If you try to calibrate with the knob in SQL mode, YWC's reading will not match the rig's display and the calibration will be wrong.**

    Check or change the mode: **FUNC → OPERATION SETTING → GENERAL → RF/SQL VR → "RF"** (this is the default). The setting is shared between MAIN and SUB bands.

2. **Use the correct knob.** The FTdx101MP/D has **two** concentric RF/SQL knobs — one for MAIN, one for SUB. On the FTdx101MP, the **MAIN AF/RF-SQL knob is the LOWER of the two** stacked knobs on the front panel; the SUB AF/RF-SQL knob is above it. The OUTER ring is RF/SQL; the inner knob is AF (audio level). YWC's VFO A reads the MAIN band's S-meter (`SM0;` CAT query) — so for calibrating the VFO A gauge, you must turn the **lower outer ring** on the FTdx101MP.

3. **Provide a steady signal.** Easiest: connect a **dummy load** to the antenna socket — the receiver picks up internal background noise which is stable and predictable. Alternatively, tune to a strong stable broadcast station or beacon.

**The procedure:**

1. Open the **Meter Calibration** page on YWC. Watch the **Raw** indicator above the S-Meter row — it updates live.
2. Turn the MAIN RF/SQL knob (outer ring of the lower knob on the FTdx101MP) **fully clockwise** — maximum RF gain. The rig's S-meter will read its highest value with this signal source. Note the YWC Raw value and the S-unit the rig is showing. Click **Edit** on the matching row in the calibration table (or **Add Point** if no row matches) and enter the raw value alongside the S-unit the rig displays.
3. **Slowly turn the knob anti-clockwise.** Both the rig's S-meter AND YWC's Raw value will drop together — that's RF Gain actually attenuating the signal in the RF/IF stages, not just changing what's shown.
4. When the rig's S-meter reaches each labelled S-unit boundary (S9 → S7 → S5 → S3 → S1 → S0), pause and update the corresponding row in the calibration table with the YWC Raw value at that point.
5. Repeat down to S0 (or as far as the knob will go).
6. Click **Save Calibration**.
7. **Look at the gauge.** The needle should now move to the correct S-unit position as you adjust the signal. Walk the knob through one more time to verify YWC tracks the rig at each S-unit.
8. After you're finished, return the knob to fully clockwise (max RF gain) for normal listening.

**Sharing your data.** If your calibration result is meaningfully different from the shipped default — especially for any radio model other than FTdx101MP — please copy your `calibration.user.json` to [Discussion #30](https://github.com/mm5agm/Yaesu_Web_Control/discussions/30). Multiple submissions per model are averaged into improved shipped defaults in future releases.

### 10.2 Calibrating the Power meter (transmit)

The power meter on YWC reads the radio's transmitted RF power. To calibrate it, you transmit at known power levels and record the raw values YWC sees.

![The Power panel on the Meter Calibration page, annotated. The "Power Out" badge (ringed in red and struck through) is the app's computed result — do not read it. Read the green-ringed live Raw indicator instead — a whole number that only moves while transmitting — type it into the Raw Value column, and put the watts your radio's own meter shows in the Radio Value column.](pictures/Calibration-Power-Annotated.png)

**Before you start:**

- Have a **dummy load** connected — not an antenna, since you'll be transmitting briefly at various power levels.
- Decide the band and mode you want to calibrate on — CW gives the cleanest carrier for short test transmits; SSB into a dummy load with mic gain low also works.

**The procedure:**

1. Open the **Meter Calibration** page on YWC. The Power row's **Raw** indicator (just above the Raw Value column) updates only during transmit, and is always a **whole number**.
2. Set the radio's RF Power to a low value (e.g. 5 W) via the radio's RF POWER control or YWC's slider.
3. Press the PTT or use YWC's TX button briefly — long enough for the meter to stabilise (about a second).
4. Note the whole-number **Raw** value YWC shows. Release PTT. In the calibration table, type that number into the **Raw Value** box and the known power into the **Radio Value** box (for example `Raw Value = 78`, `Radio Value = 25`).
5. Increase RF Power to the next test point (e.g. 25 W → 50 W → 100 W → max for your radio).
6. Repeat brief transmits at each level and record the raw values.
7. Click **Save Calibration**.

> **Get the two columns the right way round.** The **Raw Value** is the whole number YWC reports; the **Radio Value** is the watts you set on the rig. Don't put watts in the Raw box.
>
> **Every higher power must give a higher Raw.** More output always drives the meter reading up, so your raw numbers must *increase* with the power. If 25 W ever shows a *lower* raw than 10 W, two readings have got crossed — redo that pair. This is the single most common power-calibration mistake, and it makes the gauge read backwards.

For a quick sanity check after saving: transmit at a known power and watch YWC's power gauge — the needle should sit on the correct watts label.

### 10.3 Other meters

The same general approach applies to other meters (ALC, SWR, Compression, IDD, VPA, TPA), but the techniques differ:

- **SWR**: vary the antenna mismatch in known steps (a known-load or a controllable mismatch box).
- **ALC**: speak into the mic and adjust MIC GAIN to walk the ALC reading through known points.
- **Compression**: enable Speech Processor and walk PROC LEVEL.
- **IDD / VPA**: drain current and PA voltage vary with RF power output and band — calibrate alongside Power.
- **TPA**: temperature rises during sustained transmit; calibrate at known temperatures from the radio's display.

These are lower-priority for most users than the S-Meter and Power calibrations.

---

## 11. Diagnostics

Open the Diagnostics page from **Settings**: it is a tile on the window's **Overview** tab. It is primarily used when something is not working as expected.

**PC and YWC load** — the panel near the top of the page, always visible. **PC** is how busy the whole computer is, and **YWC** is YWC's own share. **Wait** is how long YWC's work waits for its turn to run: a few milliseconds is normal. Over 2 seconds means YWC isn't getting time to run, and pages freeze, even though the radio and the cable are fine. Underneath is a list of every freeze, busy spell (the PC over 90% for 10 seconds) and sleep since YWC started, with the time of each, and every time YWC's meter poll got stuck. **If YWC froze or went slow, click Copy to clipboard and paste it into the GitHub issue or discussion.** The same lines are in the log.

**COM Ports button** — Opens a list of all serial ports currently detected on your PC. Use this if you are unsure which port the radio is connected to.

**CAT Status JSON button** — Opens a live JSON view of every radio parameter the app knows about. Useful when reporting a bug.

**Live Meter Readings table** — Shows the most recent raw value (0–255) received from the radio for each meter, alongside the CAT command used to request it and the time it was last updated. Rows flash yellow when a new value arrives. High SWR raw values are highlighted in orange.

**SignalR Event Log** — A scrolling log of every radio state update received over the websocket connection, with millisecond timestamps. Use the filter dropdown to narrow the log to a single property (e.g., SWR, Power, S-Meter). The **Pause** button freezes the log so you can read it; **Clear** empties it; **Save…** downloads the current log as a text file.

**About-page Diagnostics block** — the **About** page in the navigation bar has a separate Diagnostics block with a one-click **Copy diagnostics** button. The block lists YWC version, radio model, COM port, browser, .NET runtime, operating system, and (from v2.3.7) the **CPU model + logical core count** and **total physical memory** of the host PC. Paste the block when reporting a bug so it's clear whether you're running on hardware that can comfortably drive two SDRs + radio polling + spectrum render or whether resource pressure might be a factor.

### 11.1 The log file, and sending me one

YWC keeps a log of what it did, one file per day, rolling daily and keeping the last seven days. On Windows that is `%APPDATA%\MM5AGM\Yaesu Web Control\logs\ywc-YYYYMMDD.log`; §14.1 lists the macOS, Linux and Docker paths.

**It is always on, and I would ask you not to turn it off.** The faults that are hardest to fix are the intermittent ones — the app hangs at "Initializing" one morning in twenty, and by the time you tell me the moment has passed. A log that is already running is the only thing that catches those. It is deliberately modest: startup, the radio connection, band and mode changes, warnings and errors, at roughly a megabyte a day.

**Sending me a log.** Rather than hunting through the folder, use the buttons at the top of the Diagnostics page:

1. Click **Start fresh test log**. This drops a marker in the file — it does not erase anything.
2. Do the thing that goes wrong.
3. Click **Download test log**. You get only the lines since the marker, which is usually a page or two rather than a hundred thousand lines.
4. Drag the downloaded file straight into the GitHub issue or discussion.

If you want the lot instead, there is a **Download the full log** link beside those buttons.

**Detailed logging.** Settings has a **Detailed logging (for bug reports)** switch, off by default. Turning it on adds every CAT command sent, every reply received, each saved state and each status poll — tens of thousands of extra lines a day. For most problems the normal log is enough and the extra volume only makes the interesting line harder to find, so **please only turn it on if I've asked you to.**

Three things worth knowing about it:

- **It takes effect immediately**, with no restart. That is deliberate — if restarting were needed, the restart would often clear the very state that caused the problem.
- **It writes to its own file**, `ywc-detail-YYYYMMDD.log`, alongside the normal one. Your ordinary log carries on unchanged, so switching this on can never bury or shorten the history that might explain a problem you hit last week. **Download test log** hands you the detailed file automatically while the setting is on, so you do not have to pick.
- **Turn it off again when you're done**, but nothing breaks if you forget. The detailed file is capped and rolls rather than filling your disk. It is written fast — on a busy radio it can be a hundred times the size of the normal log — so there is no point leaving it running for days.

The natural order is: switch **Detailed logging** on in Settings → go to Diagnostics → **Start fresh test log** → reproduce the fault → **Download test log** → switch detailed logging back off.

---

## 12. Using the App on a Tablet or Phone

The app is designed to work well on tablets and phones.

1. Make sure the **Network Interface** in Settings is set to `0.0.0.0 (all interfaces)`.
2. Note the network URL shown on the Settings page (e.g., `http://192.168.1.42:8080`).
3. Open that URL in the browser on your tablet or phone.
4. For the best experience on a tablet, use the browser's **Add to Home Screen** option to create a shortcut.

**Touch-friendly frequency tuning:**

On touch devices, tap a digit in the frequency display to select it (it highlights). Two buttons appear — **▲** (increase) and **▼** (decrease) — which you can tap to adjust that digit.

---

## 13. Keyboard Shortcuts

Press **?** (**Shift+/**) or **h** on the main control panel to open an in-app dialog that lists every live shortcut. The same table is summarised below. A keyboard-icon button in the top bar (tooltip: *Keyboard shortcuts (?)*) opens that dialog as well.

While the help dialog is open, **↑ / ↓** (and Page Up / Page Down) scroll the list — they do not tune or IF-shift. The Spectrum / Scope section shows a two-column table (SDR vs Radio Scope) and highlights which target **z / w / s** currently drive; press **t** there (or the top-bar **Keys → SDR** / **Keys → Scope** button) to switch — the button flashes briefly so the change is easy to see.

Shortcuts apply on the **Index** (main control) page. They are **ignored while typing** in a text field, select box, the CW Send line, a DX Watch input, memory prompts, or while the on-screen frequency keypad is open. Browser chords such as **Ctrl/⌘+F** (find) are never captured. Some OS or GPU overlays can still steal keys (especially Ctrl chords); YWC therefore avoids Ctrl for primary shortcuts.

**Active VFO.** Most shortcuts act on the active / operating VFO (MAIN/SUB on dual-receiver radios, or the RX selector on single-receiver radios). **g** opens frequency entry for that VFO.

### 13.1 Global navigation shortcuts

| Key | Action |
|---|---|
| **?** (**Shift+/**) / **h** | Open / close the keyboard shortcuts help dialog |
| **Esc** | Close the help dialog; also closes other panels (frequency keypad, Memories, …) and exits full-screen |
| **g** | Open the on-screen frequency keypad for the active VFO |
| **j** / **←** | Frequency step down (100 Hz) |
| **i** / **→** | Frequency step up (100 Hz) |
| **Shift** + j/i/←/→ | Step ×10 (1 kHz) |
| **Alt** + j/i/←/→ | Step ×100 (10 kHz) |
| **[** / **]** | Step 1 Hz |
| **Shift** + **[** / **]** | Step 50 Hz |
| **Shift+Alt** + **j** / **i** | Jump to the previous / next DX spot on the spectrum overlay |
| **m** | Open / focus the Memories panel |
| **n** | Toggle active VFO (A ↔ B) |
| **N** | Copy VFO A → B (A = B) |
| **b** / **B** | Previous / next amateur band |
| **x** | Show / hide the VFO B panel |
| **y** | Show / hide the S-meter history strip |
| **f** / **F** | Enter full-screen mode |
| **D** | Toggle the DX Spots list |
| **@** | Open the DX Watch dialog |
| **R** | Show / scroll to the Radio Display panel (when configured) |
| **r** | Start / stop Remote Audio |

**Arrow keys and the frequency display.** When a VFO frequency display has keyboard focus, **← → ↑ ↓** and **PageUp/PageDown** keep their digit-editing behaviour (see §13.4). Global tune / IF-shift shortcuts do not override that focused editor. Left/Right also stay with the band button group when that group has focus.

### 13.2 Mode and passband

| Key | Action |
|---|---|
| **l** | LSB |
| **u** | USB |
| **c** | CW-U |
| **C** or **Alt+c** | CW-L |
| **a** | AM |
| **A** or **Alt+a** | AM-N |
| **q** | FM |
| **Q** or **Alt+q** | FM-N |
| **d** | DATA-U |
| **Alt+d** | DATA-L |
| **p** | Narrow IF width (previous step in the dropdown) |
| **P** | Widen IF width (next step) |
| **/** (unshifted) | Restore default IF width |
| **↑** / **↓** | IF Shift ±20 Hz (when the frequency display is not focused) |
| **Shift** + ↑/↓ | IF Shift ±100 Hz |

FM uses **q** (not **f**) so full-screen can keep the existing **f** / **F** binding. Modes that are not in the radio's mode list are announced as unavailable.

### 13.3 Spectrum, Radio Scope, and remote audio (conditional)

**Display target.** The span / range / hold keys (**z**, **w**, **s**, and friends) act on either the **SDR spectrum** panel or the **Radio Scope** CAT controls — whichever is the current target. Press **t** (or the top-bar **Keys → SDR** / **Keys → Scope** button) to switch. The choice is remembered in the browser. If only one of the two is available, that one is used automatically (for example Radio Scope on a CAT-only host, or SDR when the radio has no CAT scope).

| Key | Action | When |
|---|---|---|
| **t** | Toggle z/w/s target between SDR spectrum and Radio Scope | Both available |
| **z** / **Z** | Zoom in / out (narrower / wider span) | Active display target |
| **Alt+z** / **Alt+Z** | Jump to narrowest / widest span | Active display target |
| **<** / **>** (**Shift+,** / **Shift+.**) | Wider / narrower span | Active display target |
| **w** / **W** | SDR: vertical range −/+ 1 dB. Radio Scope: smaller / larger spectrum pane (L → N → S) | Active display target |
| **Alt+w** / **Alt+W** | SDR: range −/+ 10 dB. Radio Scope: smallest / largest pane | Active display target |
| **o** / **O** | Radio Scope reference level −/+ 1 dB | Radio Scope target |
| **Alt+o** / **Alt+O** | Radio Scope reference level −/+ 10 dB | Radio Scope target |
| **s** | Toggle Hold (freeze / live) | Active display target |
| **S** | SDR: reset range to 60 dB. Radio Scope: reset reference level to 0 dB | Active display target |
| **v** / **V** | Remote Audio RX gain −/+ | Remote Audio controls present |
| **Shift+M** | Mute / unmute Remote Audio RX | Remote Audio controls present |

The optional **TX keyboard shortcut** in Settings (often Space) is unchanged — mute no longer uses Space. With Caps Lock on, bare **m** still opens Memories; mute stays **Shift+M**.

### 13.4 Frequency display — digit editing

Every VFO frequency display is a "digit-pickable" control. You select a digit (it highlights yellow), then step it up or down. Three input methods reach the same set of actions, so pick whichever suits you:

| Input | Action | What happens |
|---|---|---|
| **Click** a digit | Select | That digit highlights yellow. The next step / arrow / button action acts on it, and that digit also becomes the spectrum mouse-wheel tuning step for this VFO (§5.4). |
| **Mouse wheel** over a digit | Select + step | Wheels up = +1, wheels down = −1 on the digit under the cursor. |
| **Tab** into the freq display | Focus the display | A blue outline appears around the whole display. Now the keyboard keys below act on it. |
| **ArrowUp** / **ArrowDown** | Step selected digit by ±1 | If no digit is currently highlighted, the first press just highlights the kHz digit (4th from the right) — a second press then steps it. This avoids accidentally changing a digit you can't see is selected. |
| **PageUp** / **PageDown** | Step selected digit by ±10 | Carries propagate up — "9 + 1" rolls over into the next digit left. |
| **ArrowLeft** / **ArrowRight** | Move the selection cursor | Highlights the digit to the left / right. Does not change the frequency. |
| **Home** | Jump to the most-significant digit | Selection moves to the **leftmost** digit (tens of MHz). |
| **End** | Jump to the least-significant digit | Selection moves to the **rightmost** digit (Hz). |
| **▲ / ▼** buttons | Step the selected digit by ±1 | Only visible if Settings → Accessibility → **Show frequency up/down arrow buttons** is on. A click does the same as one ArrowUp / ArrowDown. If no digit is selected, the first click auto-selects the kHz digit and steps it in one go (buttons are a deliberate action — unlike the keyboard, they don't need a "show me the cursor" first press). **Press and hold to repeat** the same step every 500 ms until released — mouse, touch, and keyboard (Enter/Space) all work. |
| Click anywhere outside the display + arrow buttons | Deselect | The selection is cleared; the next ArrowUp will start over with the "first press picks the kHz digit" behaviour. |

A few extra notes:

- **Click-tuned changes are throttled** — live CAT updates are sent while you step; a trailing settle send runs after you pause (~250 ms).
- **Selection persists** across polling cycles — you can press ArrowUp repeatedly and the selection stays on the same digit. The radio's confirmation of one step doesn't blow your selection away.
- **The selected digit highlights yellow** when an actual digit is selected. The whole display also gains a blue focus ring when it has keyboard focus (e.g. you tabbed into it).

### 13.5 Frequency keypad and other existing keys

| Key / Action | Result |
|---|---|
| Mouse wheel (on spectrum) | Tune that panel's VFO by the current tuning step (1 kHz until you change it — see §5.4) |
| Right-click (on spectrum) | Open the tuning-step menu, 1 Hz to 10 MHz, current step ticked |
| Click on spectrum | Tune that panel's VFO to the clicked frequency |
| **Tab** (in band buttons) | Move focus into the band button group |
| **← / →** (in band buttons) | Move to the previous/next band and switch immediately |
| Numeric entry button next to MHz | Open the on-screen frequency keyboard for that VFO |
| **0–9** (frequency keyboard open) | Type the digit at the cursor position |
| **← →** (frequency keyboard open) | Move the cursor left or right |
| **Backspace** (frequency keyboard open) | Clear the current digit and move cursor back |
| **Delete** (frequency keyboard open) | Clear all digits |
| **↵ Enter** (frequency keyboard open) | Send the entered frequency to the radio and close the keyboard |
| **Esc** (frequency keyboard open) | Close the keyboard without changing frequency |
| **Esc** (Memory panel open) | Close the Memory panel |

### 13.6 Browser zoom

YWC is a web page, so it honours your browser's standard zoom keyboard shortcuts. This is the easiest way to make controls more readable on a high-resolution monitor or to fit more on a small tablet screen:

| Key | Result |
|---|---|
| **Ctrl + +** (Ctrl and plus / equals) | Zoom in — make the whole page larger |
| **Ctrl + −** (Ctrl and minus) | Zoom out — make the whole page smaller |
| **Ctrl + 0** (Ctrl and zero) | Reset to 100% — back to the default size |
| **Ctrl + mouse wheel** | Smooth zoom in or out (over the page anywhere except the spectrum, which uses the wheel for tuning) |

The browser remembers your zoom level per site, so once you've set it, every YWC session opens at that size until you change it. Worth setting once if the default text is too small (or too large) for you — and especially worth knowing about for partially-sighted operators who don't otherwise know browsers can do this.

As the page gets narrower the VFO panels rearrange themselves rather than overflow: around 150–175 % the AGC / IPO / NR / NB / Notch column moves down beneath the band buttons, and at 200 % and beyond VFO B stacks below VFO A. Everything stays inside its own panel at every zoom level (fixed in v2.5.2-pre4, [#157](https://github.com/mm5agm/Yaesu_Web_Control/issues/157)).

**Keeping the dialog and this section aligned.** The in-app **?** dialog is generated from the same shortcut registry as the dispatcher (`wwwroot/js/ui/keyboard-shortcuts.js` → `SHORTCUT_HELP`). When adding or renaming a shortcut, update that registry and this §13 table in the same change.

## 14. Troubleshooting

### 14.1 Reporting a bug

The fastest way to get a bug fixed is a good report. YWC has three features that work together to make this easy.

**1. The Diagnostics block on the About page.** Click **About** in the top navigation bar. The page shows app information, useful resource links, and a **Diagnostics** block — a single small text block listing:

- YWC version and release date
- Radio model and selected band plan
- Serial port and baud rate
- Current radio connection state
- SDR device (if configured)
- DX cluster host and your cluster login callsign (if configured)
- Browser and version
- .NET runtime version and Windows version
- The firmware versions of my bench radio (so you can compare against yours — see below)

That gives me everything needed to reproduce your setup — including a callsign so I know who I'm talking to.

**Radio firmware versions worth knowing.** Above the Diagnostics block on the About page there's a section titled **Developer's tested radio firmware** that lists my bench radio firmware values. Some YWC behaviours depend on the radio's firmware version — for example, the FTdx101's IF Width dropdown gained 3.5 kHz and 4.0 kHz options only in firmware released after the 2023 CAT manual was published. If you're hitting a CAT-related bug, comparing your firmware against the listed values quickly tells you whether a Yaesu firmware difference might be involved. To read your own firmware on an FTdx101MP / FTdx101D: **Func → Extension Settings → Soft Version** on the radio's front panel. Include any firmware mismatch in your bug report.

![The About page — version + release date at top, Resources section, Diagnostics block with the user's environment summary, and the Copy diagnostics + Report a bug buttons that send everything straight into a GitHub bug-report form](pictures/AboutPage.png)

**2. Report a bug button** *(recommended)*. Right below the Diagnostics block. Clicking it opens a pre-filled bug-report form on GitHub in a new browser tab. The new tab takes a second or two to load while it negotiates with GitHub — be patient, don't keep clicking. Once it lands you'll see the form with the Diagnostics section already populated; you only need to type a description of what went wrong and, ideally, the steps to reproduce. Submit when ready.

![GitHub new-issue page after clicking the Report-a-bug button — the bug-report template is selected and the Diagnostics section is pre-filled](pictures/GitHubCreateIssue.png)

If you're not already signed in to GitHub, you'll be asked to sign in first — GitHub then brings you back to the form with the diagnostics still intact. You'll need a (free) GitHub account; new operators can sign up at https://github.com/signup in about a minute.

**3. Copy diagnostics button**. The alternative path for anyone who'd rather paste the diagnostics somewhere else — an email to me (mm5agm@outlook.com), a GitHub Discussion, a Groups.io reply, etc. Clicking it puts the same diagnostics block onto your clipboard; you can then paste with Ctrl+V into wherever you're writing.

**Going to GitHub manually?** When you click **New issue** on the GitHub Issues page, you'll be offered a template picker — pick **Bug report** and the new-issue editor pre-fills with a structured skeleton: *Describe the bug · Steps to reproduce · Expected behaviour · Actual behaviour · Diagnostics · Screenshots / logs · Anything else*. Fill in each section as best you can. Paste the diagnostics block into the **Diagnostics** section. (The **Report a bug** button does all of this automatically — recommended.)

If you've got an F12 → Console error message, paste that into the **Screenshots / logs** section too — JavaScript errors are often the smoking gun for UI bugs that don't reproduce in the backend logs.

**Attaching a log file.** For anything involving the radio connection, CAT commands, or rigctld (WSJT-X, Log4OM, etc.), the backend log is usually more useful than a screenshot. YWC writes one log file per day under the user-data folder:

- **Windows:** `%APPDATA%\MM5AGM\Yaesu Web Control\logs\ywc-YYYYMMDD.log`
- **macOS / Linux:** `~/.config/MM5AGM/Yaesu Web Control/logs/ywc-YYYYMMDD.log`
- **Docker:** `./data/ywc/MM5AGM/Yaesu Web Control/logs/` on the host (default compose volume)

Paste that path into Explorer / Finder / your file manager, find the file covering when the problem happened, and attach it to your GitHub report in the **Screenshots / logs** section. GitHub's attachment picker doesn't always accept a `.log` extension — if the upload fails, rename it to `.txt` or zip it first.

**There is an easier way**, and it gives me a better log: the Diagnostics page can mark a fresh capture and download just that slice, so you send me a page or two instead of a whole day. If I've asked for a *detailed* log, that page is also where the instructions live. See §11.1.

A **Feature request** template is also available for ideas / improvements rather than bugs.

> Please report on **GitHub** — not Groups.io. Groups.io threads scroll off and become impossible to find again. GitHub Issues stay open until fixed and closed when resolved, with the conversation preserved. See the [Issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).

### 14.2 Common problems

**First thing to try: hard-refresh the browser (Ctrl+F5)**

If something on screen isn't behaving the way you expect — a VFO panel looks greyed out or locked when it shouldn't be, a reading has stopped updating, a control seems stuck, or the layout looks wrong — the quickest fix is almost always a hard refresh of the browser. Click into the YWC page, then hold **Ctrl** and press **F5** (do it a couple of times if needed). If that doesn't help, close the browser tab completely and open a fresh one to the YWC address.

This matters most **after you change the Radio Model or other settings**: the page carries some information decided at the moment it first loaded, so a browser showing a cached copy from a previous session can look out of step with your current setup. A hard refresh forces a completely fresh copy. If the problem clears after a hard refresh, there was nothing wrong with your setup; if it survives a hard refresh, it's worth reporting (see Section 14.1).

**"COM4 is in use by another program"**

Another program has the radio's COM port open: often WSJT-X, a logger or HRD that was started before YWC. Close that program and YWC connects by itself within a few seconds. You don't need to restart YWC. **Reconnect now** tries at once. To use both together, connect the other program through YWC instead of to the COM port: WSJT-X and loggers can use YWC's rigctld or CAT server port (see their sections in this manual).

**"COM4 isn't there"**

Windows doesn't list that port. The radio's USB ports disappear when the radio is switched off or its USB cable is out, so switch it on or plug it in, and YWC connects by itself. If the port number has changed, choose the right one in **Settings**.

**App shows "Initialising…" and never clears**

- Check that the radio is powered on.
- On **Windows or macOS**, if ports are missing or CAT never answers, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** ([§2.4](#24-usb-serial-driver-windows--macos--linux)). On **Linux**, skip that package — check cable, permissions (`dialout`), and the `/dev/…` path instead.
- Check the COM / `/dev/…` port in Settings — use the **Enhanced** (CAT) port, not Standard. Go to **Diagnostics → Ports** to see which ports are available.
- Check the baud rate in Settings matches the radio's **Menu → CAT Rate** setting (default 38400).
- Click **Test Connection** in Settings.
- If meters and frequency are otherwise updating live and only the overlay itself is stuck, this was a known bug (a one-off network hiccup during startup could strand the overlay permanently) fixed in v2.4.2-pre2 — just reload the page, or update to the latest version.

**The page opens, but there are no meters and no value ever changes** (v2.4.2 and earlier, and v2.4.3-pre1 to pre3)

The layout, the buttons and the band selectors are all there, but the gauges are missing, the frequency never moves, and the icons show as empty boxes. The browser's status bar may sit on "Transferring data from cdn.jsdelivr.net…" while the page loads.

Up to and including v2.4.2 — and in the v2.4.3 pre-releases up to pre3 — the page fetched three files from public servers on the internet. A PC that had been online at some point kept its own copy of them and worked fine; a PC that had never been online got nothing, and without the library that carries live updates the rest of the page's script stopped before it started. See the note in Section 1.

- **Upgrade to v2.4.3-pre4 or later.** All three files now ship inside YWC and nothing is fetched from the internet. There is no setting to change and no workaround on older versions.

**Frequency display shows 0 or does not update**

- The radio may not be responding to CAT commands. Test the connection from the Settings page.
- Check that no other software (e.g., another instance of the app, Ham Radio Deluxe, WSJT-X in direct CAT mode, Omni-rig) is using the same COM port. If you use Log4OM with Omni-rig, see Section 9.3 — Omni-rig is not needed and will conflict with this app.
- On a fresh Mac or Windows PC, if CAT still fails after checking port and baud, install the Silicon Labs VCP driver and reboot before blaming the cable ([§15.11](#1511-test-connection-fails--cat-does-not-respond-over-usb)).

**WSJT-X does not show as connected**

- Make sure you have configured WSJT-X's **WebApp** profile (see Section 8.1). This must be done once after a fresh install.
- Check that the UDP address in Application Setup (default 239.255.0.1) matches WSJT-X's **Settings → Reporting → UDP Server** address.
- Check that the UDP port (default 2237) also matches.
- If WSJT-X was already running when you started the app, restart WSJT-X from the app button.

**WSJT-X cannot control the radio (CAT fails)**

- Make sure WSJT-X's Radio settings are:
  - Rig: Hamlib NET rigctl
  - Network Server: localhost, port 4532
- The rigctld server starts automatically when this app starts. Check the app is running.

**Spectrum display shows "No SDR" or "Disconnected"**

- For SDRplay devices: confirm the **SDRplay API** is installed and the **SDRplay API Service** is running (check services.msc).
- For RTL-SDR: check the device is plugged in and not in use by another application (e.g., SDR#).
- Try clicking **Scan** again in Settings and re-selecting the device.
- Verify the SDR centre frequency is `9000000` for VFO A (and `8895000` for a VFO B SDR on an FTdx101).

**Meters appear to show incorrect values**

- The meters use a default calibration that may not exactly match every individual radio. See Section 10 to adjust the calibration.
- If the PA temperature on the main page disagrees with the one on the Calibration page, you are on a build older than v2.5.2-pre4: the main page held on to the first reading it saw after loading ([#151](https://github.com/mm5agm/Yaesu_Web_Control/issues/151)).

**Settings says "The SoapySDR device scan crashed inside a native driver"**

- YWC itself is fine — the scan runs in a separate throwaway process precisely so that a faulty SDR driver on the PC cannot take the app down ([#143](https://github.com/mm5agm/Yaesu_Web_Control/issues/143), [#164](https://github.com/mm5agm/Yaesu_Web_Control/issues/164)). If you do not use an RTL-SDR, Airspy or HackRF with YWC, ignore it; SDRplay devices are not involved in this scan.
- The scan is not repeated automatically once it has crashed in a session; click **Scan** to run it again.
- If you do use one of those SDRs, the log (Diagnostics page) lists the SoapySDR folders and driver modules that were loaded, and Windows Event Viewer (Windows Logs → Application, source "Application Error", faulting application `Yaesu_Sdr_Worker.exe`) names the DLL that faulted. Please attach both to an issue.

**App will not start — "Already Running"**

- Only one instance of the app can run at a time. If you launch it again while a copy is already running, a box appears offering three choices:
  - **Yes** — open the running copy in your browser (at its address, e.g. `http://localhost:8080`).
  - **No** — close the running copy and start a fresh one. YWC asks the old copy to close cleanly first, and force-ends it if it will not go.
  - **Cancel** — do nothing and leave the running copy alone.
- The box also shows the running copy's process ID, or notes that its window may be minimised to the system tray. If **No** reports it "could not be closed", end **Yaesu_Web_Control.exe** in Windows Task Manager (**Ctrl+Shift+Esc**) and start it again.

**App shuts down unexpectedly after closing the browser**

- This is normal behaviour. When the last browser tab is closed, the app waits 30 seconds for a reconnection before exiting. **Any** page counts as an open tab, including the Remote Audio and Radio Display pop-out windows, so listening on Remote Audio alone will not let the app quit underneath you.
- YWC also stays open while WSJT-X, a logger or N1MM is connected to it (rigctld on port 4532 or the N1MM CAT port), even with no browser open. It closes about 30 seconds after the last of them disconnects *(new in v2.5.6-pre46)*.
- If you want the app to keep running with nothing connected at all, turn off **Automatically exit when no browser is connected** in **Settings**, and quit it from the system tray on Windows or with Ctrl+C in the console on macOS and Linux. (In Docker the app ignores the setting and always stays up.) Otherwise, just leave any one tab open.
- If you need to force-quit immediately without waiting, open Windows Task Manager (**Ctrl+Shift+Esc**), find **Yaesu_Web_Control.exe**, and click **End Task**.

**Cannot access the app from a tablet**

- Check that **Network Interface** in Settings is set to `0.0.0.0 (all interfaces)`, not `localhost`.
- Check that Windows Firewall allows inbound connections on port 8080. You may see a firewall prompt the first time you use the app.
- Make sure the tablet is on the same Wi-Fi network as the shack PC.

---

## 15. Frequently Asked Questions

### 15.1 WSJT-X transmits but the radio shows no TX audio (or zero power output) in DATA-U / DATA-L mode

This is the most common digital-mode setup pitfall, and it's not a YWC problem. The usual cause is a one-time radio menu setting that has to be done on the radio itself. Yaesu radios ship with the rear DATA/ACC jack as the default audio input for DATA modes, **not** the USB codec that WSJT-X is sending audio to. Until you switch the radio over, DATA-mode TX produces silence. If the menus are already right, work through the checklist after the table.

**Fix on the radio menu:**

| Radio | Menu item | Set to |
|---|---|---|
| FTdx101MP / FTdx101D | 070 **DATA MOD SOURCE** | **REAR** |
| FTdx101MP / FTdx101D | 071 **REAR SELECT** | **USB** |
| FTdx10 | 070 **MOD SOURCE / DATA** | **USB** |
| FT-710 | 070 **DATA MOD SOURCE** | **REAR** |
| FT-710 | 071 **REAR SELECT** | **USB** |
| FTDX3000 | 075 **DATA IN SELECT** | **USB** |

(Menu numbers may shift slightly across firmware revisions — if a number doesn't match, look for an item with a similar name nearby.)

The radio remembers this across power cycles, so it's a once-only change. **Why not configure it from YWC?** An earlier version of YWC tried to send the CAT commands for these menu items automatically, but testing revealed the commands were writing to the wrong menu addresses and never actually worked — the radio appeared to be correctly configured only because operators had set it manually at first install. The auto-config feature was removed rather than ship something misleading.

If you can't find these menu items, your operating manual's index under "DATA MOD SOURCE" or "REAR SELECT" is the authoritative reference for your firmware version.

**Menus right but still no power?** Work down this list. It applies to WSJT-X and to programs built on it, such as WSJT-Z and WS. A quick test first: if CW gives power, and so does SSB when you whistle into the mic, the transmitter is fine and the problem is in one of these steps.

1. **The radio is in DATA-U, not USB.** In USB the radio takes its audio from the SSB input, normally the microphone, so it ignores WSJT-X. WSJT-X sets DATA-U itself when **Settings → Radio → Mode** is **Data/Pkt**. If you then press USB on a YWC page, the radio stays in USB until you change it back.
2. **The mic gain and AMC level aren't at the bottom.** On the FTdx101 both affect SSB, AM and DATA, but not CW, so CW gives full power while DATA gives none. In DATA-U, turn the **MIC/SPEED** knob, then the outer **PROC/PITCH** knob (the AMC level, with the speech processor off). Each value shows on the screen for a moment. About 50 for each is a good start. Menu Clear doesn't reset either of them. Also check the USB input level menu, RPORT GAIN, is about 50. On other radios, check the mic gain and the USB input level menu.
3. **The WSJT-X Audio tab** has the codec as Output, with channel **Both** (see [§9.1](#91-wsjt-x)).
4. **The Pwr slider** at the right of the WSJT-X main window is at the top.
5. **Windows:** in **Settings → System → Sound**, the codec's Speakers device isn't muted and its volume is 100. Under **Volume mixer**, WSJT-X's Output device should be **Default** or the codec, not your PC speakers. The Windows default output doesn't need to be the codec; leave it on your speakers.
6. **The WSJT-X audio has stuck.** Sometimes WSJT-X keys the radio but sends no audio, even with every setting right. Open **File → Settings → Audio**, select the Output device again and click **OK**. If that doesn't help, close WSJT-X and start it again. Changing any Windows sound device has the same effect, which can make that change look like the fix.

---

### 15.2 My RSP1 shows serial number `0000000001` — is it broken?

No. The original SDRplay RSP1 (the first-generation receiver, no longer in production) shipped with a placeholder serial number of `0000000001` until later in its production run. SDRplay subsequently released a small utility that lets owners program a real unique serial into the device's flash memory. The RSP1A, RSP1B and all later models ship with a real serial pre-programmed at the factory.

For ordinary single-SDR use, this doesn't matter — YWC opens the only SDR plugged in regardless of what serial it reports.

**It does matter for dual-SDR setups** (one RSP per VFO) because YWC needs a stable identifier to remember "this physical device serves VFO A" across reconnects. YWC handles this from v2.3.0 onwards by composing the device key as `sdrplay:hw<hwVer>-<serial>` — including the hardware version means an RSP1 with the placeholder serial doesn't collide with an RSP1B that happens to use the same number. So:

- **One RSP1 + one RSP1B (my setup)** — works fine, no action needed.
- **Two of the same model**, both with the placeholder serial — this would still collide. The fix is to program a real serial into at least one device. If SDRplay's Serial Number Update Utility isn't on their downloads page, ask their support: it's a small Windows tool that writes a serial of your choice into the device's flash.

YWC migrates settings from the v2.2.x key format (`sdrplay:<serial>` only) to the new format (`sdrplay:hw<N>-<serial>`) automatically the first time you save Settings on v2.3.0 or later. No user action required.

---

### 15.3 Why two SDRplay RSPs instead of one RSPduo?

The dual-SDR support in YWC (v2.3.0+) is designed for two completely separate receivers — typically two SDRplay RSPs, one wired to each of the FTdx101MP/D's IF OUT sockets. You might assume an **RSPduo** (two tuners in one box) would be the natural pick. Three reasons it isn't:

1. **Bandwidth.** A single **RSP1B** can sample up to **10 MHz** of spectrum at once — wide enough to display the full 9 MHz IF in one shot if you wanted to. An RSPduo in dual-tuner mode is limited to roughly **2 MHz total shared** between its two tuners, so each side gets ~1 MHz at best.
2. **Cost.** At UK retail prices (mid-2026): RSPduo around **£240**, RSP1B around **£125**. Two RSP1Bs come in at roughly the same total cost as one RSPduo, with double the bandwidth and full independence.
3. **My own setup was "I had an old RSP1 sitting unused".** Adding a second SDR meant buying just one new RSP1B (£125) rather than a £240 RSPduo. That happens to be a common situation for hams who've upgraded their SDRplay receivers over the years — chances are there's an RSP1 or RSP2 in a drawer that can serve VFO B perfectly well.

If you already own an RSPduo it will still work. It is listed twice in the SDR device list — **SDRplay RSPduo (serial) — Tuner 1** and **— Tuner 2** — because the RSPduo has two separate antenna sockets, and I have to tell the SDRplay service which one to stream from before it will hand the device over. Pick the entry matching the socket the IF cable is plugged into: **Tuner 1** is the 50 Ω SMA socket, **Tuner 2** the second SMA socket (the Hi-Z port is not used). Set that entry as the VFO A SDR and leave VFO B as *(none)*. The dual-tuner mode that lets one RSPduo serve both VFOs is not yet implemented.

If the spectrum shows a flat ripple of noise that never follows the radio, the wrong tuner is selected — swap to the other entry.

---

### 15.4 Why not use a £25 RTL-SDR dongle instead of an RSPplay?

RTL-SDR dongles are supported via SoapySDR and will function — but for a serious HF setup, an SDRplay RSP1B is a significant step up:

- **Bit depth:** RTL-SDR is 8-bit. The original SDRplay RSP1 is 12-bit (about 24 dB more dynamic range); the RSP1A, RSP1B and later are 14-bit (about 36 dB more). Weak signals next to a strong neighbour are far easier to see.
- **HF coverage:** Most RTL-SDR dongles need a separate upconverter to receive HF. RSPs cover 1 kHz to 2 GHz natively.
- **Front-end filtering:** RSPs have selectable bandpass filters; dongles have essentially none. With a kilowatt-class transmitter on the next band, a dongle will overload long before an RSP does.
- **Clock stability:** the RSP1A, RSP1B and later use a TCXO (the original RSP1 has a plain crystal, which the *SDR frequency trim* setting corrects). Cheap dongles drift visibly during warm-up — a spectrum centred on the 9 MHz IF will appear to slide sideways for the first ten minutes after power-on.

For casual VHF/UHF listening an RTL-SDR is fine. For a permanent HF-band-monitoring setup the RSP is the better tool.

---

### 15.5 Why is there a 3-second delay when I change the spectrum bandwidth?

Only a span of **200k or wider** changes the SDR's sample rate — from 100k down the SDR keeps running and the span changes instantly (see §6.3). When a change does cross a rate (e.g. 500k → 2M) the spectrum visibly freezes for about **three seconds** before resuming at the new bandwidth. YWC keeps the previous frame visible during the pause rather than blanking out — the frozen image is intentional, not a glitch.

The delay is **hardware**, not software:

1. YWC sends the new sample-rate request to the SDR's dedicated worker process.
2. The worker calls **sdrplay_api_Uninit** to release the current device configuration — typically ~500 ms to 1 s.
3. The worker then calls **sdrplay_api_Init** with the new sample rate — another ~500 ms to 1 s while the SDRplay API service reconfigures the hardware.
4. Streaming resumes; the frontend's next frame replaces the frozen one.

With two SDRs running, only the one whose span you changed goes through the cycle; the other panel carries on. Changing the Sample Rate on the Settings page resets both, so both restart.

This is normal SDRplay API behaviour, not specific to YWC. The first time you see it you'll blink; from the second time on it's just how RSPs reconfigure.

---

### 15.6 Can I use VSPE, OmniRig, com0com or a similar virtual COM port sharer?

Short answer: **not reliably, and we'd suggest avoiding it**. YWC's CAT layer talks directly to the radio over a regular Windows COM port. Virtual-port sharers sit between YWC and the real port, and even when they're configured correctly they introduce timing and forwarding behaviours that YWC isn't currently tested against.

Symptoms when there's a port sharer in the chain:

- **"Test Connection" fails** with a "COM port opened but the radio did not respond to a CAT probe" error (YWC v2.3.0+ catches this case explicitly).
- Or worse — the port opens, YWC reports connected, but the frequency/mode displays never follow the radio's actual state. CAT chatter is being swallowed somewhere between YWC and the radio.

> **Update (v2.4.2-pre2):** one specific cause of the second symptom is fixed — a frequency-only freeze (meters still live) over VSPE, caused by YWC discarding a receive-buffer race that a virtual port's added latency made much easier to hit than on real hardware. See [#74](https://github.com/mm5agm/Yaesu_Web_Control/issues/74). This doesn't make VSPE (or other port sharers) a generally supported or tested configuration — the advice below still stands — but if this was your exact symptom, it's worth updating.

Why this happens in practice:

- **VSPE** (Virtual Serial Port Emulator) doesn't always forward client-side port settings (baud rate, parity) through to the underlying physical port. If another app set up the chain at a different baud rate previously, YWC's 38400 setting is applied at the virtual layer only and the physical port stays at whatever rate it was last given. The radio hears garbled bytes and silently drops them.
- **OmniRig** is designed as a CAT *abstraction* layer for multiple apps to share a radio. Apps that want OmniRig support are expected to use OmniRig's COM-server interface, not pretend to talk to a generic virtual COM port underneath. YWC speaks raw CAT, not OmniRig.
- **com0com** creates virtual port pairs but doesn't talk to physical ports on its own — you need a separate bridge program (like hub4com) to connect the virtual pair to a real COM port. The chain is easy to misconfigure.

**Recommended setup:** plug your radio's USB-CAT cable in, see what COM port Windows assigns (Device Manager → Ports), set that COM port directly in YWC Settings. If you also want WSJT-X, JTAlert, Log4OM, etc. to control the same radio, point them at YWC's rigctld interface on **localhost:4532** rather than letting them open the COM port themselves. YWC then acts as the single owner of the radio's COM port and serves CAT to every other app over the network.

If you must use a virtual port sharer (e.g. you've already built a working setup around one), the easiest test is to point YWC at the real physical COM port directly while everything else stays on the sharer's virtual ports — and only re-add the sharer to YWC's path if a specific need forces it.

### 15.7 What is the TX button for? When I press it the radio goes into TX mode but there's no audio from my microphone.

The TX button in YWC sends the `TX1;` CAT command, which puts the radio into transmit mode (PTT engaged) but **by itself does not create microphone audio**. With nothing modulating the carrier, what actually goes on-air depends on the current mode and how audio is fed:

- **CW** — an unmodulated carrier (a steady tone). Useful for tune-up, SWR measurement, or driving an external tuner / amplifier into its tune cycle.
- **SSB / AM / FM** — the TX path is open; you need audio into the radio (front mic, or USB/REAR audio from the PC).
- **DATA / digital modes** — typically USB audio from WSJT-X (or similar) into the rear DATA/USB path.

**Local mic:** press the PTT on the hand mic / footswitch / VOX as usual.

**Remote browser mic:** enable [Remote Audio](#18-remote-audio), pick the radio’s USB devices in Settings, use HTTPS for non-localhost browsers, click **Start audio** on the Index page, then use the TX button (or TX toggle key) for PTT. On the radio, set **MOD SOURCE** to USB / REAR (USB).

What people use the TX button for without remote audio:

1. **Tune-up.** Switch to CW, click TX, watch your SWR or let your ATU find a match.
2. **Driving an external amplifier or antenna tuner** into its auto-tune cycle.
3. **Digital-mode keying tests.** When WSJT-X is feeding audio into USB, the TX button verifies CAT keying.

---

### 15.8 Why was Alexa voice control dropped in favour of the built-in microphone method?

Earlier development branches explored using Amazon Alexa to control YWC — you'd say "Alexa, set frequency to fourteen point zero seven four" to your Echo device and the command would route through Amazon's cloud, hit a custom skill, and arrive at YWC over a Cloudflare tunnel. That work reached a fully-working end-to-end prototype, but **the setup overhead made it impractical for anyone who isn't already comfortable with Cloudflare tunnels and the Amazon Developer Console**.

The current voice control uses **Windows' built-in speech recognition (SAPI 5)** with a press-and-hold microphone button beside each VFO panel. No cloud round-trip, no external accounts, no public endpoint, and your audio never leaves your computer.

| What's needed | Alexa method | Built-in microphone method |
| --- | :---: | :---: |
| A public domain name | ✅ Required | ❌ Not required |
| Cloudflare account &amp; tunnel | ✅ Required | ❌ Not required |
| Amazon Developer account | ✅ Required | ❌ Not required |
| SMAPI command-line install | ✅ Required | ❌ Not required |
| Skill build in Alexa Developer Console | ✅ Required | ❌ Not required |
| An Echo device (or Alexa app on a phone) | ✅ Required | ❌ Not required |
| Internet connection (for every command) | ✅ Required | ❌ Not required |
| Audio sent to a cloud service | ✅ Yes (Amazon) | ❌ Stays on your PC |
| Hands-free wake-word ("Alexa, …") | ✅ Yes | ❌ No — press-and-hold mic button |
| Works from anywhere in the house | ✅ Yes | ❌ Only at the PC |
| Typical setup time | ~30–60 minutes | ~2 minutes |

The Alexa code **isn't deleted** — it lives on a parked branch and can be revived if Amazon ever simplifies the developer experience, or if a contributor wants to package the cloud side as a one-click installer. For now, the built-in microphone method gives most of the same usefulness at a small fraction of the setup complexity, and it works equally well for users on a restricted home network where opening a Cloudflare tunnel isn't viable.

---

### 15.9 WSJT-X is very slow to key the radio (10–20 second delay on PTT / Tune)

If pressing **Test PTT** or **Tune** in WSJT-X takes ten to twenty seconds before the radio actually transmits — and sometimes seems to stay in transmit afterwards — the delay is almost certainly **not** in YWC.

When this was traced from an operator's logs ([issue #73](https://github.com/mm5agm/Yaesu_Web_Control/issues/73)), YWC was keying the radio within about 40 *milliseconds* of receiving each PTT command — the wait was happening *before* the command ever reached YWC. WSJT-X talks to YWC's rigctld server over the local loopback address (`127.0.0.1`), and on some Windows machines that loopback path can be bottlenecked by legacy networking.

The fix that resolved it for that operator: **disable NetBIOS over TCP/IP**. It's a legacy protocol that can slow down local loopback traffic. To disable it:

1. Open **Network Connections** (press **Win + R**, type `ncpa.cpl`, press Enter).
2. Right-click your active network adapter → **Properties**.
3. Select **Internet Protocol Version 4 (TCP/IPv4)** → **Properties**.
4. Click **Advanced…**, then open the **WINS** tab.
5. Under *NetBIOS setting*, choose **Disable NetBIOS over TCP/IP**, then **OK** out.

This is a machine-specific networking quirk rather than a YWC bug, so it won't affect most setups — but if you're seeing long PTT delays with an otherwise-working WSJT-X ↔ YWC link, it's the first thing to try.

As a safety backstop, YWC (v2.4.2 and later) will force the radio back to receive if a program keys it through rigctld and never sends the matching release, so a stuck transmit can't be left keyed indefinitely — but that's a safety net, not a cure for the delay. The loopback fix above is the real solution.

---

### 15.10 What's different on macOS / Linux vs Windows?

**Short version:** CAT control and the browser UI work on all three; SDR spectrum and Voice Control are Windows-only. See the platform table in [§1](#1-introduction).

| Topic | What to expect |
|---|---|
| Getting the app | Windows: unsigned installer from Releases. macOS: unsigned DMG from Releases (Apple Silicon or Intel) — Gatekeeper needs **Open** / **Open Anyway** the first time ([§2.2](#22-macos-dmg)). Linux: build `net10.0` from source, or Docker (`ghcr.io/mm5agm/yaesu_web_control`, amd64 + arm64). |
| Host chrome | Windows tray · macOS menu-bar item · Linux/Docker console only |
| Serial port | `COMn` on Windows; `/dev/cu.*` on macOS; `/dev/ttyUSB*` / `/dev/ttyACM*` on Linux (pass through with `YWC_SERIAL_DEVICE` in Docker). Always use the **Enhanced** CAT port when two CP210x ports appear. |
| USB serial driver | **Windows / macOS:** install [Silicon Labs CP210x VCP](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** only if ports are missing or CAT never answers ([§2.4](#24-usb-serial-driver-windows--macos--linux)). **Linux:** skip — in-kernel CP210x is enough. |
| Settings & logs | Windows `%APPDATA%\MM5AGM\Yaesu Web Control\` · Unix `~/.config/MM5AGM/Yaesu Web Control/` · Docker volume under `/data/…` |
| Leaving the shack with no browser open | Turn **off** “Automatically exit when no browser is connected”. Docker already forces that behaviour. |
| SDR / Voice Control | Not on macOS/Linux/Docker. Use a Windows host if you need those. |
| WSJT-X / Log4OM launch buttons | Default paths are Windows. On other OSes run those apps yourself and point them at YWC's rigctld over the network. |

The browser UI from a phone or tablet is the same regardless of which OS hosts YWC — only the machine that owns the serial cable (or Docker device mapping) must run the host.

---

### 15.11 Test Connection fails / CAT does not respond over USB

**Windows / macOS — if ports are missing or CAT never answers:** install the official [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot the host**. Incomplete or missing USB-serial stacks can make a port show up and even open in YWC while CAT commands (`ID;`, etc.) get no reply. After install + reboot, Test Connection should work once baud rate and the Enhanced port are correct.

**Linux:** do **not** install Silicon Labs' VCP package first — CP210x support is already in the kernel. Check cable, power, `dialout` group membership, and that you picked the right `/dev/ttyUSB*` / `/dev/ttyACM*` node (Enhanced vs Standard when two appear).

Checklist:

1. Radio powered on; rear-panel USB cable connected.
2. Settings baud rate matches **Menu → CAT Rate** (usually **38400**).
3. Serial Port is the **Enhanced** (CAT) virtual port, not Standard / TX-only. On macOS try the other `/dev/cu.usbserial-…` if the first fails.
4. No other app is holding the same port.
5. Prefer a direct USB port over a flaky hub when diagnosing.
6. **Windows / macOS only:** if the steps above still fail, install the Silicon Labs VCP driver from the link above, then **reboot**.

See also [§2.4](#24-usb-serial-driver-windows--macos--linux) and [§3](#3-first-time-setup).

---

### 15.12 The Memories page shows a blank `HTTP ERROR 400` when I press Save

Two different things produce that identical blank page, and they are told apart by what happens on a reload.

**It fails every time, on a freshly loaded page, and you have more than about fifty memories.** This is the form-size limit fixed under [discussion #167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167): the web framework accepted at most 1,024 form fields, and the Memories page sends twenty per memory, so the page died at 52 memories - exactly the number a full import from the radio produces. Install a version that has the fix (see the *Fixed since the last release* table in the README for which build) and it will take up to 1,000 memories. Nothing was lost: `memories.json` on disk was never touched by the failed save.

**It fails once, after the page has sat open for a long time, and works after a reload.** That is the page's security token expiring - every form in YWC carries one, and it is only good for the life of the page. Reload, make your change again, and Save. Your edits from before the reload are gone, so if you have changed a lot of rows, save as you go rather than at the end.

---

## 16. Accessibility and Screen Readers

### 16.1 Making Everything Bigger

The single quickest way to make YWC more readable: **press Ctrl and the plus key** to zoom the whole page in. Each press makes everything bigger. **Ctrl and minus** zooms back out; **Ctrl and 0** resets to 100%. Your browser remembers the zoom level per site, so once you've set it, every future YWC session opens at the same size. See §13 Keyboard Shortcuts for the full list.

---

### 16.2 Windows High Contrast Mode

When a Windows High Contrast theme is active, the gauge displays automatically adjust:

- Gauge needles are shown in bright **yellow** so they remain clearly visible against dark backgrounds.
- Gauge plate backgrounds become transparent, preserving the half-circle appearance.

To enable a High Contrast theme: **Windows Settings → Accessibility → Contrast themes**, choose a theme, and click **Apply**. No changes to the app are needed — it detects the theme automatically.

---

### 16.3 Screen Reader Support

All interactive controls in the app have accessible labels that screen readers announce when you hover over or focus on them:

| Element | What is announced |
|---------|------------------|
| Band buttons | Full band name — e.g., "20 metres, radio button" |
| Band button group | Announced as a radio group; arrow keys move between bands |
| Meter gauges | Meter name and current reading — e.g., "S meter, VFO A: S5", "Amplifier supply voltage meter: 50.2 V" |
| Frequency display | "VFO A frequency" with current value in MHz |
| Sliders, dropdowns, buttons | Their purpose — e.g., "Transmit power", "VFO A mode" |

**Announcements interrupt rather than queue.** From v2.3.7, the ARIA live region used for hover and value-change announcements is set to `assertive`, meaning each new announcement cancels whatever was previously being read out. Combined with longer debounces on rapid-fire events (mouse-wheel frequency changes wait 500 ms after the last tick before announcing; sweeping the mouse across a row of controls only announces controls you pause on for ≥400 ms), this stops the screen reader from reading every passed-over button on the way to the one you actually wanted. Thanks to Thomas (OZ1JTE) for the detailed report on issue #20 that drove these changes.

---

### 16.4 NVDA

NVDA (NonVisual Desktop Access) is a free, open-source screen reader for Windows.

**Download:** [https://www.nvaccess.org/download/](https://www.nvaccess.org/download/)

NVDA works with Edge, Chrome, and Firefox. Install it, then open the app in Edge as normal.

**Essential NVDA keys:**

| Key | Action |
|-----|--------|
| `Insert + N` | Open the NVDA menu |
| `Insert + Q` | Quit NVDA |
| `Insert + M` | Toggle mouse tracking on/off |

**How meter announcements work:**

The app does **not** rely on NVDA's built-in mouse tracking for meter gauges. Instead, the meter canvases are intentionally hidden from NVDA's accessibility tree (`aria-hidden`). An ARIA live region — a standard web accessibility technique — handles all meter announcements directly.

When you move the mouse over a meter gauge, the app reads:

1. The meter's accessible label from your saved labels (see Section 15.5)
2. The current reading at that moment (e.g., "S5", "50.2 V", "1.5:1")

It then writes *both* into the live region, and NVDA announces them as a single phrase — for example: **"Amplifier supply voltage meter: 50.2 V"**.

Because the live region is always active, meter values are announced whether or not NVDA's mouse tracking is enabled. The label used is always your custom label, not a title generated by the gauge library.

**Behaviour on startup:**

When the app loads, NVDA does not automatically read through the page. Two design decisions achieve this:

- The main control panel uses `role="application"`, which tells NVDA to stay in forms/interaction mode rather than reading the page from top to bottom in browse mode.
- The navigation bar at the top of the page is hidden from the accessibility tree so it is not announced when the page loads or when you return to the tab.

**Band navigation:** When Tab moves focus into a band button group, NVDA announces *"Band — use arrow keys to change band, group"*. Press the **left/right arrow keys** to move between bands. Each band change is announced immediately (e.g., "20 metres, radio button, checked").

> **Note:** NVDA reads abbreviations aloud. "SWR" is read as three separate letters ("S W R"). "PA" may be expanded to "Power Amplifier". The default labels in this app are written to avoid ambiguous abbreviations.

---

### 16.5 Windows Narrator

Narrator is the screen reader built into Windows 11 — no download required.

**Toggle Narrator on/off:** `Win + Ctrl + Enter`

Once running, Narrator reads aloud the element that has keyboard focus. To navigate the app with Narrator:

- Use `Tab` to move between interactive controls (buttons, sliders, dropdowns).
- Narrator announces the control's label and current value as focus moves to it.
- In **Scan mode** (`Caps Lock + Space`): use the arrow keys to move through all elements on the page, including non-interactive text and meter labels.

---

### 16.6 Customising Screen Reader Labels

Every control in the app — band buttons, meters, VFO controls, the on-screen frequency keyboard, spectrum span buttons, and the navigation bar home link — has a text label that screen readers announce. You can change any of these labels through the built-in **Accessibility Labels** editor.

**Editing labels:**

1. Click **Settings**, then the **Accessibility Labels** tile on the **Overview** tab.
2. The page shows all labels grouped by section. Edit the text in any **Label** field.
3. Click **Save Labels**.
4. Switch back to the main page — the new labels take effect automatically without needing to reload.

To restore all labels to their factory defaults, click **Reset to Defaults** at the bottom of the page.

---

**What can be customised:**

| Section | Controls covered |
|---------|-----------------|
| Band Buttons | Band buttons — 160m through 4m |
| Meters | All meter gauges (S-meter, SWR, Power, etc.) |
| VFO Controls | Frequency displays, up/down buttons, mode selector |
| Radio Controls | AGC, IPO/AMP, ATT, NR, NB, Notch, Roofing filter, AF gain, IF width, IF shift, TX power, Mic gain |
| Frequency Keyboard | On-screen frequency keyboard — all buttons including digits 0–9 |
| Spectrum Display | Spectrum canvas and the span buttons (1k to 8M) for each VFO |
| Navigation | Application name / home link |

---

**Complete French translation:**

On the Accessibility Labels page, replace each label value with the French equivalent below. The section names (Band Buttons, Meters, etc.) and internal keys are not editable — only the label values shown in the input boxes.

| Section | Key | French label |
|---------|-----|-------------|
| Band Buttons | 160m | 160 mètres |
| Band Buttons | 80m | 80 mètres |
| Band Buttons | 60m | 60 mètres |
| Band Buttons | 40m | 40 mètres |
| Band Buttons | 30m | 30 mètres |
| Band Buttons | 20m | 20 mètres |
| Band Buttons | 17m | 17 mètres |
| Band Buttons | 15m | 15 mètres |
| Band Buttons | 12m | 12 mètres |
| Band Buttons | 10m | 10 mètres |
| Band Buttons | 6m | 6 mètres |
| Band Buttons | 4m | 4 mètres |
| Meters | S meter — VFO A | Indicateur S, VFO A |
| Meters | S meter — VFO B | Indicateur S, VFO B |
| Meters | Power output meter | Indicateur de puissance |
| Meters | SWR meter | Indicateur ROS |
| Meters | ALC meter | Indicateur ALC |
| Meters | Compression meter | Indicateur de compression |
| Meters | Amplifier temperature meter | Indicateur de température ampli |
| Meters | Drain current meter | Indicateur de courant de drain |
| Meters | Amplifier supply voltage meter | Indicateur de tension d'alimentation |
| VFO Controls | VFO A — frequency display | Fréquence VFO A en mégahertz |
| VFO Controls | VFO B — frequency display | Fréquence VFO B en mégahertz |
| VFO Controls | VFO A — frequency up button | VFO A fréquence plus haute |
| VFO Controls | VFO A — frequency down button | VFO A fréquence plus basse |
| VFO Controls | VFO B — frequency up button | VFO B fréquence plus haute |
| VFO Controls | VFO B — frequency down button | VFO B fréquence plus basse |
| VFO Controls | VFO A — mode selector | Mode VFO A |
| VFO Controls | VFO B — mode selector | Mode VFO B |
| Frequency Keyboard | Open keyboard — VFO A | Ouvrir le clavier de fréquence pour VFO A |
| Frequency Keyboard | Open keyboard — VFO B | Ouvrir le clavier de fréquence pour VFO B |
| Frequency Keyboard | Close keyboard | Fermer le clavier de fréquence |
| Frequency Keyboard | Digit key: 0 | Zéro |
| Frequency Keyboard | Digit key: 1 | Un |
| Frequency Keyboard | Digit key: 2 | Deux |
| Frequency Keyboard | Digit key: 3 | Trois |
| Frequency Keyboard | Digit key: 4 | Quatre |
| Frequency Keyboard | Digit key: 5 | Cinq |
| Frequency Keyboard | Digit key: 6 | Six |
| Frequency Keyboard | Digit key: 7 | Sept |
| Frequency Keyboard | Digit key: 8 | Huit |
| Frequency Keyboard | Digit key: 9 | Neuf |
| Frequency Keyboard | Move cursor left | Déplacer le curseur à gauche |
| Frequency Keyboard | Move cursor right | Déplacer le curseur à droite |
| Frequency Keyboard | Backspace — clear digit and move left | Retour arrière — effacer le chiffre et reculer |
| Frequency Keyboard | Clear all digits | Effacer tous les chiffres |
| Frequency Keyboard | Confirm frequency entry | Saisir la fréquence |
| Spectrum Display | Spectrum canvas | Affichage du spectre RF |
| Spectrum Display | Span 250 kHz button | Largeur de bande 250 kHz |
| Spectrum Display | Span 500 kHz button | Largeur de bande 500 kHz |
| Spectrum Display | Span 1 MHz button | Largeur de bande 1 MHz |
| Spectrum Display | Span 2 MHz button | Largeur de bande 2 MHz |
| Navigation | Application name / home link | Accueil Yaesu Web Control |

---

**Complete Danish translation:**

| Section | Key | Danish label |
|---------|-----|-------------|
| Band Buttons | 160m | 160 meter |
| Band Buttons | 80m | 80 meter |
| Band Buttons | 60m | 60 meter |
| Band Buttons | 40m | 40 meter |
| Band Buttons | 30m | 30 meter |
| Band Buttons | 20m | 20 meter |
| Band Buttons | 17m | 17 meter |
| Band Buttons | 15m | 15 meter |
| Band Buttons | 12m | 12 meter |
| Band Buttons | 10m | 10 meter |
| Band Buttons | 6m | 6 meter |
| Band Buttons | 4m | 4 meter |
| Meters | S meter — VFO A | S-måler, VFO A |
| Meters | S meter — VFO B | S-måler, VFO B |
| Meters | Power output meter | Udgangseffektmåler |
| Meters | SWR meter | SWR-måler |
| Meters | ALC meter | ALC-måler |
| Meters | Compression meter | Kompressionsmåler |
| Meters | Amplifier temperature meter | Forstærkertemperaturmåler |
| Meters | Drain current meter | Drænstrømmåler |
| Meters | Amplifier supply voltage meter | Forsyningsspændingsmåler |
| VFO Controls | VFO A — frequency display | VFO A frekvens i megahertz |
| VFO Controls | VFO B — frequency display | VFO B frekvens i megahertz |
| VFO Controls | VFO A — frequency up button | VFO A frekvens op |
| VFO Controls | VFO A — frequency down button | VFO A frekvens ned |
| VFO Controls | VFO B — frequency up button | VFO B frekvens op |
| VFO Controls | VFO B — frequency down button | VFO B frekvens ned |
| VFO Controls | VFO A — mode selector | VFO A tilstand |
| VFO Controls | VFO B — mode selector | VFO B tilstand |
| Frequency Keyboard | Open keyboard — VFO A | Åbn frekvenstastaturt for VFO A |
| Frequency Keyboard | Open keyboard — VFO B | Åbn frekvenstastaturt for VFO B |
| Frequency Keyboard | Close keyboard | Luk frekvenstastaturt |
| Frequency Keyboard | Digit key: 0 | Nul |
| Frequency Keyboard | Digit key: 1 | En |
| Frequency Keyboard | Digit key: 2 | To |
| Frequency Keyboard | Digit key: 3 | Tre |
| Frequency Keyboard | Digit key: 4 | Fire |
| Frequency Keyboard | Digit key: 5 | Fem |
| Frequency Keyboard | Digit key: 6 | Seks |
| Frequency Keyboard | Digit key: 7 | Syv |
| Frequency Keyboard | Digit key: 8 | Otte |
| Frequency Keyboard | Digit key: 9 | Ni |
| Frequency Keyboard | Move cursor left | Flyt markør til venstre |
| Frequency Keyboard | Move cursor right | Flyt markør til højre |
| Frequency Keyboard | Backspace — clear digit and move left | Tilbage — slet ciffer og flyt til venstre |
| Frequency Keyboard | Clear all digits | Ryd alle cifre |
| Frequency Keyboard | Confirm frequency entry | Indtast frekvens |
| Spectrum Display | Spectrum canvas | RF-spektrum visning |
| Spectrum Display | Span 250 kHz button | Spændvidde 250 kHz |
| Spectrum Display | Span 500 kHz button | Spændvidde 500 kHz |
| Spectrum Display | Span 1 MHz button | Spændvidde 1 MHz |
| Spectrum Display | Span 2 MHz button | Spændvidde 2 MHz |
| Navigation | Application name / home link | Yaesu Web Control startside |

---

### 16.7 Frequency tuning by keyboard or buttons

If you can't use a mouse wheel — head-tracking input, on-screen keyboard users, reduced-dexterity operators — the VFO frequency display is fully keyboard-driven. You can also enable two on-screen ▲ / ▼ buttons that step the selected digit by one.

**Enable the on-screen ▲ / ▼ buttons (off by default):** Settings → Accessibility → tick **Show frequency up/down arrow buttons** → Save. Two small buttons appear next to each VFO's frequency display.

**The full keyboard / button reference is in §13 Keyboard Shortcuts** under "Frequency display — changing the value digit by digit". The short version:

- **Tab** into the frequency display to focus it (blue outline appears).
- **ArrowUp / ArrowDown** step the selected digit by ±1.
- **PageUp / PageDown** step by ±10.
- **ArrowLeft / ArrowRight** move the selection cursor sideways.
- **Home / End** jump the selection to the **leftmost** (most significant — tens of MHz) or **rightmost** (least significant — Hz) digit.
- The first arrow press when nothing is selected just highlights the kHz digit — a second press then steps it. This protects against an accidental ArrowUp changing the radio without you realising a digit was selected.
- Click the ▲ / ▼ buttons to step the selected digit by ±1 (one button click = one ArrowUp / ArrowDown). Press and hold to repeat that step every 500 ms until released.
- Clicking outside the display deselects.

**The spectrum's tuning step is keyboard-reachable too.** The mouse wheel over a spectrum panel tunes by a settable step (§5.4), and while right-clicking the spectrum is one way to pick that step, it is not the only one: the **Step** box on the spectrum's control bar, beside Smooth, is an ordinary dropdown you can Tab to and change from the keyboard. Selecting a digit in the frequency display sets the same step, so if you tune by ArrowUp / ArrowDown you are setting it as you go.

Originally requested by Yuri W4YSW. Shipped in v2.3.9.

---

## 17. Voice Control

> **Windows host only.** Voice Control uses Windows SAPI 5 (`System.Speech`) and is not available on the macOS and Linux hosts or in Docker. Voice *announcements* (§5.16) still work on every platform — they use the browser's text-to-speech.

> **Not the same as Voice Announcements (§5.16).** Voice *control* (this section) is **you speaking to the app** — a press-and-hold mic button that lets you issue spoken commands. Voice *announcements* (§5.16) is **the app speaking to you** — automatic spoken cues for band, mode, TX state, DX alerts, etc., useful as an accessibility feature. They are independent features with separate on/off switches. If you're looking for the toggle to silence YWC's automatic speech, you want §5.16.

YWC includes hands-free voice control of common operating actions. **Each VFO has its own mic button**, on the main Index page next to that VFO's band/mode controls — press and hold VFO A's button to control VFO A, VFO B's button to control VFO B. On single-receiver radios (FTdx10, FT-710, FTDX3000) only VFO A's button appears, since there's no independent VFO B to target. Recognition happens entirely on your PC via Windows' built-in speech engine — your audio never leaves your computer. See [§15.8](#158-why-was-alexa-voice-control-dropped-in-favour-of-the-built-in-microphone-method) for the reasoning behind this approach and the Alexa method that was considered and dropped.

Voice control is **off by default** — it has to be turned on in Settings before the mic buttons appear (see [§17.2](#172-enabling-voice-control)).

> **You must teach Windows your voice before Voice Control will work well.** Windows' speech engine has to learn how you speak, and it learns by having you read sentences aloud in its training wizard. This takes about 15 minutes, so set the time aside. Without it, numbers in particular get misheard or ignored. It's step 6 in [§17.2](#172-enabling-voice-control).

### 17.1 What you can say

Every command below targets whichever VFO's mic button you're holding down — a command spoken into VFO B's button only ever touches VFO B, and vice versa. The phrases are the built-in English (UK) defaults; they're editable (see [§17.6](#176-adding-your-own-commands)), so if your installation has custom phrases, "Settings → Voice Control → Voice Phrases" is the definitive list, not this table.

| Command family | Say | What happens |
| --- | --- | --- |
| Set frequency | "tune to fourteen point zero seven four megahertz", "set frequency to fourteen megahertz" | Held VFO tunes to that frequency. Whole MHz, one decimal, or three decimals; "megahertz" is optional |
| Change band | "forty metres", "go to twenty metres", "switch to eighty metres"; or the digit form "two zero metres", "eight zero metres" | Held VFO jumps to that band's default (usually FT8) frequency. The lead-in word ("go to" / "switch to") is optional. Bands: 160, 80, 60, 40, 30, 20, 17, 15, 12, 10, 6 and 4 metres, plus "two metres" and "seventy centimetres" on a radio that has them. "top band" also works for 160 m |
| Step up / down | "tune up" / "step up" / "nudge up"; "tune down" / "step down" / "nudge down" | Held VFO moves by that VFO's configured step size (see below; default 10 kHz) |
| Set step size | "set step to ten kilohertz", "step size one kilohertz", or just "ten kilohertz" | Changes the held VFO's step size: 1 Hz, 10 Hz, 100 Hz, 1 kHz, 10 kHz, or 100 kHz — the wheel also offers 1 MHz and 10 MHz, which have no voice phrase. The lead-in word is optional here too. Same value as the dropdown next to that VFO's mic button — either one updates the other, and it is the same step the spectrum mouse wheel uses (§5.4) |
| Band up / down | "band up" / "band down" | Held VFO jumps to the next/previous ham band |
| Set mode | "mode U S B", "set mode L S B", "mode ritty", "mode data lower" (every mode in the mode list: C W, C W lower, F M narrow, A M, data upper, data F M and so on — spell mode letters out one at a time) | Held VFO switches to that mode |
| Swap VFOs | "swap V F O", "swap A and B" | VFO A and B contents swap (radio-wide, not VFO-specific) |
| Set attenuator | "set attenuator off", "attenuator six d b" (also twelve, eighteen dB) | Held VFO's attenuator changes |
| Set preamp | "set preamp off" / "i p o", "preamp one" (also two) | Held VFO's preamp changes |
| Set AGC | "set a g c fast" (also mid, slow, auto, off) | Held VFO's AGC speed changes |
| Set AF gain | "set a f gain fifty" (0–100 in the steps listed in the phrase editor, or "mute"/"maximum") | Held VFO's volume changes |
| IF filter width | "filter wider" / "filter narrower" | Held VFO's IF (roofing) filter bandwidth nudges one step |
| Transmit | "start transmitting" / "transmit on"; "stop transmitting" / "go to receive" | Radio keys up once you say "confirm" (see below) / drops back to receive straight away |
| Split | "split on" / "enable split"; "split off" / "simplex" | Split operation toggles |
| Antenna tuner | "tuner on" / "tuner off"; "tune antenna" | "tuner on"/"off" engages/bypasses the ATU; "tune antenna" starts the auto-tune cycle, and needs a clear match (see below). There's deliberately no bare "tune" — that would collide with the "tune up" / "tune down" step commands above |
| Status read-back | "what frequency", "what mode", "what band" | YWC speaks the held VFO's current value out loud — no CAT command is sent to the radio |
| Help | "help", "what can I say" | YWC speaks a short list of the available command categories |
| Macros | "noise reduction on/off", "noise blanker on/off", "copy a to b" / "copy b to a", "fine step up/down", "roofing three/six/twelve kilohertz" | Runs the matching one-shot CAT command. See the Macros group in the phrase editor for the full list and their exact CAT strings |

A few notes on phrasing:

- **Spell out mode letters.** Say "U S B" (three letters), not "USB" as a word — the speech engine handles letter-by-letter spelling much more reliably for short acronyms.
- **Fractional frequencies are spoken digit-by-digit** after "point". "Fourteen point zero seven four" parses as 14.074, not "fourteen point seventy-four". Say "zero", not "oh": "oh" was taken out in v2.5.7-pre2 because the speech engine confused it with "two".
- **"megahertz" is optional.** Both "set frequency to fourteen point zero seven four megahertz" and "tune to fourteen point zero seven four" work — say it or skip it.
- **MHz only — no kHz.** The grammar recognises frequencies in whole-or-decimal **megahertz** on HF, 6 m and 4 m, plus 144 to 148 MHz (2 m) and 430 to 450 MHz (70 cm) on radios that have them (*new in v2.5.7-pre2*). **Only whole MHz in or at the edge of an amateur band can be said**: 1, 2, 3, 4, 5, 7, 10, 14, 18, 21, 24, 28, 29, 50 to 54 and 70, plus 144 to 148 and 430 to 450 (*new in v2.5.7-pre2*). The speech engine mixes up "-teen" and "-ty" words (fifteen and fifty, thirteen and thirty), so the in-between MHz are left out: "tune to fifteen point two" isn't a command, and "fourteen" can't turn into "forty". For a frequency outside the ham bands, use the keyboard or the mouse. Whole megahertz can also be said digit by digit: "tune to one four point zero seven four" works as well as "tune to fourteen point zero seven four", and 2 m and 70 cm can be "one four four", "one forty four" or "one hundred and forty four". A voice pack saved by an older version gets the new words when YWC loads it; your own words are kept. It does **not** recognise kilohertz input. If you say something the grammar can't parse — e.g. "tune to thirty kilohertz" — the engine will fuzzy-match to the nearest valid phrase (perhaps "tune to three point eight") and act on that instead. **Listen to the spoken confirmation** that follows every command: it tells you exactly what got recognised, which is the safety net against misrecognition. For sub-MHz tuning (LF, MF, the 30 kHz lower limit on the FTdx101), use the mouse or the keyboard-driven frequency display instead — see §16.7.
- **Bands supported:** 160, 80, 60, 40, 30, 20, 17, 15, 12, 10, 6 and 4 metres, plus 2 m and 70 cm on a radio that tunes them (the FT-991A). On a radio without them, "two metres" does nothing. The default frequency picked for each band is roughly the FT8 / digital hangout — adjust with a follow-up "set frequency to …" or "tune up" / "tune down".
- **Band and step phrases work with or without the lead-in word.** "forty metres" is the same as "go to forty metres", and "ten kilohertz" is the same as "set step to ten kilohertz". Say whichever feels natural.
- **Digit-form band names for tricky mics/accents.** "twenty metres" and "eighty metres" share the same rhythm, so on a quiet microphone or with a strong accent the speech engine can confuse them. Every band therefore also accepts a **digit form** where the leading word is unmistakable — "two zero metres", "eight zero metres", "four zero metres", and so on. "two" and "eight" sound nothing alike, so these are recognised reliably when the natural form isn't. "top band" is also accepted for 160 m.
- **Scots variants** are accepted: "go tae forty metres" works the same as "go to forty metres".

**After every command, YWC speaks a short confirmation** through the PC's default audio output:

- *"Move to fourteen point zero seven four megahertz, successful"* — for SetFrequency.
- *"Move to 20 metres, successful"* — for SetBand.
- *"Mode U S B, successful"* — for SetMode.
- *"Swap V F O, successful"* — for SwapVFO.
- *"Tune up, successful"* / *"Tune down, successful"* — for nudge.
- *"Antenna tuning"* — for "tune antenna". This one is a plain acknowledgement rather than a "successful"/"unsuccessful" verdict, because the radio doesn't report whether the tune cycle found a match.
- If the command was rejected (e.g. frequency out of range), the suffix is *"unsuccessful"* instead.

This is a primary accessibility feature: a partially-sighted operator can drive the radio without watching the screen and hear exactly what happened to each command. The confirmation also doubles as the safety net for misrecognition — if you said "tune to fourteen" but heard *"Move to eighteen megahertz, successful"*, the spoken readback tells you the engine misheard and you can issue the command again. Confirmations don't name the VFO — you already know which one from which mic button you were holding. Disable in **Settings → Voice Control → Speak confirmation after each voice command** if you find it chatty.

### 17.2 Enabling voice control

1. Open **Settings** in the YWC top navbar.
2. Scroll to the **Voice Control** section.
3. Tick **Enable voice control**, then click **Save Settings**. Every long section on the Settings page now has its own **Save Settings** button, so you can save in place without scrolling to the bottom — the one in the Voice Control section sits just above the Voice Phrases editor.
4. **Restart YWC.** The speech engine is loaded once at startup; the toggle takes effect on the next launch.
5. Confirm the **Windows speech recognition pack for your active language** is installed. Open Windows → Settings → Time &amp; Language → Speech and check the installed-languages list. The active language defaults to English (United Kingdom) — if it isn't listed, install it from there (most UK Windows installs already have it). The **Active language** dropdown in the Voice Control section lets you switch to any other installed language pack (see [§17.7](#177-more-languages)).
6. **Teach Windows your voice. This is required, and takes about 15 minutes.** Windows' speech engine doesn't know your voice until you train it: the training wizard has you read sentences aloud and learns how you speak. Voice Control uses that engine, so without training it mishears words (fifteen as thirteen, for example) or isn't sure enough to act on them. Allow about 15 minutes to do it in one go. Use the microphone you'll use for Voice Control, in the room you'll use it in.

   - **Windows 11**: the wizard is still there, but Settings no longer links to it. Press **Win + R**, paste this line and press Enter:

     `C:\Windows\System32\Speech\SpeechUX\SpeechUXWiz.exe UserTraining`

     Or press **Win + R**, type `control /name Microsoft.SpeechRecognition` and press Enter, then click **Train your computer to better understand you**. If it asks you to set up the microphone first, do that.
   - **Windows 10, 8.1 and 7**: **Control Panel → Ease of Access → Speech Recognition → Train your computer to better understand you**.

   You can run it more than once; each run adds to what it has learned. A new microphone or a different room may need another run. When it's done, test your words on the **Voice Setup** page (§17.8).

   **Mac and Linux**: Voice Control runs on the Windows host only, so there's nothing to train on a Mac. On a Mac or Linux host, Voice Control isn't available; it needs YWC running on a Windows PC.

**Choosing the microphone and speaker.** The Voice Control section also lets you pick which **microphone** the recogniser listens to and which **speaker** the spoken confirmations play through, each with a **Test** button. Leave them on the Windows defaults to follow your system settings — but if your default output is tied up by another program (WSJT-X, rig audio) you may never hear the confirmations, so it's worth picking your own speakers here. Picking a device in YWC does **not** change your Windows defaults.

Both lists are read once when the Settings page opens, so a microphone or headset plugged in *after* that won't be in them. Each list has a **Refresh** button beside it that re-scans without reloading the page — plug the device in, press Refresh, and it appears.

After restart, you should see a **mic button on the Index page beside each VFO panel** — VFO A's next to VFO A's band/mode controls, and (on dual-receiver radios) VFO B's next to VFO B's. If you don't see them, jump to [§17.4 Troubleshooting](#174-troubleshooting).

The mic buttons are on every main view:

- **Classic** (the Index page): beside each VFO panel, as above.
- **Experimental UI**: inside the **VFO A** and **VFO B** panels.
- **Radio**: press the **VOICE** key under WINDOWS. The VOICE window has a mic for MAIN and, on dual-receiver radios, one for SUB, each with its step size, plus a **VOICE SETUP** link. The key only appears when voice control is on.

They all work the same way, and right-clicking any of them shows the command list.

### 17.3 Using the mic buttons

Each mic button is a **press-and-hold** control — it doesn't latch. The two VFOs' buttons are independent, but only one can be listening at a time (there's a single speech engine underneath); holding one button while the other is already listening simply has no effect until you release the first.

1. **Press and hold** a VFO's mic button. The button has three clear states so you can always tell what it's doing: **amber** when it's armed (pointer over it, not yet listening), a **pulsing red, pressed-in** look while it's listening, and **green** for a moment when a command was recognised. The pressed-in shape change (not just the colour) is there to help if colour alone is hard to make out.
2. **Speak the command clearly** at a normal volume.
3. **Release** the button. The engine processes what it heard.
4. If the phrase matched the grammar, that VFO responds within a fraction of a second. The button returns to its idle colour.
5. Bold text under the button shows the **last phrase recognised** and which command it matched — useful for spotting misrecognitions ("set frequency to forty metres" instead of "go to forty metres", say).

If you change your mind mid-phrase, just release the button without speaking. Nothing is sent to the radio unless a full grammar match is found.

**Right-click a mic button** (on desktop) to pop up the full list of commands you can say, grouped by category. The list is generated live from your current phrase set, so it always matches what your installation actually responds to — including any phrases you've customised — and it's a quick on-screen reference without leaving the main page. The **Voice Setup** link at the top of the list opens the page where you test each word with your own voice (§17.8). Close it with the red **✕** or the **Esc** key.

**Low-confidence matches are rejected.** If you say something the engine isn't sure about — a phrase outside the grammar, background noise during PTT, an ambient TV in the room — the recognition is dropped rather than fitted to the closest rule. This stops random audio from accidentally firing a "set mode" or "go to band" command that would change the radio's state without you intending it. The "Last heard" hint under the mic button shows what the engine almost picked up; the Diagnostics block on the Settings page logs it as "Low-confidence match".

**Commands that transmit have to be confirmed.** The recogniser always picks its closest phrase, so ordinary speech can be taken for a command: in testing, the word "transmission" matched "transmit on" with a high score. So "transmit on" and the other transmit phrases, "tune antenna", and any custom macro that keys the radio never act straight away. You hear *"Are you sure?"* and the voice status shows that it's waiting. Say **"confirm"** within 6 seconds and the command runs. You can keep holding the button or let go and press it again. If you say any other command, or say nothing, the radio stays on receive and the transmit command is dropped. The question doesn't contain the word "confirm", so that the app can't hear itself through your speakers and answer its own question.

The transmit command and "confirm" must each score 0.85 or better, where other commands need 0.5. Below that the radio stays on receive, and if spoken confirmations are on you hear *"Not transmitting, not heard clearly"*. A distant or low-quality microphone may rarely reach 0.85: if so, those commands will need repeating, or use the button on screen. Commands that stop transmitting aren't affected: "stop transmitting" needs only the normal score and no "confirm".

The Settings page → Voice Control section has a **Diagnostics** block that shows the current state of the engine, the last phrase heard, the last intent matched, and any error message. Open it in another browser tab if you want a live view of what voice control is doing.

### 17.4 Troubleshooting

**No mic buttons on the Index page.**
- Did you tick "Enable voice control" in Settings *and* restart YWC? The toggle only takes effect on next launch.
- Only one mic button (VFO A's)? That's expected on single-receiver radios (FTdx10, FT-710, FTDX3000, FT-991A) — there's no independent VFO B to target.
- Open the Settings page → Voice Control → Diagnostics. If the **State** is anything other than `Idle`, there's an engine error — read the **Last error** line.
- If Diagnostics shows the active language's Windows speech pack isn't installed, install it (Windows → Settings → Time &amp; Language → Speech → Add a language) — see [§17.2](#172-enabling-voice-control).

**Mic button is there but commands don't do anything.**
- Open the **Diagnostics page** (`http://localhost:8080/Diagnostics`), click the **Voice Control Log** button at the top, then click **Refresh**. This shows the recent voice events (start / stop / heard / rejected / dispatched) from today's log without you having to find or parse the raw log file. Click **Copy to clipboard** to grab them for a bug report.
- You should see `SAPI recogniser ready` shortly after YWC startup and a `Rejected (best alt: '…')` line for each unmatched press. The "best alt" is the engine's best guess at what you said — if it's wildly wrong, the mic itself may have a problem (try Windows Sound settings → Input → speak and see if the level meter responds).
- If the log shows `Rejected (best alt: '<your phrase>')` and your phrase looks correct, the grammar wording isn't matching what you said. Try one of the alternative phrasings listed in [§17.1](#171-what-you-can-say), or open a [GitHub discussion](https://github.com/mm5agm/Yaesu_Web_Control/discussions) and propose a new phrasing.
- The raw log file lives at `%APPDATA%\MM5AGM\Yaesu Web Control\logs\ywc-YYYYMMDD.log` if you ever need the unfiltered version (e.g. CAT command traffic, SDR worker status, etc.), but the Diagnostics page is the right tool for voice-specific issues.

**A lot of commands are misheard, or the "best alt" is close but wrong.**
- A **very quiet microphone** is the usual cause — the engine gets too little signal to be confident, so correct recognitions get dropped and marginal ones get mis-fitted. YWC now amplifies a weak mic automatically, but if recognition is still poor, move closer to the mic, or raise the input level in Windows → Sound settings → Input (and check any hardware `-10 dB / 0 dB` pad switch on the mic itself is set to `0 dB`).
- For the specific case of **"twenty metres" being heard as "eighty metres"** (or vice versa), use the digit forms **"two zero metres"** / **"eight zero metres"** instead — see [§17.1](#171-what-you-can-say). They can't be confused the way the natural words can.

**"Tune up" doesn't seem to do much.**
- Check you're watching the VFO panel whose mic button you actually pressed — each VFO steps independently, so "tune up" spoken into VFO B's button moves VFO B, not VFO A.
- Each VFO's step size is shown (and changeable) in the dropdown next to that VFO's mic button, default **10 kHz**. If it's set small (e.g. 1 Hz or 10 Hz) the movement can be easy to miss. Change it with the dropdown or by voice: "set step to ten kilohertz". This is the same per-VFO step the spectrum mouse wheel uses (§5.4), so setting it here changes the wheel too.
- If you need bigger jumps use "set frequency to …" or "go to … metres" instead.

**Speech engine works for a while then stops responding.**
- Restart YWC. The engine is held alive across recognitions, and on rare Windows audio-stack hiccups it can lose its mic handle. Restart is the cleanest fix; if you see this often, report it on GitHub with the log.

### 17.5 Privacy

- All speech recognition happens **locally on your PC** through the Windows SAPI 5 engine. No audio is uploaded to Anthropic, Microsoft, Amazon, or anyone else.
- Recognised phrases are written to YWC's log file (`ywc-YYYYMMDD.log`) so that misrecognitions can be diagnosed. If that's a concern, set the log retention / rotation in Settings, or simply disable voice control when not in use.
- Nothing leaves the PC except the standard CAT commands going to the radio over the serial port.

### 17.6 Adding your own commands

The voice command grammar is **data, not code** — it lives at `%APPDATA%\MM5AGM\Yaesu Web Control\Grammars\<culture>\Commands.<culture>.json` and is edited live from **Settings → Voice Control → Voice Phrases**:

- **Voice Phrases editor.** Every command family from the [§17.1](#171-what-you-can-say) table is listed with its trigger phrases in an editable grid — add, remove, or reword phrases, one or more per row, comma-separated. **Save phrases** writes immediately and takes effect with no restart; **Validate** checks for empty/duplicate entries before you save. A phrase you say on its own (a trigger, a simple command or a custom command) must belong to one command only. A value word said after a trigger, such as **off** in "attenuator off", "preamp off" and "A G C off", can be used by several commands, so the editor doesn't flag it *(fixed in v2.5.6: earlier versions warned about "off" in the built-in set)*; **Reset to defaults** restores the built-in English (UK) set.
- **Test this pack.** A dry-run tester — speak a command and see what's recognised without sending anything to the radio, useful for checking a reworded phrase actually matches before trusting it live. A command that transmits shows **Say confirm** in the Trace and goes no further until you say "confirm", dry run or not.
- **Version history.** Every save (and every pack import) snapshots the previous version — up to the last 5 — so a bad edit or import can be undone from **Show version history**.
- **Export / import as a language pack.** **Export language pack** bundles the current phrases, a generated `.srgs` reference copy, and author/description metadata into `YWC-VoicePack-<culture>-vN.zip` — share it on the [GitHub Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) group. **Preview import** lets you inspect another pack's contents before installing it.
- **Open user grammars folder** jumps straight to the `Grammars\` folder in Explorer if you'd rather hand-edit the JSON or inspect the generated `.srgs` file (a human-readable reference copy, not what the engine actually loads).
- **Advanced mode** (off by default) allows a Custom Command's CAT string to be anything, not just a recombination of prefixes the built-in Core Commands already send. Only enable it if you trust the source of any pack you import.

If there's a particular command or phrasing you'd like added to the *built-in* defaults (as opposed to your own local edit), please file it as a GitHub issue or discussion.

### 17.7 More languages

Only **English (UK)** ships as the built-in default, but the language pack system itself is already multi-language. As of v2.4.1 an **English (US)** pack is also available — same commands and phrases as the UK default, with US spelling ("meters" instead of "metres"). Get it from `/voice-packs/YWC-VoicePack-en-US-v2.zip` on your running YWC instance and install it via **Preview import** below.

1. **The Windows speech pack for the target language must be installed** on the operator's PC (Windows → Settings → Time &amp; Language → Speech → Add a language). Microsoft ships full recognition packs for US English, French, German, Spanish, Italian, Japanese, Mandarin Chinese, Brazilian Portuguese and Australian English (the list shifts between Windows releases). Some languages only ship voice synthesis, not recognition — those can't be used for voice control regardless of what YWC does.
2. **A phrase pack for that culture.** The **Active language** dropdown in Settings → Voice Control lists every culture with an installed pack (a ✓ or ⚠ shows whether Windows also has a matching recogniser). Installing a new one means either importing a `YWC-VoicePack-<culture>-vN.zip` someone else has authored and shared (**Preview import** → **Install**), or hand-authoring `Commands.<culture>.json` and dropping it into `Grammars\<culture>\` via **Open user grammars folder** — the semantic keys (intent names, parameter vocab) stay identical to the English defaults, only the phrases change.
3. **Switching locale takes effect immediately** — no restart needed, unlike the initial enable toggle.

The **Voice Phrases editor** itself currently only edits the **en-GB** pack in place; editing an *installed non-English pack* through the same in-app grid isn't wired up yet — for now, translate by hand-editing that culture's JSON file directly, or ask a fluent speaker to export their pack after editing it locally. If you'd like a particular language prioritised for a built-in default, or want the editor to support editing other locales directly, please open a GitHub discussion or issue and mention it.

### 17.8 Voice Setup: test your words

(*new in v2.5.7-pre2*)

**Voice Setup** shows every voice word as a big tile, so you can test each one with your own voice, your own mic and your own room. Open it from **Settings → Voice Control → Open Voice Setup**, from the link at the top of the voice command list (right-click a mic button), or go to `/voice-setup`. Voice control must be turned on, and the Windows speech pack for the active language installed (§17.2). **Teach Windows your voice first** (§17.2, step 6): untrained, most number words fail.

**Nothing is sent to the radio from this page.** It only listens and shows what it heard, so it's safe to test any word.

**Testing a word**

1. Click (or tab to and press Space on) a tile. A big **Say "fourteen"** appears, with a beep.
2. Say the word. You get three tries in a row, each up to 8 seconds. After each one the screen shows **✓ Heard**, **✗ Not heard**, **~ Nearly**, or the word it heard instead.
3. The tile then shows the result:
   - **Green ✓ Works**: all three tries were heard, and none was heard as a different word.
   - **Red ✗ Not heard**: at least one try was missed, or heard as another word. If it heard another word, the tile shows it ("heard: forty").
   - **Orange ~ Nearly**: the speech engine's best guess was the right word, but it wasn't sure enough to act on it (the tile shows how sure, for example "nearly (35%)"). Live voice control would ignore a try like that. Say the word a little more clearly or closer to the mic, or train Windows to your voice (below).
   - **Orange, Not tested**: not tried yet with this mic and language.

   The three dots on a tile are the last three tries: green for heard, orange for nearly, red for missed.

Each try is heard against all the words in the group, not just the one on the tile. That's how a near miss shows up: if you say "fourteen" and it hears "forty", you know those two sound too alike for this mic.

**The groups**

- **Numbers**: the words every frequency is made of: the whole MHz you can say (only those in the ham bands your radio tunes, see §17.1: no 144 or 430 MHz words on a radio that stops at 4 m), the digit words after the point ("zero" to "nine"), the decimal word ("point"), "megahertz" and the start words ("tune to"). "Twenty one" has no tile of its own: once "twenty" and "one" work, it does too.
- **Whole frequencies**: a few full frequencies said in one go, such as "tune to fourteen point zero seven four megahertz". Words that work alone can still fail in a run. If one fails, check the red Numbers tiles first. 2 m and 70 cm examples appear only on radios that tune those bands.
- **Modes**: one tile per mode word, in the same order as the mode list on the main page. Each tile is headed with the mode as the list names it (**DATA-U**, **RTTY-L**, **D-FM-N**), with the word to say underneath, such as "data upper" or "ritty". A mode with two words has two tiles. PSK appears on most radios; the FT-991A has C4FM instead.
- **Bands**: the words for each band, and the start word. Bands your radio can't tune are left out: "two metres" and "seventy centimetres" show only on a radio with 2 m and 70 cm, such as the FT-991A.

The tiles come from the active voice pack, so if you change a phrase in the **Voice Phrases** editor, or switch language, the tiles change too.

**The bar under the tiles**

- **Back** and **Next** move between pages. **Page 2 of 4** says where you are.
- **Test this page** tests every tile on the page that isn't green, one after another, so a switch user doesn't need to pick each tile. When the whole page is green it tests them all again. **Stop testing** (or **Stop** on the big panel, or Esc) stops after the current try; a word stopped part-way isn't saved.
- **Grid size** sets the number of columns and rows, each 1 to 6. 3 × 3 suits a tablet across the room; 5 × 5 suits a big monitor. The word text grows and shrinks with the tiles, and the page tells you if it's getting too small to read. The size is saved with your settings.
- **Hear tries** plays back what the speech engine heard on a tile's last try. Tap **Back to testing** when done.
- **Not for me** is for words you'll never say. Tap it, then tap each tile you won't use, such as "one seven metres" if you always say "seventeen metres". The tile goes, and the word leaves your voice words, so the speech engine stops listening for it and can't mishear something else as it. Tap **Back to testing** when done. See **Words you won't say** below.
- **Undo** brings back the last tile you hid, and its words.
- **Show hidden (3)** brings back every hidden tile and its words (tap twice to confirm).
- **Clear results** wipes the results for this language and mic (tap twice to confirm). Your voice words are not changed.

**Words you won't say**

You only need to test the words you'll use. **Not for me** takes a word out of your voice words only where something else still says the same thing, so every mode, band and frequency can always be said:

- **Modes and Bands**: the word leaves your voice words, unless it's the only word for that mode or band, or the only start word. Then the tile is only hidden, and a message says why.
- **Numbers**: the digit words, "point" and "megahertz" are in every frequency, so those tiles are only hidden. Other number words leave the frequency names that use them, where the number keeps another name: hiding "hundred" takes out "one hundred and forty four" but keeps "one forty four".
- **Whole frequencies**: only hidden.

Hidden tiles are kept per language, in `%APPDATA%\MM5AGM\Yaesu Web Control\Voice\setup-hidden.json`. To bring a word back by hand, add it again in the **Voice Phrases** editor.

Results are kept per language and per microphone, in `%APPDATA%\MM5AGM\Yaesu Web Control\Voice\setup-progress.json`, so a new mic starts a fresh set. No recordings are kept.

**If a word keeps failing**, try it a little louder or closer to the mic, or try a quieter room. You can add other words for it in the **Voice Phrases** editor (for example "niner" for nine) and test those. A later version will suggest other words on the page itself.

**If words still come up ~ Nearly or Not heard**, run the Windows voice training again ([§17.2](#172-enabling-voice-control), step 6). Each run adds to what it has learned. Then test the failed words again here.

---

## 18. Remote Audio

Remote Audio is Fabio Valente's (CR7CDC) work (#92, #112); I tested it on my FTdx101MP and on a Raspberry Pi 3B.

Remote Audio streams **radio RX → browser speakers** and **browser microphone → radio TX** over a dedicated WebSocket on the YWC host. PTT remains the normal Index **TX** button (or optional TX toggle key). It is intended for **LAN or VPN** use (for example WireGuard) as a simpler alternative to running Mumble or SonoBus alongside YWC.

> **In Docker:** `docker-compose.yml` passes the host's sound devices through by mapping `/dev/snd`. If the radio's USB codec isn't listed, set `YWC_AUDIO_GID` to the host's audio group (`getent group audio`; usually 29 on Debian and Raspberry Pi OS). Then choose the codec in **Settings > Remote Audio**.

### 18.1 Radio setup

1. Connect the radio’s USB cable so the PC sees both CAT and USB audio.
2. In the radio menu, set **MOD SOURCE** to **REAR** with **REAR SELECT = USB**, or **MOD SOURCE = USB** on models that use that wording (e.g. FT-710). Same idea as FT-Control / digital-mode USB audio.
3. Confirm the OS lists the radio’s USB audio endpoints. Factory names are usually variants of **USB Audio CODEC** (e.g. Microphone/Line for recording, Speakers for playback). Many operators rename them in the OS sound panel (e.g. to “FTDX101”) — that is fine; pick the renamed entry in YWC.

### 18.2 YWC host setup

1. Open **Settings → Remote Audio**.
2. Enable **remote audio**.
3. Pick **Radio RX device** (capture / what you hear) and **Radio TX device** (playback / where mic audio goes). Both are **required** when the feature is on — YWC will not fall back to the PC’s default mic/speakers (blank TX previously caused browser-mic feedback into the room). Use **Refresh device list** after plugging the radio in. On Windows only **WASAPI** devices are shown. The sound card inside your Yaesu is marked **★**: pick its recording side (Line or Microphone) for RX and its playback side (Speakers) for TX. Other entries that look like a USB codec are sorted first and marked 📻; renamed devices stay in the full list without a mark.
4. **Save Settings**. RX/TX software gain is adjusted later via **Mic & Gain** on Home (or the pop-out), not on this page.

Setting **Radio RX device** on its own — with remote audio left off — is enough for the Filter Function Display on the main page to show the receiver's audio spectrum (§5.7); the **Show the radio's RX audio in the Filter Function Display** switch on this card turns that off.

### 18.3 HTTPS for remote browsers

Browsers only allow the microphone on a **secure context** (`https://` or `localhost`).

1. Under **Settings → Web / HTTP**, enter any WireGuard/LAN IPs or hostnames under **Certificate SAN hostnames / IPs**.
2. Click **Generate self-signed certificate**.
3. Enable **HTTPS**, note the HTTPS port (default **8443**), **Save Settings**, and **restart YWC**.
4. On the remote machine, open `https://<host>:8443` (not the HTTP port). Accept the certificate warning once (Advanced → Proceed), or trust the cert in the OS if you prefer.

Local testing on the same PC can use `http://localhost:8080` without HTTPS.

### 18.4 Operating

1. Open the Index page (over HTTPS if remote).
2. Click **Start audio** on the Remote Audio bar. Grant microphone permission when asked.
3. You should hear RX audio; speak into the mic (levels show on the bar). Use **Mic & Gain** to pick the browser microphone, choose **Opus** or **PCM16**, and adjust RX/TX software gain (codec and mic choice are remembered in the browser; gain is saved on the host).
4. Use **TX** / your TX toggle key to key the radio (on Home or on the Remote Audio pop-out). Audio flows continuously (like Mumble); CAT controls PTT.
5. **Mute mic** / **Mute RX** as needed. **Stop** ends the session and closes host audio devices.
6. Only **one** audio session is allowed at a time; a second browser is rejected busy.

The status line shows the active codec while streaming (for example `Streaming (opus)`). A codec change requires stopping and reconnecting remote audio — it does not apply to an active session.

#### Pop-out window (keep audio while changing pages)

Audio on the Index page stops when you leave Home (for example to open **Settings**). To keep streaming:

1. Click **Pop out** on the Remote Audio bar. A small **Remote Audio** window opens.
2. If you were already streaming, YWC hands the session to that window (brief reconnect). Otherwise click **Start audio** in the pop-out.
3. Leave the pop-out open while you use Settings or other pages. Home shows status such as *In pop-out window (streaming)*; mute switches on Home still control the pop-out session. Filter-scope on Home keeps receiving live RX spectrum from the pop-out. The pop-out has its own **TX** button (same PTT as Home) and a **VFO A / VFO B** badge for the current transmit VFO; it also honours the same **TX toggle key** from Settings when that window is focused. TX on/off stays in sync with the main window when Home is open.
4. **Stop** on Home stops the pop-out session. **Close** in the pop-out (or closing the window) ends audio and returns control to Home.
5. If the browser blocks the window, allow pop-ups for the YWC site and try again.

### 18.5 Troubleshooting

| Symptom | What to try |
|---------|-------------|
| Mic permission denied / “requires HTTPS” | Use the HTTPS URL; regenerate the cert with the IP you type in the address bar; restart after enabling HTTPS. |
| No RX sound | Check Radio RX device; confirm radio AF gain / USB volume; look at the RX meter while Start audio is active. |
| TX keys but no modulation | Confirm MOD SOURCE / USB; check Radio TX device is the radio USB **Speakers**/playback endpoint (not PC speakers); unmute mic; watch the TX meter while speaking. |
| TX keys and you hear yourself in the PC speakers | Radio TX device is wrong (or was left blank on an older build). Set it to the radio USB playback / Speakers endpoint and Save. |
| Choppy audio | Prefer wired Ethernet/VPN; reduce other load; stay on LAN/VPN (no TURN/WebRTC in v1). Use **Opus** instead of PCM16 on limited links (see [§18.6](#186-audio-codecs-opus-vs-pcm16)). |
| “Audio session busy” | Stop audio in the other tab/browser (or pop-out window) first. |
| Audio dies when opening Settings | Use **Pop out** before leaving Home so the session lives in the separate window. |
| Pop-out blocked | Allow pop-ups for the YWC origin; click **Pop out** / **Open pop-out** again. |
| Devices missing from the list | Unplug/replug USB; Refresh device list; check OS privacy permissions for microphone (host process). |
| Session connects but no RX (RX meter stuck at 0) on macOS | macOS treats the radio USB **recording** endpoint as a microphone. Grant **System Settings → Privacy & Security → Microphone → Yaesu Web Control**. If the app was built without `NSMicrophoneUsageDescription`, macOS never prompts and PortAudio still “opens” the device but returns silence — rebuild/reinstall a DMG that includes that key (see `scripts/macos/build-dmg.sh`), then allow Microphone when prompted. |
| Wrong browser mic | Open **Mic & Gain** on the Remote Audio bar (or use the pop-out controls) and pick the right browser microphone. Choice is remembered in the browser. |
| Opus unavailable / forced to PCM16 | The browser needs WebCodecs `AudioEncoder` / `AudioDecoder` (current Chrome, Edge, or Chromium). Older Safari/Firefox builds may only offer PCM16. |
| Voice Control vs radio USB | Keep Voice Control’s mic on your headset; leave Remote Audio devices on the Yaesu USB endpoints. |

### 18.6 Audio codecs (Opus vs PCM16)

Remote Audio always samples at **48 kHz mono** on the host bridge. What changes is how those samples are packed on the WebSocket:

| | **Opus** (default / recommended) | **PCM16** |
|--|--|--|
| What it is | Compressed speech (VOIP-style) | Uncompressed 16-bit samples |
| Approx. payload per direction | **~32 kb/s** | **~768 kb/s** |
| Duplex (RX + TX) | Roughly **~64 kb/s** (+ framing) | Roughly **~1.5 Mb/s** (+ framing) |
| Audio quality | Good for SSB / voice; may soften noise floor slightly vs PCM | Bit-for-bit transparent (aside from gain / device resampling) |
| Best for | Limited bandwidth, VPN, cellular, choppy links | Fast LAN when you want maximum fidelity or Opus is unavailable |
| Browser requirement | WebCodecs Opus encode/decode | Any modern browser |

**Preference:** YWC offers **Opus first** whenever the browser supports it. Choose **PCM16** only if you need uncompressed audio on a fast LAN, or if Opus is greyed out in your browser.

Both directions use the same codec for a session. Stop remote audio and connect again after changing the selector.

---

## 19. Radio Display

Radio Display captures the radio's **external video output** (or any USB UVC webcam) on the YWC host and streams it to the browser as **MJPEG**. It complements CAT control when you need to see menus, meters, or status that are not exposed over CAT. No OBS or separate streaming app is required.

**This feature is Fabio Valente's (CR7CDC) work, not mine.** He designed it, wrote it and carried it through three pull requests (#97, #117 and #120). All I did was test it on my FTdx101MP and make a couple of suggestions along the way. If it is useful to you, he is the one to thank.

**Two videos** made by other radio amateurs, both on the [M8KHC YouTube channel](https://www.youtube.com/@M8KHC), that explain the problem with the Yaesu DVI to monitor connection and how to overcome it:

- **Yaesu DVI-D to HDMI — investigation:** <https://www.youtube.com/watch?v=dtlziYEsXxE> — the possible problems with taking video off the radio's DVI-D socket. Watch this one *before* you plug anything in.
- **Capturing Yaesu video:** <https://www.youtube.com/watch?v=1EY7m5e91TI> — the feature in action: the radio's screen in the browser, with the CAT scope controls driving it.

**What I use.** These are the two parts on my bench. Other cables and capture sticks may well work, but these are the ones I can vouch for:

- **DVI-D to HDMI cable:** <https://www.amazon.co.uk/dp/B0002GRUIC?th=1>
- **HDMI to USB capture card:** <https://www.amazon.co.uk/dp/B0C4STMPS2?th=1>

![The Radio Display card on the main page with the radio's screen showing, and the scope Controls column docked beside it, its MULTI group open with the Main and Sub audio scopes from the ACC board](pictures/Radio_Display_Docked.png)

### 19.1 Hardware chain

```text
Radio DVI-D / HDMI video output
            │
            ▼
    Suitable DVI-D→HDMI cable / adapter (model-specific — see §19.2)
            │
            ▼
  HDMI→USB capture dongle (UVC)
            │
            ▼
 Computer / Pi / Docker host running Yaesu Web Control
            │
            ▼
        Web browser (Index panel or /RadioDisplay pop-out)
```

Typical radio panel resolutions are modest (e.g. FTDX-10 **800×480** or **800×600**). Many cheap capture sticks still open at **720p/1080p** — leave **Max width** at **800** so the host downscales before JPEG encode (important on a Raspberry Pi). On Windows and macOS the host picks **one** capture size for **15 / 30 / 60 fps** (this is what **Auto size** on the panel does; you can override it — see §19.3): a 4:3 mode at least 800 px wide when the dongle has one (typically **800×600** after scale, or 1024×768 → 800×600). Changing FPS does not jump between 640×480 and 720p. **640×480** is used only if the dongle has nothing ≥800 wide. **60 fps** may stay ~30 if that 4:3 pin cannot run 60 — the size stays put rather than switching to 1080p60. The **15 fps** setting is paced in software even when the pin’s floor is 20.

#### Set the radio's output resolution first

Before touching anything in Yaesu Web Control, check what the radio is actually
sending. All three radios with a DVI-D output have the same menu item, and it
matters more than any setting on my side:

| Radio | Menu path | Values |
|---|---|---|
| FTDX101MP / D | DISPLAY SETTING → EXT MONITOR → **PIXEL** | 800×480 / 800×600 |
| FTDX10 | DISPLAY SETTING → EXT MONITOR → **PIXEL** | 800×480 / 800×600 |
| FT-710 | Menu **04 (EXT-MONITOR) → 02 PIXEL** | 800×480 / 800×600 |

**The factory default is 800×480, and I recommend changing it to 800×600.**

Here is why. At the default **Max width** of 800 the host picks an 800×600
capture, because that is the 4:3 mode most dongles offer — almost none of them
offer 800×480 at all. If the radio is still set to 800×480, the dongle has to
turn 480 lines into 600, and on the two dongles I have measured it does that by
**stretching the picture to fill the frame rather than adding black bars**. The
result is a silently squashed display, about 25% too tall, with nothing on
screen to tell you it has happened. Setting the radio to 800×600 makes the whole
chain pixel-for-pixel with no scaling at either end.

If you would rather leave the radio on 800×480, set the **capture size**
dropdown to a 16:9 mode instead — 1280×720 is within about 7% of 5:3, which is
far closer than 4:3 is. It costs more bandwidth for no extra detail, but the
geometry will look right.

#### Bigger is not better

It is tempting to raise **Max width** for a sharper picture. It does the
opposite. The radio only ever sends 800 pixels across, so every larger capture
mode is the dongle's own scaler inventing pixels — no additional detail exists
to recover. I measured this on my FTDX101MP by comparing the spatial frequency
content of native and upscaled captures: the 800×600 capture carries real
detail all the way to the limit, while a 1920×1080 capture of the same screen
has had its fine detail attenuated by more than 25 dB by the interpolation. The
larger frames are both **softer** and considerably more expensive:

| Capture mode | Mean frame | At 15 fps |
|---|---|---|
| 800×600 (native) | 78 KB | 1.2 MB/s |
| 1280×960 | 114 KB | 1.7 MB/s |
| 1920×1080 | 158 KB | 2.4 MB/s |

So leave the capture size on **Auto** unless you have a specific reason not to.
It gives the best picture *and* the lowest load — which is unusual enough to be
worth stating plainly. If you want to see this for yourself, the **capture
size** dropdown on the Radio Display panel lets you switch modes and compare
(§19.3).

### 19.2 Electrical safety

Yaesu Web Control does **not** supply or electrically protect video adapters or capture hardware.

- Verify that any **DVI-D→HDMI** cable or adapter is electrically suitable for **your** radio model before connecting.
- Do **not** assume every passive DVI-D→HDMI adapter is safe on every Yaesu transceiver.
- Follow the radio manufacturer's guidance and published investigations of Yaesu video-output interfaces. The investigation video on the M8KHC YouTube channel (<https://www.youtube.com/watch?v=dtlziYEsXxE>), made by another radio amateur, goes through the possible problems with the DVI-D socket — watch it before connecting anything.
- Treat the capture chain as an external accessory under your responsibility.

### 19.3 Settings and Index panel

1. Open **Settings → Radio Display** and enable **Radio display**, then Save.
2. In the same Settings section, choose the capture device (your HDMI dongle, often **USB Video**) and leave **Start the picture automatically** ticked. The Setup Wizard has the same three choices. The **Radio Display** card then appears on the Classic, Experimental and Radio pages and starts by itself when the dongle is plugged in. Untick auto start if you'd rather press **Start** yourself; the **Auto** box on the panel is the same setting, saved in YWC, so it applies on every page and browser. Two dongles of the same model show the same name, so the list adds a short tag from the USB socket each is plugged into, for example **USB Video (#0, 35a07035)**; on Windows that tag, not the number, is what YWC remembers.
3. **Capture size** — in the panel's gear menu (Experimental) or beside the frame rate.
   **Auto size** (the default) lets the host rank the dongle's modes and pick
   the one that matches a radio panel, which is the right answer for almost
   everyone; read §19.1 before overriding it, because a larger mode is nearly
   always the dongle upscaling the same 800-pixel-wide picture rather than
   showing you more of it. The list contains only the **MJPEG** modes the
   device actually advertises — an uncompressed mode at the same size is the
   USB2 low-frame-rate trap and is never offered. Changing this **restarts the
   capture** (the pin is chosen when the device is opened), so the picture
   drops for a second or two. A size you picked that a later dongle does not
   offer silently reverts to Auto rather than leaving the panel unable to open.
   The dropdown is hidden when the host cannot enumerate modes — on macOS, and
   on any device with no MJPEG mode at all.
4. Frame rate (**15 / 30 / 60 fps**; default **15**) and image quality (**Low / Medium / Max** = 40 / 65 / 85; default **Max**) are chosen on the same card. The FPS list is a **target** — USB bandwidth, JPEG encode, and host CPU can still deliver less. Rates above what the capture device advertises (for example **60** on a 30 fps stick) are hidden. **Max** keeps the capture JPEG (least CPU when the dongle already sends MJPEG). **Low** / **Medium** recompress — smaller stream, more CPU. Prefer **15 fps** on a Raspberry Pi; use Low/Medium there only if the link needs a smaller stream. On Windows/macOS, 15 / 30 / 60 share the same panel-sized pin (see §19.1); the badge should track the dropdown (15 via pacing if the pin floor is 20).
5. Other controls:
   - **Start / Stop** — attach or release the MJPEG viewer (Stop lets the host drop the dongle after a couple of seconds)
   - **Fit / Fill** — two-button toggle on the video bar: **Fit** (`object-fit: contain`, whole TFT visible) or **Fill** (cover, pane filled and edges may crop). On the Index card, **Fill** is capped to the radio’s aspect ratio so a wide or short pane never crops the TFT to a header strip — Fit and Fill may look nearly the same there. In the pop-out window, Fill is true cover and may crop when the window is not roughly 4:3.
   - **Fullscreen** — fullscreen the card
   - **Pop out** — opens `/RadioDisplay` in a separate window you can move to another monitor; on Classic it closes the card, on Experimental the panel says the picture is in its own window. If you were streaming, the pop-out keeps the stream. The Radio page's **POP OUT** does the same
   - **Reattach** (pop-out) — returns the stream to the main window and closes the pop-out
   - **Close** — stops the stream and closes the panel (Show button restores it); preference stored in the browser

If the capture dongle is unplugged (or the host cannot open the saved device), the badge stays **Disconnected**. Recovery: (1) check the dongle is plugged in, (2) if in doubt, press **Refresh** in Settings → Radio Display and confirm the right device is chosen, (3) click **Start**. Windows camera indexes can move when devices are replugged — do not assume the old index still refers to the same camera. The host does **not** automatically reopen whatever camera now sits at the old index (that would be the laptop webcam on many PCs). **Auto** still means start when the panel opens with a saved device, not retry after an unplug; reloading the page while disconnected also leaves capture halted until you press **Start** or choose a different device in Settings.

Capture opens while at least one browser is viewing the stream, and stays open for a couple of seconds after the last viewer disconnects so **Pop out** / **Close** does not tear down the USB capture device mid-handoff. After that idle window the host releases the dongle so an idle Pi pays no capture CPU. Max width stays at **800** (host default) for modest radio panels — except when you have chosen a capture size explicitly, in which case that width is used for the encode too, so a mode you asked for by name is not then quietly scaled back down.

### 19.4 CAT scope controls

The Radio Display picture is a live capture of the radio’s TFT. Clicks on that image never reach the touchscreen (the dongle is one-way). On radios that expose the spectrum scope over CAT (`SS`), a **Controls** button on the video bar (next to FPS / quality) shows scope controls beside the video by default — the stream on the left, buttons on the right — so nothing floats over the picture. Hide the column with **✕** on the column header (or **Controls** on the video bar); the video recentres. **Controls** only shows or hides the panel — when hidden, click it again to bring controls back in the same layout (docked column or floating panel). The picture-in-picture icon on the column header switches to a floating panel; the sidebar icon on the floating panel pins the column again (hover either icon for its label). **✕** closes the panel without changing layout mode. Drag the column’s left edge to widen or narrow it (Arrow keys nudge when the edge is focused; Home/End jump to the limits; double-click restores the default width); the choice is remembered in the browser. **Reattach** from the pop-out window restores the controls panel in the same docked or floating layout you had before pop-out.

On the **FTdx101MP/D**, with the radio in MONO W/F, YWC also treats the captured picture as a control surface: hover over the spectrum or waterfall for the frequency under the cursor, click to tune that VFO, click the ANT / ATT / IPO / R.FIL / AGC readouts to cycle them, and click CURSOR / SPAN / 3DSS / HOLD for the same CAT scope commands as **Controls**. The frequency is measured from the radio’s own VFO marker line, so it is right whatever the span. MONO / MULTI / EXPAND / MEM CH have no CAT command — a click flashes that on the label rather than doing nothing silently. The **FTdx10** has the same overlay on its MONO W/F screen: no ANT target (one jack), and the soft-button row is CURSOR / 3DSS / MULTI / EXPAND / SPAN / SPEED, of which MULTI and EXPAND have no CAT command. **FT-710** has no click overlay.

On the **FTdx101MP/D**, clicking the meter at the top left of the picture opens a small **TX meters** box under it, the same choice the radio's own touch pop-up gives: **Left meter** PO / COMP / TEMP and **Right meter** ALC / VDD / ID / SWR. The one lit is what the radio is showing now. Click another and YWC sends it to the radio (CAT `MS`), and the meter on the picture changes to match. The box closes itself once you have picked a meter on each side, so both can be changed in one go; to change just one side, or to close it without choosing, use **×**, **Esc**, or a click anywhere else on the picture. These are **transmit** meters: the radio only moves their needles while RF is going out, so on receive (or in CW with the key up) they sit at zero whatever you pick. Normally YWC sets the FTdx101's meters to COMP + SWR while you transmit, because that is the only way it can read those two for its own gauges. Once you pick meters in this box, YWC leaves your choice on the radio during TX for the rest of the session, and reads COMP and SWR only when your choice shows them. So with TEMP + VDD picked, the radio's needles show temperature and supply voltage on transmit, and YWC's own COMP and SWR gauges read zero. Its power, ALC and ID gauges are unaffected. The box tells you which of YWC's gauges your choice leaves blank. Restarting YWC goes back to the COMP + SWR behaviour until you pick again. The **FTdx10** and **FT-710** have one meter with six choices; YWC knows the choices, but the overlay has no meter zone for them until the FTdx10's screen has been measured.

One limitation, the same on both radios: **EXPAND** grows the scope up over the readout row, and the radio does not report it over CAT (`SS` reports W/F vs 3DSS, placement and size, never EXPAND), so the overlay assumes EXPAND is off. With it on, the readout clicks land on scope and the top of the plot is wrong — press EXPAND on the radio to put it back. This is CAT, not the radio’s touchscreen, and it is not the SDR IF-OUT axis correction in §6.3 — the FTdx10 has no IF tap, and that correction stays on the FTdx101.

The controls change what the radio draws: Center / Cursor / Fix, 3DSS vs waterfall, Size (L / N / S — the size of the spectrum pane, see [§5.20](#520-radio-scope--the-radios-own-display-ftdx101mpd-and-ftdx10)), FFT SPAN, FFT SPEED, Level, Peak, Marker, Hold, Color / NB colour (FTdx101 only), and AF-FFT / OSC attenuators and timebase. The pop-out window behaves the same way. Your docked vs floating choice is remembered in the browser.

**FTdx10** and **FTdx101MP/D** show **Controls**. **FTdx101** also has MAIN / SUB (two independent scopes). **FTdx10** is a single receiver, so that row is omitted. **FT-710** stays off until the `SS` writes have been probed on that radio.

**MULTI** (scope + oscilloscope + AF-FFT on the TFT) has no CAT command on any supported radio. The MULTI group in YWC is collapsed by default — expand it for AF-FFT ATT (0 / 10 / 20 dB) and OSC ATT / timebase, which apply once MULTI is already showing on the radio. Press MULTI on the TFT; YWC cannot turn it on. The radio keeps the three in one CAT setting, so YWC reads them first and changes only the one you pressed. If the radio doesn't answer that read, YWC takes the other two from the ACC board's frames, or from what it last read or set itself, rather than setting them to 0 *(fixed in v2.5.6-pre17: on an FTdx10, each button set the other two back to 0)*.

The FTdx10 doesn't answer any scope read, so YWC doesn't ask it *(since v2.5.6-pre18)*. Its scope controls show what YWC last set rather than what the radio has. YWC saves the three AF-FFT and oscilloscope values when it changes them, so after a restart it starts from the last values it set, not 0. With the ACC board running, the board's frames show the radio's real settings and take priority. Without the board, a change made on the radio's own screen while YWC wasn't running isn't seen: press the button once in YWC, or set them on the radio again.

SPAN, display mode, and SPEED on the front panel live-sync the highlighted buttons while the controls are visible (docked column or floating panel).

If Radio Display is **off**, FTdx101 and FTdx10 still have a standalone **Radio Scope** card above the SDR panels with the same CAT controls. Enabling Radio Display hides that card so the buttons are not shown twice; use **Controls** on the video bar instead.

### 19.5 Raspberry Pi and Docker

**Bare metal (Linux / Pi):**

- Plug in the capture dongle; confirm nodes with `ls /dev/video*` and names under `/sys/class/video4linux/*/name`.
- Ensure the YWC process user can open the device (often membership of the **`video`** group).
- Keep **Max width ≤ 800** (host default) and prefer **15 fps** on Pi-class CPUs. **Max** quality keeps the capture JPEG (least extra CPU). **Low** / **Medium** recompress and add encode load — use them only if the browser link needs a smaller stream. Raising FPS to 30–60 increases load sharply.

**Docker:** map the V4L2 device and the host **video** group GID, similar to serial/audio:

```yaml
devices:
  - ${YWC_VIDEO_DEVICE:-/dev/video0}:${YWC_VIDEO_DEVICE:-/dev/video0}
  - ${YWC_VIDEO_DEVICE_ALT:-/dev/video1}:${YWC_VIDEO_DEVICE_ALT:-/dev/video1}
group_add:
  - "${YWC_VIDEO_GID:-44}"   # host `getent group video`
```

UVC dongles typically expose **video0** (capture) and **video1** (metadata). The device list is built from `/sys/class/video4linux`, which is visible even when the matching `/dev/videoN` is not mapped into the container — selecting an unmapped or metadata node fails with **Could not open capture device index N**. Map both nodes, add the **video** group, then choose the capture device (usually **USB Video (video0)**).

See comments in `docker-compose.yml`. Install the Silicon Labs (or other) serial driver on the **host** as usual; video uses the kernel UVC/V4L2 stack.

### 19.6 Troubleshooting

| Symptom | What to try |
|---------|-------------|
| Panel hidden | Enable Radio Display in Settings, then Show Radio Display; check Close was not pressed. |
| `/api/video/stream` → 403 | Feature disabled or no device key saved. |
| Black / disconnected | Wrong device index; another app holding the UVC device exclusively; unplug/replug. Unplug is reported as **Disconnected** and the host does **not** reopen that index (Windows may have given it to another camera). Recovery: check the dongle is plugged in (Settings → Radio Display, **Refresh**, to confirm the device), then click **Start**. `/api/video/stream` returns **409** while halted. **Auto** and page reload cannot bypass the halt. |
| Shows **Disconnected** a second after **Start**, though the capture box is still plugged in | Use v2.5.7-pre13 or later. Some capture boxes take about a second for their first picture, and earlier builds took that for an unplug. Now the first picture's timing is ignored, and the device is only given up after 4 late pictures in a row. |
| Panel blank while badge says Streaming | The MJPEG `<img>` connection dropped; it should reconnect on its own within a few seconds. Hard-reload if it does not. |
| High CPU on Pi | Prefer **15 fps**; confirm the dongle is not capturing full 1080p without downscale. **Low** / **Medium** quality add a recompress step. |
| Resolution jumps when changing FPS (640×480 vs 800×600 vs 720p) | Use a current build. 15 / 30 / 60 share one ≥800 4:3 pin when the dongle has one; **640×480** only if nothing is ≥800 wide. |
| 15 fps badge shows ~20 | Use a current build — the host paces to 15 even when the pin’s floor is 20. |
| Device list empty (Linux) | Check `/dev/video*`, `video` group, Docker `devices:` / `group_add`. |
| Could not open capture device index N (Docker) | That index is listed from sysfs but `/dev/videoN` is not in the container, or it is a metadata/codec node. Map `video0` **and** `video1`, set `YWC_VIDEO_GID` (`getent group video`, often 44), and select the capture node (usually video0). |
| Device list empty (macOS) | Launch via the `.app` / `scripts/macos/run-dev.sh` (not bare `dotnet run`), then allow **Camera** for Yaesu Web Control. |
| `Could not open capture device` on Intel Mac | OpenCvSharp’s `osx-x64` native library needs Homebrew **libavif**. Run `brew install libavif`, restart YWC, pick the device again. (Apple Silicon builds do not need this.) |
| Stream stays black / FPS stays 0 after allowing Camera | Quit YWC fully and relaunch via `scripts/macos/run-dev.sh` (or the DMG). The first permission grant must complete before OpenCV can deliver frames; also confirm the HDMI cable is live into the USB capture dongle. |
| Host app exits when stopping / popping out the stream | USB HDMI dongles crash if the capture graph is closed and immediately reopened. Use a current build — pop-out hands off the live device; Close waits ~2 s before release. |

OCR, capture-device audio, and WebRTC are **not** in this version. Clicks on the picture never reach the radio’s touchscreen; what a click does is send CAT for the spot you clicked (§19.4), and only on the FTdx101MP/D and FTdx10 in MONO W/F — everywhere else, drive the radio’s scope from **Controls** on the video bar.

---

## 20. CW Reader

The **CW Read** button on the main control panel opens a reader that listens to the radio's receive audio and prints the Morse it hears as text. It also offers a **Reader Mode** button that sets the radio up for decoding and puts your settings back afterwards, keeps a transcript of everything it decoded, and can turn a contact into a line in an ADIF log.

Nothing here transmits. The reader only listens. To answer the station you are reading, use **CW Send** ([§21](#21-cw-send)).

If you move MAIN out of CW (to RTTY or SSB, say) and it stays there for two seconds, the panel closes itself and a screen reader hears "CW reader closed, mode is now ...". Only the panel closes. The reader keeps running, as it does when you close it with **×**, so your copy is still there when you open it again. A brief change, such as a band change or a memory recall passing through another mode, does not close it.

The **↗** button in the panel's title bar opens the reader in a window of its own, which you can put on a second monitor ([§5.21](#521-pop-out-windows)). That window doesn't close when the mode changes. Instead it says *Not in CW mode, so the reader is paused*, and carries on as soon as MAIN is back in CW. **Log QSO** stays on the main page and isn't in the pop-out window.

![The CW Reader panel — decoded text at the top, the status line beneath it, and the Reader Mode, transcript and log controls](pictures/CW-Reader.png)

If CW is new to you, read [§20.1](#201-if-cw-is-new-to-you) and [§20.2](#202-what-to-expect-from-a-machine-reading-morse) first. They are short, and between them they save most of the disappointment people have with machine copy.

### 20.1 If CW is new to you

The panel uses a handful of words that are second nature on the CW bands and mean nothing off them. None of it is hard, but the controls make a great deal more sense once you know what they refer to.

| Word | What it means here |
|---|---|
| **Pitch** | The note a CW signal comes out as. A receiver does not reproduce a Morse carrier — it beats against it to make an audible tone, and the tone you get depends on exactly where you tune. Pitch is the note you have asked for, set in the CW Keyer panel ([§5.12](#512-cw-keyer-panel)), 300–1050 Hz. Pick one, learn it, and leave it alone: 600–700 Hz suits most ears, and a lower pitch tires you less over a long session. It is also the note the reader listens for — so every station you want to copy has to be tuned onto it. |
| **Zero beat / on pitch** | Tuned so the station sings at exactly your pitch. **ZIN** does it in one click ([§5.12](#512-cw-keyer-panel)); so does clicking the signal on the spectrum display ([§5.4](#54-spectrum-display)). |
| **WPM** | Words per minute — the sending speed. As a rule of thumb, 12–18 is learner speed, 20–25 ordinary QSO speed, 30 and up contest speed. The reader reports the speed it has locked onto, which is a useful check on whether you are ready to answer. |
| **Break-in** | Whether the keyer actually puts you on the air. **Off** means the radio keys its own sidetone and transmits nothing — the practice setting. **Semi** transmits and drops back to receive after the Delay time. **Full** (also called QSK) lets you hear the band in the gaps between your own dots. |
| **CW-U / CW-L** | Which side of the signal the tone is taken from. Both copy the same station equally well and the reader is happy with either; the difference is which way the dial reads, and which side interference falls on. Stay on **CW-U** until you have a reason not to. Keyboard shortcut **c** ([§13.2](#132-mode-and-passband)). |
| **IF width** | How wide a slice of the band reaches the audio. SSB uses about 2.4 kHz; CW wants 250–500 Hz. A wide filter on a busy CW band puts half a dozen stations into the decoder at once, and it will read none of them. |
| **Roofing filter** | A second, earlier filter, in the radio's hardware rather than its DSP — 12 kHz, 3 kHz, 1.2 kHz, 600 Hz or 300 Hz, whichever of those you have fitted ([§6.4](#64-roofing-filters)). The **narrower of the roofing filter and the IF width is the one doing the work**, so a 250 Hz IF width behind a 12 kHz roofing filter is still a 250 Hz passband as far as the decoder is concerned. Where it earns its keep is a crowded band: it throws the strong neighbours away before they ever reach the receiver's later stages, so a loud station a kilohertz away stops pumping the AGC on the weak one you are reading. **Reader Mode does not change it** — set 600 Hz or 300 Hz by hand when the band is busy. This is a Yaesu feature; my Icom app has no equivalent because the IC-7300 is a direct-sampling SDR with no roofing filters at all. |
| **APF** | Audio Peak Filter — a sharp resonance at the CW note, on top of the IF filter. It is exactly what the decoder wants. Some operators find the ringing tiring, so it can be switched off ([§6.10](#610-cw-reader-mode)). |
| **RST, 599, 5NN** | The signal report: readability 1–5, strength 1–9, tone 1–9. On CW almost everyone sends **599** regardless, and often abbreviates it to **5NN**, because `N` is a shortened `9`. The reader recognises both. |
| **DE, CQ, K, TU, 73, QRZ?** | The standard shorthand. `CQ` is a general call, `DE` means "from" and is followed by the caller's own callsign, `K` invites the other station to transmit, `TU` is thank you, `73` is best wishes and ends the contact, `QRZ?` asks who is calling. The reader tints these in the decoded text, so you can find the shape of a QSO at a glance. |

**The five things the reader needs, in the order they are usually the problem:**

1. **YWC can hear the radio.** The reader uses the same capture device as Remote Audio — set the **RX device** to the radio's USB codec in Settings ([§6.8](#68-remote-audio)). If it cannot open it, the status line says so in words.
2. **The radio is in CW.** Press **c**, or use the Mode dropdown.
3. **The station is on your pitch.** Not merely audible — on your pitch. This is the most common reason a perfectly readable signal prints nothing.
4. **The filter is narrow.** **Reader Mode** ([§20.6](#206-reader-mode)) does this for you in one click.
5. **Your expectations are calibrated.** [§20.2](#202-what-to-expect-from-a-machine-reading-morse) covers that, and it matters more than the other four.

### 20.2 What to expect from a machine reading Morse

I want to be straight about this before describing the controls, because it is the thing that surprises people.

On a strong, clean, machine-sent signal the reader is close to perfect. On a marginal one it prints plausible-looking rubbish that looks exactly the same as good copy — the same confident letters, the same spacing. It has no way of knowing the difference, and neither has the screen. My own measurements have had it report full confidence on nearly six hundred characters of complete junk.

Two consequences are worth taking on board early:

- **The reader is an aid to your ears, not a replacement for them.** Operators who copy by ear use it to catch the callsign they missed. It is not a route to working CW without learning it, and if you try to run a QSO purely from the screen you will eventually send `TU 73` to a station that was calling somebody else.
- **Hand-sent Morse is much harder for it than machine-sent.** A good fist reads well; a poor one may not read at all even when a human copies it comfortably. That is the decoder's limit, not your receiver's.

That is why the **status line** under the text matters as much as the text. It tells you which of the two you are looking at:

| What it says | What it means |
|---|---|
| `signal` / `no signal` | Whether there is a keyed tone in the passband at all. |
| `nothing readable - the tone is breaking up, not keying` | Something is there but it is not Morse — QSB, splatter, a chopped-up signal. The reader deliberately prints nothing rather than guessing. |
| `nothing readable - more than one signal in the passband` | Two or more stations are inside your filter. Narrow it, or move. |
| `tone 612 Hz` / `pitch 600 Hz` | The note it is tracking, and the CW pitch you have the radio set to. |
| `off pitch - tune +120 Hz` | The signal is not on your pitch. Tune, or use **ZIN** in the CW Keyer panel. This is worth watching: a station that reads as very weak is often just sitting on the skirt of a narrow filter. |
| `filter 500 Hz` / `filter unknown` | The IF width the radio reported. Unknown means the reader is using a default search window rather than your passband — usually because the radio is in AM or FM. |
| `search +/-250 Hz` | How far either side of your pitch it will hunt for a tone. It is half the filter width, clamped to between 100 and 500 Hz — so widening a 2.4 kHz filter further will **not** widen the search, and narrowing below 200 Hz will not narrow it. |
| `22 wpm` | Only shown once it has genuinely locked onto the keying. If it is absent, it does not know. |
| `SNR 14 dB` | Signal-to-noise in the audio passband. |

Colour in the decoded text marks what *looks like* QSO traffic — procedural signals (`CQ`, `DE`, `73`), signal reports, and callsigns, with a callsign heard more than once shown brighter than one heard only once. Nothing is hidden and nothing is corrected: the colour is a hint about what the reader thinks it saw, laid over exactly what it decoded.

A reading that says `signal`, carries a `wpm` figure, shows an SNR in double figures and prints text you can make words out of is copy you can act on. Anything else, treat the text as a guess.

### 20.3 Your first session, step by step

This is the whole thing from cold, on a band you have never listened to in CW. It takes a couple of minutes.

1. **Set the capture device — once.** Settings → Remote Audio ([§6.8](#68-remote-audio)) → **RX device** → the radio's USB codec. You only ever do this once; the reader and Remote Audio share it.
2. **Set your pitch — once.** Open the CW Keyer panel with the **CW** button and set **Pitch** to 600 or 700 Hz. This is a decision, not a per-station adjustment — leave it there from now on.
3. **Go to a CW segment.** 7.020 or 14.020 MHz will nearly always have something on a weekday evening. Press **c** for CW-U.
4. **Open the reader** with **CW Read**.
5. **Press Reader Mode.** The radio goes to a 250 Hz filter with APF on. Everything it changes is put back when you stop ([§20.6](#206-reader-mode)).
6. **Find a station.** With an SDR spectrum panel, click the peak — that tunes it onto your pitch in one action. Without one, tune until you hear a signal and press **ZIN**; the radio nudges itself so the tone sits exactly on your pitch.
7. **Press Start.** Watch the status line before you watch the text. You want `signal`, a tone within a few Hz of your pitch, and after a few seconds a `wpm` figure.
8. **If nothing prints**, read the status line and do what it says. `off pitch - tune +120 Hz` means press **ZIN** again, or nudge the dial. `nothing readable - more than one signal` means you are sitting on top of two stations, so move. `no signal` means you are not on a station at all.

Once it is reading, turn **Tune** on for a minute ([§20.5](#205-the-tune-display)) even if you do not need it. It is the quickest way to get a feel for what "on pitch" actually looks like, and after a few stations you will be tuning by eye without thinking about it.

**Start it before you understand the band, not after.** The reader costs nothing to leave running and it writes a transcript, so if a callsign goes past while you were reaching for the mouse it is still on disk ([§20.7](#207-transcripts)).

Some practical notes on what it needs:

The reader opens the radio's USB audio codec for listening on its own. You do **not** need a Remote Audio session running first. If the capture device is not chosen or has gone away, the status line says so in words rather than sitting there blank.

**It shares the radio's audio with Remote Audio rather than competing for it.** If you are already listening from another room ([§18](#18-remote-audio)) you can start the reader without stopping anything, and in either order — one capture of the radio feeds both. Starting or stopping either one leaves the other running.

**The reader is not Windows-only.** Unlike the SDR spectrum and Voice Control, it runs on the macOS and Linux hosts and in Docker as well. What it needs is a capture device it can open — on Linux and in Docker that means the sound devices have to be passed through, which is the same requirement Remote Audio has ([§18](#18-remote-audio)).

The reader decodes at the pitch you are using, because that is the tone you have tuned the signal to — hunting for a note you are not listening to is not much use to either of you.

### 20.4 The panel controls

Along the top of the panel are six buttons and two switches. The switches — **Follow** and **Tune** — are easy to miss because they do not look like the buttons beside them, and both are worth knowing about.

| Control | What it does |
|---|---|
| **Start / Stop** | Runs the decoder. Stop also restores your radio settings if Reader Mode is on. |
| **Clear** | Empties the on-screen text. The transcript file on disk is not touched, so this is safe to press when you move to a new station. |
| **Save** | Saves the text in the panel to a `.txt` file, headed with the UTC time. In Chrome and Edge on the PC running YWC it opens a Save dialog in the folder you saved to last time; in other browsers, or from another PC, the file goes to your browser's download folder. The panel keeps the last 20,000 characters, so for a whole session use the transcript ([§20.7](#207-transcripts)), which YWC writes for you. |
| **Reader Mode** | Sets the radio up for decoding, and puts your settings back afterwards — see [§20.6](#206-reader-mode). |
| **Auto** | Finds the station being read, tunes it onto your CW pitch and sets the filter for its speed — see [Auto](#auto-tune-the-station-in-for-you) in §20.6. |
| **Log QSO** | Opens the log form — see [§20.8](#208-logging-a-qso). |
| **Follow** *(switch, on by default)* | Keeps the newest text in view. See below. |
| **Tune** *(switch, off by default)* | Shows the tuning display beside the text — see [§20.5](#205-the-tune-display). |
| **↗** | Opens the reader in a window of its own, for a second monitor — see [§5.21](#521-pop-out-windows). In that window, **Reattach** puts it back in the main page. |
| **×** | Closes the panel. It does **not** stop the reader — see [§20.6](#206-reader-mode). |

**Follow** is the one to understand first, because the situation it exists for comes up in your first hour.

Leave it **on** and the text pane scrolls itself, so the character arriving right now is always the one at the bottom of the box. That is what you want nearly all the time, which is why it starts on.

Turn it **off** when you want to read back without being dragged forward. The moment that matters: the other station is part way through a long over and you want to check the callsign he sent thirty seconds ago before you answer. With Follow on, every new character yanks you back to the bottom and you never get to read it. With Follow off, the text stays exactly where you put it while decoding carries on underneath — nothing is lost, and turning Follow back on jumps you to the newest text again.

So the habit is: Follow off to read back, Follow on to carry on. The setting is remembered in that browser between sessions, so if you find you prefer it off, it stays off.

### 20.5 The Tune display

Turn **Tune** on and two small displays appear to the right of the decoded text. Between them they answer the two questions a beginner actually has: *is there anything there?* and *am I on it?*

**The passband spectrum** (the upper one) draws the slice of audio the reader is searching, with a fixed marker at your pitch. A signal shows as a peak. The tuning error is simply the horizontal gap between the peak and the marker — no number to interpret, no beat note to judge. A second marker shows where the reader believes the tone is, so if it has locked onto the wrong thing you can see that rather than guess at it. The axis deliberately does not move as you tune, because a scale that slides under you while you are turning the dial is worse than no display at all.

The caption beneath says the same thing in words: `On pitch (600 Hz)`, `Tone 140 Hz above the marker`, or `No signal. Marker at 600 Hz - a peak away from it means the dial is off.`

**The X-Y figure** (the lower one) is the zero-beat display, an idea borrowed from RTTY tuning indicators. It resolves the received audio against the pitch you asked for:

| What the figure does | What it means |
|---|---|
| Holds still | You are on pitch. This is what you are tuning for. |
| Walks anticlockwise | The station is high — one turn per second for every Hz off. |
| Walks clockwise | The station is low. |
| Smears into a ring | A long way off. Use the spectrum above it to see which way to go. |

Its caption gives the same thing numerically — `12 Hz high - turning anticlockwise, 12 turns a second`.

The two are complementary, which is why both are on screen. The figure is precise but blind: it only ever looks at the one frequency the reader is watching, so when it says nothing you cannot tell whether the band is empty or your dial is simply in the wrong place. The spectrum sees the whole search window and answers exactly that.

You do not need the Tune display to use the reader — **ZIN** and click-to-tune both get you on pitch without it. It is there for tuning by eye instead of by ear, which some operators much prefer, and it is the fastest way to learn what "on pitch" sounds like: leave it on for an evening and you will start hearing the difference you have been watching.

### 20.6 Reader Mode

**Reader Mode** is one button that sets the radio the way the decoder wants it, and remembers what you had so it can put it back:

- **CW mode** — if the radio is already on CW-U or CW-L it stays on the one you were using.
- **A narrow IF filter** — 250 Hz by default, configurable in [§6.10](#610-cw-reader-mode).
- **APF on** — at your current APF frequency, unless you have turned that off in settings.

Press it again, or press **Stop**, and your mode, filter width and APF go back exactly as they were.

The button's tooltip names what it is holding for you, so you can see before you press it a second time what is about to come back.

If you are new to CW, use it. Narrowing the filter is the single biggest improvement you can make to machine copy, and this is one button instead of three controls you have not learned yet. The one thing it may surprise you with is how much quieter the band suddenly gets — that is the filter doing its job, not a fault.

Two details worth knowing:

- **It restores on Stop, not when you close the panel.** Closing the reader deliberately leaves it running — you can put the panel away and come back to it. Stop is when you have actually finished reading, so that is when the radio goes back to how you had it. A filter that quietly re-opened to 2.4 kHz in the middle of a QSO would be the worse surprise.
- **It survives a page reload.** YWC remembers your previous settings on the host, not in the browser tab, so if you reload the page — or open YWC in a second browser — the button still knows what to put back. That is the whole reason it is a server-side feature rather than three quick commands from the page.

Reader Mode only touches VFO A.

#### Auto: tune the station in for you

**Auto** does for a CW station what the RTTY Tuner's Auto does for RTTY ([§22.3](#223-auto-working-out-what-you-are-listening-to)). Press it with a station keying somewhere in your filter, and it moves the dial so the station's tone sits on your CW pitch, then sets the filter for the speed it is sending. The status line says what it did, for example *Auto: 17 wpm, moved the dial -347 Hz onto pitch, filter 250 Hz, APF on.*

It works in two steps:

1. **If the station can't be read yet** — well off pitch in a wide filter, with neighbours either side — Auto moves onto the tone and closes the filter to 500 Hz. That is usually what lets the reader start copying.
2. **Once it is copying**, Auto makes the final small move onto pitch and sets the width for the speed: your Reader Mode width (250 Hz unless you changed it in [§6.10](#610-cw-reader-mode)) at most speeds, opening up to 500 Hz for fast CW, which a narrow filter would smear.

A station that is already readable skips the first step. The dial always moves before the filter narrows, so a station a little off pitch isn't thrown out of the filter before it has been brought onto pitch.

The filter and APF go through Reader Mode, so **Stop** puts your own filter back. The dial stays where Auto put it: that is the station, and moving back would take you off it.

Auto changes nothing when it can't be sure. With no steady tone for 10 seconds — a bare carrier, noise, or two stations of equal strength — it says so and leaves the radio alone. It only works in CW-U or CW-L, never while transmitting, and like Reader Mode it only touches VFO A. If it found the station but it still isn't readable after the first step, it says so; press **Auto** again once text is appearing.

### 20.7 Transcripts

Every session writes a plain-text transcript, so nothing you decoded is lost because you did not think to save it at the time.

- **Windows:** `%APPDATA%\MM5AGM\Yaesu Web Control\CW Transcripts\`
- **macOS / Linux:** `~/.config/MM5AGM/Yaesu Web Control/CW Transcripts/`

Files are named for when the session started — `cw-20260901-143000.txt` — with a header line recording the frequency, mode and pitch, and each line stamped with the time it began. A session that decodes nothing leaves no file at all, so the folder does not fill up with empties.

The text is written as it arrives rather than held until you close the reader, because the thing a transcript most needs to survive is a crash, and a crash happens while something is arriving. You can open a transcript in a text editor while the reader is still running.

If you are learning to copy by ear, the transcript is the most useful part of the whole panel. Run the reader while you practise, and afterwards you have both your copy and the machine's to compare. The machine's is not ground truth — see [§20.2](#202-what-to-expect-from-a-machine-reading-morse) — but where the two agree you can be reasonably confident, and where they disagree is exactly where to listen again.

Transcripts are never deleted automatically. They are small — a long session is a few kilobytes — but they are yours to tidy up.

### 20.8 Logging a QSO

**Log QSO** opens a short form under the decoded text and appends a confirmed contact to an ADIF file:

- **Windows:** `%APPDATA%\MM5AGM\Yaesu Web Control\ywc-log.adi`
- **macOS / Linux:** `~/.config/MM5AGM/Yaesu Web Control/ywc-log.adi`

Log4OM and GridTracker both watch ADIF files, so this reaches those programs with nothing else to set up (see §9.3 and §9.4).

One rule shapes the whole form, and it follows directly from [§20.2](#202-what-to-expect-from-a-machine-reading-morse):

> **A field the radio or the clock knows is filled in. A field the *decoder* thinks it knows is offered, and left empty until you pick it.**

So the frequency, band, mode and UTC time are simply shown as a line of facts — they come from the rig and the system clock, and they will be written whatever you do. The callsign, report, name and QTH come from the copy, and the copy can be confidently wrong. Those boxes start **empty**, with suggestions beside them as buttons. Each button carries the reason it was suggested — *follows DE*, *sent 3 times* — on its face, so you can weigh it. One click fills the box.

That costs you a single click when the copy was good, and saves you a wrong log entry when it was not. A callsign silently pre-filled from junk is worse than an empty box, because you have no reason to look twice at a field that already has something in it.

| Field | Where it comes from |
|---|---|
| Callsign | Suggested from the copy. Required — the form will not save without one. |
| RST rcvd | Suggested from the copy. `5NN` and `599` are both recognised. |
| RST sent | Pre-filled with `599`, because it is what you decided, not something in the copy. |
| Name, QTH | Suggested from the copy. |
| Comment | Yours to type. |
| Frequency, band, mode, time, your callsign | From the radio, the clock and your DX cluster login callsign. Shown on the facts line. |

**Re-read copy** asks the reader again. This is worth a button of its own — you usually open the form when the other station starts sending their details, and the name and QTH arrive after that.

After a save the QSO fields clear but **RST sent** and the facts line stay, ready for the next contact on the same frequency.

If a suggestion box says *nothing in the copy*, that is a result rather than a failure: the reader found no candidate it was willing to put its name to, and you should type the field yourself.

### 20.9 Troubleshooting

| Symptom | What to try |
|---|---|
| Status says the radio audio could not be opened | Set the Remote Audio **RX device** to the radio's USB codec in Settings (§6.8). The reader uses the same device. |
| Nothing prints, but the status line looks healthy | Read the status line properly — `nothing readable` means the reader is deliberately refusing to guess. `no signal` means there is no keyed tone in the passband. |
| Status shows `off pitch - tune ±N Hz` | The station is not on your CW pitch. Tune, or press **ZIN** (§5.12). This is the commonest cause of a strong signal that will not read. |
| Text is confident but wrong | That is the normal failure mode on a marginal signal. Narrow the filter (**Reader Mode**), and check the SNR and `wpm` readings before trusting a callsign. |
| A human copies it easily and the reader cannot | Almost always a hand-sent fist the decoder cannot follow. Nothing to fix — see [§20.2](#202-what-to-expect-from-a-machine-reading-morse). |
| The text keeps jumping to the bottom while I am reading back | Turn **Follow** off ([§20.4](#204-the-panel-controls)). |
| `filter unknown` | The radio is in a mode with no IF width table — AM or FM. Go to CW. |
| Widening the filter did not widen the search | It is clamped to ±500 Hz. See the `search` row in [§20.2](#202-what-to-expect-from-a-machine-reading-morse). |
| `N frames dropped` | The host could not keep up with the audio. On a Pi-class machine, close other panels — particularly the spectrum display and Radio Display. |
| Reader Mode did not restore my filter | Press it again, or press **Stop**; if a command failed part way it will retry. Reader Mode only touches VFO A. |
| The log file is not where I expected | The exact path is shown in the form's status line after a save. |

The reader decodes from the receive audio, so anything you can hear is something it can be given — but equally, if you cannot hear it, neither can it.

---

## 21. CW Send

The **CW Send** button on the main control panel opens the other half of the CW Reader: a box you type into, and the radio keys what you typed. Read in one panel, answer in the other. It needs nothing beyond the CAT cable — no key, no keyer interface, no extra audio — and it works on every host YWC runs on.

![The CW Send panel part way through a long line — the character being keyed is highlighted, the tag on the right says which piece of the line is going out, and the speed slider and status line sit beneath the box](pictures/CW-Send.png)

If you have never sent CW, start at [§21.2](#212-practising-without-transmitting) and [§21.3](#213-what-to-actually-send). You can get everything wrong there with the radio on your bench and nobody else hearing a thing.

### 21.1 Sending a line

Type into the box and press **Enter**. Nothing leaves the radio until you press Enter, so you can type ahead, correct yourself, and paste. Each line you send appears in the log above the box with the time, and a tag on the right that follows it through: **queued**, **sending part 2 of 3**, then **sent** — or **monitor only** if break-in was off (see below).

You can press Enter again while a line is still going out; the next line is queued and starts as soon as the first finishes, and the status line says how many are waiting.

The keyer takes **A–Z, 0–9, space, and `? / . ,`**. Anything else is dropped before sending, and lower case is sent as upper. A line with nothing sendable in it is refused with a message rather than silently keying nothing. The **Speed** slider sets the radio’s keyer speed (4–60 wpm) and is the same setting as the one on the CW Keyer panel.

**The transmit VFO must be in CW** (CW-U or CW-L). In any other mode the radio accepts the text and keys nothing, not even the sidetone, so CW Send checks first. If VFO A is in DATA-U, say, a banner says *"VFO A is in DATA-U, so the radio won't play CW"* and nothing is sent. The **Switch VFO A to CW** button beside it puts that VFO into CW-U. The mode is changed only when you press it, never behind your back.

**Break-in decides whether it goes out**, exactly as it does for M1–M5 ([§5.12](#512-cw-keyer-panel)). With Break-in **Semi** or **Full** the line is transmitted. With Break-in **Off** the radio plays it to the sidetone monitor and no RF leaves the set — a yellow banner across the top of the panel says so while that is the case, and each line is tagged **monitor only** rather than **sent**.

### 21.2 Practising without transmitting

That last paragraph is the beginner's whole first evening, so it deserves saying plainly:

**Set Break-in to Off on the CW Keyer panel, turn the radio's MONI level up, and everything you type is keyed to your own ears and nowhere else.** The yellow banner on the panel tells you that is the state you are in, and every line in the log is tagged **monitor only** rather than **sent**, so there is no way to be transmitting and think you are not.

That is worth an hour before you call anybody:

- Type a call — `CQ CQ DE MM5AGM MM5AGM K` — and listen to what it sounds like at 15 wpm, then at 22, then at 30. Pick the speed you can actually copy back at, not the one that sounds impressive; whoever answers will reply at roughly the speed you called at.
- Send your own callsign a dozen times until you know its rhythm. You will be hearing it in noise soon enough, and the one thing you must never miss is your own call.
- Leave **CW Read** ([§20](#20-cw-reader)) running alongside with its Tune display on, and you have a closed loop: type it, hear it, watch it decode.

When you are ready to be heard, set Break-in to **Semi** and the banner disappears. Nothing else changes.

### 21.3 What to actually send

A CW contact is shorter and more formulaic than it looks from outside. Most of what goes past on a busy band is these two exchanges, and nothing else.

**Answering someone calling CQ.** Say you hear `CQ CQ DE DL1ABC DL1ABC K`:

| You type | What it means |
|---|---|
| `DL1ABC DE MM5AGM MM5AGM K` | Calling them, twice, so they can catch it through a fade. |
| `DL1ABC DE MM5AGM GM TNX FER CALL UR RST 599 599 NAME COLIN COLIN QTH SCOTLAND SCOTLAND HW? DL1ABC DE MM5AGM K` | The exchange: report, name, location. Important things go twice. `HW?` asks how you are copying. |
| `DL1ABC DE MM5AGM TNX FER QSO 73 ES GL DL1ABC DE MM5AGM SK` | The close. `ES` is "and", `GL` good luck, `SK` end of contact. |

**Calling CQ yourself:** `CQ CQ CQ DE MM5AGM MM5AGM MM5AGM K`, then listen. Someone answering sends their call; reply as in the second row above with their call in place of yours.

Substitute your own callsign, name and QTH throughout. Three points of etiquette that matter more than the exact words:

- **Send at a speed you can receive at.** The reply comes back at about the speed you called.
- **If they send `PSE QRS`, slow down.** `QRQ` means speed up. Both are polite requests, not complaints.
- **`?` on its own means "say again".** It is normal and nobody minds sending it or receiving it.

Anything you send more than occasionally belongs in a memory instead of your fingers. Put `CQ CQ DE {CALL}` in M1 and your `TU 73` in M2 ([§6.5](#65-cw-memory-messages-m1m5)) and a whole QSO becomes two buttons and one typed line.

**Keep lines to a sentence or two.** Not style advice — [§21.4](#214-what-the-radio-is-actually-doing) explains why the radio makes long lines slightly worse than short ones, and [§21.5](#215-stopping) why a short line is easier to abandon.

### 21.4 What the radio is actually doing

There is no “send this text” command on any Yaesu. What the radio has is five keyer memories of up to 50 characters each, and a command that plays one of them whole. So CW Send cuts your line into pieces of a word or two (about 10 characters, split at word boundaries), writes each piece into **keyer memory 5**, plays it, waits for it to finish, and writes the next. A single word longer than that goes in one piece, up to the memory's 50 characters. When the last piece has gone, your own **M5** text is written back.

Three things follow from that, and all are worth knowing:

**The pieces join at word spaces.** Each piece is a separate memory write and playback, and the radio cannot be told to start the next one early. So every piece is timed from the keyer speed, and the next one is written and started as the last ends. On my FTdx101MP the extra wait at each join is about a fifth of a second at 25 wpm, and by ear the joins sound like ordinary word spaces, with nothing clipped.

**Your M5 is borrowed.** While a line is going out, the radio’s keyer memory 5 holds a piece of it, not your message. It is read before the first piece and put back after the last, and the panel tells you if the write-back failed — check M5 in the CW Keyer panel if it ever does. The M1–M5 buttons are disabled while CW Send is busy, for the same reason a second message cannot be started on top of a first.

**The highlight follows the keying.** As a piece plays, the character being sent is lit in the log and the ones already gone turn white. The radio does not report where it is in the text, so the highlight is the standard Morse timing — a dot is one unit, a dash three, three between letters, seven between words, and a unit is 1200 ÷ wpm milliseconds — run from the moment playback started. On my FTdx101MP it keeps pace with the sidetone across a full line, which is also how I know the radio’s own keyer runs to that timing. The log scrolls itself so the character under the key stays in view.

### 21.5 Stopping

**Stop** (or **Escape** with the cursor in the box) drops everything that has not started: queued lines are tagged **not sent**, and a line part way through is tagged **stopped after part 2 of 3**. The piece already playing has to finish, so what you hear after pressing Stop is the word or two already playing. The radio has no command to stop a memory playback, and I measured every candidate on the air before writing that ([§5.12](#512-cw-keyer-panel)). That includes going to receive, switching break-in off, changing mode and back, and sending the same play command a second time, which is what stops it from the radio's front panel. This is why the line is sent in short pieces rather than as one long memory: the most you can ever be committed to is one piece.

**Escape** with nothing sending simply empties the box (as does the **Clear** button beside it) — handy after a paste that was never meant for the keyer. **Clear log** empties the sent-lines log.

### 21.6 The panel

The panel is non-modal: it can stay open while you work the rest of the page, and the CW Reader can be open beside it. That pairing is the normal way to use it — read in one, answer in the other, with nothing to switch between. Drag the title bar to move it; drag the bottom-right corner to resize it, and the log grows to fill whatever height you give it. Both are remembered between sessions. Close it with **×**; a line already going out finishes on its own.

**In a window of its own.** The **↗** button in the title bar opens CW Send in a separate window, which can go on a second monitor beside the CW Reader's ([§5.21](#521-pop-out-windows)). It works exactly as the panel does, and follows the radio's speed and break-in. A line is sent by whichever window you typed it in, so:

- **↗** is greyed out while a line from the main page is still going out, and **Reattach** is greyed out while a line from the window is. Wait for it to finish, or press **Stop**. Both pages are protecting M5: switching mid-line would leave the radio's keyer memory 5 holding a piece of the line instead of your own text.
- Closing the window with **×** while a line is going out makes the browser ask first, for the same reason.
- While the window is sending, the M1–M5 buttons on the main page are greyed out, as they are when the panel sends.

**What you send with a paddle** on the CW Paddle page ([§23](#23-cw-paddle)) appears in the log too, on lines of its own tagged *paddle*, or *paddle, dry run* while no key line is chosen and nothing reaches the radio. *New in v2.5.4.*

### 21.7 Troubleshooting

| Symptom | What to try |
|---|---|
| Nothing is sent, and a banner says *"VFO A is in DATA-U, so the radio won't play CW"* (or another mode) | The radio only plays its keyer memories in CW. Press **Switch VFO A to CW** on the banner, or change the mode yourself, and send again. |
| Lines are tagged **monitor only** and nothing is transmitted | Break-in is **Off**. Set it to **Semi** or **Full** on the CW Keyer panel ([§5.12](#512-cw-keyer-panel)). The yellow banner on the panel says the same. If you meant to practise, that is the setting you want ([§21.2](#212-practising-without-transmitting)). |
| I can’t hear the sending | With break-in off the radio plays to the monitor, so turn the radio’s **MONI** level up. |
| “Radio is still sending – waiting for it to finish” | Something else is playing — an M button, or a piece from the previous line. It resumes on its own. |
| The gap between pieces is long | The wait between pieces is worked out from the keyer speed, so a slider that disagrees with the radio makes it wait too long. Nudge the **Speed** slider and it is written to the radio. |
| M5 has the wrong text after sending | The write-back failed, and the status line will have said so. The next line you send from CW Send puts M5 back again; or press **M5** on the CW Keyer panel, which rewrites the slot from YWC’s own text before playing it. |
| Characters missing from what was sent | Only A–Z, 0–9, space and `? / . ,` are keyed. The rest are dropped before the line is stored. |
| Nobody comes back to my CQ | Check you are actually transmitting — the banner and the **sent** tag both tell you. Then check the radio: power, antenna, and whether the ATU has tuned on that band. |

---

## 22. RTTY

The **RTTY Tune** button on the main control panel opens one panel with three parts in it: the **decoded text** and a **send** box down the left, and the **tuning scope** and its settings in a column on the right. One panel, because tuning a RTTY signal and reading it are the same job — you watch the cross and the text together, and what you change on one side you see on the other.

The scope is the kind that sat beside every RTTY terminal unit before anything had a waterfall. The receive audio goes through two narrow filters, one on the mark tone and one on the space tone. The mark filter drives the scope sideways and the space filter drives it up and down, so a signal shifting between the two tones draws a cross. You tune for the cross.

Drag the panel narrower than about 640 pixels and the two columns fold into one, scope on top, so it still works on a phone or squeezed into a corner of the screen.

**It decodes RTTY into text.** That is the Decode pane, and [§22.5](#225-decoding-the-text) is all of it. The decoder has no Mark, Shift, Speed or Rev of its own: it uses the ones in the Tune column beside it, so getting the cross upright is the whole of putting the decoder on the signal. **Sending is not built** — the Send box is there so you can see where it will go, and [§22.6](#226-sending) says why it is empty.

Nothing here transmits. It does change things on the receiver — the mode, the IF filter and, after **Auto**, the dial — all of them so that the figure can be believed, and the first two put back when you close it. [§22.8](#228-what-the-tuner-changes-on-your-radio) is the whole of that, and both of the automatic ones can be switched off on the Settings page.

It will also put the radio's own **RTTY MARK FREQUENCY** and **SHIFT FREQUENCY** menu in step with what you choose, so its built-in decoder does not have to be set twice ([§22.2](#222-mark-shift-speed-and-rev)).

**You probably have a second decoder, in the radio.** The supported Yaesu radios decode RTTY themselves, onto their own screen, with no PC involved — your radio's manual will say where. That is worth having as well as this one, and not only as a spare: when the two agree you can believe the copy, and when they disagree you are looking at a marginal signal and should trust neither very far. What the browser gives you is the figure and the text together in front of you, instead of leaning over to read the radio's display. PC software such as MMTTY or fldigi is tuned in exactly the same way.

The scope and the decoder are both shared with my Icom app, so the two draw an identical figure and read identical text from identical audio. What differs is only where the audio comes from, and what the radio does with its filter.

It uses the same capture device as the CW Reader: set the **RX device** to the radio's USB codec under Settings → Remote Audio ([§6.8](#68-remote-audio)). Remote Audio itself does not need to be switched on. The device is held open only while something is using it, and let go a couple of seconds after the last thing stops. The CW Reader, the RTTY figure and the RTTY decoder can all run at once.

The panel closes itself if MAIN leaves the modes it works in and stays out for two seconds, which is what happens when you change mode yourself while it is open. It stays open in RTTY-L, RTTY-U, the DATA modes, PSK, LSB and USB, because in the DATA modes and SSB the tones come from your RTTY software. A screen reader hears "RTTY tuner closed, mode is now ...". Nothing opens on its own: moving to CW does not open the CW Reader. **Closing the panel does not stop the decoder** — it keeps running on the server, and the text is still there when you open it again.

**Size, tones only and its own window.** Drag the tuner's bottom-right corner to make it bigger or smaller; the scope stays square and fills the space, and the size is remembered. Once **Mark** is set, the **Tones only** button in the title bar hides the settings, the buttons, the status lines and the whole decode-and-send column, leaving just the scope, so the panel can be made very small. Press it again to bring them back. The **↗** button opens the tuner in a window of its own, which you can put on a second monitor ([§5.21](#521-pop-out-windows)). That window doesn't close when the mode changes. It says it is paused, lets go of the audio, and starts again when you go back to RTTY, DATA, LSB or USB.

The tuner can be open in more than one place at once, for example the main page and a pop-out window, or a PC and a tablet. Closing it in one leaves it running in the others, and the audio is let go only when the last one closes.

### 22.1 Reading the figure

![RTTY Tuner on a real off-air RTTY signal in RTTY-L on 80 m: a clean cross, mark across and space up, with Mark 2125 Space 2295 Hz, M -31, S -34, in -25 dBFS](pictures/RTTY-Tuner.png)

That is a real RTTY station on 80 m, received on my FTdx101MP in RTTY-L. The two arms are about the same size: mark is at -31 dBFS and space at -34, only 3 dB apart. **Equal arms are what tell you it is RTTY.** A steady carrier in the mark filter draws a bright, convincing line too, but only one, and its space level stays far below its mark level however long you watch.

| What you see | What it means |
|---|---|
| A clean cross, each arm a thin ellipse | On tune. Mark draws the line across, space the line up. |
| The arms lean towards each other and open into fat ellipses | Off tune. Each tone is getting into both filters. Tune until they close up. |
| One arm right, the other a blob or missing | The shift is wrong, **Rev** is wrong, or the station is idling on one tone. |
| A dim, fuzzy ball in the middle | Noise. Nothing is landing in the tone filters. |

The figure grows to fill the face whatever the signal level. So that plain noise does not look as solid as a signal, the trace is drawn dim whenever little of the audio is landing in the two filters.

On tune, mark lies flat and space stands upright at the same dial setting. Until v2.5.4 each arm leaned about 4 degrees even on tune, so straightening mark and then space could put the dial in two places about 50 Hz apart (Bruce VK2RT found it on an FTdx101D). The filters are now shaped so the other tone no longer tilts them.

Under the scope, a line gives the two filter frequencies and three levels in dBFS: mark filter (**M**), space filter (**S**) and everything the receiver is passing (**in**). The line under that says in words which of the cases above you are looking at.

### 22.2 Mark, Shift, Speed and Rev

Four controls, and for ordinary amateur RTTY you will not touch any of them. If you would rather not set them by hand at all, **Auto** will work all four out from the signal ([§22.3](#223-auto-working-out-what-you-are-listening-to)).

- **Mark** is the mark tone in the receive audio. In the radio's RTTY-L and RTTY-U that is the radio's own MARK FREQUENCY setting, **2125 Hz** unless you have changed it. In DATA-L it is whatever your RTTY software uses: many operators run **1415 Hz**, which puts the two tones in the middle of the SSB passband.
- **Shift** is the station's shift. Amateur RTTY is **170 Hz**; 200, 425, 450 and 850 are there for everything else. 450 is the shift of the German weather service broadcasts (DDK9 on 10.1008 MHz, among others), which run all day and are the easiest real RTTY to find when the amateur bands are quiet.
- **Speed** is how fast the station is sending. **45.45 baud** is amateur RTTY; **50** is most European weather and commercial traffic, with **75** and **100** on faster circuits. The figure does not use it — two narrow filters listening for two tones do not care how fast they are being keyed, and the cross draws just as cleanly on a 75-baud utility station. It is what the decoder works from, and what **Auto** measures.
- **Rev** puts the space filter below mark instead of above it. It is for when **the other station** is sending reversed; leave it unticked otherwise. The radio's own RTTY-L / RTTY-U setting is followed for you, so a change of mode needs nothing here. A station sending reversed does not land its tones in different places from one sending normally — that is what Rev is for, and it is the one case the mode cannot tell you about.

> **A figure in a box labelled "measured"** is one **Auto** worked out that is on no list — 452 Hz rather than 450, or 56.9 baud on a press circuit. It is used exactly as a standard one is. There is nothing to correct; it is what the station is actually doing, and rounding it to a familiar number would be the error.

In every mode the space filter goes above mark, at 2125 and 2295 Hz unless you change **Mark**:

- **RTTY-L:** I measured this on my FTdx101MP. The dial sits on the mark tone, and a signal below the dial comes out higher in the audio.
- **RTTY-U:** I measured this too. The two tones come out at the same 2125 and 2295 Hz, so the cross is the same as in RTTY-L. But the dial is still on the upper tone, which on the air is the station's mark, and the radio's own decoder reads it reversed. Use RTTY-L for amateur RTTY.
- **DATA-L, DATA-U and anything else:** that is AFSK, where your RTTY software makes the tones, and space above mark is the usual default in RTTY software.

These settings are remembered in the browser. In **DATA-L**, click-to-tune on the spectrum uses them as well, to put a clicked signal's tones where your software is listening ([§5.4](#54-spectrum-display)). So set **Mark** to your software's mark tone even if you never use the tuner.

#### Keeping the radio in step, and the **From radio** button

**In RTTY, Mark and Shift are kept in step with the radio both ways round.**

*Radio to tuner:* while the tuner is open it re-reads the radio's **MARK FREQUENCY** and **SHIFT FREQUENCY** menu items every four seconds, so changing the shift on the radio changes the tuner with it and the two never quietly disagree. There is no CAT message for a menu change, so re-reading is the only way to notice; it costs two short reads every four seconds, and only while the tuner is open.

*Tuner to radio:* change Mark or Shift here and the radio's menu changes with you, so its built-in decoder does not have to be set a second time by hand. The menu is a short list of fixed choices rather than a pair of numbers, so some of what the tuner offers has nowhere to go:

| | The radio's menu has | The tuner also offers |
|---|---|---|
| **Mark** | 1275 and 2125 Hz | anything you type, and anything **Auto** measures |
| **Shift** | 170, 200, 425 and 850 Hz | **450**, and anything **Auto** measures |

Pick one the radio does not have and the tuner uses it, the radio keeps its own setting, and the status line tells you which of the two it could set — *"Radio set to mark 2125 Hz; it has no shift 450 Hz."* Nothing is lost by this: the figure is two filters and the decoding is arithmetic, and neither goes anywhere near that menu. The only thing that cannot be told about a 450 Hz station is the radio's *built-in* decoder, and nothing here depends on it. **Rev writes nothing**, because it is a statement about the station you are listening to and the radio has no setting for it.

**It follows, but it does not argue.** The moment you type your own Mark or Shift, the tuner stops replacing it and leaves your figure alone — for the rest of the session and across a page reload. That matters more than it sounds. The radio's menu describes the radio's own decoder, and it is routinely the wrong description of what you are listening to: a utility station on 425 Hz shift while the menu still says 170 is the ordinary case, not an exotic one, and a tuner that dragged you back to 170 every four seconds would be useless for exactly the signals this scope is best at.

**From radio** is how you hand control back. Press it and the tuner takes the radio's numbers again, and goes on following from there. (Typing a figure of your own is not undone by this — it is written to the radio, but the *following* stops until you press the button.) It tells you what it read, and says so when the two already match. It is also the only way to read the menu in an AFSK mode, where nothing is synced for you.

Two things about the reading itself are worth knowing:

- **It only describes FSK.** Those menu items belong to the radio's own RTTY mode. If you are running AFSK — DATA-L, DATA-U, PSK, LSB or USB, with MMTTY or fldigi making the tones — the radio's menu has nothing to do with what is arriving, which is why nothing is synced automatically in those modes and **nothing is written to the radio there either**. Those items also govern how the radio *transmits* RTTY, and a receive-side tuning aid has no business changing that on behalf of someone who is not using it. Pressing the button there is not refused: it reports the radio's values along with a note that you are not in FSK, and leaves the decision to you.
- **Rev is not read from the radio**, and that is deliberate. The obvious candidate, **POLARITY RX**, is about the radio's own decoder rather than about the station, and which way up a received signal arrives depends on the mode, which the tuner already follows. If you have POLARITY RX set to REV on the radio, that is the one case where ticking **Rev** matches it.

### 22.3 Auto: working out what you are listening to

Press **Auto** and the tuner listens for about four seconds, then fills in all four settings from the signal itself — the two tones, the shift between them, which way round they are, and the speed. It is the quickest way onto an unfamiliar station, and it is the only practical way onto one whose parameters you have no way of knowing, which outside the amateur bands is most of them.

It needs the signal tuned in well enough that both tones are inside the receiver's audio, and not much better than that. It does **not** need a signal strong enough to read: it is measuring the timing of the keying, not copying the text, so a station too weak and ragged for a decoder is usually still well within its reach.

**If it cannot make sense of what it hears, it says so and changes nothing.** That is deliberate, and it is the behaviour to rely on: you press Auto exactly when you cannot tell what you are listening to, which is when a confident-looking wrong answer would do the most harm — it would overwrite the settings you had and leave you nothing to go back to. So pressing it on an empty band, on SSB, or on a data mode that is not RTTY costs you nothing but the four seconds.

There are four different kinds of answer, and the status line distinguishes them because they call for different things:

| What it says | What to do |
|---|---|
| It could not make sense of it | Nothing was changed. Tune the signal in better, narrow the IF, and try again. If it keeps refusing, what you are hearing is probably not RTTY — PSK and the FT modes will never satisfy it. |
| It says **only one of the two tones was in range** | Nothing was changed. You are tuned so far off that one tone has fallen outside the audio the measurement works in, so there is no pair to measure. If it moved the dial towards the signal, press **Auto** again and it will measure it properly; otherwise tune closer first. |
| It gives you figures, and adds that **which tone is mark is a guess** | The speed and both tones are measured; only which of the two is mark is uncertain. Try it, and if the text does not come out, tick **Rev**. |
| It gives you figures with no warning | Use them. |

> **How it does it, for the curious.** Every RTTY character ends with a stop element one and a half bits long, and that element is always mark. So runs of *space* are always a whole number of bits and runs of mark never quite are — and that one asymmetry gives up both answers at once. Measuring which yardstick divides the space runs most exactly gives the speed, to about a percent; whether the tones have to be swapped to make that work gives which one is mark. A station that sends a one-bit stop element instead is still measured correctly for speed, but the asymmetry it leans on is then simply absent, and that is the case where it warns you about mark.

> **Why one tone out of range gets its own answer.** It is the one failure that does not look like one. With both tones present, a signal Auto cannot read gives a low score and is refused. With only one tone present, it measures that tone against the loudest thing left beside it — which is a piece of the same tone's own skirt — and the keying in it fits a speed beautifully, so the answer comes back *confident* and wrong: on the bench a true 450 Hz shift at 50 baud was reported as 115 Hz at 100 baud, and scored 0.92 out of 1. It no longer writes anything at all in this case, and says which case it is, because the dial correction it makes from the tone it can hear is usually enough that a second press gets it right.

Auto measures rather than choosing from a list, so a station on no standard shift or speed is reported as it is, shown in the box labelled *measured*, and used that way. It will also tick or untick **Rev** for you, and when it does, its message says so in a sentence of its own. If Auto ticks Rev on your own signal, check the Rev setting in the program you send with. It does **not** write the mark or shift to the radio's own RTTY menu, as typing them does ([§22.2](#222-mark-shift-speed-and-rev)): the radio transmits FSK on that shift, so a 425 written for a utility station you were listening to would go out on your next contest call. Type the shift if you want the radio's own decoder on it, and **From radio** puts the tuner back on the menu's figures. Up to v2.5.3 Auto did write them.

**And when it is sure of what it heard, it tunes the signal in.** The dial moves so that the mark tone arrives on the tuner's **Mark** — 2125 Hz unless you have changed it — and the status line says which way it went and by how much: *"Moved the dial 66 Hz down to put the mark on 2125 Hz - it was arriving at 2191 Hz."* The figure then redraws upright, because the signal is now where the filters are.

This is the most useful thing Auto does, and it is not only about saving you the tuning. A signal sitting off-centre in the receiver's filter arrives with one tone quieter than the other, and the speed cannot be measured from keying whose two halves are unequal — which is why a badly tuned station can give a steady, correct shift and a different speed on every press. Putting the signal in the middle of the filter fixes the figure, the speed and anything decoding it, all at once.

What it will not do: move the mark further than your **IF filter is wide**, and never less than **500 Hz** whatever the filter is set to — beyond the passband it is more likely a different station than a mistuning. It will not move at all unless it is sure, or if the answer is within about 25 Hz, which is the limit of what it can measure; move while you are transmitting; or move the dial in **LSB, USB, PSK or the DATA modes**, where your own RTTY software is making the tones and has its own tuning indicator. The exception is a DATA mode the tuner itself is holding the radio in (**MODE** on RTTY Contest, or **RTTY mode** in Settings with *Set RTTY mode when the tuner starts* ticked): there Auto moves the dial so the mark lands on the tuner's **Mark**, the same place a click puts it, so set the Mark to match your RTTY software (1415 for MMTTY). If the mark is already within 25 Hz of it, the dial and the Mark are left alone. That came in v2.5.4. Turn it off altogether with *Auto also tunes the signal in* on the Settings page.

### 22.4 Your first session, step by step

1. **Set the audio device first.** The tuner uses the Remote Audio **RX device** on the Settings page, which is the same one the CW Reader uses — on a USB-connected radio that is the radio's own USB codec ([§6.8](#68-remote-audio)). If the CW Reader works, so will this.
2. **Tune roughly onto a signal.** RTTY lives just below the FT8 frequencies on most bands — 14.080–14.099 on 20 m is the usual hunting ground. You do not have to put the radio in RTTY first: if you are in CW, AM or FM, pressing **RTTY Tune** does it for you and puts your mode back when you close the panel ([§22.8](#228-what-the-tuner-changes-on-your-radio)).
3. **The filter looks after itself, within reason.** The tuner opens the IF if it is too narrow for the shift you are set to, but it will not narrow a wide one — a 2.4 kHz SSB filter puts half the band into the tuner at once and the figure will never settle, so if you are in SSB or DATA, narrow it yourself ([§5.8](#58-if-width-audio-filter-if-shift-and-af-gain)).
4. **Press RTTY Tune.** The figure starts drawing within a second or so.
5. **If you do not know the station's shift or speed, press Auto** and let it work them out ([§22.3](#223-auto-working-out-what-you-are-listening-to)). On amateur RTTY you can skip this — the defaults are already right.
6. **Tune slowly** — 10 Hz steps are about right — until the cross stands upright. On a strong signal this is unmistakable; on a weak one, aim for the most upright you can get and the most equal arm lengths. If you pressed **Auto** and it was sure, this is already done: it moves the dial itself and tells you it has.
7. **Press Start in the Decode pane** and read the text ([§22.5](#225-decoding-the-text)). You can do this at any point — before tuning, even — but it has the best chance once the cross is upright.
8. **Close the panel when you are done.** Your mode and filter go back, and the audio device is let go a couple of seconds later.

The panel can be dragged by its title bar, like the others.

### 22.5 Decoding the text

The **Decode** pane prints what the software is making of the two tones. Press **Start** and the text begins to arrive; press **Stop** and it stops. It keeps running while the panel is closed, so shutting the panel and opening it again does not lose the copy, and a second browser or a tablet sees the same text.

There is no Mark, Shift, Speed or Rev in the Decode pane, and that is deliberate. It uses the ones in the **Tune** column next to it. Get the cross upright, or press **Auto** and let it work them out ([§22.3](#223-auto-working-out-what-you-are-listening-to)), and the decoder is already listening in the right place. Change the radio's mode between **RTTY-L** and **RTTY-U** and it follows that too, with nothing for you to press. One set of settings is one thing to get right, instead of two that can disagree.

![The RTTY panel decoding real off-air contest exchanges in RTTY-L through a 400 Hz IF filter, with Mark 2131 Space 2301 Hz, M -28, S -26, in -23 dBFS and a clean cross](pictures/RTTY-Tuner-400Hz-IF.png)

That is real copy off the air on my FTdx101MP in RTTY-L, with the radio's IF filter at 400 Hz. The cross is clean and the two arms are within 2 dB of each other, so both tones are well inside the filter. The odd wrong letter is ordinary RTTY in a crowded band, not the filter.

The counters beside the text are worth a glance when nothing is arriving. **Activity** is how much of the audio is landing in the two tone filters; **characters** is how many it has tried to assemble; and **framing errors** is how many of those did not have their stop element where a character of that speed should have put it. Text with a low error count is good copy. A lot of characters and a lot of errors together means it is being fed something that is nearly right — the commonest causes are the wrong speed, or **Rev** the wrong way round. Nothing arriving at all, with activity near zero, is an audio or tuning problem rather than a decoding one.

### 22.6 Sending

The **Send** box is in the panel, and it does nothing. It is disabled, and it is there so that the shape of the panel is the shape it will keep.

Receive came first on purpose. RTTY transmit needs more than a text box — AFSK through the radio's data input or FSK keying, the right data mode, drive level, and a PTT path — and each of those is a way to put a badly set-up signal on the air. There is a working decoder here now, which is useful on its own, so it ships on its own.

### 22.7 Contest Mode: the tuner on its own

If you are contesting you almost certainly have a decoder already — MMTTY,
2Tone, or the one built into your logger — and the thing those cannot draw is
the crossed figure. **RTTY Contest Mode**, on the Settings page under **RTTY
Tuner**, trims the panel to just that.

- **The decode and send panes go**, leaving the figure and its controls.
- **The hint under the figure goes.** It is there to teach you the picture, and
  by the time you are contesting with it you have learnt it.
- **The panel stops changing size.** The two lines under the figure are the
  readouts and the status line, and their text changes length as the tuner
  reports — *"Stopped."* one moment, *"Mark 2125, shift 450"* the next. Each
  change used to reflow the panel and shift the scope under the mouse that was
  tuning it. In Contest Mode both lines keep two lines' worth of height
  whatever they say.

Everything else is unchanged: **Tones only** still shrinks it to the figure
alone, and the panel still pops out into a window of its own
([§5.21](#521-pop-out-windows)) at whatever size you leave it. The same switch,
under the same name, is in Icom Web Control.

### 22.8 What the tuner changes on your radio

Three things, and two of them are put back. Both of the automatic ones can be switched off on the Settings page under **RTTY Tuner**.

**The mode.** Open the tuner and the radio goes to your RTTY mode — RTTY-L, RTTY-U, DATA-L or DATA-U, set in Settings or on the MODE list of RTTY Contest ([§5.24](#524-rtty-contest)) — from any other mode, the other sideband included, and your mode comes back when you close it. While the tuner is open it holds that kind of mode: move the radio to CW or USB and it goes back, but a change to the other sideband (RTTY-U for RTTY-L, DATA-U for DATA-L) is left as you set it. Turn **Set RTTY mode when the tuner starts** off in Settings to have the mode left entirely to you.

The reason it does this rather than just warning you is worth knowing: the tuner opens on whatever the radio was last doing, and what the radio was last doing is often CW with a 250 Hz filter. A passband that narrow cannot carry a 170 Hz shift's keying sidebands, let alone a 450 Hz shift's — and the figure then draws a perfectly convincing ellipse out of one tone and the skirt of the other, which looks exactly like a correctly tuned signal. **A tuning indicator that lies is worse than none**, so the conditions it needs are set rather than hoped for.

**The IF filter**, and only ever wider. A width you set by hand in your RTTY mode is kept instead, for that band, and left as it is when the tuner closes, until you press **AUTO** beside WIDTH ([§5.24](#524-rtty-contest)). Changing to RTTY brings your own stored RTTY filter width with it, which is better evidence about your band than any formula, and it is touched only if it is too narrow to have carried the shift you are set to. Narrowing is left to you: a narrow filter is how you dig a signal out of a crowded band, and only you know the band.

> **Where the filter sits.** In RTTY-L the FTdx101MP centres its IF filter on the middle of the tone pair **its own RTTY menu** expects: MARK FREQUENCY plus half the SHIFT FREQUENCY. With the usual 2125 Hz and 170 Hz that is about 2210 Hz. It does not follow the tuner's **Mark** box, only the radio's menu. I proved that on 2026-10-13 on a real station, with the dial left alone: with the menu at 2125/170 the pair around 2208 Hz came through and a pair around 1485 Hz was more than 20 dB down. Changing only the menu to 1275/425 swapped them round.
>
> That is why keeping the radio's menu in step with **Mark** and **Shift** matters ([§22.2](#222-mark-shift-speed-and-rev)). When the two agree, the tones sit evenly either side of the middle of the filter. The width the tuner asks for is then the shift plus twice the baud rate for the keying sidebands: about **260 Hz** for 170 Hz shift at 45.45 baud, **550 Hz** for 450 Hz at 50 baud, and **950 Hz** for 850 Hz at 50 baud. A 400 Hz filter is comfortably wide enough for amateur RTTY, as the picture in [§22.5](#225-decoding-the-text) shows. If the menu and the tuner disagree, the tones sit off to one side, and the tuner asks for more, because it works the width out from where the radio has really put the filter.
>
> In RTTY-U I have assumed the filter sits the mirror-image way, at the menu mark minus half the shift, and I have not measured it. Outside RTTY (DATA-L, DATA-U, USB and LSB) there is no RTTY menu. There the FTdx101MP's passband sat at about 1485 Hz in my measurements, and it moved one for one with IF SHIFT. That IF SHIFT moves the RTTY filter in the same way is assumed too.
>
> If even the widest filter cannot reach both tones, the status line says so and asks you to move the dial, which is the only thing that can fix it. My Icom app follows the same rule, because the IC-7300 also centres its RTTY filter on its own menu.

**The dial**, after **Auto**, and only when it is sure of what it heard. [§22.3](#223-auto-working-out-what-you-are-listening-to) has the limits: never further than your IF filter is wide, never less than 500 Hz, never in an AFSK mode and never while transmitting. It always says what it moved and by how much. This one is not put back, because it is a correction rather than a borrowing — you asked it to tune the signal in.

### 22.9 Troubleshooting

| Symptom | What to try |
|---|---|
| Status says the radio audio could not be opened | Set the Remote Audio **RX device** to the radio's USB codec in Settings ([§6.8](#68-remote-audio)). The tuner uses the same device as the CW Reader. |
| Only ever a fuzzy ball, even on a strong signal | Check that **Mark** and **Shift** match the signal and that the mode is right. A 3 kHz SSB filter passes plenty of noise; a narrower RTTY filter on the radio gives a cleaner cross. |
| Both arms there but they swap over | That is harmless: the picture is the same either way round. |
| A perfect cross but the radio's decoder prints rubbish | Check the mode. In RTTY-U the radio decodes amateur RTTY reversed; switch to **RTTY-L** at the same dial frequency. **Rev** does not help: it only moves the tuner's filter, and it will break the cross. |
| The cross broke when I changed between RTTY-U and RTTY-L | Untick **Rev**. Before this was fixed, RTTY-U needed Rev to draw a cross. |
| The cross is upright but the Decode pane prints nothing | Check **Speed** — 45.45 for amateur RTTY, 50 for most weather and commercial traffic — and press **Auto** if you do not know it. A lot of characters with a lot of framing errors means nearly-right settings; nothing at all, with activity near zero, means the audio is not arriving. |
| The text comes out as runs of the same wrong letter | **Rev** is the wrong way round for this station. Tick it, or untick it. |
| **Auto** keeps saying it cannot make sense of it | It needs both tones inside the receiver's audio. Tune closer, and narrow the IF if it is wide open. If it refuses on everything, what you are listening to is probably not RTTY. |
| **Auto** says the filter cannot carry the signal | Move the dial rather than widening further — see the note in [§22.8](#228-what-the-tuner-changes-on-your-radio). The tones are sitting too far from the middle of the passband for any width to reach both. |

## 23. CW Paddle

Send CW with your own paddle. The paddle goes into a small USB adapter that shows up as a MIDI device, and the adapter plugs into the computer the browser runs on. That can be the shack PC, or a laptop somewhere else in the house. The keyer and the sidetone run in the browser, so what you hear never waits on the network. YWC on the shack PC gets the keying and plays it on DTR of the radio's second USB COM port, which keys the radio.

**It is for operating away from the radio.** If you sit at the radio, plug the paddle into the radio's KEY jack and use its own keyer: that has no delay and needs nothing from YWC. CW Paddle is for when the radio is somewhere else, such as a remote station, the shack at the bottom of the garden, or a laptop in another room, and you still want to send with a paddle.

Open it with **CW Paddle** in the top bar, or **MENU → CW → CW Paddle** on the Radio panel and RTTY Contest. The address is `/CwPaddle`.

> **New in v2.5.4, and still being tested.** It has been tested on an FTdx101MP with an ESP32-S3 adapter, but not yet with a HaliKey or with the browser away from the shack. Please tell us how it works with your paddle and radio.

### 23.1 What you need

- **A paddle.** Any iambic paddle, or a single-lever paddle.
- **A paddle-to-MIDI adapter**, one of these two:
  - a **HaliKey MIDI** ([§23.2](#232-the-halikey-midi)). It is hard to get outside the USA.
  - an **ESP32-S3 board** that you program from this page ([§23.3](#233-an-esp32-s3-board-as-the-adapter)). The boards are cheap and sold everywhere, and you need no tools beyond the browser and three wires.

  You can have both plugged in at once, for example while you make an ESP32 adapter for a friend. Each one appears in **Device** once connected. Pick one, or leave *All MIDI inputs* and either paddle keys.
- **Chrome or Edge.** Firefox and Safari have no Web MIDI.
- **HTTPS if the browser is on another computer.** Browsers allow MIDI only on `https://` pages and on `localhost`. Set up HTTPS as in [§18.3](#183-https-for-remote-browsers) and open `https://<shack-PC>:8443/CwPaddle`.
- **The radio's USB cable to the shack PC**, the one YWC already uses for CAT. The keying goes over the same cable.

### 23.2 The HaliKey MIDI

Plug the HaliKey in, press **Connect paddle**, and let the browser use MIDI devices. It sends note 20 for dit and note 21 for dah, which are the page's defaults, so it works straight away. **Device** can stay on *All MIDI inputs*, or be set to the HaliKey if you have other MIDI devices.

### 23.3 An ESP32-S3 board as the adapter

**Which boards.** An **ESP32-S3** board whose native USB port is on a socket. On boards with two USB sockets, such as the ESP32-S3-DevKitC-1 and its many copies, the native one is marked **USB** and the other is marked **COM** or **UART**. Original ESP32 boards (ESP-WROOM-32, such as ELEGOO's) and ESP32-C3 boards can't be adapters. Their USB socket is a serial chip only, and they can't be a MIDI device.

**Wiring.** Connect the dit contact to **GPIO4**, the dah contact to **GPIO5**, and the paddle's common to **GND**. You need no resistors, because the board's own pull-ups are used. A 3.5 mm socket wired the same way lets you unplug the paddle.

**Programming it.**

1. Plug the board in by its **USB** socket.
2. On the CW Paddle page, press **Install / Update** in the *Paddle adapter firmware* box.
3. A panel says the browser will ask about MIDI devices. Press **Continue**, then **Allow** in the browser.
4. A second panel says the browser will list the ESP32 boards. Press **Continue**, choose **USB JTAG/serial debug unit**, and press **Connect**. The list shows only ESP32 boards, never the radio's COM ports.
5. Programming takes about a minute. Don't unplug the board. When it is done, the board restarts, and the page says *Done: YWC Paddle Adapter is running firmware 1.0.*

A new board goes straight to step 4. If the list is empty, press **Cancel** in the list. Then hold the board's **BOOT** button while you plug it in, let go, and press **Install / Update** again.

**Updates.** **Check adapter** asks the adapter which firmware it has, and says whether YWC carries a newer one. To update, press **Install / Update** again. The adapter restarts itself for the update, so BOOT isn't needed.

Once programmed, the board is the MIDI device **YWC Paddle Adapter**. It sends the same notes as a HaliKey (20 and 21), so **Connect paddle** works with it straight away.

### 23.4 Keyer and sidetone

| Setting | What it does |
|---|---|
| **WPM** | Keyer speed, 5 to 50 words per minute. |
| **Iambic** | **Mode B** (the default) or **Mode A**: what happens when you let go of both paddles while squeezing. |
| **Swap paddles** | For left-handed operators, or a paddle wired the other way round. |
| **Paddle stuck after** | A paddle held down this long (5 s by default) is treated as let go until it is released, so a paddle knocked over doesn't key the radio forever. |
| **Sidetone, Pitch, Volume** | The tone made in the browser, with no delay. If the radio's MONI is on as well, you will hear the radio's own monitor a moment later, so most operators turn one of them off. |
| **Dit note, Dah note, Channel** | The MIDI notes the adapter sends. Leave them at 20 and 21 unless you use some other MIDI adapter. |

The settings are kept in the browser.

What you send appears in the page's **What the keyer sent** box, and in the **CW Send** log on the main page ([section 21](#21-cw-send)), so the log shows both what you typed and what you keyed. Paddle lines are tagged *paddle*, or *paddle, dry run* while no key line is chosen. A pause of 3 seconds starts a new line.

### 23.5 Keying the radio

**The page starts in dry run every time YWC starts.** In dry run the keyer and the sidetone work, and nothing reaches the radio. With **Send to the shack PC** ticked, YWC writes the keying to its log but opens no COM port. That is the place to practise, and to check the link over the network.

To go on the air:

1. **On the radio:** set **PC KEYING** to **DTR** from the radio's own MENU. On the FTdx101 this can't be set by CAT.
2. Put the radio in **CW**.
3. Tick **Send to the shack PC**.
4. In **Key line**, choose the radio's **Standard** COM port, not the CAT port. The radio's USB gives two COM ports. The one YWC doesn't use for CAT is the Standard port. On Linux the ports are named where udev allows (Enhanced is the CAT port), and on the Mac only the `/dev/cu.*` ports are listed.

> ⚠️ **Choosing a COM port in Key line transmits, even with BREAK-IN off.** On the FTdx101MP the radio goes to transmit on DTR whatever BREAK-IN is set to. Connect a dummy load, or be ready to be on the air. Choose **Dry run: log only** to stop keying.

**The delay.** YWC holds the keying for 150 ms before playing it, so that network hiccups don't chop up your Morse. The radio therefore follows your sidetone by about 150 ms plus the network time. That doesn't matter for sending, but with full break-in you hear the band later by the same amount. The log under the page shows how much of the 150 ms the network used. *Some keying played late* means the network needed more than 150 ms.

### 23.6 Troubleshooting

| Symptom | What to try |
|---|---|
| *This browser has no Web MIDI* | Use Chrome or Edge, and open the page on `https://`, or on `localhost` on the shack PC. |
| The browser never asks about MIDI, or says it is blocked | Click the icon left of the address, set **MIDI devices** to **Allow**, and reload the page. |
| The DIT and DAH lamps don't light | Check **Device** and the notes. For an ESP32 adapter, check the wiring to GPIO4, GPIO5 and GND, and that the board is plugged in by its **USB** socket, not COM. |
| *No paddle adapter found over MIDI* on a new board | A new board has no adapter firmware yet. Go straight to **Install / Update**. |
| The board list is empty when installing | Hold **BOOT** while you plug the board in, let go, and press **Install / Update** again. If it is still empty, try another USB cable: some cables carry power only. |
| *The board did not answer* | Unplug the board, plug it back in, and press **Install / Update** again. If that fails, use BOOT as above. |
| The adapter stops answering after sitting idle | Unplug it and plug it back in. If it keeps happening, turn off USB selective suspend in the Windows power plan. |
| Keying arrives but the radio doesn't transmit | Set **PC KEYING = DTR** on the radio's own menu, check that the radio is in CW, and check that Key line is the **Standard** port, not the CAT port. |
| Morse on the air is choppy | The log says when the network went over the 150 ms buffer. Use a wired connection or a closer Wi-Fi access point. |

---

## 24. FT8 Tiles

*New in v2.5.6-pre3, for testing. Off unless you turn it on (from v2.5.6-pre4).*

**FT8 Tiles** (`/ft8-tiles`, or **FT8 Tiles** in the menu bar once it's turned on) is a page of large tiles for working FT8 and FT4 with a switch, an eye-gaze tablet or Windows Voice Access instead of a mouse and keyboard. Every tile is one click. Nothing needs holding down, typing or double-clicking. It was made for an operator in [#332](https://github.com/mm5agm/Yaesu_Web_Control/issues/332).

The stations you can call come from WSJT-Z's decodes:

- **CQ**: stations calling CQ or QRZ.
- **Just finished**: stations that have just sent RR73, RRR or 73, so they've finished a QSO and are often happy to take another.
- **Calling you**: stations sending your callsign. These go first, with an orange border.

One click on a station's tile asks WSJT-Z to answer it, exactly as if you'd double-clicked that line in WSJT-Z. **If Enable Tx is on in WSJT-Z, it will transmit**, the same as a double-click would.

The page works best with **WSJT-Z** ([sq9fve/wsjt-z](https://github.com/sq9fve/wsjt-z)). Standard WSJT-X only answers CQ and QRZ stations this way and ignores clicks on **Just finished** stations, and it has no Auto Call.

### 24.1 Setting up WSJT-Z

WSJT-Z is set up the same way as WSJT-X in [§9.1](#91-wsjt-x): **Rig** set to **Hamlib NET rigctl** on `localhost:4532`, so that WSJT-Z controls the radio through YWC. Then, on WSJT-Z's **Reporting** tab:

- **UDP Server** and **UDP Server port** the same as YWC's (`239.255.0.1` and `2237` unless you've changed them in YWC's Settings).
- Tick **Accept UDP requests**. Without it, WSJT-Z ignores every tile.
- Untick **Accepted UDP request restores window**, or WSJT-Z jumps in front of everything on the shack PC each time you click a tile.

Click **Settings** in YWC's menu bar, then the **Application Setup** tile on the **Overview** tab. Under **WSJT-X UDP Settings**, tick **Show the FT8 Tiles page**, then click **Save All Settings**. It's off until you do: the **FT8 Tiles** menu item is hidden, the page says it's turned off, and YWC refuses its tile clicks from any browser, apart from **Stop transmit**. **Enable WSJT-X integration**, on the same page, must be on too (it is by default).

### 24.2 Using the tiles

| Tile | What it does |
|---|---|
| **Call 1** to **Call 9** | Answers that station. Its tile gets a blue border while WSJT-Z is working it. |
| **Stop transmit** | Stops transmitting at once and turns Enable Tx off, like WSJT-Z's **Halt Tx** button. From v2.5.6-pre41 it also turns WSJT-Z's Auto CQ and Auto Call off, so nothing starts again next period. |
| **Auto Call on** | Turns on WSJT-Z's Auto Call. |
| **Call CQ** | Turns on WSJT-Z's Auto CQ at the start of the next period, so the first CQ goes out in full; until then the tile reads **CQ next period**. WSJT-Z calls CQ every other period until a station answers, then works it. Auto Call goes off. Click **Stop transmit** to end it. While CQ is going out the tile turns orange and reads **Calling CQ**, whatever started it. Call CQ needs WSJT-Z; WS and standard WSJT-X ignore it. From v2.5.6-pre41, in place of the old **Auto Call off** tile. From v2.5.6-pre51 it **stops by itself** after 6 CQs in a row that nobody answered, so it never calls all night if you nod off: the tile counts them (**Calling CQ 3 of 6**), lets the last CQ finish, then turns Auto CQ and Enable Tx off and reads **stopped after 6, no answer**. When a station answers, WSJT-Z works them as usual and the count starts again. Change the number in **Settings → Call CQ stops after**; 0 calls until you click **Stop transmit**. |
| **Next page** | Shows the next nine stations when there are more than nine. |
| **Change band** | Opens a page of band tiles. Choose a band to put the radio on its FT8 frequency (FT4 if WSJT-Z is in FT4), or **Back** to stay where you are. WSJT-Z follows the radio within a few seconds. |
| **Sort** | Puts the stations in a new order, once, and steps to the next order each time you click it: **as heard**, **by strength** (strongest first), **newest first** (most recently heard first) and **by callsign**. Stations calling you stay first in every order. The tile shows the order in use, and the page remembers it. From v2.5.6-pre38. |
| **Main page** | Goes to YWC's Radio page. From v2.5.6-pre38. |

The bar at the top shows the frequency, band and mode, who WSJT-Z is working, and whether WSJT-Z is **Receiving**, **Waiting to transmit** (Enable Tx on, between transmissions) or **Transmitting** (red).

Under it, the status line says the same in words, with what WSJT-Z is sending, for example **Transmitting to G4ABC · sending G4ABC MM5AGM R-10** or **Not transmitting · last sent G4ABC MM5AGM RR73**. On its right is the last QSO: **Last QSO: G4ABC · logged ✓** once WSJT-Z logs it, or **not logged** if WSJT-Z moved on without logging it. The message text needs a WSJT-Z or WSJT-X recent enough to send it (WSJT-X 2.6 or later); with an older one the line still says whether it is transmitting. From v2.5.6-pre38.

The status line also shows your **transmit levels** (from v2.5.6-pre51): **ALC 4% · SWR 1.2:1** while you transmit, then **Last TX: ALC 4% good · SWR 1.2:1** for 10 minutes afterwards. These are the highest readings in each transmission, after the first second. For FT8 the ALC should sit at or near 0%. If it reaches the ALC limit of the TX alert (Settings, 50% unless you changed it), it turns red and says **too high: turn Pwr down in WSJT-Z**: pull WSJT-Z's **Pwr** slider down a step or two and watch the next transmission. SWR at or over the alert's SWR limit shows **high** in red. Your transmit audio level can be checked this way from any room, without the radio in front of you.

When WSJT-Z logs a QSO, a green banner under the top bar shows it for 30 seconds, for example **Logged ✓ G4ABC · 14.075.512 · FT8 · sent -10 rcvd -12**. WSJT-Z's **Log QSO** window can't be clicked from the tiles, so to log without going to the shack PC, untick **Prompt me to log QSO** on WSJT-Z's Reporting tab. WSJT-Z then logs each QSO as soon as it ends, passes it on to your logger as usual, and the banner tells you it went in.

A station keeps its tile from one cycle to the next, so it's still there when you reach it. **Sort** moves the stations only when you click it; after that each keeps its new tile, and new stations take the empty tiles. A station that goes quiet fades after one cycle and its tile empties after two. A station that starts a QSO with someone else goes at once.

You can open the page on the tablet's own browser. Use the address in the **Network Access (Tablets/Phones)** line at the top of YWC's **Settings** page ([§6](#6-settings-page)), with `/ft8-tiles` on the end, for example `http://192.168.1.20:8080/ft8-tiles`. Go by the port that line shows: YWC uses 8080 unless another program has it, and then takes the next free port up to 8089, so a saved shortcut can stop working if that changes. A browser on the tablet works better than a remote-desktop view of the shack PC, because WSJT-Z can't cover it.

### 24.3 Voice Access and switches

Every tile has a short fixed name, so **Windows Voice Access** can click it: say *"click Call 3"*, *"click Call CQ"*, *"click Stop transmit"*, *"click Change band"*, then *"click 20 m"*. The station tiles are always numbered 1 to 9 on every page, so the names stay one digit.

Switch-scanning and eye-gaze software see the tiles as ordinary buttons. A tile is clicked once on the press, so a dwell click or a single switch press is enough.

### 24.4 Troubleshooting

| Symptom | What to try |
|---|---|
| The top bar says *WSJT-Z not connected* | WSJT-Z isn't sending to YWC. Check the UDP Server and port on WSJT-Z's Reporting tab against YWC's Settings, and that WSJT-X integration is on in YWC. |
| Stations show but clicking does nothing | Tick **Accept UDP requests** in WSJT-Z. |
| Clicking a **Just finished** station does nothing | That's standard WSJT-X. Use WSJT-Z. |
| *no longer in the list* | The station dropped off between seeing it and clicking. Pick another. |
| The QSO ends but no **Logged** banner appears | WSJT-Z is waiting in its **Log QSO** window. Click OK there, or untick **Prompt me to log QSO** on WSJT-Z's Reporting tab so it logs by itself. |
| **Change band** moves the radio, then it goes back | WSJT-Z isn't controlling the radio through YWC. Set its Rig to Hamlib NET rigctl, `localhost:4532` ([§9.1](#91-wsjt-x)). |

## 25. Voice Keyer

*New in v2.5.7-pre7.*

Voice messages sent at a click: CQ calls, your call sign, a contest exchange. Open it with **Voice Keyer** in the Classic page's menu bar, or **MENU → PHONE → Voice Keyer** on the Radio page. It opens in a window of its own. The address is `/voice-keyer`; the old `/pc-voice-keyer` address opens it too.

**Pressing a message button transmits.** Try it into a dummy load first.

### 25.1 Where the messages are kept

The switch at the top of the page, **Messages kept in**, chooses where the recordings are. The page remembers your choice. On Windows it starts on **This computer**.

| | **This computer** | **The radio (PB1–PB5)** |
|---|---|---|
| The recordings are | .wav files on the PC YWC runs on | the radio's own voice message memories |
| You record them | in YWC, with a microphone on the computer or tablet you're using | with the radio's microphone, started from YWC or the radio |
| How many | up to 50, up to 60 seconds each | 5, up to 20 seconds each |
| When you press a button | YWC keys the radio and plays the file into its USB sound device | YWC tells the radio "play message 1", and the radio plays it |
| Without YWC | not available | play them from the radio's front panel |
| Works on | Windows | every computer YWC runs on |

The two sets are separate. A message recorded on the computer can't be copied into the radio, and the radio's memories don't appear on the computer side.

Messages on the computer can be recorded with the microphone of the computer or tablet you're operating from, so you can record them when operating remotely.

![The Voice Keyer page, This computer side: the switch at the top (Messages kept in: This computer or The radio), then the Name box, Record (after the beep) and Stop in one row, with the level bar and Edit names / delete beside them, twelve example messages below as blue buttons five to a row, each with its number, name and length, and Setup folded away at the bottom](pictures/pc-voice-keyer.png)

> **New, and still being tested.** Try it into a dummy load first.

### 25.2 This computer: setting up the radio

A Yaesu takes its transmit audio from the microphone or from the rear/USB input, not both. So on an **FTdx101MP, FTdx101D, FTDX10, FT-710** and **FT-991A** there is nothing to set: just before a message, YWC reads the menu items for the mode you're in and sets them to the USB input, and straight after the message it puts them back as they were, so your microphone works as before.

| Radio | Set for the message |
|---|---|
| FTdx101MP, FTdx101D, FTDX10 | **[SSB/AM/FM] MOD SOURCE** to REAR, and that mode's **REAR SELECT** to USB |
| FT-710 | **MOD SOURCE** to USB |
| FT-991A | **[SSB/AM/FM] MIC SELECT** to REAR |

If YWC can't read one of them, or the radio doesn't take the new value, it doesn't transmit and puts back anything it had already changed. If YWC closes in the middle of a message, it keeps the old values in `mod-restore.json` and puts them back the next time you press Stop or send a message.

On other radios, set the mode's transmit audio source to USB (REAR) on the radio yourself.

### 25.3 This computer: recording a message

First choose which microphone, under **Setup** at the bottom of the page. Setup stays open or shut as you left it.

![The Voice Keyer page, This computer side, with Setup open: under the messages, three boxes. Record with: This computer's microphone or The shack PC's microphone, and Microphone here. Shack PC sound devices: Shack PC microphone, Play to (the radio) and Save. Add a .wav file: Choose File and Add .wav file. The help text is underneath](pictures/pc-voice-keyer2.png)

- **This computer's microphone** uses a microphone on the computer or tablet the page is open on, and sends the recording to the shack PC. Use it when operating remotely. Choose the microphone in **Microphone here**. The first time, the browser asks to use the microphone: allow it.
- **The shack PC's microphone** uses a microphone plugged into the PC YWC runs on. Choose it in **Shack PC microphone** and press **Save**. Left on *First microphone found*, YWC uses the first one it finds.

The radio's own sound device, and any *USB Audio CODEC* (which may be another radio's), is never offered as a microphone, on either side: it is a radio's receiver, so it would record the band rather than your voice.

A browser can only use a microphone over HTTPS, or on the shack PC itself (`http://localhost`). From another computer, open YWC by its `https://` address: setting that up is in [18.3](#183-https-for-remote-browsers). Until then the page records with the shack PC's microphone.

Then:

1. Type a name for the message, up to 15 characters, such as *CQ contest*.
2. Press **● Record (after the beep)**. Wait for the short beep, then speak: recording starts just after the beep, so the beep isn't in the message. The level bar beside **■ Stop** shows the level: it should reach about the middle on your loudest words and never turn red.
3. Press **■ Stop and keep**, or **■ Stop**, or Esc. Recording stops by itself after 60 seconds.

You don't need to key the microphone or touch the radio. Recording never transmits. Every message is levelled to the same peak when it is saved, so they all drive the radio the same. A message that clipped, or was very quiet, says so on its button: record it again.

To use a recording you already have, type a name, then choose the file under **Setup**, **Add a .wav file**, and press **Add .wav file** (mono or stereo, any sample rate, up to 60 seconds).

The messages are buttons, 5 to a row, each with its number, name and length. The Name box, **● Record** and **■ Stop** sit in one row above them and stay at the top while you scroll. A small label beside them appears only while a message is sending or recording, or when a message can't be sent, for example when the radio is in CW. To rename or delete, tick **Edit names / delete** above the messages: a name box and **Delete** appear under each button. **Delete** asks *Sure?* first: press it again within four seconds. Untick it to put them away.

### 25.4 This computer: sending a message

Press the message's button. YWC sets the USB input ([25.2](#252-this-computer-setting-up-the-radio)), keys the radio with `TX1;`, waits 150 ms, and plays the message. The button turns red and **■ Stop** lights up while it transmits. Setting the menu items takes up to about a second before the radio is keyed.

- **■ Stop** (or Esc) stops it and unkeys at once.
- The radio is unkeyed when the message ends, if the sound fails, after the message's length plus 3 seconds whatever happens, and when YWC closes. Each time, the MOD source is put back afterwards.
- Only one message plays at a time.

YWC won't transmit a message when:

- the transmit VFO is not in LSB, USB, AM or FM (in split on a single-receiver radio, the transmit VFO is the other one);
- the radio is not connected, or is already transmitting;
- the radio uses the older five-byte CAT (FT-817, FT-818, FT-857, FT-897, FT-847);
- no radio sound device is found: YWC never plays a message to the PC's speakers;
- the MOD source can't be read or set ([25.2](#252-this-computer-setting-up-the-radio)).

A yellow label at the end of the top row says which one.

### 25.5 This computer: the sound device

YWC plays messages to the sound device inside the Yaesu. Windows tells YWC which one that is: it sits on the same USB hub, inside the radio, as the radio's COM ports. Left on *Find the radio's sound device*, YWC uses that one, or else the radio TX device chosen for Remote Audio. It never picks a device by its name alone, because another radio's sound card plugged in beside it can have the same kind of name (an Icom's can be a *USB Audio CODEC* too). If it finds none, it refuses rather than guessing: choose the device under **Play to (the radio)** and press **Save**. If the one you saved is unplugged, YWC refuses rather than playing to another.

### 25.6 This computer: checking the level

Into a dummy load, send a message and watch the radio's ALC meter. If the ALC goes past the top of its zone, turn down the mode's **RPORT GAIN** (FTdx101, FTDX10) or **USB MOD GAIN** (FT-710) in the radio's menu. The messages are all saved at the same level, so once one is right, they all are.

### 25.7 This computer: where the messages are kept

In `%AppData%\MM5AGM\Yaesu Web Control\voice-messages`: one .wav per message, and `messages.json` for the names and order. Copy the folder to keep them, or to move them to another computer.

The **This computer** side works on Windows only for now.

### 25.8 The radio: its voice message memories

**The recordings are in the radio, not in YWC.** They are kept in the radio's own memory. YWC holds only the button names, in this browser.

- Choose **The radio (PB1–PB5)** at the top of the page. There is a button for each of the radio's five voice messages. Type a name in the box under a button (for example "CQ contest") and the button shows it. The names are kept in this browser.
- **STOP**, or the **Esc** key, stops a message that is playing.
- The line at the top says which VFO will transmit and its mode, or why the buttons are greyed out.
- Messages play only when the transmit VFO is in **LSB**, **USB**, **AM** or **FM**. In CW, RTTY or a DATA mode the buttons are greyed out, so a click can't put a voice message on a data frequency.

**Recording the messages.** On the FTdx101MP, FTdx101D, FTDX10, FT-991A, FTDX3000, FTDX5000 and FTDX1200 there is a **REC** button under each message:

1. Put the transmit VFO in LSB, USB, AM or FM.
2. Press **REC** under the message. The line at the top turns amber, and a bar under it counts the time down.
3. Press the mic's PTT once and let go. This starts the recording. Without this press the radio records nothing.
4. Speak into the mic. A message can be up to 20 seconds; the radio stops by itself at the end.
5. Press **STOP** (or **Esc**) when you've finished.

Recording doesn't transmit, and the short PTT press while recording doesn't transmit either.

**Checking the level.** The radio doesn't report the mic level while it records, so check each message by playing it into a dummy load. While a message plays, an **ALC** bar shows under the status line, with a white mark at your TX alert ALC limit (Settings). When the message ends, the line under its button shows its ALC peak, in red if it went over the limit. Re-record a message that peaks much higher or lower than the others. On the FT-710, record the messages on the radio itself, with the voice message (DVS) steps in its operating manual. The FTDX1200 needs the optional DVS-6 unit for voice messages.

**Notes:**

- YWC plays a message with the CAT command PB01; to PB05; and stops it with PB00;.
- YWC records a message with LM01; to LM05; and stops recording with LM00;. LM0n; only gets the radio ready to record; the PTT press starts it.
- On the FTDX3000 and FTDX1200 the radio treats a second press of the same message as stop.
- The FT-817, FT-818, FT-847, FT-857 and FT-897 have no CAT command for voice messages, so the page says so and the buttons stay greyed out.

---

*Yaesu Web Control is written and maintained by mm5agm@outlook.com. For bug reports and feedback, please use the [Groups.io discussion group](https://groups.io/g/Yaesu-Web-Control/topics) or the [GitHub issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).*
