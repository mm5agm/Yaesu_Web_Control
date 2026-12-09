# Yaesu Web Control — User Manual

> **The manual has moved.** It is now a website with search, split into Getting started, How-to guides, Reference and Explanation:
> **[https://mm5agm.co.uk/Yaesu_Web_Control/](https://mm5agm.co.uk/Yaesu_Web_Control/)**
>
> The same manual is built into Yaesu Web Control. Choose **User Manual** in YWC and it opens from your own PC, with no internet needed.
>
> This page keeps the old section list so old links still work. Each section below links to its new page.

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

## 1. Introduction

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/introduction.html](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/introduction.html)

### Platforms at a glance

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/introduction.html#platforms-at-a-glance](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/introduction.html#platforms-at-a-glance)

### The FT-847

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/older-radios.html#the-ft-847](https://mm5agm.co.uk/Yaesu_Web_Control/reference/older-radios.html#the-ft-847)

### The FT-817, FT-818, FT-857 and FT-897

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/older-radios.html#the-ft-817-ft-818-ft-857-and-ft-897](https://mm5agm.co.uk/Yaesu_Web_Control/reference/older-radios.html#the-ft-817-ft-818-ft-857-and-ft-897)

## 2. Installation

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html)

### 2.1 Windows (installer)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#windows-installer](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#windows-installer)

#### Windows security warnings

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#windows-security-warnings](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#windows-security-warnings)

### 2.2 macOS (DMG)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#macos-dmg](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#macos-dmg)

#### Alternative: build from source (macOS / Linux)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#alternative-build-from-source-macos--linux](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#alternative-build-from-source-macos--linux)

### 2.3 Linux Docker (including Raspberry Pi)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#linux-docker-including-raspberry-pi](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#linux-docker-including-raspberry-pi)

### 2.4 USB serial driver (Windows / macOS / Linux)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#usb-serial-driver-windows--macos--linux](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/install.html#usb-serial-driver-windows--macos--linux)

## 3. First-Time Setup

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/first-setup.html](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/first-setup.html)

### 3.1 Setup wizard

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/first-setup.html#setup-wizard](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/first-setup.html#setup-wizard)

### 3.2 Setting up by hand

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/first-setup.html#setting-up-by-hand](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/first-setup.html#setting-up-by-hand)

## 4. Starting the Application

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html)

### Windows

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#windows](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#windows)

### macOS

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#macos](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#macos)

### Linux (from source)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#linux-from-source](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#linux-from-source)

### Linux Docker

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#linux-docker](https://mm5agm.co.uk/Yaesu_Web_Control/getting-started/starting.html#linux-docker)

## 5. Main Control Panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html)

### 5.1 Top Bar

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#top-bar](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#top-bar)

### 5.2 Meters

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#meters](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#meters)

### 5.3 Power, Mic Gain and Speech Processor

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#power-mic-gain-and-speech-processor](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#power-mic-gain-and-speech-processor)

### 5.4 Spectrum Display

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#spectrum-display](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#spectrum-display)

### 5.5 VFO Panels

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#vfo-panels](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#vfo-panels)

### 5.6 Frequency Display and Tuning

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#frequency-display-and-tuning](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#frequency-display-and-tuning)

### 5.7 Receiver Controls

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#receiver-controls](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#receiver-controls)

### 5.8 IF Width, Audio Filter, IF Shift, and AF Gain

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#if-width-audio-filter-if-shift-and-af-gain](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#if-width-audio-filter-if-shift-and-af-gain)

### 5.9 Band and Segment Selection

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#band-and-segment-selection](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#band-and-segment-selection)

### 5.10 Transmit Controls

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#transmit-controls](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#transmit-controls)

### 5.11 VOX Panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#vox-panel](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#vox-panel)

### 5.12 CW Keyer Panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#cw-keyer-panel](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#cw-keyer-panel)

#### Sending a memory message

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#sending-a-memory-message](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#sending-a-memory-message)

### 5.13 FM Repeater Panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#fm-repeater-panel](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#fm-repeater-panel)

### 5.14 DX Watch Panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-watch-panel](https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-watch-panel)

### 5.15 Memory Panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#memory-panel](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#memory-panel)

### 5.16 Voice Announcements

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#voice-announcements](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#voice-announcements)

