# Key CW with a paddle

Send CW with your own paddle. The paddle goes into a small USB adapter that shows up as a MIDI device, and the adapter plugs into the computer the browser runs on. That can be the shack PC, or a laptop somewhere else in the house. The keyer and the sidetone run in the browser, so what you hear never waits on the network. YWC on the shack PC gets the keying and plays it on DTR or RTS (your choice) of the radio's second USB COM port, which keys the radio.

**It is for operating away from the radio.** If you sit at the radio, plug the paddle into the radio's KEY jack and use its own keyer: that has no delay and needs nothing from YWC. CW Paddle is for when the radio is somewhere else, such as a remote station, the shack at the bottom of the garden, or a laptop in another room, and you still want to send with a paddle.

Open it with **CW Paddle** in the top bar, or **MENU → CW → CW Paddle** on the Radio panel and RTTY Contest. The address is `/CwPaddle`.

> **New in v2.5.4, and still being tested.** It has been tested on an FTdx101MP with an ESP32-S3 adapter, but not yet with a HaliKey or with the browser away from the shack. Please tell us how it works with your paddle and radio.

## What you need

- **A paddle.** Any iambic paddle, or a single-lever paddle.
- **A paddle-to-MIDI adapter**, one of these two:
    - a **HaliKey MIDI** ([The HaliKey MIDI](#the-halikey-midi)). It is hard to get outside the USA.
    - an **ESP32-S3 board** that you program from this page ([An ESP32-S3 board as the adapter](#an-esp32-s3-board-as-the-adapter)). The boards are cheap and sold everywhere, and you need no tools beyond the browser and three wires.

  You can have both plugged in at once, for example while you make an ESP32 adapter for a friend. Each one appears in **Device** once connected. Pick one, or leave *All MIDI inputs* and either paddle keys.
- **Chrome or Edge.** Firefox and Safari have no Web MIDI.
- **HTTPS if the browser is on another computer.** Browsers allow MIDI only on `https://` pages and on `localhost`. Set up HTTPS as in [HTTPS for remote browsers](remote-audio.md#https-for-remote-browsers) and open `https://<shack-PC>:8443/CwPaddle`.
- **The radio's USB cable to the shack PC**, the one YWC already uses for CAT. The keying goes over the same cable.

## The HaliKey MIDI

Plug the HaliKey in, press **Connect paddle**, and let the browser use MIDI devices. It sends note 20 for dit and note 21 for dah, which are the page's defaults, so it works straight away. **Device** can stay on *All MIDI inputs*, or be set to the HaliKey if you have other MIDI devices.

## An ESP32-S3 board as the adapter

**Which boards.** An **ESP32-S3** board whose native USB port is on a socket. On boards with two USB sockets, such as the ESP32-S3-DevKitC-1 and its many copies, the native one is marked **USB** and the other is marked **COM** or **UART**. Original ESP32 boards (ESP-WROOM-32, such as ELEGOO's) and ESP32-C3 boards can't be adapters. Their USB socket is a serial chip only, and they can't be a MIDI device.

**Wiring.** Connect the dit contact to **GPIO4**, the dah contact to **GPIO5**, and the paddle's common to **GND**. You need no resistors, because the board's own pull-ups are used. A 3.5 mm socket wired the same way lets you unplug the paddle.

**Programming it.**

1. Plug the board in by its **USB** socket.
2. On the CW Paddle page, press **Install / Update** in the *Paddle adapter firmware* box.
3. A panel says the browser will ask about MIDI devices. Press **Continue**, then **Allow** in the browser.
4. A second panel says the browser will list the ESP32 boards. Press **Continue**, choose **USB JTAG/serial debug unit**, and press **Connect**. The list shows only ESP32 boards, never the radio's COM ports.
5. Programming takes about a minute. Don't unplug the board. When it is done, the board restarts, and the page says *Done: YWC Paddle Adapter is running firmware 1.0.*

A new board goes straight to step 4. If the list is empty, press **Cancel** in the list. Then hold the board's **BOOT** button while you plug it in, let go, and press **Install / Update** again.

**Updates.** **Check adapter** asks the adapter which firmware it has, and says whether YWC carries a newer one. To update, press **Install / Update** again. The adapter restarts itself for the update, so BOOT isn't needed.

Once programmed, the board is the MIDI device **YWC Paddle Adapter**. It sends the same notes as a HaliKey (20 and 21), so **Connect paddle** works with it straight away.

## Keyer and sidetone

| Setting | What it does |
|---|---|
| **WPM** | Keyer speed, 5 to 50 words per minute. |
| **Iambic** | **Mode B** (the default) or **Mode A**: what happens when you let go of both paddles while squeezing. |
| **Swap paddles** | For left-handed operators, or a paddle wired the other way round. |
| **Paddle stuck after** | A paddle held down this long (5 s by default) is treated as let go until it is released, so a paddle knocked over doesn't key the radio forever. |
| **Sidetone, Pitch, Volume** | The tone made in the browser, with no delay. If the radio's MONI is on as well, you will hear the radio's own monitor a moment later, so most operators turn one of them off. |
| **Dit note, Dah note, Channel** | The MIDI notes the adapter sends. Leave them at 20 and 21 unless you use some other MIDI adapter. |

The settings are kept in the browser.

What you send appears in the page's **What the keyer sent** box, and in the **CW Send** log on the main page ([CW Send](../reference/cw-send.md)), so the log shows both what you typed and what you keyed. Paddle lines are tagged *paddle*, or *paddle, dry run* while no key line is chosen. A pause of 3 seconds starts a new line.

## Keying the radio

**The page starts in dry run every time YWC starts.** In dry run the keyer and the sidetone work, and nothing reaches the radio. With **Send to the shack PC** ticked, YWC writes the keying to its log but opens no COM port. That is the place to practise, and to check the link over the network.

To go on the air:

1. **On the radio:** set **PC KEYING** to **DTR** (or **RTS**) from the radio's own MENU. On the FTdx101 this can't be set by CAT.
2. Put the radio in **CW**.
3. Tick **Send to the shack PC**.
4. In **Signal**, choose the same line as PC KEYING: **DTR** or **RTS**. The page remembers it.
5. In **Key line**, choose the radio's **Standard** COM port, not the CAT port. The radio's USB gives two COM ports. The one YWC doesn't use for CAT is the Standard port. On Linux the ports are named where udev allows (Enhanced is the CAT port), and on the Mac only the `/dev/cu.*` ports are listed.

> ⚠️ **Choosing a COM port in Key line transmits, even with BREAK-IN off.** On the FTdx101MP the radio goes to transmit on the key line whatever BREAK-IN is set to. Connect a dummy load, or be ready to be on the air. Choose **Dry run: log only** to stop keying.

**The delay.** YWC holds the keying for 150 ms before playing it, so that network hiccups don't chop up your Morse. The radio therefore follows your sidetone by about 150 ms plus the network time. That doesn't matter for sending, but with full break-in you hear the band later by the same amount. The log under the page shows how much of the 150 ms the network used. *Some keying played late* means the network needed more than 150 ms.

## Troubleshooting

| Symptom | What to try |
|---|---|
| *This browser has no Web MIDI* | Use Chrome or Edge, and open the page on `https://`, or on `localhost` on the shack PC. |
| The browser never asks about MIDI, or says it is blocked | Click the icon left of the address, set **MIDI devices** to **Allow**, and reload the page. |
| The DIT and DAH lamps don't light | Check **Device** and the notes. For an ESP32 adapter, check the wiring to GPIO4, GPIO5 and GND, and that the board is plugged in by its **USB** socket, not COM. |
| *No paddle adapter found over MIDI* on a new board | A new board has no adapter firmware yet. Go straight to **Install / Update**. |
| The board list is empty when installing | Hold **BOOT** while you plug the board in, let go, and press **Install / Update** again. If it is still empty, try another USB cable: some cables carry power only. |
| *The board did not answer* | Unplug the board, plug it back in, and press **Install / Update** again. If that fails, use BOOT as above. |
| The adapter stops answering after sitting idle | Unplug it and plug it back in. If it keeps happening, turn off USB selective suspend in the Windows power plan. |
| Keying arrives but the radio doesn't transmit | Check that **PC KEYING** on the radio's own menu matches **Signal**, that the radio is in CW, and that Key line is the **Standard** port, not the CAT port. If DTR doesn't key it, set both to **RTS**: one FTDX101MP keyed only on RTS. |
| Morse on the air is choppy | The log says when the network went over the 150 ms buffer. Use a wired connection or a closer Wi-Fi access point. |
