#!/usr/bin/env bash
# MK2: record clips from tools/press/clips.json as mp4: Godot's Movie Maker at a fixed 30 fps (each frame rendered in turn, so the
# cloud's slow software renderer still gives smooth video), then ffmpeg (H.264 + AAC, the game's own sound).
#
#   tools/press/make_clip.sh <out-dir> <clip-id> [<clip-id> ...]            one mp4 per clip
#   tools/press/make_clip.sh <out-dir> --reel <clip-id> [<clip-id> ...]     ...and reel.mp4, the clips joined in that order
#   GFX=high (default), medium or low; JOBS=2 clips rendered at once; FPS=30 (FPS=10 for a quick preview of the paths)
#   With a screen (DISPLAY set) it records in a window on the graphics card; XVFB=1 forces the cloud's virtual screen
#   CLIP_ARGS="--clip-no-title" leaves the clip's title line off (for an edit that letters its own)
#   RES=1920x1080 (default): the picture's size, set for the run in game/override.cfg (Movie Maker records the viewport's size)
#   PHONE=1: the tall 1080x1920 version for phones (<id>-phone.mp4): a wider eye, the title wrapped (--clip-phone)
#
# Clips are sent to the owner, never committed (D55). Each run's log is <out-dir>/<id>.log ("CLIP START/END frame=" mark the clip).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
out=$(realpath -m "$1"); shift
reel=0; [ "${1:-}" = "--reel" ] && { reel=1; shift; }
PHONE=${PHONE:-0}; [ "$PHONE" = 1 ] && RES=${RES:-1080x1920}
RES=${RES:-1920x1080}; GFX=${GFX:-high}; JOBS=${JOBS:-2}; FPS=${FPS:-30}; GODOT=${GODOT:-godot}
W=${RES%x*}; H=${RES#*x}
tag=""; extra=""; [ "$PHONE" = 1 ] && { tag="-phone"; extra="--clip-phone"; }
mkdir -p "$out"
dotnet build game/Telo.Game.csproj --nologo -v q > /dev/null
# the picture's size for this run only (git ignores override.cfg); one size per batch, so phone and wide runs take turns
cfg=game/override.cfg
[ -e "$cfg" ] && { echo "game/override.cfg exists (another recording running?): remove it first"; exit 1; }
printf '[display]\nwindow/size/viewport_width=%s\nwindow/size/viewport_height=%s\n' "$W" "$H" > "$cfg"
trap 'rm -f "$cfg"' EXIT

one() {
  local id=$1 name=${1//:/-}$tag
  local raw="$out/$name.raw.avi" log="$out/$name.log"
  local gargs=()
  if [ -n "${GODOT_ARGS:-}" ]; then read -r -a gargs <<< "$GODOT_ARGS"; fi
  if { [ -z "${DISPLAY:-}" ] || [ "${XVFB:-0}" = 1 ]; } && ! compgen -G "/usr/share/vulkan/icd.d/*.json" > /dev/null; then
    gargs+=(--rendering-driver opengl3)
  fi
  local run=("$GODOT" --path game --resolution "$RES" "${gargs[@]}" --write-movie "$raw" --fixed-fps "$FPS" -- --clip="$id" --graphics="$GFX" $extra ${CLIP_ARGS:-})
  # a PC with a screen and a graphics card records in a window (about 3x slower than real time; the cloud's xvfb is ~25x)
  if [ -n "${DISPLAY:-}" ] && [ "${XVFB:-0}" != 1 ]; then "${run[@]}" > "$log" 2>&1 || true
  else xvfb-run -a -s "-screen 0 ${W}x${H}x24" "${run[@]}" > "$log" 2>&1 || true; fi
  local s e
  s=$(grep -o "CLIP START frame=[0-9]*" "$log" | grep -o "[0-9]*$" || true)
  e=$(grep -o "CLIP END frame=[0-9]*" "$log" | grep -o "[0-9]*$" || true)
  [ -n "$s" ] && [ -n "$e" ] || { echo "FAIL $name (no CLIP START/END: see $log)"; return 1; }
  ffmpeg -loglevel error -y -ss "$(echo "$s/$FPS" | bc -l)" -i "$raw" -t "$(echo "($e-$s)/$FPS" | bc -l)" \
    -c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p -c:a aac -b:a 160k -ar 48000 -movflags +faststart "$out/$name.mp4"
  rm -f "$raw"
  echo "ok   $name: $(echo "($e-$s)/$FPS" | bc) s -> $out/$name.mp4"
}

pids=()
for id in "$@"; do
  one "$id" & pids+=($!)
  while [ "$(jobs -rp | wc -l)" -ge "$JOBS" ]; do sleep 2; done
done
fail=0; for p in "${pids[@]}"; do wait "$p" || fail=1; done

if [ "$reel" = 1 ] && [ "$fail" = 0 ]; then
  : > "$out/reel.txt"; for id in "$@"; do echo "file '$out/${id//:/-}$tag.mp4'" >> "$out/reel.txt"; done
  ffmpeg -loglevel error -y -f concat -safe 0 -i "$out/reel.txt" -c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p -c:a aac -b:a 160k -ar 48000 -movflags +faststart "$out/reel$tag.mp4"
  echo "ok   reel: $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$out/reel$tag.mp4" | cut -d. -f1) s -> $out/reel$tag.mp4"
fi
exit $fail
