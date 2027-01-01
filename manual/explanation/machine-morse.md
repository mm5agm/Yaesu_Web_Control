# Machines reading Morse

## If CW is new to you

The panel uses a handful of words that are second nature on the CW bands and mean nothing off them. None of it is hard, but the controls make a great deal more sense once you know what they refer to.

| Word | What it means here |
|---|---|
| **Pitch** | The note a CW signal comes out as. A receiver does not reproduce a Morse carrier — it beats against it to make an audible tone, and the tone you get depends on exactly where you tune. Pitch is the note you have asked for, set in the CW Keyer panel ([CW Keyer Panel](../reference/receive-transmit.md#cw-keyer-panel)), 300–1050 Hz. Pick one, learn it, and leave it alone: 600–700 Hz suits most ears, and a lower pitch tires you less over a long session. It is also the note the reader listens for — so every station you want to copy has to be tuned onto it. |
| **Zero beat / on pitch** | Tuned so the station sings at exactly your pitch. **ZIN** does it in one click ([CW Keyer Panel](../reference/receive-transmit.md#cw-keyer-panel)); so does clicking the signal on the spectrum display ([Spectrum Display](../reference/spectrum.md#spectrum-display)). |
| **WPM** | Words per minute — the sending speed. As a rule of thumb, 12–18 is learner speed, 20–25 ordinary QSO speed, 30 and up contest speed. The reader reports the speed it has locked onto, which is a useful check on whether you are ready to answer. |
| **Break-in** | Whether the keyer actually puts you on the air. **Off** means the radio keys its own sidetone and transmits nothing — the practice setting. **Semi** transmits and drops back to receive after the Delay time. **Full** (also called QSK) lets you hear the band in the gaps between your own dots. |
| **CW-U / CW-L** | Which side of the signal the tone is taken from. Both copy the same station equally well and the reader is happy with either; the difference is which way the dial reads, and which side interference falls on. Stay on **CW-U** until you have a reason not to. Keyboard shortcut **c** ([Mode and passband](../reference/keyboard-shortcuts.md#mode-and-passband)). |
| **IF width** | How wide a slice of the band reaches the audio. SSB uses about 2.4 kHz; CW wants 250–500 Hz. A wide filter on a busy CW band puts half a dozen stations into the decoder at once, and it will read none of them. |
| **Roofing filter** | A second, earlier filter, in the radio's hardware rather than its DSP — 12 kHz, 3 kHz, 1.2 kHz, 600 Hz or 300 Hz, whichever of those you have fitted ([Roofing Filters](../reference/settings.md#roofing-filters)). The **narrower of the roofing filter and the IF width is the one doing the work**, so a 250 Hz IF width behind a 12 kHz roofing filter is still a 250 Hz passband as far as the decoder is concerned. Where it earns its keep is a crowded band: it throws the strong neighbours away before they ever reach the receiver's later stages, so a loud station a kilohertz away stops pumping the AGC on the weak one you are reading. **Reader Mode does not change it** — set 600 Hz or 300 Hz by hand when the band is busy. This is a Yaesu feature; my Icom app has no equivalent because the IC-7300 is a direct-sampling SDR with no roofing filters at all. |
| **APF** | Audio Peak Filter — a sharp resonance at the CW note, on top of the IF filter. It is exactly what the decoder wants. Some operators find the ringing tiring, so it can be switched off ([CW Reader Mode](../reference/settings.md#cw-reader-mode)). |
| **RST, 599, 5NN** | The signal report: readability 1–5, strength 1–9, tone 1–9. On CW almost everyone sends **599** regardless, and often abbreviates it to **5NN**, because `N` is a shortened `9`. The reader recognises both. |
| **DE, CQ, K, TU, 73, QRZ?** | The standard shorthand. `CQ` is a general call, `DE` means "from" and is followed by the caller's own callsign, `K` invites the other station to transmit, `TU` is thank you, `73` is best wishes and ends the contact, `QRZ?` asks who is calling. The reader tints these in the decoded text, so you can find the shape of a QSO at a glance. |

**The five things the reader needs, in the order they are usually the problem:**

1. **YWC can hear the radio.** The reader uses the same capture device as Remote Audio — set the **RX device** to the radio's USB codec in Settings ([Remote Audio](../reference/settings.md#remote-audio)). If it cannot open it, the status line says so in words.
2. **The radio is in CW.** Press **c**, or use the Mode dropdown.
3. **The station is on your pitch.** Not merely audible — on your pitch. This is the most common reason a perfectly readable signal prints nothing.
4. **The filter is narrow.** **Reader Mode** ([Reader Mode](../reference/cw-reader.md#reader-mode)) does this for you in one click.
5. **Your expectations are calibrated.** [What to expect from a machine reading Morse](#what-to-expect-from-a-machine-reading-morse) covers that, and it matters more than the other four.

## What to expect from a machine reading Morse

I want to be straight about this before describing the controls, because it is the thing that surprises people.

On a strong, clean, machine-sent signal the reader is close to perfect. On a marginal one it prints plausible-looking rubbish that looks exactly the same as good copy — the same confident letters, the same spacing. It has no way of knowing the difference, and neither has the screen. My own measurements have had it report full confidence on nearly six hundred characters of complete junk.

Two consequences are worth taking on board early:

- **The reader is an aid to your ears, not a replacement for them.** Operators who copy by ear use it to catch the callsign they missed. It is not a route to working CW without learning it, and if you try to run a QSO purely from the screen you will eventually send `TU 73` to a station that was calling somebody else.
- **Hand-sent Morse is much harder for it than machine-sent.** A good fist reads well; a poor one may not read at all even when a human copies it comfortably. That is the decoder's limit, not your receiver's.

That is why the **status line** under the text matters as much as the text. It tells you which of the two you are looking at:

| What it says | What it means |
|---|---|
| `signal` / `no signal` | Whether there is a keyed tone in the passband at all. |
| `nothing readable - the tone is breaking up, not keying` | Something is there but it is not Morse — QSB, splatter, a chopped-up signal. The reader deliberately prints nothing rather than guessing. |
| `nothing readable - more than one signal in the passband` | Two or more stations are inside your filter. Narrow it, or move. |
| `tone 612 Hz` / `pitch 600 Hz` | The note it is tracking, and the CW pitch you have the radio set to. |
| `off pitch - tune +120 Hz` | The signal is not on your pitch. Tune, or use **ZIN** in the CW Keyer panel. This is worth watching: a station that reads as very weak is often just sitting on the skirt of a narrow filter. |
| `filter 500 Hz` / `filter unknown` | The IF width the radio reported. Unknown means the reader is using a default search window rather than your passband — usually because the radio is in AM or FM. |
| `search +/-250 Hz` | How far either side of your pitch it will hunt for a tone. It is half the filter width, clamped to between 100 and 500 Hz — so widening a 2.4 kHz filter further will **not** widen the search, and narrowing below 200 Hz will not narrow it. |
| `22 wpm` | Only shown once it has genuinely locked onto the keying. If it is absent, it does not know. |
| `SNR 14 dB` | Signal-to-noise in the audio passband. |

All of this is about **FAST**, the reader's own decoder. The other one, **DEEP**, reads weaker signals but can be just as confidently wrong: see [FAST and DEEP](../reference/cw-reader.md#fast-and-deep).

Colour in the decoded text marks what *looks like* QSO traffic — procedural signals (`CQ`, `DE`, `73`), signal reports, and callsigns, with a callsign heard more than once shown brighter than one heard only once. Nothing is hidden and nothing is corrected: the colour is a hint about what the reader thinks it saw, laid over exactly what it decoded.

A reading that says `signal`, carries a `wpm` figure, shows an SNR in double figures and prints text you can make words out of is copy you can act on. Anything else, treat the text as a guess.
