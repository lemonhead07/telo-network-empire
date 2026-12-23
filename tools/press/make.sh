#!/usr/bin/env bash
# The store pictures (MK1): render every shot in tools/press/shots.json from the real game, then cut the capsules and the
# contact sheet into docs/marketing/press/ (tools/press/compose.py).
#
#   tools/press/make.sh                 everything (about 15 minutes here: one Godot run per start, each ~2 min to boot)
#   tools/press/make.sh van-coast,poles only those shots (the others' renders are kept from the last run)
#
# Renders go to $PRESS_WORK (default: /tmp/telo-press), so a partial run still composes from the last full one.
# In a cloud session it runs under xvfb (no screen there); the screen is 4K so the library hero can render at 3840 wide.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
GODOT=${GODOT:-godot}
WORK=${PRESS_WORK:-/tmp/telo-press}
mkdir -p "$WORK"
only=${1:-}

# the starts the shots need, in the order they first appear
starts=$(python3 - "$only" <<'EOF'
import json, re, sys
only = [s for s in sys.argv[1].split(",") if s]
shots = json.loads(re.sub(r"^\s*//.*$", "", open("tools/press/shots.json").read(), flags=re.M))
seen = []
for s in shots:
    if (not only or s["id"] in only) and s["from"] not in seen:
        seen.append(s["from"])
print(" ".join(seen))
EOF
)

extra=()
if [ -n "${GODOT_ARGS:-}" ]; then read -r -a extra <<< "$GODOT_ARGS"; fi
if [ -z "${DISPLAY:-}" ] && ! compgen -G "/usr/share/vulkan/icd.d/*.json" > /dev/null; then
  extra+=(--rendering-driver opengl3 --audio-driver Dummy)
fi
run() { if [ -n "${DISPLAY:-}" ]; then "$@"; else xvfb-run -a -s "-screen 0 3840x2160x24" "$@"; fi; }
for from in $starts; do
  args=(--shots=press "--shot=$WORK/x.png")
  [ "$from" = start ] || args=("--from=$from" "${args[@]}")
  [ -z "$only" ] || args+=("--press=$only")
  echo "press: rendering the shots from $from"
  run "$GODOT" --path game --resolution 1920x1080 "${extra[@]}" -- "${args[@]}" > "$WORK/$from.log" 2>&1 || true
  grep -E "^PRESS|PRESS .*skipped" "$WORK/$from.log" || { echo "press: the $from run took no shots; see $WORK/$from.log"; exit 1; }
done
python3 tools/press/compose.py "$WORK"
