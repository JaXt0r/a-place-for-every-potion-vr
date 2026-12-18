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

# Headless Monado (null compositor; stdin must stay open, so a fifo). A fresh one per run: a Monado that served an
# earlier game session can leave the next game hanging at graphics device creation.
if [ -f "$STATE/monado.pid" ] && kill -0 "$(cat "$STATE/monado.pid")" 2>/dev/null; then
    kill "$(cat "$STATE/monado.pid")"
    for _ in $(seq 20); do kill -0 "$(cat "$STATE/monado.pid")" 2>/dev/null || break; sleep 0.5; done
fi
if pgrep -x monado-service >/dev/null; then
    echo "a monado-service not started by this runner is running: stop it first"; exit 1
fi
rm -f "$XDG_RUNTIME_DIR/monado_comp_ipc"; [ -p "$STATE/monado.stdin" ] || mkfifo "$STATE/monado.stdin"
SIMULATED_ENABLE=1 QWERTY_ENABLE=1 XRT_COMPOSITOR_NULL=1 env ${MONADO_ENV:-} monado-service <>"$STATE/monado.stdin" >"$STATE/monado.log" 2>&1 &
echo $! >"$STATE/monado.pid"
for _ in $(seq 20); do [ -S "$XDG_RUNTIME_DIR/monado_comp_ipc" ] && break; sleep 0.5; done
[ -S "$XDG_RUNTIME_DIR/monado_comp_ipc" ] || { echo "monado failed to start, see $STATE/monado.log"; exit 1; }
MONADO_JSON=$(readlink -f "$(dirname "$(readlink -f "$(command -v monado-service)")")/../share/openxr/1/openxr_monado.json")

# Proton only bridges OpenXR into the game if an OpenVR path registry exists; point it at xrizer.
if [ -n "${XRIZER_DIR:-}" ]; then
    printf '{"runtime":["%s"],"version":1}' "$XRIZER_DIR" >"$G/PotionVR/openvrpaths.vrpath"
elif [ ! -f "$G/PotionVR/openvrpaths.vrpath" ]; then
    cp "$(ls ~/.config/openvr/openvrpaths.vrpath* | head -1)" "$G/PotionVR/openvrpaths.vrpath"
fi

sed -i "s#^TestScript = .*#TestScript = \"PotionVR/tests/$NAME.txt\"#" "$P"
cleanup() {
    sed -i "s#^TestScript = .*#TestScript = \"\"#" "$P"
    kill "$(cat "$STATE/monado.pid" 2>/dev/null)" 2>/dev/null || true
}
trap cleanup EXIT
stop_game() { pkill -f 'A Place for Every Potion\.exe' || true; pkill -f 'system32\\steam\.exe .*A Place for Every Potion' || true; }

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
# Watchdog: the mod logs its version once Unity is up; a launch stuck before that never recovers.
for _ in $(seq 90); do grep -q "PotionVR v" "$L" && break; sleep 1; done
if ! grep -q "PotionVR v" "$L"; then echo "HUNG: the game did not get past startup in 90 s, stopped it"; stop_game; kill $TP; exit 2; fi
sleep 5
while pgrep -f 'A Place for Every Potion\.exe' >/dev/null; do
    sleep 2; [ $(( $(date +%s) - START )) -gt "$TIMEOUT" ] && { echo "TIMEOUT: game still running, stopped it"; stop_game; break; }
done
sleep 1; kill $TP 2>/dev/null || true
echo "screenshots: $G/PotionVR/tests/out"
