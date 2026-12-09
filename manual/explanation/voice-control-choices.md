# Why the built-in microphone, not Alexa

Earlier development branches explored using Amazon Alexa to control YWC — you'd say "Alexa, set frequency to fourteen point zero seven four" to your Echo device and the command would route through Amazon's cloud, hit a custom skill, and arrive at YWC over a Cloudflare tunnel. That work reached a fully-working end-to-end prototype, but **the setup overhead made it impractical for anyone who isn't already comfortable with Cloudflare tunnels and the Amazon Developer Console**.

The current voice control uses **Windows' built-in speech recognition (SAPI 5)** with a press-and-hold microphone button beside each VFO panel. No cloud round-trip, no external accounts, no public endpoint, and your audio never leaves your computer.

| What's needed | Alexa method | Built-in microphone method |
| --- | :---: | :---: |
| A public domain name | ✅ Required | ❌ Not required |
| Cloudflare account &amp; tunnel | ✅ Required | ❌ Not required |
| Amazon Developer account | ✅ Required | ❌ Not required |
| SMAPI command-line install | ✅ Required | ❌ Not required |
| Skill build in Alexa Developer Console | ✅ Required | ❌ Not required |
| An Echo device (or Alexa app on a phone) | ✅ Required | ❌ Not required |
| Internet connection (for every command) | ✅ Required | ❌ Not required |
| Audio sent to a cloud service | ✅ Yes (Amazon) | ❌ Stays on your PC |
| Hands-free wake-word ("Alexa, …") | ✅ Yes | ❌ No — press-and-hold mic button |
| Works from anywhere in the house | ✅ Yes | ❌ Only at the PC |
| Typical setup time | ~30–60 minutes | ~2 minutes |

The Alexa code **isn't deleted** — it lives on a parked branch and can be revived if Amazon ever simplifies the developer experience, or if a contributor wants to package the cloud side as a one-click installer. For now, the built-in microphone method gives most of the same usefulness at a small fraction of the setup complexity, and it works equally well for users on a restricted home network where opening a Cloudflare tunnel isn't viable.
