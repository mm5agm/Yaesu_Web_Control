# Keyboard shortcuts

Press **?** (**Shift+/**) or **h** on the main control panel to open an in-app dialog that lists every live shortcut. The same table is summarised below. A keyboard-icon button in the top bar (tooltip: *Keyboard shortcuts (?)*) opens that dialog as well.

While the help dialog is open, **↑ / ↓** (and Page Up / Page Down) scroll the list — they do not tune or IF-shift. The Spectrum / Scope section shows a two-column table (SDR vs Radio Scope) and highlights which target **z / w / s** currently drive; press **t** there (or the top-bar **Keys → SDR** / **Keys → Scope** button) to switch — the button flashes briefly so the change is easy to see.

Shortcuts apply on the **Index** (main control) page. They are **ignored while typing** in a text field, select box, the CW Send line, a DX Watch input, memory prompts, or while the on-screen frequency keypad is open. Browser chords such as **Ctrl/⌘+F** (find) are never captured. Some OS or GPU overlays can still steal keys (especially Ctrl chords); YWC therefore avoids Ctrl for primary shortcuts.

**Active VFO.** Most shortcuts act on the active / operating VFO (MAIN/SUB on dual-receiver radios, or the RX selector on single-receiver radios). **g** opens frequency entry for that VFO.

## Global navigation shortcuts

| Key | Action |
|---|---|
| **?** (**Shift+/**) / **h** | Open / close the keyboard shortcuts help dialog |
| **Esc** | Close the help dialog; also closes other panels (frequency keypad, Memories, …) and exits full-screen |
| **g** | Open the on-screen frequency keypad for the active VFO |
| **j** / **←** | Frequency step down (100 Hz) |
| **i** / **→** | Frequency step up (100 Hz) |
| **Shift** + j/i/←/→ | Step ×10 (1 kHz) |
| **Alt** + j/i/←/→ | Step ×100 (10 kHz) |
| **[** / **]** | Step 1 Hz |
| **Shift** + **[** / **]** | Step 50 Hz |
| **Shift+Alt** + **j** / **i** | Jump to the previous / next DX spot on the spectrum overlay |
| **m** | Open / focus the Memories panel |
| **n** | Toggle active VFO (A ↔ B) |
| **N** | Copy VFO A → B (A = B) |
| **b** / **B** | Previous / next amateur band |
| **x** | Show / hide the VFO B panel |
| **y** | Show / hide the S-meter history strip |
| **f** / **F** | Enter full-screen mode |
| **D** | Toggle the DX Spots list |
| **@** | Open the DX Watch dialog |
| **R** | Show / scroll to the Radio Display panel (when configured) |
| **r** | Start / stop Remote Audio |

**Arrow keys and the frequency display.** When a VFO frequency display has keyboard focus, **← → ↑ ↓** and **PageUp/PageDown** keep their digit-editing behaviour (see [Frequency display — digit editing](#frequency-display--digit-editing)). Global tune / IF-shift shortcuts do not override that focused editor. Left/Right also stay with the band button group when that group has focus.

## Mode and passband

| Key | Action |
|---|---|
| **l** | LSB |
| **u** | USB |
| **c** | CW-U |
| **C** or **Alt+c** | CW-L |
| **a** | AM |
| **A** or **Alt+a** | AM-N |
| **q** | FM |
| **Q** or **Alt+q** | FM-N |
| **d** | DATA-U |
| **Alt+d** | DATA-L |
| **p** | Narrow IF width (previous step in the dropdown) |
| **P** | Widen IF width (next step) |
| **/** (unshifted) | Restore default IF width |
| **↑** / **↓** | IF Shift ±20 Hz (when the frequency display is not focused) |
| **Shift** + ↑/↓ | IF Shift ±100 Hz |

FM uses **q** (not **f**) so full-screen can keep the existing **f** / **F** binding. Modes that are not in the radio's mode list are announced as unavailable.

## Spectrum, Radio Scope, and remote audio (conditional)

**Display target.** The span / range / hold keys (**z**, **w**, **s**, and friends) act on either the **SDR spectrum** panel or the **Radio Scope** CAT controls — whichever is the current target. Press **t** (or the top-bar **Keys → SDR** / **Keys → Scope** button) to switch. The choice is remembered in the browser. If only one of the two is available, that one is used automatically (for example Radio Scope on a CAT-only host, or SDR when the radio has no CAT scope).

| Key | Action | When |
|---|---|---|
| **t** | Toggle z/w/s target between SDR spectrum and Radio Scope | Both available |
| **z** / **Z** | Zoom in / out (narrower / wider span) | Active display target |
| **Alt+z** / **Alt+Z** | Jump to narrowest / widest span | Active display target |
| **<** / **>** (**Shift+,** / **Shift+.**) | Wider / narrower span | Active display target |
| **w** / **W** | SDR: vertical range −/+ 1 dB. Radio Scope: smaller / larger spectrum pane (L → N → S) | Active display target |
| **Alt+w** / **Alt+W** | SDR: range −/+ 10 dB. Radio Scope: smallest / largest pane | Active display target |
| **o** / **O** | Radio Scope reference level −/+ 1 dB | Radio Scope target |
| **Alt+o** / **Alt+O** | Radio Scope reference level −/+ 10 dB | Radio Scope target |
| **s** | Toggle Hold (freeze / live) | Active display target |
| **S** | SDR: reset range to 60 dB. Radio Scope: reset reference level to 0 dB | Active display target |
| **v** / **V** | Remote Audio RX gain −/+ | Remote Audio controls present |
| **Shift+M** | Mute / unmute Remote Audio RX | Remote Audio controls present |

The optional **TX keyboard shortcut** in Settings (often Space) is unchanged — mute no longer uses Space. With Caps Lock on, bare **m** still opens Memories; mute stays **Shift+M**.

## Frequency display — digit editing

Every VFO frequency display is a "digit-pickable" control. You select a digit (it highlights yellow), then step it up or down. Three input methods reach the same set of actions, so pick whichever suits you:

| Input | Action | What happens |
|---|---|---|
| **Click** a digit | Select | That digit highlights yellow. The next step / arrow / button action acts on it, and that digit also becomes the spectrum mouse-wheel tuning step for this VFO ([Spectrum Display](spectrum.md#spectrum-display)). |
| **Mouse wheel** over a digit | Select + step | Wheels up = +1, wheels down = −1 on the digit under the cursor. |
| **Tab** into the freq display | Focus the display | A blue outline appears around the whole display. Now the keyboard keys below act on it. |
| **ArrowUp** / **ArrowDown** | Step selected digit by ±1 | If no digit is currently highlighted, the first press just highlights the kHz digit (4th from the right) — a second press then steps it. This avoids accidentally changing a digit you can't see is selected. |
| **PageUp** / **PageDown** | Step selected digit by ±10 | Carries propagate up — "9 + 1" rolls over into the next digit left. |
| **ArrowLeft** / **ArrowRight** | Move the selection cursor | Highlights the digit to the left / right. Does not change the frequency. |
| **Home** | Jump to the most-significant digit | Selection moves to the **leftmost** digit (tens of MHz). |
| **End** | Jump to the least-significant digit | Selection moves to the **rightmost** digit (Hz). |
| **▲ / ▼** buttons | Step the selected digit by ±1 | Only visible if Settings → Accessibility → **Show frequency up/down arrow buttons** is on. A click does the same as one ArrowUp / ArrowDown. If no digit is selected, the first click auto-selects the kHz digit and steps it in one go (buttons are a deliberate action — unlike the keyboard, they don't need a "show me the cursor" first press). **Press and hold to repeat** the same step every 500 ms until released — mouse, touch, and keyboard (Enter/Space) all work. |
| Click anywhere outside the display + arrow buttons | Deselect | The selection is cleared; the next ArrowUp will start over with the "first press picks the kHz digit" behaviour. |

A few extra notes:

- **Click-tuned changes are throttled** — live CAT updates are sent while you step; a trailing settle send runs after you pause (~250 ms).
- **Selection persists** across polling cycles — you can press ArrowUp repeatedly and the selection stays on the same digit. The radio's confirmation of one step doesn't blow your selection away.
- **The selected digit highlights yellow** when an actual digit is selected. The whole display also gains a blue focus ring when it has keyboard focus (e.g. you tabbed into it).

## Frequency keypad and other existing keys

| Key / Action | Result |
|---|---|
| Mouse wheel (on spectrum) | Tune that panel's VFO by the current tuning step (1 kHz until you change it — see [Spectrum Display](spectrum.md#spectrum-display)) |
| Right-click (on spectrum) | Open the tuning-step menu, 1 Hz to 10 MHz, current step ticked |
| Click on spectrum | Tune that panel's VFO to the clicked frequency |
| **Tab** (in band buttons) | Move focus into the band button group |
| **← / →** (in band buttons) | Move to the previous/next band and switch immediately |
| Numeric entry button next to MHz | Open the on-screen frequency keyboard for that VFO |
| **0–9** (frequency keyboard open) | Type the digit at the cursor position |
| **← →** (frequency keyboard open) | Move the cursor left or right |
| **Backspace** (frequency keyboard open) | Clear the current digit and move cursor back |
| **Delete** (frequency keyboard open) | Clear all digits |
| **↵ Enter** (frequency keyboard open) | Send the entered frequency to the radio and close the keyboard |
| **Esc** (frequency keyboard open) | Close the keyboard without changing frequency |
| **Esc** (Memory panel open) | Close the Memory panel |

## Browser zoom

YWC is a web page, so it honours your browser's standard zoom keyboard shortcuts. This is the easiest way to make controls more readable on a high-resolution monitor or to fit more on a small tablet screen:

| Key | Result |
|---|---|
| **Ctrl + +** (Ctrl and plus / equals) | Zoom in — make the whole page larger |
| **Ctrl + −** (Ctrl and minus) | Zoom out — make the whole page smaller |
| **Ctrl + 0** (Ctrl and zero) | Reset to 100% — back to the default size |
| **Ctrl + mouse wheel** | Smooth zoom in or out (over the page anywhere except the spectrum, which uses the wheel for tuning) |

The browser remembers your zoom level per site, so once you've set it, every YWC session opens at that size until you change it. Worth setting once if the default text is too small (or too large) for you — and especially worth knowing about for partially-sighted operators who don't otherwise know browsers can do this.

As the page gets narrower the VFO panels rearrange themselves rather than overflow: around 150–175 % the AGC / IPO / NR / NB / Notch column moves down beneath the band buttons, and at 200 % and beyond VFO B stacks below VFO A. Everything stays inside its own panel at every zoom level (fixed in v2.5.2-pre4, [#157](https://github.com/mm5agm/Yaesu_Web_Control/issues/157)).

**Keeping the dialog and this section aligned.** The in-app **?** dialog is generated from the same shortcut registry as the dispatcher (`wwwroot/js/ui/keyboard-shortcuts.js` → `SHORTCUT_HELP`). When adding or renaming a shortcut, update that registry and this [Keyboard shortcuts](#) table in the same change.
