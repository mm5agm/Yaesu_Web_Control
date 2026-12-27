# Install

> **New to YWC?** The one-page [Quick start](quick-start.md) covers install, the radio menus, the setup wizard and which page to open first.

> **USB CAT tip:** if the radio's serial ports never appear, or **Test Connection** fails with no reply from the radio, install the Silicon Labs CP210x VCP driver on **Windows or macOS** and reboot — see [USB serial driver (Windows / macOS / Linux)](#usb-serial-driver-windows--macos--linux). **Linux** users can normally skip this (CP210x is in the kernel).

## Windows (installer)

1. Download the installer from the [GitHub Releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases).
2. Run the installer. .NET 10 is bundled — you do not need to install it separately.
3. A desktop shortcut and a Start Menu entry are created automatically.
4. The first time you run the app, Windows may show a **Smart App Control** or **Unknown Publisher** warning. Click **More info → Run anyway** to proceed. This warning appears because the installer is not signed with a commercial certificate.

If Device Manager never shows the radio's COM ports, or **Test Connection** fails later, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads), **reboot**, and try again ([USB serial driver (Windows / macOS / Linux)](#usb-serial-driver-windows--macos--linux)).

This is the supported product build: tray icon, SDR spectrum, and Voice Control.

### Windows security warnings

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

![Smart App Control Screenshot](../pictures/SmartAppControl.png)

These are one-time steps — once the app is installed you won't see them again.

## macOS (DMG)

The macOS and Linux/Docker builds, and the release pipeline that produces them, are all Fabio Valente's (CS7CDC) work — I only tested the Docker image on a Raspberry Pi 3B.

macOS ships as an **unsigned** app (menu-bar status item; no SDR spectrum or Windows Voice Control). There is no Apple Developer ID / notarization — this is an open-source project and that licence costs money every year. Gatekeeper will warn the first time you open a download from the internet, the same way Windows warns about the unsigned installer.

