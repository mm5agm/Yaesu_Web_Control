# Yaesu Web Control — CAT-only Linux host (multi-arch: amd64 + arm64).
# Intended for a shack PC or Raspberry Pi as the always-on CAT/web controller.
# SDR spectrum and Voice Control are Windows-only and are not in this image.
#
# Build (current arch):
#   docker build -t ywc:local .
#
# Multi-arch (needs buildx; load one platform, or push a manifest):
#   docker buildx build --platform linux/amd64,linux/arm64 -t ywc:local --load .
#   # --load only supports one platform; for both, push to a registry:
#   docker buildx build --platform linux/amd64,linux/arm64 -t YOUR/ywc:latest --push .
#
# Run: see docker-compose.yml

# syntax=docker/dockerfile:1

ARG DOTNET_VERSION=10.0

# ── Build ────────────────────────────────────────────────────────────────────
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG TARGETARCH
WORKDIR /src

# Only the project files, so the restore layer stays cached across source edits.
# core/ is the Radio_Web_Control_Core git subtree and is a ProjectReference from
# the csproj above, so its .csproj has to be here too — restore does NOT fail on
# a missing referenced project, it prints "Skipping project ... because it was
# not found" and carries on, and the damage only surfaces at the publish below
# as "NETSDK1004: Assets file '/src/core/obj/project.assets.json' not found".
COPY Yaesu_Web_Control.csproj ./
COPY core/RadioWebControl.Core.csproj core/
COPY core/deepcw/RadioWebControl.DeepCw.csproj core/deepcw/
RUN arch="$TARGETARCH"; \
    if [ "$arch" = "amd64" ]; then arch=x64; fi; \
    dotnet restore Yaesu_Web_Control.csproj -r "linux-$arch"

COPY . .
# The git tag being built (release.yml passes it); empty for a local build.
ARG YWC_BUILD_TAG=
# Publish the CAT-only TFM only (WinForms / voice / SDR worker stay out).
# The manual (wwwroot/docs) is built by CI before docker build, so it is
# already in the context; the SDK image has no Python to build it here.
RUN arch="$TARGETARCH"; \
    if [ "$arch" = "amd64" ]; then arch=x64; fi; \
    dotnet publish Yaesu_Web_Control.csproj \
      -c Release \
      -f net10.0 \
      -r "linux-$arch" \
      --self-contained false \
      --no-restore \
      -o /app/publish \
      /p:UseAppHost=true \
      "/p:YwcBuildTag=$YWC_BUILD_TAG" \
      /p:YWC_SKIP_MANUAL=true \
    && test -f /app/publish/libOpenCvSharpExtern.so \
    && test -f /app/publish/libonnxruntime.so \
    && test -f /app/publish/deepcw/model.onnx

# ── Runtime ──────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app

# System.IO.Ports on Linux talks to USB-serial via libudev.
# Remote Audio (PortAudio) needs ALSA + libportaudio against /dev/snd.
# Radio Display (OpenCvSharp / V4L2) uses kernel UVC nodes under /dev/video*.
# OpenCvSharp4.runtime.linux-arm64 ships libOpenCvSharpExtern.so linked against
# GTK3, FFmpeg 6, Tesseract, and image codecs (readelf DT_NEEDED). Those packages
# live in Ubuntu universe. aspnet:10.0 is Ubuntu 24.04 (t64 sonames).
RUN if [ -f /etc/apt/sources.list.d/ubuntu.sources ]; then \
      sed -i 's/Components: main/Components: main universe/' /etc/apt/sources.list.d/ubuntu.sources; \
    fi \
    && apt-get update \
    && apt-get install -y --no-install-recommends \
         libudev1 \
         libasound2t64 \
         libportaudio2 \
         libgtk-3-0t64 \
         libtesseract5 \
         libavcodec60 \
         libavformat60 \
         libavutil58 \
         libswscale7 \
         libjpeg-turbo8 \
         libwebp7 \
         libwebpmux3 \
         libwebpdemux2 \
         libpng16-16t64 \
         libtiff6 \
    && rm -rf /var/lib/apt/lists/*

# Persist settings/logs under XDG_CONFIG_HOME (SpecialFolder.ApplicationData).
# Official aspnet images ship a non-root `app` user (uid is image-defined).
ENV DOTNET_RUNNING_IN_CONTAINER=true \
    ASPNETCORE_URLS= \
    XDG_CONFIG_HOME=/data \
    HOME=/home/app \
    TZ=UTC

# dialout/audio/video group names are for the image; compose also group_add's the
# *host* dialout/audio/video GIDs so /dev/ttyUSB*, /dev/snd, and /dev/video*
# permissions match.
RUN usermod -aG dialout,audio,video app \
    && mkdir -p /data \
    && chown -R app:app /data /home/app

COPY --from=build /app/publish .
COPY docker/entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh \
    && chown -R app:app /app

# Stay root for ENTRYPOINT so bind-mounted ./data can be chown'd, then
# entrypoint drops to `app` via setpriv (see docker/entrypoint.sh).
USER root
EXPOSE 8080
VOLUME ["/data"]
ENTRYPOINT ["/entrypoint.sh"]
