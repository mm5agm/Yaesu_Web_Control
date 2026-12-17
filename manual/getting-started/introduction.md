# What YWC is

Yaesu Web Control — **YWC** for short — is a web-based control panel for Yaesu HF transceivers.

The **shipped installer** is for **Windows 10/11 (64-bit)** and includes the full product: system-tray host, SDR spectrum, and Voice Control. **macOS** gets an unsigned DMG from the same Releases page (menu-bar host). **Linux** runs the same host from source or via Docker (x64 PCs and arm64 Raspberry Pi). Those platforms have everything except the SDR spectrum and Voice Control, including CAT control and Remote Audio. You can always open the browser UI from another device on your LAN (tablet, phone, another laptop) once the host is running.

## Platforms at a glance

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
| CW Reader ([CW Reader](../reference/cw-reader.md)) | Yes | Yes | Yes |
| CW Send ([CW Send](../reference/cw-send.md)) | Yes | Yes | Yes |
| RTTY tuner and reader ([RTTY tuner and reader](../reference/rtty.md)) | Yes | Yes | Yes |
| Launch WSJT-X / JTAlert / etc. from YWC | Yes (Windows paths) | Buttons exist but target Windows-style paths — run those apps yourself and point them at YWC's rigctld | Hidden in Docker, because a container can't start programs on your desktop *(new in v2.5.6-pre14)*. Run the apps on the host and point them at YWC ([Linux Docker (including Raspberry Pi)](install.md#linux-docker-including-raspberry-pi)). From source they need Linux paths |
| Serial port form | `COM3`, `COM4`, … | `/dev/cu.*` | `/dev/ttyUSB*` / `/dev/ttyACM*` (pass device into the container for Docker) |
| USB serial driver | **Windows / macOS:** if the radio's COM / `/dev/cu.*` ports are missing or CAT never answers, install [Silicon Labs CP210x VCP](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** ([USB serial driver (Windows / macOS / Linux)](install.md#usb-serial-driver-windows--macos--linux)). **Linux:** usually skip — the kernel already includes CP210x support. |
| Settings / logs folder | `%APPDATA%\MM5AGM\Yaesu Web Control\` | `~/.config/MM5AGM/Yaesu Web Control/` | Volume `./data/ywc` → `/data/MM5AGM/Yaesu Web Control/` (Docker); same `~/.config/…` path when run from source |
| Auto-exit when no browser | Default **on** | Default **on** (turn **off** for a headless shack) | Forced **off** in containers; default **on** from source |
| Opens a local browser on start | Yes | Yes | No (Docker); yes from source on a desktop |

> **No internet connection needed.** YWC reaches the radio over a serial cable, reads its own SDR hardware locally, and serves its own web page from your own PC, so the whole of it works on a shack computer that has never been online. Only three things reach out to the internet, and none is required: the **DX cluster** spot feed ([DX Cluster](../reference/dx-spots.md#dx-cluster)), **RBN spots** ([Reverse Beacon Network spots](../reference/dx-spots.md#reverse-beacon-network-spots)), both off until you switch them on, and the **update check** that tells you when a new version is available. With no connection the cluster badge simply reads *Disconnected* and the update banner never appears. Everything else — meters, spectrum, tuning, WSJT-X and the rest — is entirely local.
>
> **This was not quite true up to and including v2.4.2, nor in the v2.4.3 pre-releases before pre4.** The page fetched three files — the meter-gauge library, the icon font and the library that carries live updates from the radio to the browser — from public servers on the internet instead of from your PC. Almost nobody noticed, because a browser that had loaded them once kept its own copy for a year afterwards. On a PC that had never been online they never arrived at all, and the page opened with no meters and no value that ever changed. All three now ship inside YWC. **If your shack PC has no internet, use v2.4.3-pre4 or later.**

Supported radios:

| Model | Power | Receivers |
|-------|-------|-----------|
| FTdx101MP | 200 W | Dual |
| FTdx101D | 100 W | Dual |
| FTDX3000 | 100 W | Single |
| FTDX1200 | 100 W (25 W AM) | Single (new, testers wanted) |
| FTdx10 | 100 W | Single |
| FT-710 | 100 W | Single |
| FT-991A | 100 W (50 W on 2 m and 70 cm) | Single |
| FTX-1 | 100 W (50 W on 2 m and 70 cm; 10 W with the field head alone) | Dual (new, testers wanted; see [The FTX-1](../reference/ftx-1.md)) |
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
- **CW Reader** — decodes the Morse the radio is receiving into text, with a one-click Reader Mode, transcripts and ADIF logging (see [CW Reader](../reference/cw-reader.md))
- **Radio Display** — the radio's own screen, captured from its DVI-D output and shown in the browser (Fabio Valente's work — see [Set up the Radio Display](../how-to/radio-display.md))
- **Remote Audio** — receive audio to the browser and your microphone back to the radio over the network (Fabio Valente's work — see [Set up Remote Audio](../how-to/remote-audio.md))
- **DX cluster spots** overlaid on the spectrum when SDR is available; the DX Spots list works without an SDR
- **DX watch list** — get a popup alert and a beep when watched callsigns or prefixes appear in the cluster feed (e.g. `P29*` for a DXpedition); persisted across app restarts
- **TX timeout warning** — visible red banner + audible tone if TX has been on too long (configurable threshold), as a safety net against open mics, stuck PTTs and VOX false-triggers
- **Per-VFO status line** inside each VFO panel — at-a-glance summary of band, mode, frequency, power and split state, banner-coloured to match the receiver
- **Voice announcements** — optional spoken cues for band/mode/TX changes, DX alerts and TX timeout, using your browser's built-in text-to-speech (handy for partially sighted operators; works on any host OS)
- **Voice Control** — press-and-hold mic commands via Windows SAPI (**Windows host only**; see [Control YWC by voice](../how-to/voice-control.md))
- Integration with WSJT-X, JTAlert, and Log4OM (launch buttons are Windows-oriented; rigctld works from any host, and programs on other PCs can connect once you allow them in Settings)
- Built-in rigctld server so WSJT-X can control the radio through the app
- Four IARU band plans: Region 1 (Europe, Africa, Middle East), Region 2 (Americas), Region 3 (Asia-Pacific), and Japan (JARL)
- Full screen reader support — compatible with NVDA and Windows Narrator
- Windows High Contrast mode support for all gauge displays
- Customisable accessible labels (band names, meter names, control names) for any language
