# Yaesu Web Control: Quick Start

This page gets you from download to working the radio. Everything else is in the [user manual](USER_MANUAL.md).

## 1. Install

- **Windows:** download **Yaesu_Web_Control_Setup.exe** from the [latest release](https://github.com/mm5agm/Yaesu_Web_Control/releases/latest) and run it. Windows may warn you, because the installer isn't signed. Click **More info, Run anyway**. If your antivirus quarantines the file, see [Windows security warnings](USER_MANUAL.md#windows-security-warnings).
- **Mac:** use the DMG from the same release ([manual §2.2](USER_MANUAL.md#22-macos-dmg)).
- **Raspberry Pi or Linux:** use Docker ([manual §2.3](USER_MANUAL.md#23-linux-docker-including-raspberry-pi)).

## 2. Connect the radio

Plug the radio into the PC with a USB cable and switch the radio on.

The radio shows up as **two** COM ports. YWC uses the **Enhanced** one. If no ports appear, install the [Silicon Labs CP210x driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and **reboot** ([manual §2.4](USER_MANUAL.md#24-usb-serial-driver-windows--macos--linux)).

## 3. Check two radio menus

| Menu | Set to | Why |
|---|---|---|
| **CAT RATE** | **38400** (the factory setting) | YWC must use the same speed. The FT-817, FT-818, FT-857, FT-897 and FT-847 use 4800. |
| **DATA MOD SOURCE** and **REAR SELECT** (FTdx101, FT-710), **MOD SOURCE / DATA** (FTdx10) or **DATA IN SELECT** (FTDX3000) | **REAR** and **USB**, or **USB** | Only for FT8 and other data modes through the USB cable. Without it, WSJT-X keys the radio but no power comes out. Full table in [manual §15.1](USER_MANUAL.md#151-wsjt-x-transmits-but-the-radio-shows-no-tx-audio-or-zero-power-output-in-data-u--data-l-mode). |

## 4. Run the setup wizard

Start YWC from its desktop shortcut. The first time, the browser opens on the setup wizard. It asks one thing at a time:

1. **Which radio?**
2. **Which port?** The radio's CAT (Enhanced) port is marked **★**.
3. **Which baud rate?** It suggests the right one. It must match CAT RATE.
4. **Test the connection.** Press **Save and test**. Nothing is transmitted.
5. **Which band plan?** Region 1 (Europe, Africa), Region 2 (the Americas), Region 3 (Asia-Pacific) or Japan.
6. **About you.** Your callsign and grid square. Both optional.
7. **What else do you want to use?** Tick FT8, DX spots, a logger, Remote Audio and so on, and the wizard shows a short page for each. Or tick nothing and finish.

<img src="pictures/YWC_First_Install_Port.png" width="420" alt="The wizard's Which port? step: COM4 is marked with a star as the radio's CAT port, COM3 is labelled the radio's other port, not for CAT, and a green line says COM4 looks like your radio">
<img src="pictures/YWC_First_Install_Connection_Pass.png" width="420" alt="The wizard's Test the connection step: FTdx101MP on COM4 at 38400, with a green box saying Connection succeeded, radio ID 0682">

If the test fails, press **Back** and try the other port. You can run the wizard again later from the green **Setup wizard** tab on **Settings**. If YWC can't open the radio's port when it starts, it opens the wizard for you.

*The wizard is new in v2.5.7-pre5; steps 6 and 7 are new in v2.5.7-pre11. On older versions, set the radio, port, baud rate and band plan in **Settings** and press **Test Connection** ([manual §3.2](USER_MANUAL.md#32-setting-up-by-hand)).*

## 5. Open the Radio page

When the wizard finishes, it opens the **Radio** page. **Start there.** It looks like the front of a radio: the meter and keys on the left, the VFOs and spectrum in the middle, the dial on the right and the knobs along the bottom. Click a key or turn a knob and the radio follows.

Bookmark it: **http://localhost:8080/radio** (if 8080 was taken, hover over the tray icon to see the port YWC chose). Next time, YWC opens on the page you used last.

YWC has other pages. You don't need them to start:

| Page | Who it's for |
|---|---|
| **Radio** | **Everyone, to start with.** |
| **Classic** | Screen readers, voice control and large text. Everything on one long page. Pick this one instead of Radio if you're partially sighted ([manual §16](USER_MANUAL.md#16-accessibility-and-screen-readers)). |
| **Experimental** | Panels you can drag, dock and pop out onto a second monitor. Optional. |
| **RTTY Contest** | RTTY contesting only. Optional, and still being tested. |

All of them control the same radio, and you can have several open at once.

## 6. Later, when you want them

All in **Settings**, and none of them needed to start:

- **A spectrum and waterfall.** An SDR on the radio's IF output, the radio's own scope over USB on the FT-710, or the ACC board on an FTdx101. Read the [SDR safety warning](README.md#sdr-safety) before you connect an SDR.
- **DX spots** from a DX cluster, shown on the spectrum.
- **WSJT-X, Log4OM, N1MM Logger+ and other programs** sharing the radio through YWC ([manual §9](USER_MANUAL.md#9-external-applications)).
- **Remote Audio**, to hear the radio in the browser on a tablet or another PC.
- **Voice control** (Windows only, [manual §17](USER_MANUAL.md#17-voice-control)).

## Stuck?

- **Test Connection fails:** check that you chose the Enhanced port and that CAT RATE matches ([manual §15.11](USER_MANUAL.md#1511-test-connection-fails--cat-does-not-respond-over-usb)).
- **Anything else:** ask in [Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) or the [Facebook group](https://www.facebook.com/groups/yaesuicomwebcontrol).

To close YWC, right-click its tray icon by the clock and choose **Exit**, or use **Close YWC** on the Radio page's EXIT menu.
