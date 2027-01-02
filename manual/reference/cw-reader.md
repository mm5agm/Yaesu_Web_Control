# CW Reader

The **CW Read** button on the main control panel opens a reader that listens to the radio's receive audio and prints the Morse it hears as text. It also offers a **Reader Mode** button that sets the radio up for decoding and puts your settings back afterwards, keeps a transcript of everything it decoded, and can turn a contact into a line in an ADIF log.

Nothing here transmits. The reader only listens. To answer the station you are reading, use **CW Send** ([CW Send](cw-send.md)).

If you move MAIN out of CW (to RTTY or SSB, say) and it stays there for two seconds, the panel closes itself and a screen reader hears "CW reader closed, mode is now ...". Only the panel closes. The reader keeps running, as it does when you close it with **×**, so your copy is still there when you open it again. A brief change, such as a band change or a memory recall passing through another mode, does not close it.

The **↗** button in the panel's title bar opens the reader in a window of its own, which you can put on a second monitor ([Pop-out windows](main-panel.md#pop-out-windows)). That window doesn't close when the mode changes. Instead it says *Not in CW mode, so the reader is paused*, and carries on as soon as MAIN is back in CW. **Log QSO** stays on the main page and isn't in the pop-out window.

![The CW Reader panel: the buttons and the Scroll and Tune switches along the top; the FAST / DEEP and All stations keys above the decoded text, with callsigns, CQ and 5NN picked out in colour; the tuning displays on the right; and the signal line beneath](../pictures/CW-Reader.png)

