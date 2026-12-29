# Use WSJT-X

## WSJT-X

The app integrates with WSJT-X in two ways:

1. **CAT control via rigctld** — the app runs a rigctld-compatible server on TCP port 4532. WSJT-X connects to this to control the radio (frequency, mode, PTT). If another program has port 4532 when YWC starts, YWC tries again every 2 seconds, and the log names the program holding the port. **Settings → WSJT-X and loggers (rigctld)** shows whether YWC is listening and how many programs are connected *(new in v2.5.6-pre46)*. If WSJT-X says **Rig failure** or "connection refused", look there first.
2. **UDP status sync** — WSJT-X sends status packets (frequency, mode, TX state) to the app via UDP. The app uses these to keep VFO A in sync.

**Chasing CW or SSB with WSJT-X open** *(new in v2.5.7-pre18)*: tune away as you like, with a spot click, a band button or the knob. You don't need to close WSJT-X or set its Mode to None. YWC copies WSJT-X's frequency to the radio only when you change it in WSJT-X, not while WSJT-X is still catching up with the radio. When WSJT-X asks for a data mode (PKTUSB) while the radio is more than 5 kHz from where WSJT-X last tuned it, YWC keeps your mode, and the log says so. Change band in WSJT-X, or tune back near its frequency, and the data mode comes back as before. Other programs on the rigctld port, such as Log4OM setting CW for a spot, are not affected.

**If the connection is lost while WSJT-X is transmitting:** YWC puts the radio back to receive, and keeps trying until the radio confirms it. That happens when WSJT-X closes or crashes. *New in v2.5.8-pre37:* it also happens within about 10 seconds if WSJT-X runs on another computer and the network between them fails, for example a cable is pulled out or that computer goes to sleep. YWC also stops any transmission WSJT-X has held for over 3 minutes.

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

![WSJT-X Radio tab settings](../pictures/WSJT-X_Radio.png)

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

![WSJT-X Reporting tab settings](../pictures/WSJT-X_Reporting_UDP.png)

These settings are saved in the WebApp profile and used every time WSJT-X is launched from the app button.

> **Important:** If you already use WSJT-X with a direct serial connection to the radio, the `--rig-name=WebApp` keeps those settings separate. Your normal WSJT-X profile is not affected.

**If you do not want a separate profile**, remove `--rig-name=WebApp` from the WSJT-X command line in Application Setup. WSJT-X will then use its default configuration — make sure that configuration points to rigctld on port 4532.

## WSJT-X UDP Settings

| Setting | Default | Description |
|---------|---------|-------------|
| UDP Address | 239.255.0.1 | Multicast address WSJT-X sends status packets to |
| UDP Port | 2237 | UDP port number |
| WSJT-X runs on another PC | Off | Leave off when WSJT-X runs on the same PC as YWC. YWC then ignores WSJT-X packets from other computers, and with UDP Address 127.0.0.1 the port is closed to the network. Tick it only if WSJT-X runs on a different computer, then restart YWC. |

These must match WSJT-X's **Settings → Reporting → UDP Server** settings. See [WSJT-X](#wsjt-x) for full WSJT-X setup instructions.
