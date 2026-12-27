# First-time setup

Before the app can communicate with your radio you need to tell it which serial port the radio is connected to and what baud rate to use.

## Setup wizard

The first time YWC starts on a computer, the browser opens on the **setup wizard** (`/setup`). It asks one question at a time:

1. **Which radio?** Pick your model from the list.
2. **Which port?** The radio's CAT (Enhanced) port is listed first and marked **★**. The radio's other port is labelled *not for CAT*. If you have used YWC before, the port you saved is chosen; otherwise a single ★ port is chosen for you. Press **Refresh** after plugging the radio in.
3. **Which baud rate?** The wizard suggests the rate for your radio: 38400 on most, 4800 on the FT-847, FT-817, FT-818, FT-857 and FT-897. It must match the radio's **CAT RATE** menu.
4. **Test the connection.** Switch the radio on and press **Save and test**. This saves the radio, port and baud rate, reconnects, and asks the radio for its ID. Nothing is transmitted. If the test fails, press **Back** and try the other port or rate, or press **Next (skip the test)** to carry on and fix it later.
5. **Which band plan?** Region 1, 2, 3 or Japan.
6. **Stop on high SWR?** YWC turns transmit off if the SWR goes over the figure you choose. I suggest **3.0**; you can have 1.5 to 5.0, or turn it off. See [High SWR stop](../reference/settings.md#high-swr-stop). *New in v2.5.8-pre9.*
7. **About you.** Your callsign and grid square, both optional. The DX cluster logs in with the callsign; the Spot Map, Callsign Lookup and Rotator pages use the grid square for distances and beam headings.
8. **What else do you want to use?** Tick boxes: FT8 with WSJT-X, DX spots, a logging program (Log4OM, N1MM Logger+), Remote Audio, a spectrum and waterfall, CW, voice control and the rotator. Leave them all unticked to finish now. Ticking one adds a short page for it: the settings that matter, saved when you press **Next**, the steps to do in the other program, and links to its page and its part of this manual. The spectrum, CW, voice and rotator pages only point you to the right place, because those need choices the wizard can't make for you. Nothing in the wizard transmits or turns the rotator. *About you and the tick boxes: new in v2.5.7-pre11.*

The last page shows what was saved, with a button to open the **Radio** page ([Radio panel](../reference/radio-panel.md)). From the next pre-release it also checks the few settings in the radio's own menus that WSJT-X needs, with a button to set each one that's wrong ([Radio setup check](../reference/settings.md#radio-setup-check)). That is the page to start on. If you use a screen reader or voice control, start on the Classic page instead ([Classic page (main control panel)](../reference/main-panel.md)). The Experimental UI and RTTY Contest pages are optional. Everything else (audio, the DX cluster, the band scope and so on) is in **Settings**. You can run the wizard again at any time from the green **Setup wizard** tab at the start of the tabs on **Settings**, the tray icon's **Setup wizard** item, the link at the top of **Settings → Radio Connection**, or by going to `/setup`. If YWC can't open the radio's COM port when it starts (no port chosen, the wrong port, or another program has it), the browser opens on the wizard too, and the pages' **COM port error** message has a **Run the setup wizard** link. A radio that is switched off is different: the port works, so YWC opens Settings and you can switch the radio on from the power button. *Setup wizard on the tray and after a port error: new in v2.5.7-pre10.* If you change the radio model on a computer where YWC was already set up, the wizard asks you to restart YWC from its tray icon so every page uses the new radio. *New in v2.5.7-pre5.*

The radio steps save the radio model, serial port, baud rate, band plan and high SWR stop. The steps below do the same job by hand in Settings.

## Setting up by hand

**Required — radio connection:**

1. Open a browser and go to **http://localhost:8080**. If port 8080 was already in use (e.g. Plex, Jenkins, MiniTool ShadowMaker), YWC will have automatically picked the next free port from 8081–8089.
    - **Windows:** hover over the YWC tray icon by the clock to see the actual URL — or double-click the tray icon to open it.
    - **macOS:** use the menu-bar status item (Open), or check the console log.
    - **Linux / Docker:** use the URL printed at startup, or `http://<host>:8080` from another device on the LAN.
2. Click the **Settings** link in the navigation bar.
3. Set **Radio Model** to your transceiver: **FTdx101MP** (200 W, dual receiver), **FTdx101D** (100 W, dual receiver), **FTDX3000** (100 W, single receiver), **FTDX1200** (100 W, single receiver, new), **FTdx10** (100 W, single receiver), **FT-710** (100 W, single receiver), **FT-991A** (100 W, 50 W on 2 m and 70 cm, single receiver), **FTX-1** (100 W, 50 W on 2 m and 70 cm, dual receiver, new; see [The FTX-1](../reference/ftx-1.md)), **FT-847** (100 W, 50 W on 2 m and 70 cm, frequency, mode and meters only; see [The FT-847](../reference/older-radios.md#the-ft-847)), or **FT-817**, **FT-818**, **FT-857** or **FT-897** (frequency, mode and meters only; see [The FT-817, FT-818, FT-857 and FT-897](../reference/older-radios.md#the-ft-817-ft-818-ft-857-and-ft-897)).
4. Set **Serial Port** to the radio's **Enhanced** (CAT) virtual port — not the Standard / TX-control port if two appear:
    - The list shows each port with the name your computer gives it, so you can tell the radio from a keyer or another radio. The port that looks like a Yaesu's CAT port is marked **★ Yaesu CAT port (Enhanced)**, and a line under the box points to it. YWC only reads the names; it doesn't open any port to find out, and you still choose. If you pick the Standard port by mistake, the line under the box says so.
    - **Windows:** a COM port (e.g. `COM3`). Use **Diagnostics → Ports** or Device Manager (*Silicon Labs Dual CP210x… Enhanced COM Port*).
    - **macOS:** prefer a `/dev/cu.*` device (e.g. `ls /dev/cu.usbserial-*` in Terminal). Try the other `cu.usbserial-…` node if Test Connection fails.
    - **Linux / Docker:** `/dev/ttyUSB0`, `/dev/ttyACM0`, or a stable `/dev/serial/by-id/…` path. In Docker the path inside the container should match what you passed via `YWC_SERIAL_DEVICE`.
5. Set **Baud Rate** to match the radio's CAT baud rate. The factory default is **38400** on all supported radios. You can verify or change this on the radio under **Menu → CAT Rate**.
6. Select your **Band Plan**: Region 1 (Europe/Africa/Middle East), Region 2 (Americas), Region 3 (Asia-Pacific), or Japan.
7. If you run digital modes (FT8, FT4, RTTY, PSK) via USB audio, the radio may need a once-only change in its menus. From the next pre-release, **Settings → Radio → Radio Setup Check** finds it and sets it for you ([Radio setup check](../reference/settings.md#radio-setup-check)). To do it on the radio, see the [table of menus](../how-to/faq.md#wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode).
8. On a headless macOS/Linux/Docker host, turn **off** **Automatically exit when no browser is connected** in Settings (Docker already forces this off) so closing the browser does not stop the CAT server.
9. Click **Save Settings**, then **Test Connection**. A green tick means the app is talking to the radio.

If you see a red cross, double-check the serial port (Enhanced vs Standard) and baud rate. On **Windows or macOS**, if the ports are missing or CAT still never answers, install the Silicon Labs CP210x VCP driver and reboot ([USB serial driver (Windows / macOS / Linux)](install.md#usb-serial-driver-windows--macos--linux)). On **Linux**, confirm your user (or the container's dialout group) can open the device — you normally do not need Silicon Labs' package. See [Test Connection fails / CAT does not respond over USB](../how-to/faq.md#test-connection-fails--cat-does-not-respond-over-usb).

**Optional — extras you can set up later in Settings:**

- **SDR spectrum display** ([SDR Spectrum Display](../reference/spectrum.md#sdr-spectrum-display)) — **Windows host only**; connect an SDR to your radio's 9 MHz IF output to get a live spectrum and waterfall.
- **DX cluster** ([DX Cluster](../reference/dx-spots.md#dx-cluster)) — connect to a DX cluster server to overlay live DX spots on the spectrum (and populate the DX Spots list on any host).
- **CW memory messages** ([CW Memory Messages (M1–M5)](../reference/settings.md#cw-memory-messages-m1m5)) — pre-fill the M1–M5 CW keyer memories.
- **Roofing filters** ([Roofing Filters](../reference/settings.md#roofing-filters)) — tell the app which optional roofing filters are fitted on your radio so the dropdown shows only the ones you actually have.
- **Voice Control** ([Control YWC by voice](../how-to/voice-control.md)) — **Windows host only**.

None of these are required for basic operation. Get the radio connection working first; come back for the extras when you want them.
