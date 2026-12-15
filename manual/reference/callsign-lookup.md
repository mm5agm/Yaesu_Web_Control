# Callsign Lookup

*New in v2.5.7-pre5.*

The Callsign Lookup page tells you who a station is and where to point the beam. Open it from **Lookup** at the top of the **Spot Map** ([9.6](spot-map.md)); it opens in a panel over the map, and **Pop out** moves it to a window of its own. **Right-click** a station on the Spot Map to look it up straight away. (*v2.5.7-pre6: it is no longer in the Radio page menu or the Classic menu bar.*)

Type a callsign and press **Look up** (or Enter). You always get, with no account and no internet:

- the **country**, from the callsign's prefix (AD1C's cty.dat, the same table the Spot Map uses);
- the **distance** and the **beam heading**, short path and long path, from your grid square.

With a callbook set up you also get the operator's **name**, **QTH**, state and county, **grid square**, **CQ and ITU zones**, **QSL via**, and whether they use **LoTW** and **eQSL**. The distance and heading then use the station's own grid instead of the middle of its country, and the page says which it used. Street addresses, e-mail addresses and photos are left out on purpose.

The last ten callsigns you looked up are listed under the box; click one to look it up again. Another page can open a lookup straight away with `/lookup?call=AA9ZZZ`.

**Setting up a callbook:** open **Callbook login** at the bottom of the page. Choose **HamQTH** or **QRZ.com**, type your user name and password for that site, and press **Save and test**. The page says whether the callbook accepted the login.

- **HamQTH** is free: sign up at [hamqth.com](https://www.hamqth.com/).
- **QRZ.com** gives the full record only with its XML Logbook Data subscription. Without one it gives only the name and country, and the page says so.
- To change only the callbook or the user name, leave the password blank: the saved one is kept for the same callbook and user. Choose **None** to stop using a callbook; that forgets the login.

**Your grid** (also under **Callbook login**) is where the distance and heading are measured from. If you leave it blank, YWC uses the grid from WSJT-X if it is running, or the station you typed on the Spot Map.

**Notes:**

- The login is kept on this PC in a file of its own (callsign-lookup.json in YWC's settings folder) and is only ever sent to the callbook you chose. The page never shows the password again.
- Each answer is kept for a day, so looking the same station up twice asks the callbook once. YWC asks the callbook one question at a time.
- If the PC can't reach the callbook, the page says so and still shows the country, distance and heading.
- The page never touches the radio.
