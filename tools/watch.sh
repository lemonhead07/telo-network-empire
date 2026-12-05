#!/usr/bin/env bash
# Watch the bot play, in a window on your own PC (the owner's long watch). Builds the latest code first, then plays.
#   tools/watch.sh                     the first hour and on to Act 1, at the game's own speed
#   UNTIL=act3 tools/watch.sh          further (act1 ... act6, farm, hour, planned)
#   tools/watch.sh --from=act2         watch one part: start further in (any other autoplay flag passes through)
# There is no speed-up (owner, 2026-12-05): to see a later part, start there with --from rather than play fast to it.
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
"$GODOT" --path game -- --autoplay="$out" --autoplay-until="$UNTIL" --autoplay-minutes="$MINUTES" "$@" 2>&1 \
  | grep --line-buffered -E "^AUTO|AUTOPLAY|HOLD BARS|FROM " | tee "$out/console.txt"
echo "Done. Send back the folder: $out"
