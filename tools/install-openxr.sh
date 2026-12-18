#!/usr/bin/env bash
# Installs Unity's OpenXR runtime plugin into the game, so the VR mod can start OpenXR.
# The plugin is not bundled with this mod (Unity Companion License); this script fetches it
# from Unity's public package registry.
#
#   tools/install-openxr.sh ["/path/to/A Place for Every Potion"]
set -euo pipefail

VERSION="1.18.1"
GAME="${1:-$HOME/.local/share/Steam/steamapps/common/A Place for Every Potion}"
DATA="$GAME/A Place for Every Potion_Data"
[ -d "$DATA" ] || { echo "Game not found at: $GAME" >&2; exit 1; }

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

URL="https://download.packages.unity.com/com.unity.xr.openxr/-/com.unity.xr.openxr-$VERSION.tgz"
echo "Downloading com.unity.xr.openxr $VERSION ..."
curl -fsSL "$URL" -o "$WORK/openxr.tgz"
tar xzf "$WORK/openxr.tgz" -C "$WORK"
PKG="$WORK/package"

mkdir -p "$DATA/Plugins/x86_64" "$DATA/UnitySubsystems/UnityOpenXR"
cp "$PKG/Runtime/windows/x64/UnityOpenXR.dll" "$DATA/Plugins/x86_64/"
cp "$PKG/RuntimeLoaders/windows/x64/openxr_loader.dll" "$DATA/Plugins/x86_64/"
cp "$PKG/Runtime/UnitySubsystemsManifest.json" "$DATA/UnitySubsystems/UnityOpenXR/"
# The mock runtime lets the mod be tested without any headset or VR runtime.
mkdir -p "$GAME/PotionVR/MockRuntime"
cp "$PKG/Runtime/MockRuntime/windows/x64/"*.dll "$GAME/PotionVR/MockRuntime/"

echo "Installed OpenXR plugin $VERSION into: $DATA"
