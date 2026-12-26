# Make your own CAT buttons

A CAT button sends CAT commands you choose to the radio, such as a set of filter, noise reduction and RF gain settings you use for one kind of operating. You can have up to 24, each with a name of your own, as Flrig has. *New in v2.5.8, as Bruce VK2RT asked.*

A button only sends its own commands. It cannot make the radio transmit or write over anything kept in the radio: commands that could do that are not allowed (below).

## Setting them up

1. Open **Settings**, the **Radio** tab, and open **CAT Buttons**.
2. On a row, type a name for the button, such as `RTTY 500`, and its commands beside it, each ending with a semicolon: `NR01;RF02;SH0010;`. The commands are the ones in your radio's CAT manual.
3. Press **Save CAT buttons** under the rows. This card has its own Save: the Save Settings button at the foot of the page does not save it.

Empty rows are left out, and the buttons close up when you save. A button needs a name and at least one command.

### Second commands

The last box on a row is optional. It holds a second set of commands, which the button sends instead of the first when you press it another way: **Shift+click**, a **right-click**, or a **long press** (a little over half a second) on a touch screen. One button can then switch something on and off, such as `NR01;` in the first box and `NR00;` in the second. A button that has second commands shows **⇧** after its name.

Second commands follow the same rules as the first: they can have lines for one band, and the same commands are not allowed. *New in v2.5.8.*

### Commands for one band

A line that starts with a band and a colon is sent only on that band, after the lines with no band:

```
NR01;RF02;
20m: FA014090000;
40m: FA007040000;
```

On 20 m this sends `NR01;RF02;FA014090000;`, and on 40 m `NR01;RF02;FA007040000;`. The band is the one VFO A is on when you press the button. A button with a line for that band is lit, so the one for the band you are on stands out. A button that has only lines for other bands can't be pressed on this band.

### Commands that are not allowed

These could transmit or write over the radio's memories, so a button that has one is not saved, and the card says which button and which command: **TX, MX, VX, KY, KM, PB, LM, AC, AM, BM, MW, MT, QI** and **PS**. The same rule applies to the RTTY setup on the Settings page ([RTTY Contest](../reference/rtty-contest.md)).

## Pressing them

- **Radio page:** press **CAT BUTTONS** under Windows. The window shows the first 12 buttons; **MORE…** shows all of them and **FEWER** goes back. A later button for the band you are on shows without MORE. **EDIT…** opens the CAT Buttons card in Settings in a new tab. **⇱ WINDOW** in the title bar opens the buttons in a browser window of their own, which can go on another screen; **REATTACH** puts them back on the Radio page.
- **RTTY Contest:** press **CAT**, next to MEM. The same buttons drop down; **EDIT** opens the CAT Buttons card in Settings in a new tab. **⇱ WINDOW** opens the buttons in a browser window of their own, which can go on another screen; **REATTACH** in that window brings them back to the RTTY Contest page. **×**, Escape or CAT again closes the list. *EDIT and ⇱ WINDOW in the title bar are new in v2.5.8, as Bruce VK2RT asked.*

The line under the buttons says how many commands were sent, or why nothing was. Nothing is sent while the radio is transmitting, or while YWC is not connected to the radio. After a button, YWC reads back the power, both frequencies, and each receiver's mode, width and shift, so the screen shows what the commands changed.
