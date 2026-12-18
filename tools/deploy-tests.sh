#!/usr/bin/env bash
# Copies the test scripts into the game folder (PotionVR/tests), where TestScript paths are resolved.
set -euo pipefail
GAME="${1:-$HOME/.local/share/Steam/steamapps/common/A Place for Every Potion}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$GAME/PotionVR/tests"
cp "$ROOT"/tests/scripts/*.txt "$GAME/PotionVR/tests/"
echo "test scripts copied to $GAME/PotionVR/tests"
