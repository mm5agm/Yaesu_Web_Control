# Security policy

## Reporting a problem

Please don't report a security problem in a public issue or discussion. Use GitHub's private reporting instead: go to the **Security** tab of this repository and click **Report a vulnerability**. Only the maintainer sees the report.

Say what you found, which version, and how to reproduce it if you can. You'll get a reply within a week, usually much sooner. When a fix is out, a security advisory is published, crediting you unless you'd rather not be named.

## Supported versions

Fixes go into the next pre-release and the next full release. Please check the latest pre-release before reporting: the problem may already be fixed.

## What YWC is designed for

Yaesu Web Control is meant for your own home network. The web page has **no password**: anyone who can reach it can control the radio, including transmitting. Never forward its ports (8080, 8443) on your router; to use it from outside the house, use a VPN. rigctld (port 4532) and the HRD and N1MM ports only accept programs on the same PC unless you allow other PCs in Settings.

Reports that only say "the web page has no password" are known; an optional password is planned ([#552](https://github.com/mm5agm/Yaesu_Web_Control/issues/552)).
