# Use the voice keyer

*New in v2.5.7-pre7.*

Voice messages sent at a click: CQ calls, your call sign, a contest exchange. Open it with **Voice Keyer** in the Classic page's menu bar, or **MENU → PHONE → Voice Keyer** on the Radio page. It opens in a window of its own. The address is `/voice-keyer`; the old `/pc-voice-keyer` address opens it too.

**Pressing a message button transmits.** Try it into a dummy load first.

## Where the messages are kept

The switch at the top of the page, **Messages kept in**, chooses where the recordings are. The page remembers your choice. On Windows it starts on **This computer**.

| | **This computer** | **The radio (PB1–PB5)** |
|---|---|---|
| The recordings are | .wav files on the PC YWC runs on | the radio's own voice message memories |
| You record them | in YWC, with a microphone on the computer or tablet you're using | with the radio's microphone, started from YWC or the radio |
| How many | up to 50, up to 60 seconds each | 5, up to 20 seconds each |
| When you press a button | YWC keys the radio and plays the file into its USB sound device | YWC tells the radio "play message 1", and the radio plays it |
| Without YWC | not available | play them from the radio's front panel |
| Works on | Windows | every computer YWC runs on |

The two sets are separate. A message recorded on the computer can't be copied into the radio, and the radio's memories don't appear on the computer side.

Messages on the computer can be recorded with the microphone of the computer or tablet you're operating from, so you can record them when operating remotely.

![The Voice Keyer page, This computer side: the switch at the top (Messages kept in: This computer or The radio), then the Name box, Record (after the beep) and Stop in one row, with the level bar and Edit names / delete beside them, twelve example messages below as blue buttons five to a row, each with its number, name and length, and Setup folded away at the bottom](../pictures/pc-voice-keyer.png)

> **New, and still being tested.** Try it into a dummy load first.

## This computer: setting up the radio

A Yaesu takes its transmit audio from the microphone or from the rear/USB input, not both. So on an **FTdx101MP, FTdx101D, FTDX10, FT-710** and **FT-991A** there is nothing to set: just before a message, YWC reads the menu items for the mode you're in and sets them to the USB input, and straight after the message it puts them back as they were, so your microphone works as before.

| Radio | Set for the message |
|---|---|
| FTdx101MP, FTdx101D, FTDX10 | **[SSB/AM/FM] MOD SOURCE** to REAR, and that mode's **REAR SELECT** to USB |
| FT-710 | **MOD SOURCE** to USB |
| FT-991A | **[SSB/AM/FM] MIC SELECT** to REAR |

If YWC can't read one of them, or the radio doesn't take the new value, it doesn't transmit and puts back anything it had already changed. If YWC closes in the middle of a message, it keeps the old values in `mod-restore.json` and puts them back the next time you press Stop or send a message.

On other radios, set the mode's transmit audio source to USB (REAR) on the radio yourself.

## This computer: recording a message

First choose which microphone, under **Setup** at the bottom of the page. Setup stays open or shut as you left it.

![The Voice Keyer page, This computer side, with Setup open: under the messages, three boxes. Record with: This computer's microphone or The shack PC's microphone, and Microphone here. Shack PC sound devices: Shack PC microphone, Play to (the radio) and Save. Add a .wav file: Choose File and Add .wav file. The help text is underneath](../pictures/pc-voice-keyer2.png)

- **This computer's microphone** uses a microphone on the computer or tablet the page is open on, and sends the recording to the shack PC. Use it when operating remotely. Choose the microphone in **Microphone here**. The first time, the browser asks to use the microphone: allow it.
- **The shack PC's microphone** uses a microphone plugged into the PC YWC runs on. Choose it in **Shack PC microphone** and press **Save**. Left on *First microphone found*, YWC uses the first one it finds.

The radio's own sound device, and any *USB Audio CODEC* (which may be another radio's), is never offered as a microphone, on either side: it is a radio's receiver, so it would record the band rather than your voice.

