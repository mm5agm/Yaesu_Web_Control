# Settings

Access Settings from the navigation bar or by clicking the settings icon. Changes take effect only after clicking **Save Settings**.

**The Settings window.** Click **Settings** in the menu bar and the settings open in a window of their own, the way **File > Settings...** does in WSJT-X. Click **Settings** again and the window comes to the front, with anything you've typed still there. If your browser blocks the window, or you Ctrl-click the link, Settings opens in the main window as before.

A row of tabs along the top groups the settings: **Overview**, **Radio**, **Audio & SDR**, **Programs & Spots**, **CW & RTTY**, **Voice & Accessibility**, **Network** and **Backup**. Click a tab to see just that group, with its sections open. **All settings** shows the whole page in one list, as it was before the tabs. The arrow keys move between tabs too. **Save Settings**, **Test Connection** and **Close** stay at the bottom of the window as you scroll.

The window remembers the last tab you used, and an address such as `/Settings#tab-radio` opens a tab directly. **Save Settings** always saves every setting, whichever tab is showing. A search looks in every tab, and choosing a result opens the tab that holds it. **Overview** also has links to the other setup pages: Application Setup (WSJT-X UDP, FT8 Tiles, program buttons), Accessibility Labels, Meter Calibration and Diagnostics. These open in the main window.

![The Settings window, with the Radio tab chosen](../pictures/Settings_Tabs.png)

**Finding a setting.** The search box at the top of the page finds a setting by its name, by words in its help text, or by a word you might try for it, such as *debug* or *PTT*. Matching settings are listed under the box and the sections with no match are hidden while you search. Choose a result to open its section and jump to it; press Esc to clear the search and put the page back as it was. Each setting also has its own link, such as `/Settings#detailed-logging` added to your YWC address, which you can bookmark or send to someone.

At the top of the page, the **Network Access URLs** card lists the addresses you can use to reach YWC from this PC and from other devices on the LAN; the **Current Configuration** card on the right shows a one-line summary of what YWC is using right now (radio model, serial port, baud rate, network interface, web port, SDR device). The web port shown here is whichever port YWC actually managed to bind — usually 8080 but possibly 8081–8089 if 8080 was already in use on your PC.

![Top of the Settings page — Network Access URLs and Current Configuration cards](../pictures/Settings_Network_Config.png)

### Changes that need a full app restart

Most settings take effect the moment you click **Save Settings**. A few — radio model, network interface, and HTTP port — need a full YWC restart to apply cleanly because they affect how the app is bound to the operating system, or because they change what the server renders into the HTML of every open browser tab. When you change one of these, the Settings page shows a yellow **"Restart Yaesu Web Control to apply your changes"** banner above the rest of the page with a one-click **Restart Now** button:

> **Docker / Pi bind mounts:** if you hand-edit `appsettings.user.json` on the host while YWC is running in Docker (or on a Pi with a bind-mounted data directory), the in-process settings cache may not invalidate until you restart the container/host — `FileSystemWatcher` often does not fire reliably across bind mounts. Prefer saving from the Settings page, or restart after editing the file by hand.

![Restart Required banner — appears above the rest of the page when a setting that needs a restart is changed; the Restart Now button stops and restarts YWC](../pictures/Settings_Restart_Required.png)

Clicking **Restart Now** stops YWC and (when running as the installed exe) automatically relaunches it. The browser briefly shows a "Yaesu Web Control has stopped" overlay during the restart; just reload the tab once YWC is back. When running from source via `dotnet run`, the auto-relaunch is skipped — you'll need to start `dotnet run` again manually.

## Quick settings

*New in v2.5.8.* Some switches are worth changing while you operate. **Quick settings** in the top bar lists them, each with an **ON** / **OFF** button, so you don't have to open Settings. It is on Classic, the Experimental UI, RTTY Contest and the Controls page, and on Radio and Radio-S it is the **QUICK** key beside **MENU**. A change takes effect and is saved at once, with no **Save Settings** to press, and other open pages follow it.

