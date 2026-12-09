# Frequently asked questions

## WSJT-X transmits but the radio shows no TX audio (or zero power output) in DATA-U / DATA-L mode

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
| FTDX1200 | 069 **DATA MODE** | **DATA** (the FTDX1200 has no built-in USB sound card: audio goes through the rear DATA jack, for example with an SCU-17) |

(Menu numbers may shift slightly across firmware revisions — if a number doesn't match, look for an item with a similar name nearby.)

The radio remembers this across power cycles, so it's a once-only change. **Why not configure it from YWC?** An earlier version of YWC tried to send the CAT commands for these menu items automatically, but testing revealed the commands were writing to the wrong menu addresses and never actually worked — the radio appeared to be correctly configured only because operators had set it manually at first install. The auto-config feature was removed rather than ship something misleading.

If you can't find these menu items, your operating manual's index under "DATA MOD SOURCE" or "REAR SELECT" is the authoritative reference for your firmware version.

**Menus right but still no power?** Work down this list. It applies to WSJT-X and to programs built on it, such as WSJT-Z and WS. A quick test first: if CW gives power, and so does SSB when you whistle into the mic, the transmitter is fine and the problem is in one of these steps.

1. **The radio is in DATA-U, not USB.** In USB the radio takes its audio from the SSB input, normally the microphone, so it ignores WSJT-X. WSJT-X sets DATA-U itself when **Settings → Radio → Mode** is **Data/Pkt**. If you then press USB on a YWC page, the radio stays in USB until you change it back.
2. **The mic gain and AMC level aren't at the bottom.** On the FTdx101 both affect SSB, AM and DATA, but not CW, so CW gives full power while DATA gives none. In DATA-U, turn the **MIC/SPEED** knob, then the outer **PROC/PITCH** knob (the AMC level, with the speech processor off). Each value shows on the screen for a moment. About 50 for each is a good start. Menu Clear doesn't reset either of them. Also check the USB input level menu, RPORT GAIN, is about 50. On other radios, check the mic gain and the USB input level menu.
3. **The WSJT-X Audio tab** has the codec as Output, with channel **Both** (see [WSJT-X](wsjt-x.md#wsjt-x)).
4. **The Pwr slider** at the right of the WSJT-X main window is at the top.
5. **Windows:** in **Settings → System → Sound**, the codec's Speakers device isn't muted and its volume is 100. Under **Volume mixer**, WSJT-X's Output device should be **Default** or the codec, not your PC speakers. The Windows default output doesn't need to be the codec; leave it on your speakers.
6. **The WSJT-X audio has stuck.** Sometimes WSJT-X keys the radio but sends no audio, even with every setting right. Open **File → Settings → Audio**, select the Output device again and click **OK**. If that doesn't help, close WSJT-X and start it again. Changing any Windows sound device has the same effect, which can make that change look like the fix.

## My RSP1 shows serial number `0000000001` — is it broken?

No. The original SDRplay RSP1 (the first-generation receiver, no longer in production) shipped with a placeholder serial number of `0000000001` until later in its production run. SDRplay subsequently released a small utility that lets owners program a real unique serial into the device's flash memory. The RSP1A, RSP1B and all later models ship with a real serial pre-programmed at the factory.

For ordinary single-SDR use, this doesn't matter — YWC opens the only SDR plugged in regardless of what serial it reports.

**It does matter for dual-SDR setups** (one RSP per VFO) because YWC needs a stable identifier to remember "this physical device serves VFO A" across reconnects. YWC handles this from v2.3.0 onwards by composing the device key as `sdrplay:hw<hwVer>-<serial>` — including the hardware version means an RSP1 with the placeholder serial doesn't collide with an RSP1B that happens to use the same number. So:

- **One RSP1 + one RSP1B (my setup)** — works fine, no action needed.
- **Two of the same model**, both with the placeholder serial — this would still collide. The fix is to program a real serial into at least one device. If SDRplay's Serial Number Update Utility isn't on their downloads page, ask their support: it's a small Windows tool that writes a serial of your choice into the device's flash.

YWC migrates settings from the v2.2.x key format (`sdrplay:<serial>` only) to the new format (`sdrplay:hw<N>-<serial>`) automatically the first time you save Settings on v2.3.0 or later. No user action required.

## Why is there a 3-second delay when I change the spectrum bandwidth?

Only a span of **200k or wider** changes the SDR's sample rate — from 100k down the SDR keeps running and the span changes instantly (see [SDR Spectrum Display](../reference/spectrum.md#sdr-spectrum-display)). When a change does cross a rate (e.g. 500k → 2M) the spectrum visibly freezes for about **three seconds** before resuming at the new bandwidth. YWC keeps the previous frame visible during the pause rather than blanking out — the frozen image is intentional, not a glitch.

The delay is **hardware**, not software:

1. YWC sends the new sample-rate request to the SDR's dedicated worker process.
2. The worker calls **sdrplay_api_Uninit** to release the current device configuration — typically ~500 ms to 1 s.
3. The worker then calls **sdrplay_api_Init** with the new sample rate — another ~500 ms to 1 s while the SDRplay API service reconfigures the hardware.
4. Streaming resumes; the frontend's next frame replaces the frozen one.

With two SDRs running, only the one whose span you changed goes through the cycle; the other panel carries on. Changing the Sample Rate on the Settings page resets both, so both restart.

This is normal SDRplay API behaviour, not specific to YWC. The first time you see it you'll blink; from the second time on it's just how RSPs reconfigure.

## Can I use VSPE, OmniRig, com0com or a similar virtual COM port sharer?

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

## What is the TX button for? When I press it the radio goes into TX mode but there's no audio from my microphone.

The TX button in YWC sends the `TX1;` CAT command, which puts the radio into transmit mode (PTT engaged) but **by itself does not create microphone audio**. With nothing modulating the carrier, what actually goes on-air depends on the current mode and how audio is fed:

- **CW** — an unmodulated carrier (a steady tone). Useful for tune-up, SWR measurement, or driving an external tuner / amplifier into its tune cycle.
- **SSB / AM / FM** — the TX path is open; you need audio into the radio (front mic, or USB/REAR audio from the PC).
- **DATA / digital modes** — typically USB audio from WSJT-X (or similar) into the rear DATA/USB path.

**Local mic:** press the PTT on the hand mic / footswitch / VOX as usual.

**Remote browser mic:** enable [Remote Audio](remote-audio.md), pick the radio’s USB devices in Settings, use HTTPS for non-localhost browsers, click **Start audio** on the Index page, then use the TX button (or TX toggle key) for PTT. On the radio, set **MOD SOURCE** to USB / REAR (USB).

What people use the TX button for without remote audio:

1. **Tune-up.** Switch to CW, click TX, watch your SWR or let your ATU find a match.
2. **Driving an external amplifier or antenna tuner** into its auto-tune cycle.
3. **Digital-mode keying tests.** When WSJT-X is feeding audio into USB, the TX button verifies CAT keying.

## WSJT-X is very slow to key the radio (10–20 second delay on PTT / Tune)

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

## What's different on macOS / Linux vs Windows?

**Short version:** CAT control and the browser UI work on all three; SDR spectrum and Voice Control are Windows-only. See the platform table in [What YWC is](../getting-started/introduction.md).

| Topic | What to expect |
|---|---|
| Getting the app | Windows: unsigned installer from Releases. macOS: unsigned DMG from Releases (Apple Silicon or Intel) — Gatekeeper needs **Open** / **Open Anyway** the first time ([macOS (DMG)](../getting-started/install.md#macos-dmg)). Linux: build `net10.0` from source, or Docker (`ghcr.io/mm5agm/yaesu_web_control`, amd64 + arm64). |
| Host chrome | Windows tray · macOS menu-bar item · Linux/Docker console only |
| Serial port | `COMn` on Windows; `/dev/cu.*` on macOS; `/dev/ttyUSB*` / `/dev/ttyACM*` on Linux (pass through with `YWC_SERIAL_DEVICE` in Docker). Always use the **Enhanced** CAT port when two CP210x ports appear. |
| USB serial driver | **Windows / macOS:** install [Silicon Labs CP210x VCP](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** only if ports are missing or CAT never answers ([USB serial driver (Windows / macOS / Linux)](../getting-started/install.md#usb-serial-driver-windows--macos--linux)). **Linux:** skip — in-kernel CP210x is enough. |
| Settings & logs | Windows `%APPDATA%\MM5AGM\Yaesu Web Control\` · Unix `~/.config/MM5AGM/Yaesu Web Control/` · Docker volume under `/data/…` |
| Leaving the shack with no browser open | Turn **off** “Automatically exit when no browser is connected”. Docker already forces that behaviour. |
| SDR / Voice Control | Not on macOS/Linux/Docker. Use a Windows host if you need those. |
| WSJT-X / Log4OM launch buttons | Default paths are Windows. On other OSes run those apps yourself and point them at YWC's rigctld over the network (tick **Allow WSJT-X and loggers on another PC** in Settings if they run on another PC). |

The browser UI from a phone or tablet is the same regardless of which OS hosts YWC — only the machine that owns the serial cable (or Docker device mapping) must run the host.

## Test Connection fails / CAT does not respond over USB

**Windows / macOS — if ports are missing or CAT never answers:** install the official [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot the host**. Incomplete or missing USB-serial stacks can make a port show up and even open in YWC while CAT commands (`ID;`, etc.) get no reply. After install + reboot, Test Connection should work once baud rate and the Enhanced port are correct.

**Linux:** do **not** install Silicon Labs' VCP package first — CP210x support is already in the kernel. Check cable, power, `dialout` group membership, and that you picked the right `/dev/ttyUSB*` / `/dev/ttyACM*` node (Enhanced vs Standard when two appear).

Checklist:

1. Radio powered on; rear-panel USB cable connected.
2. Settings baud rate matches **Menu → CAT Rate** (usually **38400**).
3. Serial Port is the **Enhanced** (CAT) virtual port, not Standard / TX-only. On macOS try the other `/dev/cu.usbserial-…` if the first fails.
4. No other app is holding the same port.
5. Prefer a direct USB port over a flaky hub when diagnosing.
6. **Windows / macOS only:** if the steps above still fail, install the Silicon Labs VCP driver from the link above, then **reboot**.

See also [USB serial driver (Windows / macOS / Linux)](../getting-started/install.md#usb-serial-driver-windows--macos--linux) and [First-time setup](../getting-started/first-setup.md).

## The Memories page shows a blank `HTTP ERROR 400` when I press Save

Two different things produce that identical blank page, and they are told apart by what happens on a reload.

**It fails every time, on a freshly loaded page, and you have more than about fifty memories.** This is the form-size limit fixed under [discussion #167](https://github.com/mm5agm/Yaesu_Web_Control/discussions/167): the web framework accepted at most 1,024 form fields, and the Memories page sends twenty per memory, so the page died at 52 memories - exactly the number a full import from the radio produces. Install a version that has the fix (see the *Fixed since the last release* table in the README for which build) and it will take up to 1,000 memories. Nothing was lost: `memories.json` on disk was never touched by the failed save.

**It fails once, after the page has sat open for a long time, and works after a reload.** That is the page's security token expiring - every form in YWC carries one, and it is only good for the life of the page. Reload, make your change again, and Save. Your edits from before the reload are gone, so if you have changed a lot of rows, save as you go rather than at the end.

## Can I use YWC from outside the house?

Not directly, and please don't try to by opening it to the internet. Out of the box YWC has **no password**: anyone who can reach its page can tune, change settings and **transmit**. That suits your own home network, where reaching it from a tablet in another room is exactly what it's for. You can set a **web page password** under **Settings, Network** so other devices must sign in first, but it is a second lock, not a reason to open YWC to the internet.

- **Never forward port 8080 (or 8443) on your router** to the PC running YWC. That puts your transmitter on the internet for anyone to find.
- **From outside, use a VPN** back into your own network: your router's own VPN, [Tailscale](https://tailscale.com/), [WireGuard](https://www.wireguard.com/) or similar. Then YWC sees you as if you were at home.
- **If you only ever use YWC on the PC it runs on,** set **Settings, Web Server, Network Interface** to `localhost (This PC only)` and restart. Then nothing else on your network can reach it either.
- **Sharing your network or VPN with others?** Set a web page password under **Settings, Network**. Then a device must sign in before it can use YWC. A browser on this PC still goes straight in unless you tick **A browser on this PC must sign in too**.
- **WSJT-X and loggers** reach the radio through rigctld on port 4532. It only takes programs on this PC unless you tick **Allow WSJT-X and loggers on another PC** in Settings.
