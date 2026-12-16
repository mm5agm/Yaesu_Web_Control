# Turn a rotator

*New in v2.5.7-pre5. Tested by Rick W2JAZ on a Yaesu G-800DXA (2026-12-06).*

The Rotator page shows where your beam points and turns it, through a **Yaesu GS-232A or GS-232B** rotator controller on a COM port, or a box that copies one (ERC and many other rotator interfaces). Open it from **Rotator** in the Radio page menu (under **SETUP**, *moved in v2.5.7-pre6*), or **Rotator** in the Classic page's menu bar; it opens in a new window.

**Setting it up:** open **Settings** and its **Rotator** tab (*new in v2.5.7-pre6*), or press **Rotator setup** on the Spot Map, or the **Settings, Rotator** link under **Setup** on the Rotator page. Choose the controller's **COM port** and **baud rate** (GS-232 is usually 9600) and press **Save rotator port**. It saves at once; you don't need **Save Settings**. Close PSTRotator, HRD Rotator or any other program using that port first. The radio's own CAT port is greyed out and can't be chosen. Then type **Your grid** under **Setup** on the Rotator page, for headings to a callsign; it is shared with the Callsign Lookup page.

Saving only reads the heading. **The rotator turns only when you press a Turn button**, or when you call a station with **Turn the beam when I call a station** ticked (below).

- The compass shows the beam heading as a white needle, and where it is turning to as a dashed orange line. The heading is read once a second.
- **Turn to**: type a bearing (0-359, or a compass point such as NE) and press **Turn**, or press one of the eight compass point buttons.
- **Click the compass** *(new in v2.5.8-pre7)* where you want to point. A thin blue line marks the bearing and fills it in beside **Turn to**; press **Turn** to go there. The click alone never turns the beam.
- **STOP** (or the Esc key anywhere on the page) stops the rotator at once.
- **Point at a station**: type a callsign and press **Find heading**. The page shows the country and distance, and two buttons: **short path** and **long path**. Press one to turn. With a callbook set up ([Callsign Lookup](../reference/callsign-lookup.md)) the heading uses the station's own grid; without one, the middle of its country.

Once a rotator is set up:

- The Callsign Lookup page has **Turn rotator** and **Long path** buttons on each result.
- Each DX spot in the DX Spots list has a small compass button beside the callsign. It opens the Rotator page with that station's headings; press short or long path there to turn.
- On the **Spot Map**, click a station's dot for **Turn rotator** and **Long path** buttons. Its hover text shows the beam heading, short and long path, with or without a rotator.
- Click any empty part of the Spot Map for the same buttons, with the heading to that spot on the map. Use it for a station that isn't on the map, or to aim at the right part of a big country when a station only has an approximate position (a dashed ring).
- **Turn the beam when I call a station** *(new in v2.5.7-pre8)*: a tick box in **Settings, Rotator**, off by default. When it's ticked, calling a station from the Spot Map (a double-click on the map or in the list, or the popup's **Call** button) turns the beam to the short-path heading once the call has gone to WSJT-X. The status line says "Turning the beam to N° X." A single click never turns it.

**Notes:**

- YWC sends only three GS-232 commands: **C** (read the heading), **M** (turn to a heading) and **S** (stop).
- The port and baud rate are kept in rotator.json in YWC's settings folder. Choose **None** to turn rotator control off and free the port.
- *(New in v2.5.8-pre8)* YWC holds the COM port only while it is using the rotator. Close the Rotator page and another program can have the port about 5 seconds later. If you turned the beam from the Spot Map or the Callsign Lookup page, the port is freed a little over a minute after the turn was sent. Opening the Rotator page, or turning the beam, takes the port again. A beam that is still turning when the page closes carries on to its heading.
- *(New in v2.5.7-pre18)* YWC's log says when the controller stops answering or the port can't be opened, and when it answers again. If the Rotator page stops showing a heading, look there: usually another program (ACL's rotor control, HRD Rotator, PSTRotator) has taken the COM port.
- If the controller doesn't answer, the page says so: check it is switched on, the cable, and the baud rate.
- On a 450° rotator, a heading in the overlap is shown as the compass heading it points at.
- Another page can open the Rotator page for a station with `/rotator?call=AA9ZZZ`. It shows the headings; it never turns by itself.
