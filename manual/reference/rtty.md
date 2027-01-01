# RTTY tuner and reader

The **RTTY Tune** button on the main control panel opens one panel with three parts in it: the **decoded text** and a **send** box down the left, and the **tuning scope** and its settings in a column on the right. One panel, because tuning a RTTY signal and reading it are the same job — you watch the cross and the text together, and what you change on one side you see on the other.

The scope is the kind that sat beside every RTTY terminal unit before anything had a waterfall. The receive audio goes through two narrow filters, one on the mark tone and one on the space tone. The mark filter drives the scope sideways and the space filter drives it up and down, so a signal shifting between the two tones draws a cross. You tune for the cross.

Drag the panel narrower than about 640 pixels and the two columns fold into one, scope on top, so it still works on a phone or squeezed into a corner of the screen.

**It decodes RTTY into text.** That is the Decode pane, and [Decoding the text](#decoding-the-text) is all of it. The decoder has no Mark, Shift, Speed or Rev of its own: it uses the ones in the Tune column beside it, so getting the cross upright is the whole of putting the decoder on the signal. **Sending is not built** — the Send box is there so you can see where it will go, and [Sending](#sending) says why it is empty.

Nothing here transmits. It does change things on the receiver — the mode, the IF filter and, after **Auto**, the dial — all of them so that the figure can be believed, and the first two put back when you close it. [What the tuner changes on your radio](#what-the-tuner-changes-on-your-radio) is the whole of that, and both of the automatic ones can be switched off on the Settings page.

It will also put the radio's own **RTTY MARK FREQUENCY** and **SHIFT FREQUENCY** menu in step with what you choose, so its built-in decoder does not have to be set twice ([Mark, Shift, Speed and Rev](#mark-shift-speed-and-rev)).

**You probably have a second decoder, in the radio.** The supported Yaesu radios decode RTTY themselves, onto their own screen, with no PC involved — your radio's manual will say where. That is worth having as well as this one, and not only as a spare: when the two agree you can believe the copy, and when they disagree you are looking at a marginal signal and should trust neither very far. What the browser gives you is the figure and the text together in front of you, instead of leaning over to read the radio's display. PC software such as MMTTY or fldigi is tuned in exactly the same way.

The scope and the decoder are both shared with my Icom app, so the two draw an identical figure and read identical text from identical audio. What differs is only where the audio comes from, and what the radio does with its filter.

It uses the same capture device as the CW Reader: set the **RX device** to the radio's USB codec under Settings → Remote Audio ([Remote Audio](settings.md#remote-audio)). Remote Audio itself does not need to be switched on. The device is held open only while something is using it, and let go a couple of seconds after the last thing stops. The CW Reader, the RTTY figure and the RTTY decoder can all run at once.

The panel closes itself if MAIN leaves the modes it works in and stays out for two seconds, which is what happens when you change mode yourself while it is open. It stays open in RTTY-L, RTTY-U, the DATA modes, PSK, LSB and USB, because in the DATA modes and SSB the tones come from your RTTY software. A screen reader hears "RTTY tuner closed, mode is now ...". Nothing opens on its own: moving to CW does not open the CW Reader. **Closing the panel does not stop the decoder** — it keeps running on the server, and the text is still there when you open it again.

**Size, tones only and its own window.** Drag the tuner's bottom-right corner to make it bigger or smaller; the scope stays square and fills the space, and the size is remembered. Once **Mark** is set, the **Tones only** button in the title bar hides the settings, the buttons, the status lines and the whole decode-and-send column, leaving just the scope, so the panel can be made very small. Press it again to bring them back. The **↗** button opens the tuner in a window of its own, which you can put on a second monitor ([Pop-out windows](main-panel.md#pop-out-windows)). That window doesn't close when the mode changes. It says it is paused, lets go of the audio, and starts again when you go back to RTTY, DATA, LSB or USB.

The tuner can be open in more than one place at once, for example the main page and a pop-out window, or a PC and a tablet. Closing it in one leaves it running in the others, and the audio is let go only when the last one closes.

## Reading the figure

![RTTY Tuner on a real off-air RTTY signal in RTTY-L on 80 m: a clean cross, mark across and space up, with Mark 2125 Space 2295 Hz, M -31, S -34, in -25 dBFS](../pictures/RTTY-Tuner.png)

That is a real RTTY station on 80 m, received on my FTdx101MP in RTTY-L. The two arms are about the same size: mark is at -31 dBFS and space at -34, only 3 dB apart. **Equal arms are what tell you it is RTTY.** A steady carrier in the mark filter draws a bright, convincing line too, but only one, and its space level stays far below its mark level however long you watch.

| What you see | What it means |
|---|---|
| A clean cross, each arm a thin ellipse | On tune. Mark draws the line across, space the line up. |
| The arms lean towards each other and open into fat ellipses | Off tune. Each tone is getting into both filters. Tune until they close up. |
| One arm right, the other a blob or missing | The shift is wrong, **Rev** is wrong, or the station is idling on one tone. |
| A dim, fuzzy ball in the middle | Noise. Nothing is landing in the tone filters. |

The figure grows to fill the face whatever the signal level. So that plain noise does not look as solid as a signal, the trace is drawn dim whenever little of the audio is landing in the two filters.

On tune, mark lies flat and space stands upright at the same dial setting. Until v2.5.4 each arm leaned about 4 degrees even on tune, so straightening mark and then space could put the dial in two places about 50 Hz apart (Bruce VK2RT found it on an FTdx101D). The filters are now shaped so the other tone no longer tilts them.

Under the scope, a line gives the two filter frequencies and three levels in dBFS: mark filter (**M**), space filter (**S**) and everything the receiver is passing (**in**). The line under that says in words which of the cases above you are looking at.

## Mark, Shift, Speed and Rev

Four controls, and for ordinary amateur RTTY you will not touch any of them. If you would rather not set them by hand at all, **Auto** will work all four out from the signal ([Auto: working out what you are listening to](#auto-working-out-what-you-are-listening-to)).

- **Mark** is the mark tone in the receive audio. In the radio's RTTY-L and RTTY-U that is the radio's own MARK FREQUENCY setting, **2125 Hz** unless you have changed it. In DATA-L it is whatever your RTTY software uses: many operators run **1415 Hz**, which puts the two tones in the middle of the SSB passband.
- **Shift** is the station's shift. Amateur RTTY is **170 Hz**; 200, 425, 450 and 850 are there for everything else. 450 is the shift of the German weather service broadcasts (DDK9 on 10.1008 MHz, among others), which run all day and are the easiest real RTTY to find when the amateur bands are quiet.
- **Speed** is how fast the station is sending. **45.45 baud** is amateur RTTY; **50** is most European weather and commercial traffic, with **75** and **100** on faster circuits. The figure does not use it — two narrow filters listening for two tones do not care how fast they are being keyed, and the cross draws just as cleanly on a 75-baud utility station. It is what the decoder works from, and what **Auto** measures.
- **Rev** puts the space filter below mark instead of above it. It is for when **the other station** is sending reversed; leave it unticked otherwise. The radio's own RTTY-L / RTTY-U setting is followed for you, so a change of mode needs nothing here. A station sending reversed does not land its tones in different places from one sending normally — that is what Rev is for, and it is the one case the mode cannot tell you about.

> **A figure in a box labelled "measured"** is one **Auto** worked out that is on no list — 452 Hz rather than 450, or 56.9 baud on a press circuit. It is used exactly as a standard one is. There is nothing to correct; it is what the station is actually doing, and rounding it to a familiar number would be the error.

In every mode the space filter goes above mark, at 2125 and 2295 Hz unless you change **Mark**:

- **RTTY-L:** I measured this on my FTdx101MP. The dial sits on the mark tone, and a signal below the dial comes out higher in the audio.
- **RTTY-U:** I measured this too. The two tones come out at the same 2125 and 2295 Hz, so the cross is the same as in RTTY-L. But the dial is still on the upper tone, which on the air is the station's mark, and the radio's own decoder reads it reversed. Use RTTY-L for amateur RTTY.
- **DATA-L, DATA-U and anything else:** that is AFSK, where your RTTY software makes the tones, and space above mark is the usual default in RTTY software.

These settings are remembered in the browser. In **DATA-L**, click-to-tune on the spectrum uses them as well, to put a clicked signal's tones where your software is listening ([Spectrum Display](spectrum.md#spectrum-display)). So set **Mark** to your software's mark tone even if you never use the tuner.

### Keeping the radio in step, and the **From radio** button

**In RTTY, Mark and Shift are kept in step with the radio both ways round.**

*Radio to tuner:* while the tuner is open it re-reads the radio's **MARK FREQUENCY** and **SHIFT FREQUENCY** menu items every four seconds, so changing the shift on the radio changes the tuner with it and the two never quietly disagree. There is no CAT message for a menu change, so re-reading is the only way to notice; it costs two short reads every four seconds, and only while the tuner is open.

*Tuner to radio:* change Mark or Shift here and the radio's menu changes with you, so its built-in decoder does not have to be set a second time by hand. The menu is a short list of fixed choices rather than a pair of numbers, so some of what the tuner offers has nowhere to go:

| | The radio's menu has | The tuner also offers |
|---|---|---|
| **Mark** | 1275 and 2125 Hz | anything you type, and anything **Auto** measures |
| **Shift** | 170, 200, 425 and 850 Hz | **450**, and anything **Auto** measures |

Pick one the radio does not have and the tuner uses it, the radio keeps its own setting, and the status line tells you which of the two it could set — *"Radio set to mark 2125 Hz; it has no shift 450 Hz."* Nothing is lost by this: the figure is two filters and the decoding is arithmetic, and neither goes anywhere near that menu. The only thing that cannot be told about a 450 Hz station is the radio's *built-in* decoder, and nothing here depends on it. **Rev writes nothing**, because it is a statement about the station you are listening to and the radio has no setting for it.

**It follows, but it does not argue.** The moment you type your own Mark or Shift, the tuner stops replacing it and leaves your figure alone — for the rest of the session and across a page reload. That matters more than it sounds. The radio's menu describes the radio's own decoder, and it is routinely the wrong description of what you are listening to: a utility station on 425 Hz shift while the menu still says 170 is the ordinary case, not an exotic one, and a tuner that dragged you back to 170 every four seconds would be useless for exactly the signals this scope is best at.

**From radio** is how you hand control back. Press it and the tuner takes the radio's numbers again, and goes on following from there. (Typing a figure of your own is not undone by this — it is written to the radio, but the *following* stops until you press the button.) It tells you what it read, and says so when the two already match. It is also the only way to read the menu in an AFSK mode, where nothing is synced for you.

Two things about the reading itself are worth knowing:

- **It only describes FSK.** Those menu items belong to the radio's own RTTY mode. If you are running AFSK — DATA-L, DATA-U, PSK, LSB or USB, with MMTTY or fldigi making the tones — the radio's menu has nothing to do with what is arriving, which is why nothing is synced automatically in those modes and **nothing is written to the radio there either**. Those items also govern how the radio *transmits* RTTY, and a receive-side tuning aid has no business changing that on behalf of someone who is not using it. Pressing the button there is not refused: it reports the radio's values along with a note that you are not in FSK, and leaves the decision to you.
- **Rev is not read from the radio**, and that is deliberate. The obvious candidate, **POLARITY RX**, is about the radio's own decoder rather than about the station, and which way up a received signal arrives depends on the mode, which the tuner already follows. If you have POLARITY RX set to REV on the radio, that is the one case where ticking **Rev** matches it.

## Auto: working out what you are listening to

Press **Auto** and the tuner listens for about four seconds, then fills in all four settings from the signal itself — the two tones, the shift between them, which way round they are, and the speed. It is the quickest way onto an unfamiliar station, and it is the only practical way onto one whose parameters you have no way of knowing, which outside the amateur bands is most of them.

It needs the signal tuned in well enough that both tones are inside the receiver's audio, and not much better than that. It does **not** need a signal strong enough to read: it is measuring the timing of the keying, not copying the text, so a station too weak and ragged for a decoder is usually still well within its reach.

**If it cannot make sense of what it hears, it says so and changes nothing.** That is deliberate, and it is the behaviour to rely on: you press Auto exactly when you cannot tell what you are listening to, which is when a confident-looking wrong answer would do the most harm — it would overwrite the settings you had and leave you nothing to go back to. So pressing it on an empty band, on SSB, or on a data mode that is not RTTY costs you nothing but the four seconds.

There are four different kinds of answer, and the status line distinguishes them because they call for different things:

| What it says | What to do |
|---|---|
| It could not make sense of it | Nothing was changed. Tune the signal in better, narrow the IF, and try again. If it keeps refusing, what you are hearing is probably not RTTY — PSK and the FT modes will never satisfy it. |
| It says **only one of the two tones was in range** | Nothing was changed. You are tuned so far off that one tone has fallen outside the audio the measurement works in, so there is no pair to measure. If it moved the dial towards the signal, press **Auto** again and it will measure it properly; otherwise tune closer first. |
| It gives you figures, and adds that **which tone is mark is a guess** | The speed and both tones are measured; only which of the two is mark is uncertain. Try it, and if the text does not come out, tick **Rev**. |
| It gives you figures with no warning | Use them. |

> **How it does it, for the curious.** Every RTTY character ends with a stop element one and a half bits long, and that element is always mark. So runs of *space* are always a whole number of bits and runs of mark never quite are — and that one asymmetry gives up both answers at once. Measuring which yardstick divides the space runs most exactly gives the speed, to about a percent; whether the tones have to be swapped to make that work gives which one is mark. A station that sends a one-bit stop element instead is still measured correctly for speed, but the asymmetry it leans on is then simply absent, and that is the case where it warns you about mark.

> **Why one tone out of range gets its own answer.** It is the one failure that does not look like one. With both tones present, a signal Auto cannot read gives a low score and is refused. With only one tone present, it measures that tone against the loudest thing left beside it — which is a piece of the same tone's own skirt — and the keying in it fits a speed beautifully, so the answer comes back *confident* and wrong: on the bench a true 450 Hz shift at 50 baud was reported as 115 Hz at 100 baud, and scored 0.92 out of 1. It no longer writes anything at all in this case, and says which case it is, because the dial correction it makes from the tone it can hear is usually enough that a second press gets it right.

Auto measures rather than choosing from a list, so a station on no standard shift or speed is reported as it is, shown in the box labelled *measured*, and used that way. It will also tick or untick **Rev** for you, and when it does, its message says so in a sentence of its own. If Auto ticks Rev on your own signal, check the Rev setting in the program you send with. It does **not** write the mark or shift to the radio's own RTTY menu, as typing them does ([Mark, Shift, Speed and Rev](#mark-shift-speed-and-rev)): the radio transmits FSK on that shift, so a 425 written for a utility station you were listening to would go out on your next contest call. Type the shift if you want the radio's own decoder on it, and **From radio** puts the tuner back on the menu's figures. Up to v2.5.3 Auto did write them.

**And when it is sure of what it heard, it tunes the signal in.** The dial moves so that the mark tone arrives on the tuner's **Mark** — 2125 Hz unless you have changed it — and the status line says which way it went and by how much: *"Moved the dial 66 Hz down to put the mark on 2125 Hz - it was arriving at 2191 Hz."* The figure then redraws upright, because the signal is now where the filters are.

This is the most useful thing Auto does, and it is not only about saving you the tuning. A signal sitting off-centre in the receiver's filter arrives with one tone quieter than the other, and the speed cannot be measured from keying whose two halves are unequal — which is why a badly tuned station can give a steady, correct shift and a different speed on every press. Putting the signal in the middle of the filter fixes the figure, the speed and anything decoding it, all at once.

What it will not do: move the mark further than your **IF filter is wide**, and never less than **500 Hz** whatever the filter is set to — beyond the passband it is more likely a different station than a mistuning. It will not move at all unless it is sure, or if the answer is within about 25 Hz, which is the limit of what it can measure; move while you are transmitting; or move the dial in **LSB, USB, PSK or the DATA modes**, where your own RTTY software is making the tones and has its own tuning indicator. The exception is a DATA mode the tuner itself is holding the radio in (**MODE** on RTTY Contest, or **RTTY mode** in Settings with *Set RTTY mode when the tuner starts* ticked): there Auto moves the dial so the mark lands on the tuner's **Mark**, the same place a click puts it, so set the Mark to match your RTTY software (1415 for MMTTY). If the mark is already within 25 Hz of it, the dial and the Mark are left alone. That came in v2.5.4. Turn it off altogether with *Auto also tunes the signal in* on the Settings page.

## Your first session, step by step

1. **Set the audio device first.** The tuner uses the Remote Audio **RX device** on the Settings page, which is the same one the CW Reader uses — on a USB-connected radio that is the radio's own USB codec ([Remote Audio](settings.md#remote-audio)). If the CW Reader works, so will this.
2. **Tune roughly onto a signal.** RTTY lives just below the FT8 frequencies on most bands — 14.080–14.099 on 20 m is the usual hunting ground. You do not have to put the radio in RTTY first: if you are in CW, AM or FM, pressing **RTTY Tune** does it for you and puts your mode back when you close the panel ([What the tuner changes on your radio](#what-the-tuner-changes-on-your-radio)).
3. **The filter looks after itself, within reason.** The tuner opens the IF if it is too narrow for the shift you are set to, but it will not narrow a wide one — a 2.4 kHz SSB filter puts half the band into the tuner at once and the figure will never settle, so if you are in SSB or DATA, narrow it yourself ([IF Width, Audio Filter, IF Shift, and AF Gain](receive-transmit.md#if-width-audio-filter-if-shift-and-af-gain)).
4. **Press RTTY Tune.** The figure starts drawing within a second or so.
5. **If you do not know the station's shift or speed, press Auto** and let it work them out ([Auto: working out what you are listening to](#auto-working-out-what-you-are-listening-to)). On amateur RTTY you can skip this — the defaults are already right.
6. **Tune slowly** — 10 Hz steps are about right — until the cross stands upright. On a strong signal this is unmistakable; on a weak one, aim for the most upright you can get and the most equal arm lengths. If you pressed **Auto** and it was sure, this is already done: it moves the dial itself and tells you it has.
7. **Press Start in the Decode pane** and read the text ([Decoding the text](#decoding-the-text)). You can do this at any point — before tuning, even — but it has the best chance once the cross is upright.
8. **Close the panel when you are done.** Your mode and filter go back, and the audio device is let go a couple of seconds later.

The panel can be dragged by its title bar, like the others.

## Decoding the text

The **Decode** pane prints what the software is making of the two tones. Press **Start** and the text begins to arrive; press **Stop** and it stops. It keeps running while the panel is closed, so shutting the panel and opening it again does not lose the copy, and a second browser or a tablet sees the same text.

There is no Mark, Shift, Speed or Rev in the Decode pane, and that is deliberate. It uses the ones in the **Tune** column next to it. Get the cross upright, or press **Auto** and let it work them out ([Auto: working out what you are listening to](#auto-working-out-what-you-are-listening-to)), and the decoder is already listening in the right place. Change the radio's mode between **RTTY-L** and **RTTY-U** and it follows that too, with nothing for you to press. One set of settings is one thing to get right, instead of two that can disagree.

![The RTTY panel decoding real off-air contest exchanges in RTTY-L through a 400 Hz IF filter, with Mark 2131 Space 2301 Hz, M -28, S -26, in -23 dBFS and a clean cross](../pictures/RTTY-Tuner-400Hz-IF.png)

That is real copy off the air on my FTdx101MP in RTTY-L, with the radio's IF filter at 400 Hz. The cross is clean and the two arms are within 2 dB of each other, so both tones are well inside the filter. The odd wrong letter is ordinary RTTY in a crowded band, not the filter.

The counters beside the text are worth a glance when nothing is arriving. **Activity** is how much of the audio is landing in the two tone filters; **characters** is how many it has tried to assemble; and **framing errors** is how many of those did not have their stop element where a character of that speed should have put it. Text with a low error count is good copy. A lot of characters and a lot of errors together means it is being fed something that is nearly right — the commonest causes are the wrong speed, or **Rev** the wrong way round. Nothing arriving at all, with activity near zero, is an audio or tuning problem rather than a decoding one.

## Sending

The **Send** box is in the panel, and it does nothing. It is disabled, and it is there so that the shape of the panel is the shape it will keep.

Receive came first on purpose. RTTY transmit needs more than a text box — AFSK through the radio's data input or FSK keying, the right data mode, drive level, and a PTT path — and each of those is a way to put a badly set-up signal on the air. There is a working decoder here now, which is useful on its own, so it ships on its own.

## Contest Mode: the tuner on its own

If you are contesting you almost certainly have a decoder already — MMTTY,
2Tone, or the one built into your logger — and the thing those cannot draw is
the crossed figure. **RTTY Contest Mode**, on the Settings page under **RTTY
Tuner**, trims the panel to just that.

- **The decode and send panes go**, leaving the figure and its controls.
- **The hint under the figure goes.** It is there to teach you the picture, and
  by the time you are contesting with it you have learnt it.
- **The panel stops changing size.** The two lines under the figure are the
  readouts and the status line, and their text changes length as the tuner
  reports — *"Stopped."* one moment, *"Mark 2125, shift 450"* the next. Each
  change used to reflow the panel and shift the scope under the mouse that was
  tuning it. In Contest Mode both lines keep two lines' worth of height
  whatever they say.

Everything else is unchanged: **Tones only** still shrinks it to the figure
alone, and the panel still pops out into a window of its own
([Pop-out windows](main-panel.md#pop-out-windows)) at whatever size you leave it. The same switch,
under the same name, is in Icom Web Control.

## What the tuner changes on your radio

Three things, and two of them are put back. Both of the automatic ones can be switched off on the Settings page under **RTTY Tuner**.

**The mode.** Open the tuner and the radio goes to your RTTY mode — RTTY-L, RTTY-U, DATA-L or DATA-U, set in Settings or on the MODE list of RTTY Contest ([RTTY Contest](rtty-contest.md)) — from any other mode, the other sideband included, and your mode comes back when you close it. While the tuner is open it holds that kind of mode: move the radio to CW or USB and it goes back, but a change to the other sideband (RTTY-U for RTTY-L, DATA-U for DATA-L) is left as you set it. Turn **Set RTTY mode when the tuner starts** off in Settings to have the mode left entirely to you.

**The mode won't change while the tuner is open.** That is the tuner holding it. A box beside the mode buttons says so: *The RTTY tuner is open, so the mode stays in RTTY-L. Close the tuner to change mode.* It shows on every page with mode buttons, so you see it even when the tuner is open in another window. To keep the tuner open and choose the mode yourself, switch off **RTTY tuner sets and holds the mode** in [Quick settings](settings.md#quick-settings).

The reason it does this rather than just warning you is worth knowing: the tuner opens on whatever the radio was last doing, and what the radio was last doing is often CW with a 250 Hz filter. A passband that narrow cannot carry a 170 Hz shift's keying sidebands, let alone a 450 Hz shift's — and the figure then draws a perfectly convincing ellipse out of one tone and the skirt of the other, which looks exactly like a correctly tuned signal. **A tuning indicator that lies is worse than none**, so the conditions it needs are set rather than hoped for.

**The IF filter**, and only ever wider. A width you set by hand in your RTTY mode is kept instead, for that band, and left as it is when the tuner closes, until you press **AUTO** beside WIDTH ([RTTY Contest](rtty-contest.md)). Changing to RTTY brings your own stored RTTY filter width with it, which is better evidence about your band than any formula, and it is touched only if it is too narrow to have carried the shift you are set to. Narrowing is left to you: a narrow filter is how you dig a signal out of a crowded band, and only you know the band.

> **Where the filter sits.** In RTTY-L the FTdx101MP centres its IF filter on the middle of the tone pair **its own RTTY menu** expects: MARK FREQUENCY plus half the SHIFT FREQUENCY. With the usual 2125 Hz and 170 Hz that is about 2210 Hz. It does not follow the tuner's **Mark** box, only the radio's menu. I proved that on 2026-10-13 on a real station, with the dial left alone: with the menu at 2125/170 the pair around 2208 Hz came through and a pair around 1485 Hz was more than 20 dB down. Changing only the menu to 1275/425 swapped them round.
>
> That is why keeping the radio's menu in step with **Mark** and **Shift** matters ([Mark, Shift, Speed and Rev](#mark-shift-speed-and-rev)). When the two agree, the tones sit evenly either side of the middle of the filter. The width the tuner asks for is then the shift plus twice the baud rate for the keying sidebands: about **260 Hz** for 170 Hz shift at 45.45 baud, **550 Hz** for 450 Hz at 50 baud, and **950 Hz** for 850 Hz at 50 baud. A 400 Hz filter is comfortably wide enough for amateur RTTY, as the picture in [Decoding the text](#decoding-the-text) shows. If the menu and the tuner disagree, the tones sit off to one side, and the tuner asks for more, because it works the width out from where the radio has really put the filter.
>
> In RTTY-U I have assumed the filter sits the mirror-image way, at the menu mark minus half the shift, and I have not measured it. Outside RTTY (DATA-L, DATA-U, USB and LSB) there is no RTTY menu. There the FTdx101MP's passband sat at about 1485 Hz in my measurements, and it moved one for one with IF SHIFT. That IF SHIFT moves the RTTY filter in the same way is assumed too.
>
> If even the widest filter cannot reach both tones, the status line says so and asks you to move the dial, which is the only thing that can fix it. My Icom app follows the same rule, because the IC-7300 also centres its RTTY filter on its own menu.

**The dial**, after **Auto**, and only when it is sure of what it heard. [Auto: working out what you are listening to](#auto-working-out-what-you-are-listening-to) has the limits: never further than your IF filter is wide, never less than 500 Hz, never in an AFSK mode and never while transmitting. It always says what it moved and by how much. This one is not put back, because it is a correction rather than a borrowing — you asked it to tune the signal in.

## Troubleshooting

| Symptom | What to try |
|---|---|
| Status says the radio audio could not be opened | Set the Remote Audio **RX device** to the radio's USB codec in Settings ([Remote Audio](settings.md#remote-audio)). The tuner uses the same device as the CW Reader. |
| Only ever a fuzzy ball, even on a strong signal | Check that **Mark** and **Shift** match the signal and that the mode is right. A 3 kHz SSB filter passes plenty of noise; a narrower RTTY filter on the radio gives a cleaner cross. |
| Both arms there but they swap over | That is harmless: the picture is the same either way round. |
| A perfect cross but the radio's decoder prints rubbish | Check the mode. In RTTY-U the radio decodes amateur RTTY reversed; switch to **RTTY-L** at the same dial frequency. **Rev** does not help: it only moves the tuner's filter, and it will break the cross. |
| The cross broke when I changed between RTTY-U and RTTY-L | Untick **Rev**. Before this was fixed, RTTY-U needed Rev to draw a cross. |
| The cross is upright but the Decode pane prints nothing | Check **Speed** — 45.45 for amateur RTTY, 50 for most weather and commercial traffic — and press **Auto** if you do not know it. A lot of characters with a lot of framing errors means nearly-right settings; nothing at all, with activity near zero, means the audio is not arriving. |
| The text comes out as runs of the same wrong letter | **Rev** is the wrong way round for this station. Tick it, or untick it. |
| **Auto** keeps saying it cannot make sense of it | It needs both tones inside the receiver's audio. Tune closer, and narrow the IF if it is wide open. If it refuses on everything, what you are listening to is probably not RTTY. |
| **Auto** says the filter cannot carry the signal | Move the dial rather than widening further — see the note in [What the tuner changes on your radio](#what-the-tuner-changes-on-your-radio). The tones are sitting too far from the middle of the passband for any width to reach both. |