- Follow the band plan: the same as **Change mode automatically when tuning from the band plan**.
- Sound follows the selected VFO (FTdx101MP and FTdx101D).
- RTTY tuner sets and holds the mode. Switch it off with the tuner open and the radio stays in whatever mode you choose next.
- RTTY Auto tunes the signal in.
- CW Reader mode uses APF.
- Show transmit alerts, and the high ALC alert.
- Send a clicked spot's call to N3FJP or DXKeeper, if you have that logger switched on.
- Detailed logging, for a bug report.

They are the same switches as on the Settings page. RTTY Contest leaves out Follow the band plan, because it never follows it. The switches that protect the radio, such as **Stop transmitting on a high SWR**, are only on the Settings page, so they can't be switched off by a slip.

## Radio Connection

| Setting | Description |
|---------|-------------|
| Radio Model | **FTdx101MP** (200 W, dual RX), **FTdx101D** (100 W, dual RX), **FTDX3000** (100 W, single RX), **FTDX1200** (100 W, single RX, new), **FTdx10** (100 W, single RX), **FT-710** (100 W, single RX), **FT-991A** (100 W, 50 W on 2 m / 70 cm, single RX), **FTX-1** (100 W, 50 W on 2 m / 70 cm, dual RX, new; see [The FTX-1](ftx-1.md)), **FT-847** (100 W, 50 W on 2 m / 70 cm; frequency, mode and meters only), or **FT-817**, **FT-818**, **FT-857** or **FT-897** (frequency, mode and meters only) |
| Serial Port | Path to the radio's **Enhanced** (CAT) USB/serial port. The list names each port and marks the one that looks like a Yaesu CAT port with ★. **Windows:** `COM3`, `COM4`, … (Device Manager: *Enhanced COM Port*). **macOS:** `/dev/cu.usbserial-…` (prefer `cu.*` over `tty.*`). **Linux / Docker:** `/dev/ttyUSB0`, `/dev/ttyACM0`, or `/dev/serial/by-id/…`. If ports are missing or CAT never answers on Windows/macOS, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and reboot — [USB serial driver (Windows / macOS / Linux)](../getting-started/install.md#usb-serial-driver-windows--macos--linux). Linux can normally skip that. |
| Baud Rate | Must match the radio's CAT Rate setting. Default: 38400 |
| Turn the radio off when Yaesu Web Control closes | Off by default. Switches the radio off when YWC closes, whether you choose **Exit** from the tray icon or YWC exits by itself after the last browser has gone. **Restart Now** leaves the radio on. YWC always switches the radio on when it starts, so you don't need a setting for that. *New in v2.5.4.* |
| Sound follows the selected VFO | FTdx101MP and FTdx101D only. Off by default: both receivers can be heard, whichever VFO is selected. When on, selecting VFO B mutes MAIN and switches SUB on, and selecting VFO A does the opposite, whether you do it in YWC or on the radio. It acts when you change VFO, not when YWC connects. The volume and squelch of each receiver stay as they are, so if you hear nothing, check the AF gain of that receiver. To hear both again, press **RX** on the muted one. *New in v2.5.8-pre39.* |
| Meter Poll Interval (ms) | Minimum cycle period for CAT meter polls (delay between cycle starts). Default: **200** ms. Valid range: 50–1000. The next cycle starts after this interval minus the time the previous cycle took, so the setting is a target period rather than a raw wait after each poll. Lower values give a faster S-meter update rate but increase CAT bus traffic — if you share the port with WSJT-X or rigctld, reducing this below ~100 ms raises the chance of collisions where both programs try to read the bus at the same time. Raise it (e.g. to 500) if you see erratic readings or CAT timeouts when running digital modes. |
| Band Plan | **IARU Region 1** (Europe, Africa, Middle East — includes 4m), **IARU Region 2** (Americas), **IARU Region 3** (Asia-Pacific), or **Japan** (JARL). Affects which bands and segment frequencies are shown. UK is Region 1; USA, Canada, and South America are Region 2; Australia, New Zealand, and most of Asia (except Japan) are Region 3. |
| Change mode automatically when tuning from the band plan | On by default. Clicking the spectrum or a DX spot also sets the mode the band plan gives for that frequency. Turn it **off** for contest or off-band-plan work — RTTY above 14.100 and 40m SSB around 7.050 both fight the automatic change, and an unwanted change can move transmit audio from your data software to the microphone. Picking a named segment from a VFO band dropdown still sets that segment's mode either way. See [Spectrum Display](spectrum.md#spectrum-display). |

