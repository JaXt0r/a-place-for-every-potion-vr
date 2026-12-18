#!/usr/bin/env bash
# Run a test script in the game against a headless Monado (simulated headset and controllers), no headset needed.
#
#   tools/vrtest.sh <script name in tests/scripts, without .txt> [timeout seconds]
#
# Linux + Proton only. Needs: monado-service, an OpenVR runtime for Proton's wineopenxr bridge (xrizer, set
# XRIZER_DIR or have it in ~/.config/openvr/openvrpaths.vrpath*), and the game's launch options to expose the Monado
# socket to the Steam runtime container:
#   PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/monado_comp_ipc PRESSURE_VESSEL_FILESYSTEMS_RO=/nix/store ...
# Steam is restarted with the runtime overrides in its environment. Output lands in GAME/PotionVR/tests/out.
set -euo pipefail
NAME=${1:?test name}; TIMEOUT=${2:-240}
ROOT=$(cd "$(dirname "$0")/.." && pwd)
G=${GAME_DIR:-"$HOME/.local/share/Steam/steamapps/common/A Place for Every Potion"}
L="$G/MelonLoader/Latest.log"; P="$G/UserData/MelonPreferences.cfg"
STATE=${XDG_RUNTIME_DIR:-/tmp}/potionvr-test; mkdir -p "$STATE"

"$ROOT/tools/deploy-tests.sh" >/dev/null

# Headless Monado (null compositor; stdin must stay open, so a fifo). Reuse one that is already serving.
if pgrep -x monado-service >/dev/null; then
    [ -S "$XDG_RUNTIME_DIR/monado_comp_ipc" ] || { echo "monado-service runs without its socket: stop it first"; exit 1; }
else
    rm -f "$XDG_RUNTIME_DIR/monado_comp_ipc"; [ -p "$STATE/monado.stdin" ] || mkfifo "$STATE/monado.stdin"
    SIMULATED_ENABLE=1 QWERTY_ENABLE=1 XRT_COMPOSITOR_NULL=1 monado-service <>"$STATE/monado.stdin" >"$STATE/monado.log" 2>&1 &
    echo $! >"$STATE/monado.pid"
    for _ in $(seq 20); do [ -S "$XDG_RUNTIME_DIR/monado_comp_ipc" ] && break; sleep 0.5; done
    [ -S "$XDG_RUNTIME_DIR/monado_comp_ipc" ] || { echo "monado failed to start, see $STATE/monado.log"; exit 1; }
    echo "started monado (pid $(cat "$STATE/monado.pid")); stop with: kill \$(cat $STATE/monado.pid)"
fi
MONADO_JSON=$(readlink -f "$(dirname "$(readlink -f "$(command -v monado-service)")")/../share/openxr/1/openxr_monado.json")

# Proton only bridges OpenXR into the game if an OpenVR path registry exists; point it at xrizer.
if [ -n "${XRIZER_DIR:-}" ]; then
    printf '{"runtime":["%s"],"version":1}' "$XRIZER_DIR" >"$G/PotionVR/openvrpaths.vrpath"
elif [ ! -f "$G/PotionVR/openvrpaths.vrpath" ]; then
    cp "$(ls ~/.config/openvr/openvrpaths.vrpath* | head -1)" "$G/PotionVR/openvrpaths.vrpath"
fi

sed -i "s#^TestScript = .*#TestScript = \"PotionVR/tests/$NAME.txt\"#" "$P"
trap 'sed -i "s#^TestScript = .*#TestScript = \"\"#" "$P"' EXIT

before=$(stat -c %Y "$L" 2>/dev/null || echo 0); START=$(date +%s)
if pgrep -x steam >/dev/null; then steam -shutdown >/dev/null 2>&1 || true; for _ in $(seq 30); do pgrep -x steam >/dev/null || break; sleep 1; done; fi
VR_PATHREG_OVERRIDE="$G/PotionVR/openvrpaths.vrpath" XR_RUNTIME_JSON="$MONADO_JSON" \
    setsid steam steam://rungameid/5189500 >/dev/null 2>&1 &
until [ -f "$L" ] && [ "$(stat -c %Y "$L")" -gt "$before" ]; do
    sleep 1; [ $(( $(date +%s) - START )) -gt 120 ] && { echo "TIMEOUT: game did not start"; exit 1; }
done
# The filter runs in a process substitution, so ending tail ends the filter too and nothing holds our stdout.
tail -n +1 -F "$L" 2>/dev/null > >(grep -E --line-buffered "PotionVR|^\s{2}|rror|xception" \
    | grep -vE --line-buffered "Il2CppInterop|OpenXR step|XrVisible|XrSynchronized|XrFocused") &
TP=$!
sleep 15
while pgrep -f 'A Place for Every Potion\.exe' >/dev/null; do
    sleep 2; [ $(( $(date +%s) - START )) -gt "$TIMEOUT" ] && { echo "TIMEOUT: game still running"; break; }
done
sleep 1; kill $TP 2>/dev/null || true
echo "screenshots: $G/PotionVR/tests/out"
