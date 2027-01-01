# Use a tablet or phone

The app is designed to work well on tablets and phones.

1. Make sure the **Network Interface** in Settings is set to `0.0.0.0 (all interfaces)`.
2. Note the network URL shown on the Settings page (e.g., `http://192.168.1.42:8080`).
3. Open that URL in the browser on your tablet or phone.
4. For the best experience on a tablet, use the browser's **Add to Home Screen** option to create a shortcut.

**Touch-friendly frequency tuning:**

On touch devices, tap a digit in the frequency display to select it (it highlights). Two buttons appear — **▲** (increase) and **▼** (decrease) — which you can tap to adjust that digit.

## The Controls page

A small page with big controls for a finger: a tuning dial, and the settings you reach for most.

1. On the tablet or phone, open the same address with `/controls` on the end (e.g., `http://192.168.1.42:8080/controls`).
2. Turn the dial with one finger, anywhere on it. **−** and **+** under it move one step.
3. Tap a frequency at the top to choose VFO A or B (Main or Sub on a radio with two receivers).
4. Choose the tuning step, band and mode, and set the volume, squelch, RF gain and filter width.
5. **DNR** turns digital noise reduction on and off; it is lit when on. The slider under it sets the level, 1 to 15 (**DNR No.** on the FTdx10 and FT-710).

The older radios that YWC reaches with frequency and mode only (FT-817, FT-818, FT-847, FT-857 and FT-897) don't have the levels or DNR here.

**Lock** stops the dial and the **−** and **+** buttons, so a stray finger can't change the frequency.

**Listen** plays the radio's sound on the tablet or phone, so you can tune and listen with nothing else open. Press it again to stop. Before the first time:

1. On the PC, turn on [Remote Audio](remote-audio.md) and HTTPS. Browsers only play the radio on a secure page.
2. On the tablet, open the page at its `https://` address (e.g., `https://192.168.1.42:8443`), with `/controls` on the end.

Set how loud it is with the tablet's own volume buttons. It only listens: it never uses the microphone. One browser at a time can have the radio's sound, so stop it in the other one first. If it can't start, the page says why.

The page has no transmit controls. It shows when the radio is transmitting. [**Quick settings**](../reference/settings.md#quick-settings) at the top lists the switches you may want to change while operating. **Gauges** opens the page below.

## The Gauges page

The radio's meters, large, for a tablet beside the radio or a second monitor.

1. On the tablet, open the same address with `/gauges` on the end (e.g., `http://192.168.1.42:8080/gauges`). On the PC, choose **Gauges** in the menu.
2. Tap a gauge to change what it shows. You can choose from the meters your radio has.
3. **Set up** chooses how many gauges, round or linear, a dark or lit face, and how quickly the needles move.
4. **Full screen** shows the gauges alone. The buttons go after three seconds; a tap or a mouse move brings them back.

The page also shows the frequency, the mode, the time in UTC, and a red border and **TX** sign while the radio is transmitting. A gauge shows `--` when there is no reading. Power, SWR, ALC and compression read only while transmitting.

Three gauges also show the setting that goes with them: power shows the power you have set, ALC the mic gain, and compression the processor level. Mic gain shows only in voice modes, and the processor level only in SSB. On the FTdx101 the compression gauge shows the AMC level while the processor is off.

**A second monitor:** **Open in its own window** opens another set of gauges in a new window, which you can drag to the other monitor. There are three sets, **Screen 1** to **Screen 3**, each with its own settings. The settings are kept in that browser.

The page only shows readings. It changes nothing on the radio.

> Leave a page of the app open on the PC as well. The app closes by itself when no page is open, and a phone that has gone to sleep counts as closed.