The [setup wizard](../getting-started/first-setup.md#setup-wizard) sets the radio model, serial port, baud rate and band plan one step at a time. After changing the serial port or baud rate here, click **Test Connection** to verify the radio responds. A green tick confirms success.

> **Running WSJT-X / FT8 via USB audio?** The radio's data modes must take their sound from USB, or it transmits no power. Press **Check the radio** in the Radio setup check, next on this page, or see the [table of menus for each radio](../how-to/faq.md#wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode).

## Radio setup check

*New in v2.5.8-pre33.* **Settings → Radio → Radio Setup Check** looks at the few settings in the radio's own menus that WSJT-X needs, so you don't have to find them in the radio's menus. Press **Check the radio**. Checking only reads the radio. Each setting shows what the radio has now, and one that needs changing has a **Set it for me** button. YWC sets it, reads it back, and tells you if the radio didn't take it. The same list is on the last page of the setup wizard.

| Setting | Radios | What it's for |
|---|---|---|
| **DATA MOD SOURCE** and **REAR SELECT** | FTdx101MP, FTdx101D, FTdx10 | Where the transmit sound comes from in the data modes. WSJT-X needs **REAR**, and **USB** in REAR SELECT |
| **MOD SOURCE** (in MODE PSK/DATA) | FT-710 | The same. WSJT-X needs **USB** or **AUTO** |
| **DATA IN SELECT** and **DATA PORT SELECT** | FT-991A | The same. WSJT-X needs **REAR** and **USB** |
| **Filter width in the data mode** | The radios above, FTDX3000, FTDX1200 | WSJT-X needs a wide filter, because it decodes everything in about 3000 Hz at once. Under 2400 Hz needs changing. Pick the width from the list, 2400 Hz up to the radio's widest: it starts on the widest (4000 Hz on the FTdx101, FTdx10 and FT-710), and you can change it when it's already OK too. The FTDX3000 and FTDX1200 go no wider than 2400 Hz. The radio keeps a width for each mode, and YWC can only see the width of the mode it is in. In any other mode, **Set it for me** changes the radio to DATA-U, sets the filter, and leaves it in DATA-U, so you can pick another width. On the FTdx101 and FTdx10 it also opens the **roofing filter** when that is narrower than the width you pick, because the narrower of the two decides what you hear: a 4000 Hz width needs the 12 kHz one |

If your computer's sound goes into the radio's RTTY/DATA socket, for example from an SCU-17, leave the sound settings as they are.

YWC never sets the keying menus (**PC KEYING**, **RPTT SELECT**, **DATA PTT SELECT**) here: a wrong one can make the radio transmit when a program opens its port. It leaves the SSB, AM and FM sound menus alone too, because the [Voice Keyer](../how-to/voice-keyer.md) sets those itself for each message. Nothing is set while the radio is transmitting.

## Web Server Settings

| Setting | Description |
|---------|-------------|
| Network Interface | `localhost` (this PC only) or `0.0.0.0` (all interfaces, including LAN). Choose `0.0.0.0` to access the app from a tablet or phone. Never forward this port on your router, even with a web page password set; from outside the house use a VPN ([Can I use YWC from outside the house?](../how-to/faq.md#can-i-use-ywc-from-outside-the-house)). |
| Web page password | Off until you set one. Press **Show** beside a password box to see what you type *(new in v2.5.8-pre33)*. With a password set, a tablet, phone or other PC must sign in once before it can use YWC; tick **Keep me signed in** on the sign-in page to stay signed in on that device for 30 days. A browser on this PC goes straight in unless you turn on **A browser on this PC must sign in too**. **Turn password off** removes it, and changing it signs every device out. **Make a new key** gives scripts and add-ons (for example an ESP32 display) a key to send as an `X-Api-Key` header; it is shown once. Forgotten the password? Close YWC, delete `web-access.json` from the YWC user-data folder and start YWC again. The password is never saved in backups. Applies straight away, no restart. |
| HTTP port | Port Kestrel listens on (default **8080**; if busy, YWC tries 8081–8089 at startup). Changing this needs a restart. |
| Additional host names accepted | Names, beyond `localhost`, this PC's own name (with any domain suffix, e.g. `.local`, `.lan`, `.ts.net`), and the certificate names, that a browser may use in the address bar (one per line), e.g. a DDNS name, a NAS name for a Docker host, or a reverse proxy's public name. Any other name in `Host` is refused (HTTP 400) to block DNS rebinding; an IP address is always accepted. A reverse proxy must pass the original `Host` (for nginx, `proxy_set_header Host $http_host;`). Applies without a restart |
| Open browser automatically on startup | When **on** (default), YWC opens your default browser to the control panel after the web server starts. Turn **off** to start quietly — open the UI from the system tray / menu bar, or browse to the URL yourself. Tray/menu **Open** still works when this is off. **Docker never auto-opens** a browser. |
| Automatically exit when no browser is connected | When **on** (default on desktop hosts), YWC exits ~30 seconds after the last heartbeating browser tab closes. Turn **off** for a headless shack / always-on Pi so closing the browser does not stop CAT. **Docker always keeps the host running** regardless of this checkbox. |
| Enable HTTPS | Optional TLS listener (default port **8443**) using a YWC-generated self-signed certificate. Required for **remote microphone** access (browsers block `getUserMedia` on plain `http://` except localhost). See [Set up Remote Audio](../how-to/remote-audio.md). |
| HTTPS port | Port for the HTTPS listener when enabled (default **8443**). HTTP continues on the HTTP port (dual-listen). Restart required. |
| Certificate SAN hostnames / IPs | Extra names/IPs embedded in the self-signed cert (e.g. WireGuard IP). Always includes `localhost`. |
| Generate self-signed certificate | Writes `https.pfx` under the YWC user-data folder. Overwrites any existing cert. **Restart YWC** after generating if HTTPS is enabled. |

> **Note:** After changing the network interface, HTTP/HTTPS port, or HTTPS enable flag, save settings and restart the application.

The Settings page also shows the full URL for each detected network interface so you can bookmark the correct address on your tablet.

## Roofing Filters

Select which optional roofing filters are fitted to your radio. The app uses this list to show only the installed filters in the Roofing Filter dropdown on the main page. FTdx101MP comes fully loaded; FTdx101D, FTdx10, and FTDX3000 allow optional filter selection.

Only the boxes for the radio model chosen above are live — the other models' boxes are greyed out and ignored when you save. Before v2.5.2-pre4 a box belonging to a hidden model could still be submitted, which is why unticking 300 Hz on an FTdx101D did not stick ([#156](https://github.com/mm5agm/Yaesu_Web_Control/issues/156)), and an FTdx10's 300 Hz tick was never saved at all.

## CW Memory Messages (M1–M5)

Enter up to five CW message memories. These are available from the CW Keyer panel (see [CW Keyer Panel](receive-transmit.md#cw-keyer-panel)) via the M1–M5 buttons.

- Maximum 50 characters per message (the radio’s keyer-memory limit)
- Messages are saved in application settings and persist between sessions
- Use the M1–M5 buttons in the CW panel to send a message
- `{CALL}` is replaced with your callsign — the same one the DX cluster login uses
- Sending a message **overwrites the matching keyer memory in the radio**, so the radio’s own M1–M5 end up holding whatever you type here (see [CW Keyer Panel](receive-transmit.md#cw-keyer-panel))
- Keep them short. A message cannot be stopped once it is sending — the radio has no command for it
- **CW Send** ([CW Send](cw-send.md)) uses slot 5 as its scratch memory: while a typed line is going out the radio’s M5 holds a piece of that line, and your M5 text is written back when it finishes

**Example messages:**

| Slot | Default message |
|------|----------------|
| M1 | CQ CQ DE {CALL} |
| M2 | TU 73 |
| M3 | QRZ? |
| M4 | UR 5NN |
| M5 | DE {CALL} |

Note: `{CALL}` is a reminder placeholder — the radio's KY command does not perform variable substitution. Replace `{CALL}` with your actual callsign.

Those five defaults are close to a complete CW contact between them: M1 calls, M3 asks who is calling, M4 gives the report, M2 closes. Fill in your own callsign and you can work someone with four buttons and one typed line — see [What to actually send](cw-send.md#what-to-actually-send) for how a QSO fits together.

## Remote Audio

**Settings → Remote Audio** enables in-browser send/receive audio between a remote operator and the radio’s USB sound devices on the YWC host (an alternative to Mumble/SonoBus for remote SSB over LAN or VPN).

| Setting | Description |
|---------|-------------|
| Enable remote audio | Opt-in. When off, no audio devices are opened and the Index bar is hidden. |
| Radio RX device (capture) | The sound **from** the radio: what you **hear** in the browser. The radio's USB cable carries sound as well as CAT, and Windows sees it as a sound card called **USB AUDIO CODEC**; pick its recording side, usually `Line (USB AUDIO  CODEC)` or `Microphone (USB AUDIO  CODEC)`, or a name you gave it. When YWC can see that a sound card sits inside your Yaesu (on the same USB hub as its COM ports), it marks it **★** and a green line under the box points to it; it never chooses for you *(new in v2.5.6)*. Other names that look like a USB codec, such as an Icom's or a capture box, are marked 📻. **Required** when remote audio is enabled. If you use neither Remote Audio nor the RX audio in the filter display, leave it empty. On Windows only **WASAPI** devices are listed, so the same codec is not repeated. |
| Radio TX device (playback) | The sound going **to** the radio: your browser microphone. Pick the same sound card's playback side, usually `Speakers (USB AUDIO  CODEC)`, marked **★** like the RX one. **Required** when enabled. Do **not** pick your PC speakers or headphones: that plays the browser mic into the room and never reaches the radio. |
| RX / TX gain | Software gain in the bridge (0.05–4). Adjusted live via **Mic & Gain** on the Index Remote Audio bar (or inline on the pop-out) — not on the Settings page. |
| Audio codec | Chosen on the Index **Mic & Gain** dialog or the pop-out (not a host setting). **Opus** (default) compresses speech to ~32 kb/s per direction; **PCM16** is uncompressed ~768 kb/s. See [Audio codecs (Opus vs PCM16)](../how-to/remote-audio.md#audio-codecs-opus-vs-pcm16). |

Also configure **HTTPS** under [Web Server Settings](#web-server-settings) if you will use a remote browser (not localhost). Full setup steps are in [Set up Remote Audio](../how-to/remote-audio.md).

On the Index **Remote Audio** bar, **Pop out** opens a small dedicated window that owns the audio session. Use this before opening Settings (or any other page) so RX/TX keep running — navigating away from Home otherwise closes the in-page session. While audio is in the pop-out, Home still shows status/levels/mutes, and the filter-scope FFT on Home stays live. Only one audio session is allowed at a time; handing off briefly reconnects.

## Radio Display

**Settings → Radio Display** (or the **Radio Display** page of the Setup Wizard) turns the feature on, chooses your HDMI capture dongle once, and sets **Start the picture automatically**. You only have one dongle, so you no longer pick it on each page. Auto start is on by default: when a page shows the Radio Display and the dongle is plugged in, the picture starts by itself. The Radio Display is on the **Classic**, **Experimental** and **Radio** pages (not RTTY Contest), and each has a **Pop out** button that opens it in a window of its own, which you can put on another monitor. Capture size, frame rate, image quality and **Start / Stop** stay on the panel. Full setup and electrical-safety notes are in [Set up the Radio Display](../how-to/radio-display.md).

| Setting | Description |
|---------|-------------|
| Enable radio display | Opt-in. When off, capture stays closed and the Index panel is hidden. |
| Capture device | Your HDMI capture dongle, often called **USB Video**. Not a webcam. **Refresh** asks Windows for the list again (it declines while the picture is running). |
| Start the picture automatically | On by default. One setting for every page and browser; the **Auto** box on the panel changes the same setting. |

On the panel: set **15 / 30 / 60 fps** (rates above what the stick can do are hidden), Fit/Fill, Fullscreen, Pop out / **Reattach**, or Close. If the dongle is unplugged, the badge stays **Disconnected** until you plug it back in and click **Start** — YWC does not reopen whatever camera now sits at the old index. **Auto** and reloading the page do not bypass that halt; only **Start** or choosing a different device in Settings clears it. On Windows YWC remembers the dongle itself, not its place in the list, so two dongles of the same model (one per radio, say) each keep their own radio across a replug, as long as each goes back into the same USB socket. Moving a dongle to a different socket means choosing it again in Settings. If the chosen dongle is not plugged in when the stream starts, the badge reads **Not connected**, and the picture comes up when you plug it in.

> **Why the device list in Settings needs a Refresh at all.** Loading the page lists the names of your capture devices and nothing else. Finding out which sizes and frame rates a stick actually supports means opening it, and a capture stick does not survive being opened while something already has it open — the whole application disappears, with no error and nothing in the log. So **Refresh** beside the device list in Settings is the one place YWC asks, it is yours to press, and it declines while the stream is running. Press it after plugging a stick in, or when you want the size and frame-rate lists filled in for a device you have not used yet.

On **FTdx10** and **FTdx101MP/D**, **Controls** on the video bar opens a dialog to drive the radio’s own scope (span, 3DSS, Center/Cursor/Fix, FFT speed, Level, Peak, Marker, Color, AF-FFT/OSC). HDMI capture is still one-way — clicks never reach the radio’s touchscreen. On the **FTdx101MP/D**, YWC also maps clicks on the captured MONO W/F picture itself to CAT (tune, cycle ANT/ATT/IPO/R.FIL/AGC, and the CURSOR/SPAN/3DSS/HOLD soft-buttons). The **FTdx10** overlay is the same idea: ATT/IPO/R.FIL/AGC, click-to-tune, and CURSOR/3DSS/SPAN/SPEED (no ANT — one jack; MULTI and EXPAND have no CAT command on either radio). **FT-710** has neither the overlay nor CAT scope **Controls**. See [CAT scope controls](../how-to/radio-display.md#cat-scope-controls).

## CW Reader Mode

These two settings decide what the **Reader Mode** button on the CW reader does to your radio. Nothing here changes the radio on its own — the settings only take effect when you press that button, and pressing **Stop** puts your own settings back. The reader itself is described in [CW Reader](cw-reader.md).

| Setting | Description |
|---------|-------------|
| Reader Mode filter width | The IF width Reader Mode asks for: 50, 100, 150, 200, 250, 300, 400 or 500 Hz. Default **250 Hz**. Your radio does not necessarily have that exact filter — YWC picks the nearest width your model actually offers, and on a tie it picks the **wider** one, because a filter narrower than you asked for can push the CW note outside the passband and lose a signal you could hear perfectly well. If YWC has no filter table for your model it leaves the filter alone rather than guessing. |
| Use APF in Reader Mode | Default **on**. Turns the Audio Peak Filter on at your current APF frequency while Reader Mode is active. APF narrows the audio still further around the CW note, which is exactly what the decoder wants; some operators find it rings, so it can be turned off here. |

I have set the default to 250 Hz because that is what fixed it on my own bench. My FTdx101MP's built-in decoder could not read a signal I could copy by ear with the filters wide open, and was still poor at 600 Hz. What a decoder is fed matters more than how it decodes, and a 2.4 kHz filter full of adjacent signals will defeat any decoder there is.

## High SWR stop

*New in v2.5.8-pre9.* YWC turns transmit off when the SWR goes over your limit. It works in every mode, whichever program keyed the radio (WSJT-X, N1MM, a logger, YWC itself), and whether or not a YWC page is open. It is on, at 3.0 : 1, unless you change it, including after updating from an older version. The setup wizard asks for it too.

When it stops a transmission it sends transmit off to the radio, tells WSJT-X to halt, and ends a voice message being sent from the PC. A red box at the top of the page gives the SWR, your limit and the time. Check the antenna, tuner and feeder before you transmit again.

| Setting | Description |
|---------|-------------|
| Stop transmitting on a high SWR | Default **on**. |
| Stop transmitting above | Default **3.0 : 1**, from 1.5 to 5.0. It uses the same figure as the SWR gauge, so your meter calibration counts ([Calibrate the meters](../how-to/calibrate-meters.md)). If your antenna is normally near 3 : 1 on a band you use, set it higher. |

The SWR has to be over the limit for about half a second in total. Gaps between words or CW characters hardly count against that, so it works on voice and CW too, but takes a little longer.

It leaves two cases alone, because both start with a bad match:

- **The radio's antenna tuner**, when the tune is started from YWC or a program connected through it, until the tune ends (20 seconds at most). A tune started on the radio's own **TUNE** button may be stopped if the match is poor for long enough.
- **Power set to 10 W or less**, so you can tune up by hand. See [why](#why-10-w-or-less-is-left-alone).

**What it can't do:**

- It can't release a microphone PTT, a footswitch or a keying line you are holding on. If the radio is still transmitting a second later, the box says so and YWC keeps sending transmit off, but you have to let go.
- It needs the radio connected to YWC and reporting its SWR. The FT-847, FT-817, FT-818, FT-857 and FT-897 don't report it, so it does nothing on those.
- On the FTdx101 the radio reports only the two transmit meters chosen on its screen. If you have chosen two others on the Radio Display page, such as temperature and voltage, YWC can't see the SWR.
- It isn't fast enough to replace the radio's own protection, or an amplifier's.

### Why 10 W or less is left alone

With a manual tuner you transmit at low power into a bad match, and adjust the tuner until the SWR comes down. If the stop worked at that power, it would cut you off before you got there. At 10 W the power coming back is also small for a radio built to give 100 W.

- It goes by the power the radio is **set** to, not the power on the meter. A radio that is protecting itself from a high SWR cuts its output, so a 100 W radio might show only 8 W. The stop still works then.
- **If you always run 10 W or less, the stop never acts.** The [high SWR alert](#transmit-alerts-high-swr-high-alc) still tells you, if it's switched on.
- **If you drive an amplifier with 10 W or less, the stop doesn't act either**, however much the amplifier puts out. The radio only sees the SWR at the amplifier's input, so rely on the amplifier's own protection.
- 10 W is a figure I chose. It doesn't come from the radio's manual, and you can't change it.

## Transmit alerts (high SWR, high ALC)

A large red box at the top of the page when you transmit into a high SWR, or overdrive a data mode. It is there for the times when another program is keying the radio (N1MM, WSJT-X, a logger) and you are not watching the meters. It shows on every Yaesu Web Control page and pop-out window, whichever program put the radio into transmit, as long as one of those pages is open.

While the reading is over your limit the box pulses and shows the reading. When it drops back, or you stop transmitting, the box stays with the peak and the time, so you can still see what happened if you were looking away. **Dismiss** closes it in every open tab; the next high reading opens a new one. An alert you don't dismiss goes by itself after five minutes. Each alert is also written to the log as a warning.

The alerts only tell you. They don't stop the transmission or change the power; the [High SWR stop](#high-swr-stop) turns transmit off.

| Setting | Description |
|---------|-------------|
| Show transmit alerts | Default **on**. Turns both alerts off together. |
| SWR alert above | Default **2.5 : 1**, from 1.5 to 5.0. In every mode. YWC reads the SWR meter through your meter calibration ([Calibrate the meters](../how-to/calibrate-meters.md)), so the figure in the box is the one on the SWR gauge. |
| Alert on high ALC in DATA and PSK modes | Default **on**. Only in DATA-L, DATA-U, DATA-FM and PSK, where the PC's audio drives the radio and ALC means the audio is too high. Not in RTTY (the radio's FSK keys it, there is no audio), and not in SSB, where some ALC on voice peaks is normal. |
| ALC alert above | Default **50%** of the meter, from 10 to 100. For a clean data signal, turn the audio from the PC down until the ALC barely moves. |

The reading has to stay over the limit for 0.4 seconds before the box appears, so the brief kick an amplifier or tuner can give at the start of a transmission doesn't set it off.

## Application Setup

Open Application Setup from **Settings**: it is a tile on the **Overview** tab of the Settings window. This page configures the external application buttons and the WSJT-X UDP connection.

> **Windows-oriented.** The launch buttons run executables on the machine hosting YWC. On macOS/Linux the defaults are Windows paths — either leave the buttons hidden or point them at apps installed on that host. You can still run WSJT-X (etc.) on another PC and connect via YWC's **rigctld** server over the LAN: tick **Allow WSJT-X and loggers on another PC** in **Settings, WSJT-X and loggers (rigctld)** first, and use the YWC PC's address instead of `localhost`.

**Allow WSJT-X and loggers on another PC** *(new in v2.5.7-pre26)*. Default **off**: only programs on the PC running YWC can connect to rigctld on port 4532. rigctld can key the transmitter, so leave it off unless WSJT-X or your logger runs on another PC. Takes effect for the next connection, no restart needed. In Docker it has no effect: connections from the host always get in. Before v2.5.7-pre26 any PC on your network could connect; if you used rigctld from another PC, tick this after updating.

## External App Buttons

Up to five buttons can appear in the top bar to launch external applications. For each button you can set:

- **Show / Hide** — whether the button appears on the main page
- **Button Name** — the label shown on the button (e.g., "WSJT-X")
- **Command Line** — the full path to the executable, including any arguments. You can only change it in a browser on the PC running YWC. On a phone, tablet or other PC the box is read-only, and importing settings from one of those keeps the paths already saved. The launch buttons still work from any device.

Default command lines:

| App | Default |
|-----|---------|
| WSJT-X | `C:\WSJT\wsjtx\bin\wsjtx.exe --rig-name=WebApp` |
| JTAlert | `C:\HamApps\JTAlert\JTAlert.exe` |
| Log4OM | `"C:\Program Files (x86)\Log4OM 2\Log4OM.exe"` |
| GridTracker | `"C:\Program Files\GridTracker2\GridTracker2.exe"` |
| Fldigi | `"C:\Program Files\Fldigi-4.2.11\fldigi.exe"` (version may differ) |

Adjust these to match where you have installed each program. GridTracker and Fldigi are **off by default** — tick the **Show** box for each once you've installed it and confirmed the command line is correct. The Fldigi button was added in v2.4.0 at the request of Bill W1WRH ([#52](https://github.com/mm5agm/Yaesu_Web_Control/issues/52)); the process detection uses the `fldigi.exe` task-manager name.

### Logger buttons

*New in v2.5.7-pre31, Rick W2JAZ's idea.* Below the five application buttons, **Logger Buttons** has one box each for **N1MM Logger+**, **DXLab**, **HRD Logbook** and **N3FJP ACL**. Tick **Show** and the logger gets a button at the top of Home, a lamp key in the top row of the [Radio page](radio-panel.md) and an entry in the **Apps** key in the Experimental view. All four are **off** until you tick them.

| Logger | Default command line |
|--------|----------------------|
| N1MM Logger+ | `"C:\Program Files (x86)\N1MM Logger+\N1MMLogger.net.exe"` |
| DXLab | `"C:\DXLab\Launcher\DXLabLauncher.exe"` |
| HRD Logbook | `"C:\Program Files (x86)\HRD Software LLC\Ham Radio Deluxe\HRDLogbook.exe"` |
| N3FJP ACL | `"C:\Program Files (x86)\Affirmatech\N3FJP Software\ACLog\ACLog.exe"` |

The DXLab button starts the DXLab Launcher, which opens DXKeeper, Commander and whichever other DXLab programs you set it to start. If DXKeeper is already open, the button brings it to the front. With the Commander stand-in on ([Use DXKeeper](../how-to/dxkeeper.md)), untick Commander in the Launcher, as YWC takes its place.

A logger button is green when the logger is running, red when it isn't, and grey when YWC can't find the program at that command line. (On the Radio page the lamp beside the name shows the same: green, red, or dark for not set up.) Clicking a grey button offers to open Application Setup in a new tab so you can fix the path, or untick **Show** to hide it. The command lines follow the same rules as the five application buttons: they can only be changed in a browser on the PC running YWC, and paths with spaces need double quotes.

The buttons only open the logger. Connecting it to the radio and to YWC's spots is set up separately, in **Settings, Programs** (see [Other programs](../how-to/other-programs.md)).

### Path quoting — important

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
