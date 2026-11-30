#!/usr/bin/env bash
# MK2: film the bot playing (--autoplay --film, game/scripts/Dev/Film.cs) for the long gameplay video, as one mp4 per run.
# Godot's Movie Maker at a fixed 30 fps writes OGV (smaller than AVI: ~2.5 MB a second at 1600x900), then ffmpeg makes an mp4
# and the OGV is deleted. The log keeps "FILM frame=N <what the bot did>" lines, so an edit can find each job in the video.
#
#   tools/press/make_film.sh <out.mp4> <game args...>
#   e.g. tools/press/make_film.sh /tmp/v/act0.mp4 --autoplay --film --autoplay-minutes=25
#        tools/press/make_film.sh /tmp/v/act2.mp4 --from=act2 --autoplay --film --autoplay-fast --autoplay-sample=6 \
#             --autoplay-all-projects --autoplay-teleport --autoplay-until=act3 --autoplay-minutes=25
#   XVFB=1 for a machine with no screen (the cloud: slow, ~25 s of rendering per second of video); GFX=high|medium|low
#
# On a PC with a graphics card it runs in a window at about a third of real speed: the window looks slow, the video is not.
# Videos are sent to the owner, never committed (D55).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
out=$(realpath -m "$1"); shift
base=${out%.mp4}; raw="$base.ogv"; log="$base.log"
GFX=${GFX:-high}; GODOT=${GODOT:-godot}
mkdir -p "$(dirname "$out")"
dotnet build game/Telo.Game.csproj --nologo -v q > /dev/null
run=("$GODOT" --path game --resolution 1600x900 --write-movie "$raw" --fixed-fps 30 -- --graphics="$GFX" "$@")
if [ "${XVFB:-0}" = 1 ]; then xvfb-run -a -s "-screen 0 1600x900x24" "${run[@]}" > "$log" 2>&1 || true
else "${run[@]}" > "$log" 2>&1 || true; fi
[ -s "$raw" ] || { echo "FAIL no video (see $log)"; exit 1; }
ffmpeg -loglevel error -y -i "$raw" -c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p -c:a aac -b:a 192k -ar 48000 -movflags +faststart "$out"
rm -f "$raw"
echo "ok   $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$out" | cut -d. -f1) s -> $out ($(grep -c '^FILM' "$log") log lines)"
