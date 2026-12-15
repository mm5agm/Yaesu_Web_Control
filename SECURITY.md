# Security policy

## Reporting a problem

Please don't report a security problem in a public issue or discussion. Use GitHub's private reporting instead: go to the **Security** tab of this repository and click **Report a vulnerability**. Only the maintainer sees the report.

Say what you found, which version, and how to reproduce it if you can. You'll get a reply within a week, usually much sooner. When a fix is out, a security advisory is published, crediting you unless you'd rather not be named.

## Supported versions

Fixes go into the next pre-release and the next full release. Please check the latest pre-release before reporting: the problem may already be fixed.

## What YWC is designed for

Yaesu Web Control is meant for your own home network. Out of the box the web page has **no password**: anyone who can reach it can control the radio, including transmitting. You can set one in **Settings > Network > Web Server**. Even with a password, never forward its ports (8080, 8443) on your router; to use it from outside the house, use a VPN. rigctld (port 4532) and the HRD and N1MM ports only accept programs on the same PC unless you allow other PCs in Settings.

The programs YWC starts for you (Application Setup's **Command Line** boxes) can only be changed in a browser on the PC running YWC. Phones, tablets and other PCs can press the launch buttons but can't change what they run, and a settings import from one of those keeps the paths already saved.

WSJT-X status packets (which set the radio's frequency) are only accepted from the PC running YWC, unless you tick **WSJT-X runs on another PC** in Application Setup. With UDP Address 127.0.0.1, the WSJT-X port isn't open to the network at all.

Transmit keyed from a web page turns itself off 8 seconds after that page stops answering (closed tab, lost Wi-Fi, a phone gone to sleep), when the last browser closes, or after 10 minutes, whichever comes first. Voice TX has the last two limits. TX keyed by other programs (WSJT-X, N1MM, loggers) is left to them.
