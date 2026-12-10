# Yaesu Web Control

Yaesu Web Control (**YWC**) puts your Yaesu transceiver in a web browser: large, clear controls on the shack PC, a tablet, or a second monitor. It is free and open source.

!!! warning "Your safety comes first"

    YWC can make your radio transmit, so it is built to fail safe.

    - **Transmit turns itself off.** If the page that keyed transmit closes, loses its Wi-Fi, or its phone or tablet goes to sleep, YWC puts the radio back to receive within 8 seconds. It also does this when the last browser closes, and after 10 minutes of transmitting. Transmit started by voice has the last two limits too.
    - **Only this PC, unless you say otherwise.** rigctld (which WSJT-X and loggers use), the HRD port and the N1MM ports only accept programs on the PC running YWC. To use them from another PC, tick the box for it in Settings. WSJT-X status packets, which can change the radio's frequency, are only accepted from this PC unless you tick **WSJT-X runs on another PC** in Application Setup.
    - **A password if you want one.** Set one in **Settings > Network > Web Server** and every phone, tablet or other PC must sign in before it can use the radio.
    - **Only this PC can change what YWC runs.** The programs YWC starts for you can only be changed in a browser on the PC running YWC.
    - **Your passwords stay private.** Your DX cluster password is kept out of backups, logs and the Settings page.

    YWC is made for your own home network. Never open its ports (8080, 8443) on your router; to use it away from home, use a VPN. More in [SECURITY.md](https://github.com/mm5agm/Yaesu_Web_Control/blob/develop/SECURITY.md).

![The Radio page: laid out like the front of a radio, with the meter and keys on the left, the VFOs and spectrum in the middle and the dial on the right](pictures/Radio_Panel.png)

## Where to start

<div class="grid cards" markdown>

-   :material-rocket-launch: **Getting started**

    ---

    New to YWC? Install it, connect the radio and make your first contact.

    [Quick start](getting-started/quick-start.md)

-   :material-format-list-checks: **How-to**

    ---

    Short steps for one job: WSJT-X, a logger, Remote Audio, backups, a screen reader.

    [How-to guides](how-to/index.md)

-   :material-book-open-variant: **Reference**

    ---

    Every screen and control, and what each one does.

    [Reference](reference/index.md)

-   :material-lightbulb-on-outline: **Explanation**

    ---

    How YWC works and why it does things the way it does.

    [Explanation](explanation/index.md)

</div>

## Searching

Type in the **Search** box at the top of every page, or press **/** or **S**. Search works with no internet connection too.

## This manual with no internet

The manual is built into YWC. Choose **User Manual** from any YWC page and it opens from your own PC, so it works in a shack with no internet. The [online copy](https://mm5agm.co.uk/Yaesu_Web_Control/) is the same manual for the latest release.

## Help

Ask in [Discussions](https://github.com/mm5agm/Yaesu_Web_Control/discussions) or the [Facebook group](https://www.facebook.com/groups/yaesuicomwebcontrol). To report a bug, see [Troubleshooting](how-to/troubleshooting.md).
