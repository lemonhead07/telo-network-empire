#!/usr/bin/env bash
# Branch helper for AI sessions (docs/BRANCHES.md). Only AI sessions work on this repo, so this does the bookkeeping.
#
#   tools/branches.sh                 how far each lane is ahead of master, and every branch holding work in neither lane nor master
#   tools/branches.sh start <lane>    session start: merge master and the lane into the current branch, and show the message board
#   tools/branches.sh finish <lane>   session end: merge the current branch into the lane and push the lane
#   tools/branches.sh cleanup [--apply]  list (or with --apply, delete) remote branches already merged into master or a lane
#
# <lane> is "gameplay" or "geometry" (feature/gameplay, feature/geometry). Nothing here ever pushes to master.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

fetch() {
  for i in 1 2 3 4; do git fetch -q origin '+refs/heads/*:refs/remotes/origin/*' && return 0; sleep $((i * 2)); done
  echo "git fetch failed" >&2; return 1
}

lane_ref() {
  case "${1:-}" in
    gameplay|feature/gameplay) echo feature/gameplay ;;
    geometry|feature/geometry) echo feature/geometry ;;
    *) echo "lane must be gameplay or geometry" >&2; exit 2 ;;
  esac
}

stranded() {
  # work not reachable from master or either lane, newest first
  local found=0
  while read -r b; do
    case "$b" in origin|origin/HEAD|origin/master|origin/main|origin/feature/gameplay|origin/feature/geometry|origin/agent-board) continue ;; esac
    local n
    n=$(git rev-list --count "$b" --not origin/master origin/feature/gameplay origin/feature/geometry 2>/dev/null || echo 0)
    [ "$n" -gt 0 ] || continue
    found=1
    printf '%3s commit(s)  %-45s %s\n' "$n" "${b#origin/}" "$(git log -1 --format='%cs  %s' "$b" | cut -c1-80)"
  done < <(git for-each-ref --sort=-committerdate --format='%(refname:short)' refs/remotes/origin)
  [ "$found" = 1 ] || echo "nothing stranded: every branch's work is in master or a lane"
}

cmd=${1:-list}
case "$cmd" in
  list)
    fetch
    for l in feature/gameplay feature/geometry; do
      echo "$l: $(git rev-list --count origin/master..origin/$l) ahead of master, $(git rev-list --count origin/$l..origin/master) behind"
    done
    echo "Branches with work in neither lane nor master:"
    stranded
    ;;
  start)
    lane=$(lane_ref "${2:-}")
    fetch
    git merge --no-edit origin/master
    git merge --no-edit "origin/$lane"
    echo
    echo "Up to date with master and $lane. Stranded work elsewhere (check before building it again):"
    stranded
    if [ -x tools/board.sh ]; then
      echo
      tools/board.sh read --compact || true
    fi
    ;;
  finish)
    lane=$(lane_ref "${2:-}")
    here=$(git rev-parse --abbrev-ref HEAD)
    [ -z "$(git status --porcelain)" ] || { echo "commit your work first" >&2; exit 1; }
    fetch
    git merge --no-edit "origin/$lane"          # bring in anything the lane got meanwhile
    for i in 1 2 3 4; do git push -q origin "HEAD:$here" && break; sleep $((i * 2)); done
    for i in 1 2 3 4; do git push -q origin "HEAD:refs/heads/$lane" && break; sleep $((i * 2)); done
    echo "$here is merged into $lane and pushed."
    ahead=$(git rev-list --count "origin/master..HEAD")
    repo=$(git remote get-url origin | sed -E 's#(\.git)?$##' | awk -F/ '{print $(NF-1)"/"$NF}')
    other=feature/geometry; [ "$lane" = feature/geometry ] && other=feature/gameplay
    other_ahead=$(git rev-list --count "origin/master..origin/$other" 2>/dev/null || echo 0)
    # the note every session ends with (BRANCHES.md, "Pull requests into master"): paste it to the owner as it is
    echo
    echo "Git: what to do"
    if [ "$ahead" -gt 0 ]; then
      echo "- $lane is $ahead commit(s) ahead of master. Make sure its standing PR '$lane -> master' is open, then the owner merges it:"
      echo "  https://github.com/$repo/compare/master...$lane"
    else
      echo "- $lane is level with master: nothing to merge from this lane."
    fi
    if [ "$other_ahead" -gt 0 ]; then
      echo "- $other is also $other_ahead commit(s) ahead: merge whichever lane finished first; the other picks master up at its next start."
    fi
    echo "- Old branches: tools/branches.sh cleanup lists merged remote branches safe to delete (run with --apply to remove them)."
    if [ -x tools/board.sh ]; then
      echo "- Message board: close your claim if still open (tools/board.sh done <ITEM> \"summary\" --lane ${lane#feature/})."
    fi
    ;;
  cleanup)
    apply=0
    [ "${2:-}" = "--apply" ] && apply=1
    fetch
    merged=()
    while read -r b; do
      case "$b" in origin|origin/HEAD|origin/master|origin/feature/gameplay|origin/feature/geometry|origin/agent-board) continue ;; esac
      if git merge-base --is-ancestor "$b" origin/master 2>/dev/null \
         || git merge-base --is-ancestor "$b" origin/feature/gameplay 2>/dev/null \
         || git merge-base --is-ancestor "$b" origin/feature/geometry 2>/dev/null; then
        merged+=("${b#origin/}")
      fi
    done < <(git for-each-ref --sort=refname --format='%(refname:short)' refs/remotes/origin)
    if [ "${#merged[@]}" -eq 0 ]; then
      echo "No merged remote branches to clean up."
      exit 0
    fi
    echo "Remote branches 100% merged into master or a lane (${#merged[@]}):"
    printf '  %s\n' "${merged[@]}"
    if [ "$apply" -eq 0 ]; then
      echo
      echo "Dry run. Re-run with 'tools/branches.sh cleanup --apply' to delete these on origin."
      exit 0
    fi
    git push origin --delete "${merged[@]}"
    git fetch --prune -q origin
    echo "Deleted ${#merged[@]} merged remote branch(es)."
    ;;
  *) sed -n '2,9p' "$0"; exit 2 ;;
esac
