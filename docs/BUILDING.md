# Building Yaesu Web Control from source

Moved out of [README.md](../README.md), unchanged. Nobody installing the shipped
installer needs any of this.

```bash
# Windows product (tray + voice + SDR)
dotnet run --project Yaesu_Web_Control.csproj --framework net10.0-windows

# CAT-only host (macOS / Linux / Windows without WinForms features)
dotnet run --project Yaesu_Web_Control.csproj --framework net10.0
# then open http://localhost:8080

# macOS unsigned DMG (requires a Mac; self-contained .app)
# make dmg            # this Mac's arch
# make dmg-all        # arm64 + x64

# Linux Docker (x64 or arm64 / Raspberry Pi) — published multi-arch image
export YWC_SERIAL_DEVICE=/dev/ttyUSB0
# Optional Remote Audio: compose maps /dev/snd; override YWC_AUDIO_GID if needed
# Optional Radio Display: map YWC_VIDEO_DEVICE (/dev/video*) + YWC_VIDEO_GID (video group)
docker compose pull && docker compose up -d
# Local rebuild: docker compose up -d --build
```

On macOS/Linux set **Serial Port** in Settings to the matching `/dev/…` path. SDR and Voice Control UI are hidden on the CAT-only host. Install the [Silicon Labs CP210x VCP driver](https://www.silabs.com/software-and-tools/usb-to-uart-bridge-vcp-drivers?tab=downloads) and reboot before connecting the radio. In Docker, Remote Audio needs the host ALSA devices (`/dev/snd` + `audio` group); pick the radio USB codec in Settings after `compose up`. Radio Display (optional USB webcam / HDMI capture → MJPEG) needs `/dev/video*` + the `video` group — see the manual, How-to > Set up the Radio Display.

## The manual

The manual is in `manual/`, one Markdown page per topic, built with
[MkDocs](https://www.mkdocs.org/) and the Material theme. `mkdocs.yml` lists
the pages in the four sections: Getting started, How-to, Reference and
Explanation. Pictures stay in `pictures/`; link them as `../pictures/Name.png`.

```bash
python -m pip install -r scripts/manual/requirements.txt   # once
python -m mkdocs serve        # live preview at http://127.0.0.1:8000
python -m mkdocs build --strict
```

`dotnet build` builds the manual into `wwwroot/docs` (not committed) when
Python and MkDocs are installed, and the app serves it at `/docs`, so it
works with no internet. Without them the build carries on and `/UserManual`
links to the online copy. Set `YWC_SKIP_MANUAL=true` to skip it. CI builds
it with `.github/actions/build-manual`, and `.github/workflows/manual.yml`
publishes it to https://mm5agm.co.uk/Yaesu_Web_Control/ on every release.

Old links such as `/UserManual#24-ft8-tiles` still work: `manual/old-anchors.json`
maps each heading of the old single-page manual to its new page, and
`UserManualLinksTests` checks every manual link in the app is in the map.

The pictures with numbered callouts (`pictures/Callouts_*.png`) are made from
the running app by `scripts/manual/callouts.mjs`, from the selectors in
`scripts/manual/callouts.json`. Start YWC with the radio connected, then:

```bash
node scripts/manual/callouts.mjs            # every shot
node scripts/manual/callouts.mjs classic    # shots whose name has "classic"
node scripts/manual/callouts.mjs radio --ids   # ids and classes on the page, to pick selectors
```

It only adds badges to the page for the picture and clicks nothing. The
numbered list under each picture is written by hand in the manual page, so
keep it in step with `callouts.json` when you add or move a callout.