### 5.17 DX Spots List

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-spots-list](https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-spots-list)

### 5.18 Audio Filter popout

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#audio-filter-popout](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#audio-filter-popout)

### 5.19 VC Tune Preselector (FTdx101MP)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#vc-tune-preselector-ftdx101mp](https://mm5agm.co.uk/Yaesu_Web_Control/reference/receive-transmit.html#vc-tune-preselector-ftdx101mp)

### 5.20 Radio Scope — the radio's own display (FTdx101MP/D and FTdx10)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html)

#### The controls

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#the-controls](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#the-controls)

#### Two behaviours that look like bugs and are not

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#two-behaviours-that-look-like-bugs-and-are-not](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#two-behaviours-that-look-like-bugs-and-are-not)

#### What cannot be controlled from here

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#what-cannot-be-controlled-from-here](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#what-cannot-be-controlled-from-here)

#### Per-radio differences

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#per-radio-differences](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#per-radio-differences)

#### Screen reader use

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#screen-reader-use](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-scope.html#screen-reader-use)

### 5.21 Pop-out windows

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#pop-out-windows](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#pop-out-windows)

### 5.22 Experimental UI

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#experimental-ui](https://mm5agm.co.uk/Yaesu_Web_Control/reference/main-panel.html#experimental-ui)

### 5.23 Radio panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/radio-panel.html)

### 5.24 RTTY Contest

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty-contest.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty-contest.html)

## 6. Settings Page

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html)

#### Changes that need a full app restart

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#changes-that-need-a-full-app-restart](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#changes-that-need-a-full-app-restart)

### 6.1 Radio Connection

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#radio-connection](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#radio-connection)

### 6.2 Web Server Settings

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#web-server-settings](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#web-server-settings)

### 6.3 SDR Spectrum Display

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#sdr-spectrum-display](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#sdr-spectrum-display)

#### Dual SDR — one per VFO *(v2.3.0 and later)*

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#dual-sdr--one-per-vfo-v230-and-later](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#dual-sdr--one-per-vfo-v230-and-later)

#### Updating the band plan without a YWC release

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#updating-the-band-plan-without-a-ywc-release](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#updating-the-band-plan-without-a-ywc-release)

#### Hold — freeze the spectrum at the current frame

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#hold--freeze-the-spectrum-at-the-current-frame](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#hold--freeze-the-spectrum-at-the-current-frame)

#### Persistent cursor — bookmark a frequency

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#persistent-cursor--bookmark-a-frequency](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#persistent-cursor--bookmark-a-frequency)

#### Independent span per VFO

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#independent-span-per-vfo](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#independent-span-per-vfo)

#### The 5 MHz and 8 MHz spans

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#the-5-mhz-and-8-mhz-spans](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#the-5-mhz-and-8-mhz-spans)

#### Receiver settings — the RX button

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#receiver-settings--the-rx-button](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#receiver-settings--the-rx-button)

#### Spur suppression

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#spur-suppression](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#spur-suppression)

#### Free the SDR when the last browser closes

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#free-the-sdr-when-the-last-browser-closes](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#free-the-sdr-when-the-last-browser-closes)

#### SDR frequency trim

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#sdr-frequency-trim](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#sdr-frequency-trim)

#### Two SDRs at 1 MHz and above: use separate USB ports

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#two-sdrs-at-1-mhz-and-above-use-separate-usb-ports](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#two-sdrs-at-1-mhz-and-above-use-separate-usb-ports)

#### Why two SDRs — and why two RSP1Bs rather than one RSPduo

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#why-two-sdrs--and-why-two-rsp1bs-rather-than-one-rspduo](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#why-two-sdrs--and-why-two-rsp1bs-rather-than-one-rspduo)

#### Why an SDRplay RSP, not a cheap RTL-SDR dongle?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#why-an-sdrplay-rsp-not-a-cheap-rtl-sdr-dongle](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#why-an-sdrplay-rsp-not-a-cheap-rtl-sdr-dongle)

#### Why is there a brief pause when I change the span?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#why-is-there-a-brief-pause-when-i-change-the-span](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#why-is-there-a-brief-pause-when-i-change-the-span)

#### FT-710: the radio's own scope, no SDR needed *(experimental)*

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#ft-710-the-radios-own-scope-no-sdr-needed-experimental](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#ft-710-the-radios-own-scope-no-sdr-needed-experimental)

