#!/usr/bin/env bash
# Watch the bot play, in a window on your own PC (the owner's long watch). Builds the latest code first, then plays.
#   tools/watch.sh                     the first hour and on to Act 1, at the game's own speed
#   UNTIL=act3 tools/watch.sh          further (act1 ... act6, farm, hour, planned)
#   tools/watch.sh --from=act2         watch one part: start further in (any other autoplay flag passes through)
# WATCH1 (2026-12-25): a caption says what the bot is doing and why, and the camera eases after it. It starts at the
# game's own speed; press ] for faster (2, 3, 4x) and [ to slow back down, H to hide the words. --watch-speed=2 starts at 2x.
# To see a later part, starting there with --from is still quicker than playing fast to it.
# Everything the bot did goes in builds/watch/<date-time>/: autoplay.txt (its log, one line per thing it did, with
# "assist" lines where it needed a hand) and its snapshots. Send that folder back after the watch.
# GODOT=/path/to/godot picks the Godot 4.7 .NET binary (default: godot on the PATH). Close the window to stop early.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
GODOT=${GODOT:-godot}; UNTIL=${UNTIL:-act1}; MINUTES=${MINUTES:-180}
out="$PWD/builds/watch/$(date +%Y-%m-%d-%H%M)"
mkdir -p "$out"
echo "Building the game scripts..."
dotnet build game/Telo.Game.csproj --nologo -v q
[ -d game/.godot ] || "$GODOT" --headless --path game --import > /dev/null 2>&1 || true
echo "Playing until ${UNTIL} (at most ${MINUTES} real minutes). Log and snapshots: $out"
"$GODOT" --path game -- --autoplay="$out" --watch --autoplay-until="$UNTIL" --autoplay-minutes="$MINUTES" "$@" 2>&1 \
  | grep --line-buffered -E "^AUTO|AUTOPLAY|HOLD BARS|FROM " | tee "$out/console.txt"
echo "Done. Send back the folder: $out"
