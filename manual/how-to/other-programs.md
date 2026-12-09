# Use other programs with YWC

Only one program can open the radio's CAT port, and YWC has it. So other programs talk to YWC, and YWC passes their commands to the radio. Set each program to use YWC, not the radio's COM port. [How YWC works](../explanation/how-ywc-works.md#sharing-the-radio-with-other-programs) explains why.

Start YWC first, then the other program.

| Program | How it connects | Guide |
|---|---|---|
| WSJT-X, JTDX | Hamlib **NET rigctl**, `localhost:4532` | [Use WSJT-X](wsjt-x.md) |
| JTAlert | Through WSJT-X | [Use JTAlert](jtalert.md) |
| GridTracker | Through WSJT-X | [Use GridTracker](gridtracker.md) |
| Log4OM | Hamlib **NET rigctl** | [Use Log4OM](log4om.md) |
| N1MM Logger+ | YWC's N1MM CAT port, 4535 | [Use N1MM Logger+](n1mm.md) |
| Ham Radio Deluxe Logbook | See its guide | [Use HRD Logbook](hrd-logbook.md) |
| N3FJP Amateur Contact Log | Its TCP API | [Use N3FJP](n3fjp.md) |
| DXLab DXKeeper | See its guide | [Use DXKeeper](dxkeeper.md) |

YWC can also start these programs for you from buttons on its pages: see [Application Setup](../reference/settings.md#application-setup).