#### FTdx101: the radio's own scope from its ACC socket *(experimental)*

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spectrum.html#ftdx101-the-radios-own-scope-from-its-acc-socket-experimental)

### 6.4 Roofing Filters

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#roofing-filters](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#roofing-filters)

### 6.5 CW Memory Messages (M1–M5)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#cw-memory-messages-m1m5](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#cw-memory-messages-m1m5)

### 6.6 DX Cluster

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-cluster](https://mm5agm.co.uk/Yaesu_Web_Control/reference/dx-spots.html#dx-cluster)

### 6.7 Backup & Restore

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/back-up-radio.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/back-up-radio.html)

#### Backup & Restore

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/back-up-radio.html#backup--restore](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/back-up-radio.html#backup--restore)

#### Radio Menu

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/back-up-radio.html#radio-menu](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/back-up-radio.html#radio-menu)

### 6.8 Remote Audio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#remote-audio](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#remote-audio)

### 6.9 Radio Display

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#radio-display](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#radio-display)

### 6.10 CW Reader Mode

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#cw-reader-mode](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#cw-reader-mode)

### 6.11 Transmit alerts (high SWR, high ALC)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#transmit-alerts-high-swr-high-alc](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#transmit-alerts-high-swr-high-alc)

## 7. Application Setup

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#application-setup](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#application-setup)

### 7.1 External App Buttons

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#external-app-buttons](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#external-app-buttons)

#### Path quoting — important

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#path-quoting--important](https://mm5agm.co.uk/Yaesu_Web_Control/reference/settings.html#path-quoting--important)

### 7.2 WSJT-X UDP Settings

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/wsjt-x.html#wsjt-x-udp-settings](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/wsjt-x.html#wsjt-x-udp-settings)

## 8. Radio Memories

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html)

### 8.1 Memories Editor

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#memories-editor](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#memories-editor)

### 8.2 Importing from the Radio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#importing-from-the-radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#importing-from-the-radio)

### 8.3 Importing from ADIF

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#importing-from-adif](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#importing-from-adif)

### 8.4 Exporting to the Radio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#exporting-to-the-radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#exporting-to-the-radio)

### 8.5 Memory Banks

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#memory-banks](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#memory-banks)

### 8.6 YWC Starter Bank

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#ywc-starter-bank](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/memories.html#ywc-starter-bank)

### 8.7 What about the radio's PRESET function?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/preset.html](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/preset.html)

## 9. External Applications

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/other-programs.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/other-programs.html)

### 9.1 WSJT-X

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/wsjt-x.html#wsjt-x](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/wsjt-x.html#wsjt-x)

### 9.2 JTAlert

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/jtalert.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/jtalert.html)

### 9.3 Log4OM

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html)

#### Step 1 — UDP inbound connections

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-1--udp-inbound-connections](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-1--udp-inbound-connections)

#### Step 2 — Remote control

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-2--remote-control](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-2--remote-control)

#### Step 3 — CAT interface (Hamlib)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-3--cat-interface-hamlib](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-3--cat-interface-hamlib)

#### Step 4 — ADIF Output (so QSOs reach Log4OM)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-4--adif-output-so-qsos-reach-log4om](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#step-4--adif-output-so-qsos-reach-log4om)

#### Startup order

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#startup-order](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/log4om.html#startup-order)

### 9.4 GridTracker

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/gridtracker.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/gridtracker.html)

### 9.5 N1MM Logger+

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/n1mm.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/n1mm.html)

### 9.6 Spot Map (PSK Reporter)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/spot-map.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/spot-map.html)

### 9.7 Propagation

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/propagation.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/propagation.html)

### 9.8 Callsign Lookup

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/callsign-lookup.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/callsign-lookup.html)

### 9.9 QSO Recorder

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/qso-recorder.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/qso-recorder.html)

### 9.10 Rotator

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/rotator.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/rotator.html)

### 9.11 Ham Radio Deluxe Logbook

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/hrd-logbook.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/hrd-logbook.html)

### 9.12 N3FJP Amateur Contact Log

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/n3fjp.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/n3fjp.html)

### 9.13 DXLab DXKeeper

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/dxkeeper.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/dxkeeper.html)

## 10. Meter Calibration

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html)

