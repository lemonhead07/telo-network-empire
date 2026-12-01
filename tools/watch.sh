#!/usr/bin/env bash
# Watch the bot play, in a window on your own PC (the owner's long watch). Builds the latest code first, then plays.
#   tools/watch.sh                     the first hour and on to Act 2, at 3x speed
#   UNTIL=act3 tools/watch.sh          further (act1 ... act6, farm, hour, planned)
#   SPEED=1 tools/watch.sh             at the game's own speed
#   tools/watch.sh --from=act2         start further in (any other autoplay flag passes through)
# Everything the bot did goes in builds/watch/<date-time>/: autoplay.txt (its log, one line per thing it did, with
# "assist" lines where it needed a hand) and its snapshots. Send that folder back after the watch.
# GODOT=/path/to/godot picks the Godot 4.7 .NET binary (default: godot on the PATH). Close the window to stop early.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
GODOT=${GODOT:-godot}; SPEED=${SPEED:-3}; UNTIL=${UNTIL:-act2}; MINUTES=${MINUTES:-180}
out="$PWD/builds/watch/$(date +%Y-%m-%d-%H%M)"
mkdir -p "$out"
echo "Building the game scripts..."
dotnet build game/Telo.Game.csproj --nologo -v q
[ -d game/.godot ] || "$GODOT" --headless --path game --import > /dev/null 2>&1 || true
echo "Playing: speed ${SPEED}x until ${UNTIL} (at most ${MINUTES} real minutes). Log and snapshots: $out"
"$GODOT" --path game -- --autoplay="$out" --autoplay-speed="$SPEED" --autoplay-until="$UNTIL" --autoplay-minutes="$MINUTES" "$@" 2>&1 \
  | grep --line-buffered -E "^AUTO|AUTOPLAY|HOLD BARS|FROM " | tee "$out/console.txt"
echo "Done. Send back the folder: $out"
