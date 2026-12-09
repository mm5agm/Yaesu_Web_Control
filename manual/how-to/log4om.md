# Use Log4OM

Log4OM can receive QSO data from WSJT-X and JTAlert via UDP multicast, log QSOs with the correct frequency automatically, and show the radio's live frequency and mode through YWC's rigctld bridge.

**Do not use Omni-rig.** Yaesu Web Control owns the serial port. If Omni-rig is also configured for the same radio it will conflict with the app and one will fail.

**Live frequency in Log4OM (since v2.5.6-pre19):** with the Hamlib settings in Step 3, Log4OM's **CAT Status** goes green and its frequency and mode follow the radio. Before v2.5.6-pre19 it stayed **OFFLINE**: Log4OM asks rigctld in Hamlib's *extended* format (`;V ?`, then `+\get_vfo_info VFOA` and `VFOB` every 0.6 s), and YWC answered those with an error, so Log4OM gave up. If yours still says OFFLINE, update YWC and restart Log4OM. Only VFO A can be tuned from Log4OM; it can read VFO B. ([#387](https://github.com/mm5agm/Yaesu_Web_Control/issues/387), [#18](https://github.com/mm5agm/Yaesu_Web_Control/issues/18))

![Log4OM Hamlib settings (taken before v2.5.6-pre19, so CAT Status still shows OFFLINE)](../pictures/Log4OM_Hamlib.png)

**Workaround — getting a live frequency in Log4OM (raised by Bill, W1WRH; confirmed and documented by Jacek, SP3L):**

> Since v2.5.6-pre19 you don't need this for a live frequency: the rigctld settings in Step 3 give one. It's kept here for anyone already running it with OmniRig.

If you specifically want Log4OM's own live frequency readout — for example when you're logging SSB by hand rather than through WSJT-X — there is a setup that gives *every* program, Log4OM included, a live, synchronised frequency. It sidesteps the rigctld path above entirely and instead uses **VSPE** (Virtual Serial Port Emulator) to split the radio's real COM port into two virtual ports: one for YWC and one for OmniRig. Neither application touches the physical port directly — the splitter feeds both.

The step-by-step below was contributed by Jacek (SP3L) and confirmed working on an FTdx10.

**1. Find your radio's Enhanced COM port.** Open Windows **Device Manager** and note the port numbers your radio is using. You want the **Enhanced** COM port — COM7 in this example.

![Windows Device Manager showing the radio's Enhanced COM port number](../pictures/VSPE_01_Device_Manager.png)

**2. Open VSPE.** If you haven't purchased the full licence, you'll see this window — click **[Continue (with limitations)]**.

![VSPE unregistered-licence window with the Continue (with limitations) button](../pictures/VSPE_02_Licence_Window.png)

You'll then see the main VSPE window.

![VSPE main window](../pictures/VSPE_03_Main_Window.png)

**3. Create a new device.** Click the fifth icon, **[Create new device…]** (a plug with a red asterisk). In the New Device window, select **Virtual Splitter** from the drop-down and give it any title you like.

![VSPE New Device window with Virtual Splitter selected from the drop-down](../pictures/VSPE_04_New_Device.png)

**4. Open the splitter settings.** Click **[Next]** to reach the Virtual Splitter — Device Settings window.

![VSPE Virtual Splitter Device Settings window](../pictures/VSPE_05_Device_Settings.png)

**5. Point the splitter at your radio's Enhanced COM port.** Select the COM port equal to your radio's Enhanced COM port (COM7 here) and check that the speed shown below it is correct. Adjust it with the **[Settings…]** button if needed.

![VSPE settings — selecting the radio's Enhanced COM port as the splitter source](../pictures/VSPE_06_Select_COM_Port.png)

**6. Set the correct speed.** The default for the FTdx10 is **38400** — click the speed value (which may show 115200) and pick **[38400]** from the drop-down. Match this to your own radio's CAT baud rate. Press **[OK]**.

![VSPE speed drop-down set to 38400](../pictures/VSPE_07_Speed_Setting.png)

Optionally press **[Test]** — you should see a success pop-up. Press **[OK]** to return.

![VSPE Test success pop-up](../pictures/VSPE_08_Test_Popup.png)

**7. Add at least two virtual ports.** Back in the Device Settings window, pick a port number from the drop-down for VSPE to create and click **[Add virtual port]**. Add **at least two** — in this example virtual ports 1 and 2.

![VSPE adding two virtual ports off the splitter](../pictures/VSPE_09_Add_Virtual_Ports.png)

**8. Finish.** Click **[Finish]** to return to the main window. Both virtual ports are now active.

![VSPE main window showing both virtual ports active](../pictures/VSPE_10_Both_Ports_Active.png)

You can confirm they exist in Device Manager.

![Windows Device Manager showing the two new VSPE virtual ports](../pictures/VSPE_11_Device_Manager_Check.png)

**9. Point your applications at the virtual ports.** Set **YWC to use one** of the virtual ports and configure **OmniRig (for Log4OM) to use the other**. **Do not use the original Enhanced COM port in any application.** With that in place, a frequency change in any program is reflected in all of them, and Log4OM shows a live frequency.

> **VSPE must be running before you start YWC and OmniRig.**

A few honest caveats:

- This is a **user-contributed setup, not one I formally test against** — see [Can I use VSPE, OmniRig, com0com or a similar virtual COM port sharer?](faq.md#can-i-use-vspe-omnirig-com0com-or-a-similar-virtual-com-port-sharer) for why virtual-port sharers (VSPE, OmniRig) aren't officially supported. It's confirmed working on an FTdx10; results on other hardware may vary.
- It runs contrary to the "do not use OmniRig" note above. That note holds when OmniRig and YWC each try to open the *physical* port and fight over it; here the VSPE **splitter** is what makes sharing possible, because each application gets its own dedicated virtual port and neither touches the physical one.
- Watch the **baud rate** — VSPE doesn't always forward port settings through to the physical port, so make sure every app in the chain (and the radio) agree on the same rate (see [Can I use VSPE, OmniRig, com0com or a similar virtual COM port sharer?](faq.md#can-i-use-vspe-omnirig-com0com-or-a-similar-virtual-com-port-sharer)).

To make this concrete, here is the full logging chain end-to-end. At the end of a QSO, WSJT-X pops up its **Log QSO** confirmation dialog with all the QSO details (callsign, mode, band, grid, reports, start/end times) — clicking OK is the only manual step the operator takes:

![WSJT-X Log QSO confirmation dialog — the single click that kicks off the chain that ends with the QSO in Log4OM](../pictures/Log4OM_Confirm_Log.png)

Once confirmed, the QSO immediately appears **in progress** in Log4OM. (This screenshot is from before v2.5.6-pre19, so the CAT indicator top-left is a red OFFLINE; the QSO panel is filled from the ADIF stream either way.)

![Log4OM showing a QSO in progress with CAT OFFLINE — proof the ADIF logging path works independently of the missing live freq display](../pictures/Log4OM_QSO_in_progress.png)

And here's the **same QSO after it's logged**, appearing at the top of the Recent QSOs list with the correct frequency, band and mode populated — no manual entry, despite CAT OFFLINE:

![Log4OM showing the QSO landed in the Recent QSOs list with all fields populated correctly](../pictures/Log4OM_Final_Logged.png)

Open the logged QSO for editing and **every field is captured** — callsign, name, band, mode, exact frequency (18101.222 kHz here), grid square, country, ITU/CQ zones, DXCC entity, QSO start/end times and signal reports. Nothing has to be typed by hand:

![Log4OM Edit QSO dialog showing every field populated from the ADIF stream — frequency, band, mode, grid, country, ITU/CQ, DXCC, timestamps and reports all captured automatically](../pictures/Log4OM_Shows_All_Logging_Fields_Filled_In.png)

## Step 1 — UDP inbound connections

Go to **Software Integration → Connections** and select the **UDP** tab. Add two UDP INBOUND connections. When both are configured the list should look like this:

![Log4OM Connections screen showing two UDP inbound entries — WSJT-X on port 2237 and JTALERT on port 2236](../pictures/Log4OM_UDP_Inbound.png)

**For WSJT-X** (receives QSO data directly from WSJT-X):

- Connection name: `WSJT-X`
- Port: `2237`
- Service type: **JT_MESSAGE**
- Multicast: **ticked**
- Multicast source IP: `239.255.0.1`
- Parameters: SAVE_NEW_QSO, USE_EXTERNAL_DATA, UPLOAD_QSO, UPDATE_CQ_ITUZONE

![Log4OM UDP Inbound detail for WSJT-X](../pictures/Log4OM_WSJT-X_UDP_Inbound.png)

**For JTAlert** (receives QSO data from JTAlert):

- Connection name: `JTALERT`
- Port: `2236`
- Service type: **JT_MESSAGE**
- Multicast: **ticked**
- Multicast source IP: `239.255.0.1`
- Parameters: SAVE_NEW_QSO, USE_EXTERNAL_DATA, UPLOAD_QSO, UPDATE_CQ_ITUZONE

![Log4OM UDP Inbound detail for JTAlert](../pictures/Log4OM_UDP_Inbound_JTALERT.png)

## Step 2 — Remote control

Still in the Connections screen, select the **Remote Control** tab and set:

- **Remote control port:** `2241`
- **Enable remote control:** ticked
- **Send to specific IP address/port:** `127.0.0.1`

This allows JTAlert to exchange control messages with Log4OM bidirectionally.

![Log4OM Remote Control settings](../pictures/Log4OM_Remote_Control.png)

**Click a spot, and its call goes into Log4OM** *(new in v2.5.7-pre8)*. With Remote control enabled as above, YWC can fill Log4OM's callsign box for you. In YWC's **Settings, Programs, Log4OM**, switch on **Send a clicked spot's call to Log4OM** (address `127.0.0.1` and port `2241` unless Log4OM is on another PC), then Save. Now clicking a spot in the DX Spots list, on any spectrum or waterfall, or a callsign in the CW Reader tunes the radio and puts the call in Log4OM. Log4OM already follows the frequency and mode through rigctld (Step 3), so it shows the station, frequency and mode together. The mode changes to suit the spot as long as **Change mode automatically when tuning from the band plan** is on in YWC's Settings (it is by default). Not the Spot Map: for FT8, WSJT-X gives Log4OM the call. If you typed a callsign into Log4OM by hand, Log4OM keeps it and ignores the click, so clear the box first. **Check connection** says "listening, no answer" unless **Enable data output through UDP** is ticked in Log4OM; that's normal. Asked for by Rick W2JAZ.

## Step 3 — CAT interface (Hamlib)

Configure Log4OM's CAT interface to point at YWC's rigctld bridge. This shows the live radio frequency and mode in Log4OM (v2.5.6-pre19 or later).

Go to **Hardware Configuration → CAT interface → Settings**:

- CAT Engine: **Hamlib**

![Log4OM CAT Management — Settings tab with CAT Engine set to Hamlib](../pictures/Log4OM_Cat_Management.png)

Then switch to the **Hamlib** tab inside CAT Management and set:

- **RIG Model:** *Hamlib NET rigctl Stable*
- **Network connected radio:** ticked
- **VFO MODE (supports dual VFO):** ticked
- **Connect to active HAMLIB instance:** ticked
- **ADDRESS:** `127.0.0.1`
- **Port:** `4532`

(See `Log4OM_Hamlib.png` above for what this panel looks like.)

## Step 4 — ADIF Output (so QSOs reach Log4OM)

The WSJT-X → Log4OM logging path uses the ADIF auto-export file. Go to **User Configuration → ADIF Functions → ADIF Output** and set:

- **Enable ADIF output:** ticked
- **ADIF file:** the path WSJT-X / GridTracker write to (default `Documents\LOG4OM2\auto_export.adi`)

Log4OM watches this file and imports new QSOs as they're appended.

![Log4OM ADIF Functions Output — note the warning about a 1–2 minute random delay before the file is written](../pictures/Log4OM_ADIF_Functions_Output.png)

> **Tip — the 1–2 minute write delay is normal.** Log4OM intentionally delays writing the ADIF output so you can edit or remove a misclicked QSO before it leaves Log4OM. This is documented in the yellow notice in the screenshot. Don't panic if a QSO you just logged isn't in the ADIF file *immediately* — give it up to two minutes.

## Startup order

Always start applications in this order:

1. **Yaesu Web Control** (must be running before anything connects to rigctld)
2. **WSJT-X**
3. **JTAlert**
4. **Log4OM**
5. **GridTracker** (if used)