### 10.1 Calibrating the S-Meter (receive)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html#calibrating-the-s-meter-receive](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html#calibrating-the-s-meter-receive)

### 10.2 Calibrating the Power meter (transmit)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html#calibrating-the-power-meter-transmit](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html#calibrating-the-power-meter-transmit)

### 10.3 Other meters

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html#other-meters](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/calibrate-meters.html#other-meters)

## 11. Diagnostics

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/send-a-log.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/send-a-log.html)

### 11.1 The log file, and sending me one

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/send-a-log.html#the-log-file-and-sending-me-one](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/send-a-log.html#the-log-file-and-sending-me-one)

## 12. Using the App on a Tablet or Phone

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/tablet-or-phone.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/tablet-or-phone.html)

## 13. Keyboard Shortcuts

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html)

### 13.1 Global navigation shortcuts

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#global-navigation-shortcuts](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#global-navigation-shortcuts)

### 13.2 Mode and passband

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#mode-and-passband](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#mode-and-passband)

### 13.3 Spectrum, Radio Scope, and remote audio (conditional)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#spectrum-radio-scope-and-remote-audio-conditional](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#spectrum-radio-scope-and-remote-audio-conditional)

### 13.4 Frequency display — digit editing

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#frequency-display--digit-editing](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#frequency-display--digit-editing)

### 13.5 Frequency keypad and other existing keys

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#frequency-keypad-and-other-existing-keys](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#frequency-keypad-and-other-existing-keys)

### 13.6 Browser zoom

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#browser-zoom](https://mm5agm.co.uk/Yaesu_Web_Control/reference/keyboard-shortcuts.html#browser-zoom)

## 14. Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html)

### 14.1 Reporting a bug

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html#reporting-a-bug](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html#reporting-a-bug)

### 14.2 Common problems

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html#common-problems](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/troubleshooting.html#common-problems)

## 15. Frequently Asked Questions

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html)

### 15.1 WSJT-X transmits but the radio shows no TX audio (or zero power output) in DATA-U / DATA-L mode

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode)

### 15.2 My RSP1 shows serial number `0000000001` — is it broken?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#my-rsp1-shows-serial-number-0000000001--is-it-broken](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#my-rsp1-shows-serial-number-0000000001--is-it-broken)

### 15.3 Why two SDRplay RSPs instead of one RSPduo?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/sdr-choices.html#why-two-sdrplay-rsps-instead-of-one-rspduo](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/sdr-choices.html#why-two-sdrplay-rsps-instead-of-one-rspduo)

### 15.4 Why not use a £25 RTL-SDR dongle instead of an RSPplay?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/sdr-choices.html#why-not-use-a-25-rtl-sdr-dongle-instead-of-an-rspplay](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/sdr-choices.html#why-not-use-a-25-rtl-sdr-dongle-instead-of-an-rspplay)

### 15.5 Why is there a 3-second delay when I change the spectrum bandwidth?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#why-is-there-a-3-second-delay-when-i-change-the-spectrum-bandwidth](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#why-is-there-a-3-second-delay-when-i-change-the-spectrum-bandwidth)

### 15.6 Can I use VSPE, OmniRig, com0com or a similar virtual COM port sharer?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#can-i-use-vspe-omnirig-com0com-or-a-similar-virtual-com-port-sharer](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#can-i-use-vspe-omnirig-com0com-or-a-similar-virtual-com-port-sharer)

### 15.7 What is the TX button for? When I press it the radio goes into TX mode but there's no audio from my microphone.

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#what-is-the-tx-button-for-when-i-press-it-the-radio-goes-into-tx-mode-but-theres-no-audio-from-my-microphone](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#what-is-the-tx-button-for-when-i-press-it-the-radio-goes-into-tx-mode-but-theres-no-audio-from-my-microphone)

### 15.8 Why was Alexa voice control dropped in favour of the built-in microphone method?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/voice-control-choices.html](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/voice-control-choices.html)

### 15.9 WSJT-X is very slow to key the radio (10–20 second delay on PTT / Tune)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#wsjt-x-is-very-slow-to-key-the-radio-1020-second-delay-on-ptt--tune](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#wsjt-x-is-very-slow-to-key-the-radio-1020-second-delay-on-ptt--tune)

