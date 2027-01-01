# Troubleshooting

## Tell us how it's going

**Tell us how it's going** (**Feedback** in Classic's top bar, **HELP** in the other views' Menu, and on the About page) gets a GitHub post ready with your YWC version, radio and computer already in it. Choose **It works** or **I have a problem**, type a few words, and press **Open GitHub with this ready**. Nothing is posted until you press **Start discussion** on GitHub. You need a free GitHub account, and posts there are public.

"It works" is worth telling me: most radios are only known to work because somebody said so.

For a fault with steps to follow, the bug report below asks for more.

## Reporting a bug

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

![The About page — version + release date at top, Resources section, Diagnostics block with the user's environment summary, and the Copy diagnostics + Report a bug buttons that send everything straight into a GitHub bug-report form](../pictures/AboutPage.png)

**2. Report a bug button** *(recommended)*. Right below the Diagnostics block. Clicking it opens a pre-filled bug-report form on GitHub in a new browser tab. The new tab takes a second or two to load while it negotiates with GitHub — be patient, don't keep clicking. Once it lands you'll see the form with the Diagnostics section already populated; you only need to type a description of what went wrong and, ideally, the steps to reproduce. Submit when ready.

![GitHub new-issue page after clicking the Report-a-bug button — the bug-report template is selected and the Diagnostics section is pre-filled](../pictures/GitHubCreateIssue.png)

If you're not already signed in to GitHub, you'll be asked to sign in first — GitHub then brings you back to the form with the diagnostics still intact. You'll need a (free) GitHub account; new operators can sign up at https://github.com/signup in about a minute.

**3. Copy diagnostics button**. The alternative path for anyone who'd rather paste the diagnostics somewhere else — an email to me (mm5agm@outlook.com), a GitHub Discussion, a Groups.io reply, etc. Clicking it puts the same diagnostics block onto your clipboard; you can then paste with Ctrl+V into wherever you're writing.

**Going to GitHub manually?** When you click **New issue** on the GitHub Issues page, you'll be offered a template picker — pick **Bug report** and the new-issue editor pre-fills with a structured skeleton: *Describe the bug · Steps to reproduce · Expected behaviour · Actual behaviour · Diagnostics · Screenshots / logs · Anything else*. Fill in each section as best you can. Paste the diagnostics block into the **Diagnostics** section. (The **Report a bug** button does all of this automatically — recommended.)

If you've got an F12 → Console error message, paste that into the **Screenshots / logs** section too — JavaScript errors are often the smoking gun for UI bugs that don't reproduce in the backend logs.

**Attaching a log file.** For anything involving the radio connection, CAT commands, or rigctld (WSJT-X, Log4OM, etc.), the backend log is usually more useful than a screenshot. YWC writes one log file per day under the user-data folder:

- **Windows:** `%APPDATA%\MM5AGM\Yaesu Web Control\logs\ywc-YYYYMMDD.log`
- **macOS / Linux:** `~/.config/MM5AGM/Yaesu Web Control/logs/ywc-YYYYMMDD.log`
- **Docker:** `./data/ywc/MM5AGM/Yaesu Web Control/logs/` on the host (default compose volume)

Paste that path into Explorer / Finder / your file manager, find the file covering when the problem happened, and attach it to your GitHub report in the **Screenshots / logs** section. GitHub's attachment picker doesn't always accept a `.log` extension — if the upload fails, rename it to `.txt` or zip it first.

**There is an easier way**, and it gives me a better log: the Diagnostics page can mark a fresh capture and download just that slice, so you send me a page or two instead of a whole day. If I've asked for a *detailed* log, that page is also where the instructions live. See [The log file, and sending me one](send-a-log.md#the-log-file-and-sending-me-one).

A **Feature request** template is also available for ideas / improvements rather than bugs.

> Please report on **GitHub** — not Groups.io. Groups.io threads scroll off and become impossible to find again. GitHub Issues stay open until fixed and closed when resolved, with the conversation preserved. See the [Issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).

## Common problems

**"Not transmitting: another radio is connected"**

- Another copy of Yaesu Web Control or Icom Web Control has a radio connected. Close one of them. See [Use more than one radio](more-than-one-radio.md).

**First thing to try: hard-refresh the browser (Ctrl+F5)**

If something on screen isn't behaving the way you expect — a VFO panel looks greyed out or locked when it shouldn't be, a reading has stopped updating, a control seems stuck, or the layout looks wrong — the quickest fix is almost always a hard refresh of the browser. Click into the YWC page, then hold **Ctrl** and press **F5** (do it a couple of times if needed). If that doesn't help, close the browser tab completely and open a fresh one to the YWC address.

This matters most **after you change the Radio Model or other settings**: the page carries some information decided at the moment it first loaded, so a browser showing a cached copy from a previous session can look out of step with your current setup. A hard refresh forces a completely fresh copy. If the problem clears after a hard refresh, there was nothing wrong with your setup; if it survives a hard refresh, it's worth reporting (see [Reporting a bug](#reporting-a-bug)).

**"COM4 is in use by another program"**

Another program has the radio's COM port open: often WSJT-X, a logger or HRD that was started before YWC. Close that program and YWC connects by itself within a few seconds. You don't need to restart YWC. **Reconnect now** tries at once. To use both together, connect the other program through YWC instead of to the COM port: WSJT-X and loggers can use YWC's rigctld or CAT server port (see their sections in this manual).

**"COM4 isn't there"**

Windows doesn't list that port. The radio's USB ports disappear when the radio is switched off or its USB cable is out, so switch it on or plug it in, and YWC connects by itself. If the port number has changed, choose the right one in **Settings**.

**App shows "Initialising…" and never clears**

- Check that the radio is powered on.
- On **Windows or macOS**, if ports are missing or CAT never answers, install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** ([USB serial driver (Windows / macOS / Linux)](../getting-started/install.md#usb-serial-driver-windows--macos--linux)). On **Linux**, skip that package — check cable, permissions (`dialout`), and the `/dev/…` path instead.
- Check the COM / `/dev/…` port in Settings — use the **Enhanced** (CAT) port, not Standard. Go to **Diagnostics → Ports** to see which ports are available.
- Check the baud rate in Settings matches the radio's **Menu → CAT Rate** setting (default 38400).
- Click **Test Connection** in Settings.
- If meters and frequency are otherwise updating live and only the overlay itself is stuck, this was a known bug (a one-off network hiccup during startup could strand the overlay permanently) fixed in v2.4.2-pre2 — just reload the page, or update to the latest version.

**The page opens, but there are no meters and no value ever changes** (v2.4.2 and earlier, and v2.4.3-pre1 to pre3)

The layout, the buttons and the band selectors are all there, but the gauges are missing, the frequency never moves, and the icons show as empty boxes. The browser's status bar may sit on "Transferring data from cdn.jsdelivr.net…" while the page loads.

Up to and including v2.4.2 — and in the v2.4.3 pre-releases up to pre3 — the page fetched three files from public servers on the internet. A PC that had been online at some point kept its own copy of them and worked fine; a PC that had never been online got nothing, and without the library that carries live updates the rest of the page's script stopped before it started. See the note in [What YWC is](../getting-started/introduction.md).

- **Upgrade to v2.4.3-pre4 or later.** All three files now ship inside YWC and nothing is fetched from the internet. There is no setting to change and no workaround on older versions.

**Frequency display shows 0 or does not update**

- The radio may not be responding to CAT commands. Test the connection from the Settings page.
- Check that no other software (e.g., another instance of the app, Ham Radio Deluxe, WSJT-X in direct CAT mode, Omni-rig) is using the same COM port. If you use Log4OM with Omni-rig, see [Use Log4OM](log4om.md) — Omni-rig is not needed and will conflict with this app.
- On a fresh Mac or Windows PC, if CAT still fails after checking port and baud, install the Silicon Labs VCP driver and reboot before blaming the cable ([Test Connection fails / CAT does not respond over USB](faq.md#test-connection-fails--cat-does-not-respond-over-usb)).

**WSJT-X does not show as connected**

- Make sure you have configured WSJT-X's **WebApp** profile (see [Memories Editor](memories.md#memories-editor)). This must be done once after a fresh install.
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

- The meters use a default calibration that may not exactly match every individual radio. See [Calibrate the meters](calibrate-meters.md) to adjust the calibration.
- If the PA temperature on the main page disagrees with the one on the Calibration page, you are on a build older than v2.5.2-pre4: the main page held on to the first reading it saw after loading ([#151](https://github.com/mm5agm/Yaesu_Web_Control/issues/151)).

**Settings says "The SoapySDR device scan crashed inside a native driver"**

- YWC itself is fine — the scan runs in a separate throwaway process precisely so that a faulty SDR driver on the PC cannot take the app down ([#143](https://github.com/mm5agm/Yaesu_Web_Control/issues/143), [#164](https://github.com/mm5agm/Yaesu_Web_Control/issues/164)). If you do not use an RTL-SDR, Airspy or HackRF with YWC, ignore it; SDRplay devices are not involved in this scan.
- The scan is not repeated automatically once it has crashed in a session; click **Scan** to run it again.
- If you do use one of those SDRs, the log (Diagnostics page) lists the SoapySDR folders and driver modules that were loaded, and Windows Event Viewer (Windows Logs → Application, source "Application Error", faulting application `Yaesu_Sdr_Worker.exe`) names the DLL that faulted. Please attach both to an issue.

**A red window says "DANGER: YOU COULD DESTROY YOUR RADIO"**

- Another copy of Yaesu Web Control or Icom Web Control is already running, perhaps with no window open: look for its icon by the clock. Only one may run, because two could put two transmitters on at once.
- **Keep ...** leaves the running copy alone and opens its page. Use it when you only lost the tab.
- **Close it and start ...** closes the running copy, then starts the new one. Use it to change radio, or when the running copy is stuck.
- If it could not be closed, end **Yaesu_Web_Control.exe** or **Icom_Web_Control.exe** in Task Manager (**Ctrl+Shift+Esc**), check that its radio isn't transmitting, then press **OK**.
- More in [Use more than one radio](more-than-one-radio.md). *Changed in v2.5.8-pre35.*

**App shuts down unexpectedly after closing the browser**

- This is normal behaviour. When the last browser tab is closed, the app waits 30 seconds for a reconnection before exiting. **Any** page counts as an open tab, including the Remote Audio and Radio Display pop-out windows, so listening on Remote Audio alone will not let the app quit underneath you.
- YWC also stays open while WSJT-X, a logger or N1MM is connected to it (rigctld on port 4532 or the N1MM CAT port), even with no browser open. It closes about 30 seconds after the last of them disconnects *(new in v2.5.6-pre46)*.
- If you want the app to keep running with nothing connected at all, turn off **Automatically exit when no browser is connected** in **Settings**, and quit it from the system tray on Windows or with Ctrl+C in the console on macOS and Linux. (In Docker the app ignores the setting and always stays up.) Otherwise, just leave any one tab open.
- If you need to force-quit immediately without waiting, open Windows Task Manager (**Ctrl+Shift+Esc**), find **Yaesu_Web_Control.exe**, and click **End Task**.

**Cannot access the app from a tablet**

- Check that **Network Interface** in Settings is set to `0.0.0.0 (all interfaces)`, not `localhost`.
- Check that Windows Firewall allows inbound connections on port 8080. You may see a firewall prompt the first time you use the app.
- Make sure the tablet is on the same Wi-Fi network as the shack PC.
