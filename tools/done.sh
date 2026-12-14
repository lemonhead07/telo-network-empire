#!/usr/bin/env bash
# The end of a dev session, checked (docs/SESSIONS.md, "Dev session" step 6). Ends with "DONE OK: <item>" or "DONE FAIL".
#
#   tools/done.sh <ITEM> <lane>        e.g. tools/done.sh MAP1 gameplay
#   tools/done.sh <ITEM> <lane> part   the item didn't fit and was split (SESSIONS.md step 5): skips the tick and the archive
#
# Run it last, after the commit and `tools/branches.sh finish <lane>`. It runs `tools/check.sh` and the in-world check,
# then checks the paperwork: the item ticked on the launch path and written up in the archive, NEXT_SESSION.md and the
# session log naming it, the log entry's **Bar:** line (what the work was checked against: POLISH.md, DEPTH.md, IN_WORLD.md,
# the pictures looked at), nothing left uncommitted, and the lane pushed. It lists every problem, not just the first.
# Its last line is what an unattended `/goal` run looks for (SESSIONS.md, "Unattended runs").
set -uo pipefail
cd "$(git rev-parse --show-toplevel)"
item=${1:-}; lane=${2:-}; part=${3:-}
case "$lane" in gameplay|geometry) ;; *) sed -n '2,11p' "$0"; exit 2 ;; esac
[ -n "$item" ] || { sed -n '2,11p' "$0"; exit 2; }
bad=0
ok()   { echo "ok   $1"; }
fail() { echo "FAIL $1"; bad=$((bad + 1)); }

# the game: build, sim tests, smoke, docs
if out=$(tools/check.sh 2>&1); then ok "tools/check.sh: $(echo "$out" | grep -E '^ok ' | cut -c6- | sed -E 's/ \([0-9]+ s\)//' | paste -sd ';' | sed 's/;/; /g' | cut -c1-140)"
else fail "tools/check.sh: $(echo "$out" | grep 'CHECK FAIL')"; echo "$out" | tail -12 | sed 's/^/     /'; fi

# nothing floats (D51)
if out=$(tools/inworld-check.sh 2>&1); then ok "in the world: nothing new floats"
else fail "in the world: $(echo "$out" | grep 'INWORLD FAIL')"; echo "$out" | grep -A2 '^NEW' | sed 's/^/     /'; fi

# the paperwork
plan=docs/BUILD_PLAN.md; done_=docs/archive/BUILD_PLAN_DONE.md; log=docs/archive/SESSION_LOG.md
line=$(grep -E "^- .*\*\*$item\*\*" "$plan" | head -1)
if [ "$part" = part ]; then ok "launch path: $item was split, so not ticked yet"; line=""
elif [ -z "$line" ]; then ok "launch path: $item isn't on it (a backlog item)"
elif [[ "$line" == *✅* ]]; then ok "launch path: $item ticked"
else fail "launch path: $item isn't ticked ($plan)"; fi
if [ "$part" != part ] && grep -qE "^$item\. " "$plan"; then fail "$item's write-up is still in $plan: move it to $done_"; fi
if [ -n "$line" ] && ! grep -qE "^$item\. ✅" "$done_"; then fail "$item isn't written up as done in $done_"; fi
grep -q "$item" docs/NEXT_SESSION.md && ok "NEXT_SESSION.md names $item" || fail "NEXT_SESSION.md doesn't name $item: replace 'Where things stand'"
entry=$(awk '/^## /{n++} n==1' "$log")
if ! head -1 <<<"$entry" | grep -q "$item"; then fail "the session log's top entry isn't $item's ($log)"
elif ! grep -q '^- \*\*Bar:\*\*' <<<"$entry"; then fail "$item's log entry has no **Bar:** line (SESSIONS.md, step 6)"
else ok "session log: $item's entry, with its Bar line"; fi

# committed and pushed
[ -z "$(git status --porcelain)" ] && ok "nothing uncommitted" || fail "uncommitted changes: commit, then tools/branches.sh finish $lane"
git fetch -q origin "feature/$lane" 2>/dev/null
if git merge-base --is-ancestor HEAD "origin/feature/$lane" 2>/dev/null; then ok "pushed into feature/$lane"
else fail "not in feature/$lane yet: run tools/branches.sh finish $lane"; fi

if [ $bad -eq 0 ]; then
  # Close any active message-board claim for this item automatically
  if [ -x tools/board.sh ] && tools/board.sh status --no-fetch 2>/dev/null | grep -qiE "^claim[[:space:]]+${item}[[:space:]]"; then
    if [ "$part" = part ]; then
      tools/board.sh release "$item" "$item split/paused after passing partial checks ($lane)" --lane "$lane" || true
    else
      tools/board.sh done "$item" "$item finished and passed tools/done.sh ($lane)" --lane "$lane" || true
    fi
  fi
  echo "DONE OK: $item ($lane lane)"
else
  echo "DONE FAIL: $bad problem(s) above"
  exit 1
fi