1. Download the DMG that matches your Mac from the [GitHub Releases page](https://github.com/mm5agm/Yaesu_Web_Control/releases):
    - Apple Silicon (M1 / M2 / M3 / …): `Yaesu_Web_Control_CAT_*_macos-arm64.dmg`
    - Intel: `Yaesu_Web_Control_CAT_*_macos-x64.dmg`
2. Open the DMG and drag **Yaesu Web Control** into **Applications**.
3. The first time you launch it, macOS Gatekeeper will block an unsigned app. Do one of the following:
    - **Right-click** (or Control-click) **Yaesu Web Control** in Applications → **Open** → **Open** again in the dialog, or
    - Try to open it normally, then open **System Settings → Privacy & Security**, scroll to the message about YWC being blocked, and click **Open Anyway**.
4. A menu-bar status item appears (Open / About / Open user data folder / Exit). The browser UI is at `http://localhost:8080` (or the port shown in the menu-bar tooltip). .NET is bundled — you do not need to install the SDK.

If `/dev/cu.usbserial-…` devices never appear, or **Test Connection** fails later, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads), **reboot**, allow the Driver Extension if prompted, and try again ([USB serial driver (Windows / macOS / Linux)](#usb-serial-driver-windows--macos--linux)).

Set **Serial Port** to a `/dev/cu.*` device (see [First-time setup](first-setup.md)). SDR and Voice Control sections are hidden on this host.

### Alternative: build from source (macOS / Linux)

If you prefer not to use the DMG, or you are on Linux without Docker, build the **`net10.0`** target with the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```bash
git clone https://github.com/mm5agm/Yaesu_Web_Control.git
cd Yaesu_Web_Control
dotnet run --project Yaesu_Web_Control.csproj --framework net10.0
```

Then open `http://localhost:8080` (or the port shown in the console / menu-bar tooltip on macOS).

- **macOS:** a menu-bar status item mirrors the Windows tray (Open / About / Open user data folder / Exit). Developers can also run `make dmg` on a Mac to produce the same unsigned DMG locally.
- **Linux:** the process runs as a console host — use Ctrl+C to stop, or disable auto-exit (Settings) and leave it running headless.
- Set **Serial Port** to a USB-serial device path (see [First-time setup](first-setup.md)). SDR and Voice Control sections are hidden on this host.

## Linux Docker (including Raspberry Pi)

Like the macOS build, the Dockerfile, the multi-arch image and its build pipeline are Fabio Valente's (CS7CDC) work. The Raspberry Pi 3B is what I tested it on.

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

Open `http://<host>:8080`. If you open YWC by a DNS or NAS name rather than by IP address, the container's own hostname is its container ID, so add the host's name via the `AllowedHosts` environment variable in `docker-compose.yml` (semicolon-separated) or open YWC by IP address once and add it under **Settings → Network → Additional host names accepted**. Settings and logs persist under `./data/ywc` by default. The container entrypoint fixes ownership of that volume automatically (so a host-created `./data/ywc` does not need a manual `chown`). Auto-exit and local browser-open are disabled in the container. If the serial port is permission-denied, set `YWC_DIALOUT_GID` to the host `dialout` GID (`getent group dialout`). For Remote Audio, compose also maps `/dev/snd` and adds the host `audio` group (`YWC_AUDIO_GID`, often `29`); pick the radio USB codec in **Settings → Remote Audio**. For Radio Display, map `/dev/video*` (`YWC_VIDEO_DEVICE`) and the host `video` group (`YWC_VIDEO_GID`, often `44`); see [Set up the Radio Display](../how-to/radio-display.md) and comments in `docker-compose.yml`.

**CW paddle keying in Docker.** Keying uses the radio's second USB port, the Standard port, as well as the CAT port, so the container needs that one too. In `docker-compose.yml`, uncomment the `YWC_KEY_DEVICE` line under `devices:` and set it to the port (`ls /dev/serial/by-id/` shows both: `if00` is the Enhanced port, which carries CAT, and `if01` the Standard port). Use the `/dev/serial/by-id/...` paths for both ports if you can: `ttyUSB` numbers can change when the radio is switched off and on, and the by-id names don't. If the container still loses the ports after a power-cycle, add `device_cgroup_rules: ["c 188:* rmw"]` to the `ywc:` service (188 is the major number of USB serial ports), as Fabio suggested. Paddle keying hasn't been tested on Linux yet, so watch the timing summary on the CW Paddle page.

**WSJT-X, GridTracker2 and loggers with Docker.** The buttons that start other programs are hidden in Docker *(new in v2.5.6-pre14)*. They'd try to start the program inside the container, which has no desktop and none of your programs. Start WSJT-X or JTDX, GridTracker2 and your logger from the desktop as usual, and point them at YWC: Hamlib **NET rigctl** on `<host>:4532` for rig control (publish port 4532 in `docker-compose.yml`), and UDP multicast `239.255.0.1` port 2237 for the decodes. Multicast doesn't pass through Docker's normal bridge network, so for the decodes run the container with `network_mode: host`: it's in `docker-compose.yml`, commented out, so uncomment that one line *(new in v2.5.6-pre25)*. In host mode YWC uses the host's own network, so 8080, 8443, rigctld on 4532 and the N1MM CAT port on 4535 are on the host's address with nothing to publish, and the `ports:` section is ignored. Glenn confirmed it works on Ubuntu ([#390](https://github.com/mm5agm/Yaesu_Web_Control/issues/390)). For N1MM on a Windows PC, also tick **Allow N1MM on another PC** ([Use N1MM Logger+](../how-to/n1mm.md)).

**Two radios with Docker.** Run one container per radio, each with its own `container_name`, `YWC_DATA_DIR` and `YWC_SERIAL_DEVICE`. Only one of them can use host mode; give the other bridge ports that don't clash, for example `YWC_HTTP_PORT=8081`, `YWC_HTTPS_PORT=8444` and `"4533:4532"` for rigctld. The comments in `docker-compose.yml` show where. **Containers can't see each other's radios, so nothing stops both from transmitting.** Read the aerial warning in [Use more than one radio](../how-to/more-than-one-radio.md) first.

**Updating to a new release.** Run `docker compose pull` and then `docker compose up -d`; your settings are kept. `docker compose down` and `up -d` on their own restart the version you already have. The new image appears a few minutes after the release is announced, once its build has finished, so if `pull` still gives you the old version, wait a little and pull again.

**Shortcuts for the Docker host (optional).** Mick, W8BE, has published a set of shell aliases for the Pi or Linux host: short commands to show the container's status, ports and logs, with the output in colour using the `grc` and `jq` tools. They are in [Discussion #219](https://github.com/mm5agm/Yaesu_Web_Control/discussions/219), with the files and how to install them, and Mick keeps them up to date there. They run on the host, not inside the image, so you need to install `grc` and `jq` yourself (`sudo apt install grc jq` on Raspberry Pi OS or Debian). Nothing in YWC depends on them.

## USB serial driver (Windows / macOS / Linux)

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