### 15.10 What's different on macOS / Linux vs Windows?

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#whats-different-on-macos--linux-vs-windows](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#whats-different-on-macos--linux-vs-windows)

### 15.11 Test Connection fails / CAT does not respond over USB

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#test-connection-fails--cat-does-not-respond-over-usb](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#test-connection-fails--cat-does-not-respond-over-usb)

### 15.12 The Memories page shows a blank `HTTP ERROR 400` when I press Save

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#the-memories-page-shows-a-blank-http-error-400-when-i-press-save](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/faq.html#the-memories-page-shows-a-blank-http-error-400-when-i-press-save)

## 16. Accessibility and Screen Readers

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html)

### 16.1 Making Everything Bigger

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#making-everything-bigger](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#making-everything-bigger)

### 16.2 Windows High Contrast Mode

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#windows-high-contrast-mode](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#windows-high-contrast-mode)

### 16.3 Screen Reader Support

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#screen-reader-support](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#screen-reader-support)

### 16.4 NVDA

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#nvda](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#nvda)

### 16.5 Windows Narrator

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#windows-narrator](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#windows-narrator)

### 16.6 Customising Screen Reader Labels

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#customising-screen-reader-labels](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#customising-screen-reader-labels)

### 16.7 Frequency tuning by keyboard or buttons

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#frequency-tuning-by-keyboard-or-buttons](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/screen-readers.html#frequency-tuning-by-keyboard-or-buttons)

## 17. Voice Control

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html)

### 17.1 What you can say

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#what-you-can-say](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#what-you-can-say)

### 17.2 Enabling voice control

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#enabling-voice-control](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#enabling-voice-control)

### 17.3 Using the mic buttons

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#using-the-mic-buttons](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#using-the-mic-buttons)

### 17.4 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#troubleshooting)

### 17.5 Privacy

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#privacy](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#privacy)

### 17.6 Adding your own commands

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#adding-your-own-commands](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#adding-your-own-commands)

### 17.7 More languages

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#more-languages](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#more-languages)

### 17.8 Voice Setup: test your words

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#voice-setup-test-your-words](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-control.html#voice-setup-test-your-words)

## 18. Remote Audio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html)

### 18.1 Radio setup

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#radio-setup](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#radio-setup)

### 18.2 YWC host setup

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#ywc-host-setup](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#ywc-host-setup)

### 18.3 HTTPS for remote browsers

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#https-for-remote-browsers](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#https-for-remote-browsers)

### 18.4 Operating

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#operating](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#operating)

#### Pop-out window (keep audio while changing pages)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#pop-out-window-keep-audio-while-changing-pages](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#pop-out-window-keep-audio-while-changing-pages)

### 18.5 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#troubleshooting)

### 18.6 Audio codecs (Opus vs PCM16)

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#audio-codecs-opus-vs-pcm16](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/remote-audio.html#audio-codecs-opus-vs-pcm16)

## 19. Radio Display

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html)

### 19.1 Hardware chain

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#hardware-chain](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#hardware-chain)

#### Set the radio's output resolution first

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#set-the-radios-output-resolution-first](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#set-the-radios-output-resolution-first)

#### Bigger is not better

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#bigger-is-not-better](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#bigger-is-not-better)

### 19.2 Electrical safety

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#electrical-safety](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#electrical-safety)

### 19.3 Settings and Index panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#settings-and-index-panel](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#settings-and-index-panel)

### 19.4 CAT scope controls

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#cat-scope-controls](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#cat-scope-controls)

### 19.5 Raspberry Pi and Docker

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#raspberry-pi-and-docker](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#raspberry-pi-and-docker)

### 19.6 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/radio-display.html#troubleshooting)

## 20. CW Reader

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html)

### 20.1 If CW is new to you

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/machine-morse.html#if-cw-is-new-to-you](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/machine-morse.html#if-cw-is-new-to-you)

### 20.2 What to expect from a machine reading Morse

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/machine-morse.html#what-to-expect-from-a-machine-reading-morse](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/machine-morse.html#what-to-expect-from-a-machine-reading-morse)

### 20.3 Your first session, step by step

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#your-first-session-step-by-step](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#your-first-session-step-by-step)

### 20.4 The panel controls

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#the-panel-controls](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#the-panel-controls)

### 20.5 The Tune display

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#the-tune-display](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#the-tune-display)