A browser can only use a microphone over HTTPS, or on the shack PC itself (`http://localhost`). From another computer, open YWC by its `https://` address: setting that up is in [18.3](remote-audio.md#https-for-remote-browsers). Until then the page records with the shack PC's microphone.

Then:

1. Type a name for the message, up to 15 characters, such as *CQ contest*.
2. Press **● Record (after the beep)**. Wait for the short beep, then speak: recording starts just after the beep, so the beep isn't in the message. The level bar beside **■ Stop** shows the level: it should reach about the middle on your loudest words and never turn red.
3. Press **■ Stop and keep**, or **■ Stop**, or Esc. Recording stops by itself after 60 seconds.

You don't need to key the microphone or touch the radio. Recording never transmits. Every message is levelled to the same peak when it is saved, so they all drive the radio the same. A message that clipped, or was very quiet, says so on its button: record it again.

To use a recording you already have, type a name, then choose the file under **Setup**, **Add a .wav file**, and press **Add .wav file** (mono or stereo, any sample rate, up to 60 seconds).

The messages are buttons, 5 to a row, each with its number, name and length. The Name box, **● Record** and **■ Stop** sit in one row above them and stay at the top while you scroll. A small label beside them appears only while a message is sending or recording, or when a message can't be sent, for example when the radio is in CW. To rename or delete, tick **Edit names / delete** above the messages: a name box and **Delete** appear under each button. **Delete** asks *Sure?* first: press it again within four seconds. Untick it to put them away.

## This computer: sending a message

Press the message's button. YWC sets the USB input ([25.2](#this-computer-setting-up-the-radio)), keys the radio with `TX1;`, waits 150 ms, and plays the message. The button turns red and **■ Stop** lights up while it transmits. Setting the menu items takes up to about a second before the radio is keyed.

- **■ Stop** (or Esc) stops it and unkeys at once.
- The radio is unkeyed when the message ends, if the sound fails, after the message's length plus 3 seconds whatever happens, and when YWC closes. Each time, the MOD source is put back afterwards.
- Only one message plays at a time.

YWC won't transmit a message when:

- the transmit VFO is not in LSB, USB, AM or FM (in split on a single-receiver radio, the transmit VFO is the other one);
- the radio is not connected, or is already transmitting;
- [another radio is connected](more-than-one-radio.md);
- the radio uses the older five-byte CAT (FT-817, FT-818, FT-857, FT-897, FT-847);
- no radio sound device is found: YWC never plays a message to the PC's speakers;
- the MOD source can't be read or set ([25.2](#this-computer-setting-up-the-radio)).

A yellow label at the end of the top row says which one.

## This computer: the sound device

YWC plays messages to the sound device inside the Yaesu. Windows tells YWC which one that is: it sits on the same USB hub, inside the radio, as the radio's COM ports. Left on *Find the radio's sound device*, YWC uses that one, or else the radio TX device chosen for Remote Audio. It never picks a device by its name alone, because another radio's sound card plugged in beside it can have the same kind of name (an Icom's can be a *USB Audio CODEC* too). If it finds none, it refuses rather than guessing: choose the device under **Play to (the radio)** and press **Save**. If the one you saved is unplugged, YWC refuses rather than playing to another.

## This computer: checking the level

Into a dummy load, send a message and watch the radio's ALC meter. If the ALC goes past the top of its zone, turn down the mode's **RPORT GAIN** (FTdx101, FTDX10) or **USB MOD GAIN** (FT-710) in the radio's menu. The messages are all saved at the same level, so once one is right, they all are.

## This computer: where the messages are kept

In `%AppData%\MM5AGM\Yaesu Web Control\voice-messages`: one .wav per message, and `messages.json` for the names and order. Copy the folder to keep them, or to move them to another computer.

The **This computer** side works on Windows only for now.

## The radio: its voice message memories

**The recordings are in the radio, not in YWC.** They are kept in the radio's own memory. YWC holds only the button names, in this browser.

- Choose **The radio (PB1–PB5)** at the top of the page. There is a button for each of the radio's five voice messages. Type a name in the box under a button (for example "CQ contest") and the button shows it. The names are kept in this browser.
- **STOP**, or the **Esc** key, stops a message that is playing.
- The line at the top says which VFO will transmit and its mode, or why the buttons are greyed out.
- Messages play only when the transmit VFO is in **LSB**, **USB**, **AM** or **FM**. In CW, RTTY or a DATA mode the buttons are greyed out, so a click can't put a voice message on a data frequency.

**Recording the messages.** On the FTdx101MP, FTdx101D, FTDX10, FT-991A, FTDX3000, FTDX5000 and FTDX1200 there is a **REC** button under each message:

1. Put the transmit VFO in LSB, USB, AM or FM.
2. Press **REC** under the message. The line at the top turns amber, and a bar under it counts the time down.
3. Press the mic's PTT once and let go. This starts the recording. Without this press the radio records nothing.
4. Speak into the mic. A message can be up to 20 seconds; the radio stops by itself at the end.
5. Press **STOP** (or **Esc**) when you've finished.

Recording doesn't transmit, and the short PTT press while recording doesn't transmit either.

**Checking the level.** The radio doesn't report the mic level while it records, so check each message by playing it into a dummy load. While a message plays, an **ALC** bar shows under the status line, with a white mark at your TX alert ALC limit (Settings). When the message ends, the line under its button shows its ALC peak, in red if it went over the limit. Re-record a message that peaks much higher or lower than the others. On the FT-710, record the messages on the radio itself, with the voice message (DVS) steps in its operating manual. The FTDX1200 needs the optional DVS-6 unit for voice messages.

**Notes:**

- YWC plays a message with the CAT command PB01; to PB05; and stops it with PB00;.
- YWC records a message with LM01; to LM05; and stops recording with LM00;. LM0n; only gets the radio ready to record; the PTT press starts it.
- On the FTDX3000 and FTDX1200 the radio treats a second press of the same message as stop.
- The FT-817, FT-818, FT-847, FT-857 and FT-897 have no CAT command for voice messages, so the page says so and the buttons stay greyed out.

---

*Yaesu Web Control is written and maintained by mm5agm@outlook.com. For bug reports and feedback, please use the [Groups.io discussion group](https://groups.io/g/Yaesu-Web-Control/topics) or the [GitHub issues page](https://github.com/mm5agm/Yaesu_Web_Control/issues).*