If CW is new to you, read [If CW is new to you](../explanation/machine-morse.md#if-cw-is-new-to-you) and [What to expect from a machine reading Morse](../explanation/machine-morse.md#what-to-expect-from-a-machine-reading-morse) first. They are short, and between them they save most of the disappointment people have with machine copy.

## Your first session, step by step

This is the whole thing from cold, on a band you have never listened to in CW. It takes a couple of minutes.

1. **Set the capture device — once.** Settings → Remote Audio ([Remote Audio](settings.md#remote-audio)) → **RX device** → the radio's USB codec. You only ever do this once; the reader and Remote Audio share it.
2. **Set your pitch — once.** Open the CW Keyer panel with the **CW** button and set **Pitch** to 600 or 700 Hz. This is a decision, not a per-station adjustment — leave it there from now on.
3. **Go to a CW segment.** 7.020 or 14.020 MHz will nearly always have something on a weekday evening. Press **c** for CW-U.
4. **Open the reader** with **CW Read**.
5. **Press Reader Mode.** The radio goes to a 250 Hz filter with APF on. Everything it changes is put back when you stop ([Reader Mode](#reader-mode)).
6. **Find a station.** With an SDR spectrum panel, click the peak — that tunes it onto your pitch in one action. Without one, tune until you hear a signal and press **ZIN**; the radio nudges itself so the tone sits exactly on your pitch.
7. **Press Start.** Watch the status line before you watch the text. You want `signal`, a tone within a few Hz of your pitch, and after a few seconds a `wpm` figure.
8. **If nothing prints**, read the status line and do what it says. `off pitch - tune +120 Hz` means press **ZIN** again, or nudge the dial. `nothing readable - more than one signal` means you are sitting on top of two stations, so move. `no signal` means you are not on a station at all.

Once it is reading, turn **Tune** on for a minute ([The Tune display](#the-tune-display)) even if you do not need it. It is the quickest way to get a feel for what "on pitch" actually looks like, and after a few stations you will be tuning by eye without thinking about it.

**Start it before you understand the band, not after.** The reader costs nothing to leave running and it writes a transcript, so if a callsign goes past while you were reaching for the mouse it is still on disk ([Transcripts](#transcripts)).

Some practical notes on what it needs:

The reader opens the radio's USB audio codec for listening on its own. You do **not** need a Remote Audio session running first. If the capture device is not chosen or has gone away, the status line says so in words rather than sitting there blank.

**It shares the radio's audio with Remote Audio rather than competing for it.** If you are already listening from another room ([Set up Remote Audio](../how-to/remote-audio.md)) you can start the reader without stopping anything, and in either order — one capture of the radio feeds both. Starting or stopping either one leaves the other running.

**The reader is not Windows-only.** Unlike the SDR spectrum and Voice Control, it runs on the macOS and Linux hosts and in Docker as well. What it needs is a capture device it can open — on Linux and in Docker that means the sound devices have to be passed through, which is the same requirement Remote Audio has ([Set up Remote Audio](../how-to/remote-audio.md)).

The reader decodes at the pitch you are using, because that is the tone you have tuned the signal to — hunting for a note you are not listening to is not much use to either of you.

## The panel controls

Along the top of the panel are six buttons and two switches. The switches — **Scroll** and **Tune** — are easy to miss because they do not look like the buttons beside them, and both are worth knowing about.

| Control | What it does |
|---|---|
| **Start / Stop** | Runs the decoder. Stop also restores your radio settings if Reader Mode is on. |
| **Clear** | Empties the on-screen text. The transcript file on disk is not touched, so this is safe to press when you move to a new station. With **All stations** showing, it starts the list again. |
| **Save** | Saves the text in the panel, or the list of stations if that is showing, to a `.txt` file, headed with the UTC time. In Chrome and Edge on the PC running YWC it opens a Save dialog in the folder you saved to last time; in other browsers, or from another PC, the file goes to your browser's download folder. The panel keeps the last 20,000 characters, so for a whole session use the transcript ([Transcripts](#transcripts)), which YWC writes for you. |
| **Reader Mode** | Sets the radio up for decoding, and puts your settings back afterwards — see [Reader Mode](#reader-mode). |
| **Auto** | Finds the station being read, tunes it onto your CW pitch and sets the filter for its speed — see [Auto](#auto-tune-the-station-in-for-you) in [Reader Mode](#reader-mode). |
| **Log QSO** | Opens the log form — see [Logging a QSO](#logging-a-qso). |
| **FAST / DEEP** | Chooses which of two decoders you read — see [FAST and DEEP](#fast-and-deep). It sits just above the text. |
| **All stations** | Shown with **DEEP**. Reads every station in the passband, one line each — see [All stations](#all-stations). |
| **Scroll** *(switch, on by default)* | Keeps the newest text in view. See below. |
| **Tune** *(switch, off by default)* | Shows the tuning display beside the text — see [The Tune display](#the-tune-display). |
| **↗** | Opens the reader in a window of its own, for a second monitor — see [Pop-out windows](main-panel.md#pop-out-windows). In that window, **Reattach** puts it back in the main page. |
| **×** | Closes the panel. It does **not** stop the reader — see [Reader Mode](#reader-mode). |

**Scroll** is the one to understand first, because the situation it exists for comes up in your first hour.

Leave it **on** and the text pane scrolls itself, so the character arriving right now is always the one at the bottom of the box. That is what you want nearly all the time, which is why it starts on.

Turn it **off** when you want to read back without being dragged forward. The moment that matters: the other station is part way through a long over and you want to check the callsign he sent thirty seconds ago before you answer. With Scroll on, every new character yanks you back to the bottom and you never get to read it. With Scroll off, the text stays exactly where you put it while decoding carries on underneath — nothing is lost, and turning Scroll back on jumps you to the newest text again.

So the habit is: Scroll off to read back, Scroll on to carry on. The setting is remembered in that browser between sessions, so if you find you prefer it off, it stays off.

## FAST and DEEP

YWC has two Morse decoders. Both run while the reader is running, and the **FAST / DEEP** key above the text chooses which one you see.

| | **FAST** *(the normal choice)* | **DEEP** |
|---|---|---|
| What it is | The reader's own decoder | [DeepCW](https://github.com/e04/deepcw-engine), a neural network trained on Morse, by GitHub user e04 |
| When the text appears | As it is sent | 2 to 3 seconds later |
| Weak signals | Needs a fair signal | Reads much weaker ones |
| Empty or rough band | Prints little | Can print believable nonsense |

Press the key at any time. The text already on the screen stays, a line such as `── DEEP ──` marks the change, and the new decoder starts about half a minute back, so you may see a callsign the other one missed. The choice is remembered in that browser.

The speed, tone, **Auto** and the **Tune** display don't change with the key. They always come from FAST's side of the reader.

Two things to know about DEEP:

- **Slow Morse.** Below about 12 wpm DEEP tends to put spaces inside words. YWC takes most of them out, once it has heard a few letters. If the words still come out broken, use FAST.
- **It doesn't know when it is wrong.** YWC hides DEEP's text when it is unsure of itself, which keeps an empty band quiet, but a rough, crowded band can still produce nonsense that looks like Morse.

If the **DEEP** key is grey, the reason is written beside it. On Windows it is usually the Microsoft Visual C++ Redistributable, a free download from Microsoft. YWC goes on using FAST meanwhile.

### All stations

*New in v2.5.8-pre46.* With **DEEP** lit, press **All stations** to read every Morse station in the passband at once. YWC opens the filter as wide as it can, up to about 3 kHz, and shows one line for each station, lowest frequency first: the frequency in kHz, the strength in decibels above the noise with a bar under it, the speed, and the newest text. A station sending now is bright, with a green dot. One that has stopped is dimmer, and one not heard for a while is dimmer still.

A station appears once YWC has read something an operator sends: a callsign, CQ, TEST, a report such as 5NN, or two ordinary Morse words such as NAME and QTH. Until then it is probably noise or the edge of a strong signal, so it is left out. Once a station is on the list it stays there, even if some of its text is wrong.

While **DEEP** is lit and the reader is running, YWC also listens for stations before you open the list, so the list may already have some in it. It can hear only what your filter lets through, so with a narrow filter that may be just one or two. Tuning the radio starts it again. On a slow computer it does not do this.

![Six Morse stations listed, one on each line, with the frequency, strength, speed and newest text of each](../pictures/CW-All-Stations.png)

To work one of them (the whole contact is in [Work CW from start to finish](../how-to/working-cw.md)):

1. **Click its line.** YWC tunes to that station and narrows the filter onto it, so you read it on its own. Nothing is sent.
2. **CW Send** opens beside the text, ready for the keyboard and the **M1** to **M5** messages ([CW Send](cw-send.md)). YWC sends only when you tell it to.
3. Press **Back to all stations** to open the filter again and go back to where the list was.

Press **All stations** again, or **FAST**, to close the list and put your filter back.

- Stations very close together may be read as one, or spoil each other's text.
- While the list is showing, **Reader Mode**, **Auto** and **ZIN** are grey, because they set the radio up for one station.
- A small computer such as a Raspberry Pi may manage only a few stations. When YWC has to leave some out, it says so beside the key.

## The Tune display

Turn **Tune** on and two small displays appear to the right of the decoded text. Between them they answer the two questions a beginner actually has: *is there anything there?* and *am I on it?*

**The passband spectrum** (the upper one) draws the slice of audio the reader is searching, with a fixed marker at your pitch. A signal shows as a peak. The tuning error is simply the horizontal gap between the peak and the marker — no number to interpret, no beat note to judge. A second marker shows where the reader believes the tone is, so if it has locked onto the wrong thing you can see that rather than guess at it. The axis deliberately does not move as you tune, because a scale that slides under you while you are turning the dial is worse than no display at all.

The caption beneath says the same thing in words: `On pitch (600 Hz)`, `Tone 140 Hz above the marker`, or `No signal. Marker at 600 Hz - a peak away from it means the dial is off.`

**The X-Y figure** (the lower one) is the zero-beat display, an idea borrowed from RTTY tuning indicators. It resolves the received audio against the pitch you asked for:

| What the figure does | What it means |
|---|---|
| Holds still | You are on pitch. This is what you are tuning for. |
| Walks anticlockwise | The station is high — one turn per second for every Hz off. |
| Walks clockwise | The station is low. |
| Smears into a ring | A long way off. Use the spectrum above it to see which way to go. |

Its caption gives the same thing numerically — `12 Hz high - turning anticlockwise, 12 turns a second`.

The two are complementary, which is why both are on screen. The figure is precise but blind: it only ever looks at the one frequency the reader is watching, so when it says nothing you cannot tell whether the band is empty or your dial is simply in the wrong place. The spectrum sees the whole search window and answers exactly that.

You do not need the Tune display to use the reader — **ZIN** and click-to-tune both get you on pitch without it. It is there for tuning by eye instead of by ear, which some operators much prefer, and it is the fastest way to learn what "on pitch" sounds like: leave it on for an evening and you will start hearing the difference you have been watching.

## Reader Mode

**Reader Mode** is one button that sets the radio the way the decoder wants it, and remembers what you had so it can put it back:

- **CW mode** — if the radio is already on CW-U or CW-L it stays on the one you were using.
- **A narrow IF filter** — 250 Hz by default, configurable in [CW Reader Mode](settings.md#cw-reader-mode).
- **APF on** — at your current APF frequency, unless you have turned that off in settings.

Press it again, or press **Stop**, and your mode, filter width and APF go back exactly as they were.

The button's tooltip names what it is holding for you, so you can see before you press it a second time what is about to come back.

If you are new to CW, use it. Narrowing the filter is the single biggest improvement you can make to machine copy, and this is one button instead of three controls you have not learned yet. The one thing it may surprise you with is how much quieter the band suddenly gets — that is the filter doing its job, not a fault.

Two details worth knowing:

- **It restores on Stop, not when you close the panel.** Closing the reader deliberately leaves it running — you can put the panel away and come back to it. Stop is when you have actually finished reading, so that is when the radio goes back to how you had it. A filter that quietly re-opened to 2.4 kHz in the middle of a QSO would be the worse surprise.
- **It survives a page reload.** YWC remembers your previous settings on the host, not in the browser tab, so if you reload the page — or open YWC in a second browser — the button still knows what to put back. That is the whole reason it is a server-side feature rather than three quick commands from the page.

Reader Mode only touches VFO A.

### Auto: tune the station in for you

**Auto** does for a CW station what the RTTY Tuner's Auto does for RTTY ([Auto: working out what you are listening to](rtty.md#auto-working-out-what-you-are-listening-to)). Press it with a station keying somewhere in your filter, and it moves the dial so the station's tone sits on your CW pitch, then sets the filter for the speed it is sending. The status line says what it did, for example *Auto: 17 wpm, moved the dial -347 Hz onto pitch, filter 250 Hz, APF on.*

It works in two steps:

1. **If the station can't be read yet** — well off pitch in a wide filter, with neighbours either side — Auto moves onto the tone and closes the filter to 500 Hz. That is usually what lets the reader start copying.
2. **Once it is copying**, Auto makes the final small move onto pitch and sets the width for the speed: your Reader Mode width (250 Hz unless you changed it in [CW Reader Mode](settings.md#cw-reader-mode)) at most speeds, opening up to 500 Hz for fast CW, which a narrow filter would smear.

A station that is already readable skips the first step. The dial always moves before the filter narrows, so a station a little off pitch isn't thrown out of the filter before it has been brought onto pitch.

The filter and APF go through Reader Mode, so **Stop** puts your own filter back. The dial stays where Auto put it: that is the station, and moving back would take you off it.

Auto changes nothing when it can't be sure. With no steady tone for 10 seconds — a bare carrier, noise, or two stations of equal strength — it says so and leaves the radio alone. It only works in CW-U or CW-L, never while transmitting, and like Reader Mode it only touches VFO A. If it found the station but it still isn't readable after the first step, it says so; press **Auto** again once text is appearing.

## Transcripts

Every session writes a plain-text transcript, so nothing you decoded is lost because you did not think to save it at the time.

- **Windows:** `%APPDATA%\MM5AGM\Yaesu Web Control\CW Transcripts\`
- **macOS / Linux:** `~/.config/MM5AGM/Yaesu Web Control/CW Transcripts/`

Files are named for when the session started — `cw-20260901-143000.txt` — with a header line recording the frequency, mode and pitch, and each line stamped with the time it began. A session that decodes nothing leaves no file at all, so the folder does not fill up with empties.

The text is written as it arrives rather than held until you close the reader, because the thing a transcript most needs to survive is a crash, and a crash happens while something is arriving. You can open a transcript in a text editor while the reader is still running.

If you are learning to copy by ear, the transcript is the most useful part of the whole panel. Run the reader while you practise, and afterwards you have both your copy and the machine's to compare. The machine's is not ground truth — see [What to expect from a machine reading Morse](../explanation/machine-morse.md#what-to-expect-from-a-machine-reading-morse) — but where the two agree you can be reasonably confident, and where they disagree is exactly where to listen again.

The transcript always holds FAST's text. While you are reading DEEP, its text is kept as well, in a second file whose name starts `cw-deep-`.

Transcripts are never deleted automatically. They are small — a long session is a few kilobytes — but they are yours to tidy up.

## Logging a QSO

**Log QSO** opens a short form under the decoded text and appends a confirmed contact to an ADIF file:

- **Windows:** `%APPDATA%\MM5AGM\Yaesu Web Control\ywc-log.adi`
- **macOS / Linux:** `~/.config/MM5AGM/Yaesu Web Control/ywc-log.adi`

Log4OM and GridTracker both watch ADIF files, so this reaches those programs with nothing else to set up (see [Use Log4OM](../how-to/log4om.md) and [Use GridTracker](../how-to/gridtracker.md)).

One rule shapes the whole form, and it follows directly from [What to expect from a machine reading Morse](../explanation/machine-morse.md#what-to-expect-from-a-machine-reading-morse):

> **A field the radio or the clock knows is filled in. A field the *decoder* thinks it knows is offered, and left empty until you pick it.**

So the frequency, band, mode and UTC time are simply shown as a line of facts — they come from the rig and the system clock, and they will be written whatever you do. The callsign, report, name and QTH come from the copy, and the copy can be confidently wrong. Those boxes start **empty**, with suggestions beside them as buttons. Each button carries the reason it was suggested — *follows DE*, *sent 3 times* — on its face, so you can weigh it. One click fills the box.

That costs you a single click when the copy was good, and saves you a wrong log entry when it was not. A callsign silently pre-filled from junk is worse than an empty box, because you have no reason to look twice at a field that already has something in it.

| Field | Where it comes from |
|---|---|
| Callsign | Suggested from the copy. Required — the form will not save without one. |
| RST rcvd | Suggested from the copy. `5NN` and `599` are both recognised. |
| RST sent | Pre-filled with `599`, because it is what you decided, not something in the copy. |
| Name, QTH | Suggested from the copy. |
| Comment | Yours to type. |
| Frequency, band, mode, time, your callsign | From the radio, the clock and your DX cluster login callsign. Shown on the facts line. |

**Re-read copy** asks the reader again. This is worth a button of its own — you usually open the form when the other station starts sending their details, and the name and QTH arrive after that.

After a save the QSO fields clear but **RST sent** and the facts line stay, ready for the next contact on the same frequency.

If a suggestion box says *nothing in the copy*, that is a result rather than a failure: the reader found no candidate it was willing to put its name to, and you should type the field yourself.

## Troubleshooting

| Symptom | What to try |
|---|---|
| Status says the radio audio could not be opened | Set the Remote Audio **RX device** to the radio's USB codec in Settings ([Remote Audio](settings.md#remote-audio)). The reader uses the same device. |
| Nothing prints, but the status line looks healthy | Read the status line properly — `nothing readable` means the reader is deliberately refusing to guess. `no signal` means there is no keyed tone in the passband. |
| Status shows `off pitch - tune ±N Hz` | The station is not on your CW pitch. Tune, or press **ZIN** ([CW Keyer Panel](receive-transmit.md#cw-keyer-panel)). This is the commonest cause of a strong signal that will not read. |
| Text is confident but wrong | That is the normal failure mode on a marginal signal. Narrow the filter (**Reader Mode**), and check the SNR and `wpm` readings before trusting a callsign. |
| A human copies it easily and the reader cannot | Almost always a hand-sent fist the decoder cannot follow. Nothing to fix — see [What to expect from a machine reading Morse](../explanation/machine-morse.md#what-to-expect-from-a-machine-reading-morse). |
| A weak station prints only scraps | Press **DEEP** ([FAST and DEEP](#fast-and-deep)). |
| The **DEEP** key is grey | The reason is beside it ([FAST and DEEP](#fast-and-deep)). |
| The text keeps jumping to the bottom while I am reading back | Turn **Scroll** off ([The panel controls](#the-panel-controls)). |
| `filter unknown` | The radio is in a mode with no IF width table — AM or FM. Go to CW. |
| Widening the filter did not widen the search | It is clamped to ±500 Hz. See the `search` row in [What to expect from a machine reading Morse](../explanation/machine-morse.md#what-to-expect-from-a-machine-reading-morse). |
| `N frames dropped` | The host could not keep up with the audio. On a Pi-class machine, close other panels — particularly the spectrum display and Radio Display. |
| Reader Mode did not restore my filter | Press it again, or press **Stop**; if a command failed part way it will retry. Reader Mode only touches VFO A. |
| The log file is not where I expected | The exact path is shown in the form's status line after a save. |

The reader decodes from the receive audio, so anything you can hear is something it can be given — but equally, if you cannot hear it, neither can it.