### 20.6 Reader Mode

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#reader-mode](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#reader-mode)

#### Auto: tune the station in for you

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#auto-tune-the-station-in-for-you](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#auto-tune-the-station-in-for-you)

### 20.7 Transcripts

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#transcripts](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#transcripts)

### 20.8 Logging a QSO

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#logging-a-qso](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#logging-a-qso)

### 20.9 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-reader.html#troubleshooting)

## 21. CW Send

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html)

### 21.1 Sending a line

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#sending-a-line](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#sending-a-line)

### 21.2 Practising without transmitting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#practising-without-transmitting](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#practising-without-transmitting)

### 21.3 What to actually send

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#what-to-actually-send](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#what-to-actually-send)

### 21.4 What the radio is actually doing

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/explanation/cw-send-radio.html](https://mm5agm.co.uk/Yaesu_Web_Control/explanation/cw-send-radio.html)

### 21.5 Stopping

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#stopping](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#stopping)

### 21.6 The panel

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#the-panel](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#the-panel)

### 21.7 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/reference/cw-send.html#troubleshooting)

## 22. RTTY

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html)

### 22.1 Reading the figure

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#reading-the-figure](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#reading-the-figure)

### 22.2 Mark, Shift, Speed and Rev

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#mark-shift-speed-and-rev](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#mark-shift-speed-and-rev)

#### Keeping the radio in step, and the **From radio** button

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#keeping-the-radio-in-step-and-the-from-radio-button](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#keeping-the-radio-in-step-and-the-from-radio-button)

### 22.3 Auto: working out what you are listening to

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#auto-working-out-what-you-are-listening-to](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#auto-working-out-what-you-are-listening-to)

### 22.4 Your first session, step by step

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#your-first-session-step-by-step](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#your-first-session-step-by-step)

### 22.5 Decoding the text

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#decoding-the-text](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#decoding-the-text)

### 22.6 Sending

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#sending](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#sending)

### 22.7 Contest Mode: the tuner on its own

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#contest-mode-the-tuner-on-its-own](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#contest-mode-the-tuner-on-its-own)

### 22.8 What the tuner changes on your radio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#what-the-tuner-changes-on-your-radio](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#what-the-tuner-changes-on-your-radio)

### 22.9 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/reference/rtty.html#troubleshooting)

## 23. CW Paddle

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html)

### 23.1 What you need

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#what-you-need](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#what-you-need)

### 23.2 The HaliKey MIDI

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#the-halikey-midi](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#the-halikey-midi)

### 23.3 An ESP32-S3 board as the adapter

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#an-esp32-s3-board-as-the-adapter](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#an-esp32-s3-board-as-the-adapter)

### 23.4 Keyer and sidetone

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#keyer-and-sidetone](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#keyer-and-sidetone)

### 23.5 Keying the radio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#keying-the-radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#keying-the-radio)

### 23.6 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/cw-paddle.html#troubleshooting)

## 24. FT8 Tiles

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html)

### 24.1 Setting up WSJT-Z

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#setting-up-wsjt-z](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#setting-up-wsjt-z)

### 24.2 Using the tiles

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#using-the-tiles](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#using-the-tiles)

### 24.3 Voice Access and switches

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#voice-access-and-switches](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#voice-access-and-switches)

### 24.4 Troubleshooting

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#troubleshooting](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/ft8-tiles.html#troubleshooting)

## 25. Voice Keyer

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html)

### 25.1 Where the messages are kept

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#where-the-messages-are-kept](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#where-the-messages-are-kept)

### 25.2 This computer: setting up the radio

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-setting-up-the-radio](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-setting-up-the-radio)

### 25.3 This computer: recording a message

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-recording-a-message](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-recording-a-message)

### 25.4 This computer: sending a message

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-sending-a-message](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-sending-a-message)

### 25.5 This computer: the sound device

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-the-sound-device](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-the-sound-device)

### 25.6 This computer: checking the level

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-checking-the-level](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-checking-the-level)

### 25.7 This computer: where the messages are kept

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-where-the-messages-are-kept](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#this-computer-where-the-messages-are-kept)

### 25.8 The radio: its voice message memories

Now at: [https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#the-radio-its-voice-message-memories](https://mm5agm.co.uk/Yaesu_Web_Control/how-to/voice-keyer.html#the-radio-its-voice-message-memories)
