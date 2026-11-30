#!/usr/bin/env bash
# The in-world rule's guard (IW1, D51, docs/IN_WORLD.md "How the rule stays true"). Lists every line in game/scripts that
# breaks "everything in the world, under the crosshair": a free mouse, a camera eased away from the player, a frozen walk,
# a screen overlay, PIP talking in a bubble, a floating mark that keeps its size at any distance.
#   tools/inworld-check.sh      prints each hit as allowed (the pause), still to convert (IW2 the switchboard, IW3 the marks),
#                               or NEW; exits 1 if there is anything NEW. Run it before finishing a change to what the player sees.
# Developer tools (game/scripts/Dev) are never seen by players and are not checked. Not in CI (CI stays cheap).
set -uo pipefail
cd "$(git rev-parse --show-toplevel)/game/scripts"

# what breaks the rule
PATTERN='MouseModeEnum\.Visible|LeanTo\(|IsFrozen *=|new CanvasLayer|Hud\.Say|_hud\.Say|FixedSize *= *true'

# file:regex -> why it may stay (allowed) or which item converts it (todo). First match wins.
classify() {
  local file=$1 line=$2
  case "$file" in
    FrontDoor.cs) [[ $line =~ MouseModeEnum\.Visible ]] && { echo "allowed|the pause: PIP's handset raised, the world stopped (the one exception)"; return; } ;;
    World/WorldScreen.cs) [[ $line =~ MouseHand|PointerOnScreen|want ]] && { echo "allowed|the pause: the raised handset is worked with the mouse (MouseHand)"; return; } ;;
    GameRoot.cs)
      [[ $line =~ "new CanvasLayer" ]] && { echo "allowed|the crosshair dot and its hold ring, all that is left on the glass (UI/Hud.cs)"; return; }
      [[ $line =~ IsFrozen ]] && { echo "todo|IW2 the switchboard (and the pause): look and walk held while leaning in"; return; }
      [[ $line =~ LeanTo ]] && { echo "todo|IW2 the switchboard: the camera eased to the board"; return; } ;;
    Ferry.cs) [[ $line =~ "new CanvasLayer" ]] && { echo "allowed|a fade to black over the crossing (no words, nothing to press)"; return; } ;;
    World/SwitchboardStation.cs) echo "todo|IW2 the switchboard: the mouse is the hand while leaning in"; return ;;
    World/TownBuilder.cs|World/PoleLineView.cs) [[ $line =~ FixedSize ]] && { echo "todo|IW3 the floating marks: ▼ \$ ! become things you see from the street"; return; } ;;
  esac
  echo "NEW|breaks the rule: build it under the crosshair or on a thing (docs/IN_WORLD.md)"
}

new=0
declare -A seen
while IFS= read -r hit; do
  file=${hit%%:*}; rest=${hit#*:}; num=${rest%%:*}; line=${rest#*:}
  file=${file#./}
  verdict=$(classify "$file" "$line")
  kind=${verdict%%|*}; why=${verdict#*|}
  [ "$kind" = NEW ] && new=$((new + 1))
  seen["$kind|$why"]+="    $file:$num"$'\n'
done < <(grep -rnE --include=*.cs "$PATTERN" . | grep -v '^\./Dev/')

for kind in allowed todo NEW; do
  for key in "${!seen[@]}"; do
    [ "${key%%|*}" = "$kind" ] || continue
    case $kind in allowed) label="allowed  ";; todo) label="to convert";; NEW) label="NEW      ";; esac
    echo "$label ${key#*|}"
    printf "%s" "${seen[$key]}"
  done
done
if [ $new -gt 0 ]; then echo "INWORLD FAIL: $new new line(s) break the rule"; exit 1; fi
echo "INWORLD OK: only the pause and the crosshair are allowed; the switchboard (IW2) and the floating marks (IW3) are still to convert"
