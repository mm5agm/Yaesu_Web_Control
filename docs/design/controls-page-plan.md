# Controls page: a dial for a phone or tablet (YWC and IWC)

Colin chose this on 2026-12-30 over bought MIDI controllers and a home-made encoder box: it is free, and the mock-up felt responsive on a Samsung A7. Branch `feature/pocket-dial` in both apps.

The complete app stays at the usual address. `/controls` is a second, smaller page on the same address, with fewer and bigger controls. Both can be open together.

## Rules

- No transmit control on the page. A test lists the endpoints it may use.
- Nothing is sent unless the page and the radio are both connected.
- Only the newest value waits while a write is on its way, so a fast spin leaves no queue.
- When the radio refuses a change, the page goes back to what the radio says.
- Opening it does not change the PC's start-up page, and it is not in the Views list.

## Where the code is

- `core/js/controls-page/`: the page itself, shared by both apps.
- `wwwroot/js/ui/controls-yaesu.js` and `controls-icom.js`: each radio's bands, modes and widths.
- `Pages/Controls.cshtml` in each app.

## Stages

1. Dial, step, VFO, band, mode, volume, squelch, RF gain, width. Browser tests on the simulated radio.
2. Colin tries it on a tablet and a phone with a real radio: dial feel, speed, sizes, what is missing.
3. A link to it in Settings, website and pictures, then a pre-release.

## Known limits

- The app closes about 30 seconds after its last page goes, and a sleeping phone is dropped after 2 minutes. Leave a page open on the PC, or turn off the automatic close.
- A browser only lets a page keep the screen awake on an HTTPS address, so on plain HTTP the phone's own screen timeout applies.
