#!/usr/bin/env bash
# One command that says whether the game is healthy (CU1, docs/archive/CLEANUP_PLAN.md). Ends with "CHECK OK" or "CHECK FAIL: <step>".
#
#   tools/check.sh          build + sim tests + headless --smoke + docs (about 80 s). Run before a commit that changes rules.
#   tools/check.sh quick    the game build only (about 15 s): run after every change. Fails on any warning.
#   tools/check.sh docs     the notes' size budgets and their links (instant)
#   tools/check.sh nosmoke  everything but the smoke test (no Godot needed)
#
# GODOT=/path/to/godot picks the Godot binary (default: godot on the PATH). Used by .github/workflows/check.yml too.
set -uo pipefail
cd "$(git rev-parse --show-toplevel)"
GODOT=${GODOT:-godot}
LOGS=$(mktemp -d)
trap 'rm -rf "$LOGS"' EXIT
mode=${1:-all}

fail() { echo "CHECK FAIL: $1"; [ -f "$LOGS/$2" ] && { echo "--- last lines of the $2 log ---"; tail -25 "$LOGS/$2"; }; exit 1; }
timed() { local t=$SECONDS; "$@"; local r=$?; DUR=$((SECONDS - t)); return $r; }

build() {
  timed dotnet build game/Telo.Game.csproj --nologo -v q > "$LOGS/build" 2>&1 || fail "game build" build
  local w; w=$(grep -E "warning [A-Z]+[0-9]+" "$LOGS/build" | sed 's/ \[.*//' | sort -u | wc -l)
  [ "$w" -eq 0 ] || { grep -E "warning [A-Z]+[0-9]+" "$LOGS/build" | sed 's/ \[.*//' | sort -u; fail "game build has $w warning(s): fix them" build; }
  echo "ok   game build, 0 warnings (${DUR} s)"
}

tests() {
  # the test project, not Telo.slnx: the .NET 8 SDK can't read .slnx files
  timed dotnet test tests/Telo.Sim.Tests --nologo > "$LOGS/tests" 2>&1 || { grep -E "^\s+Failed |error" "$LOGS/tests" | head -20; fail "sim tests" tests; }
  echo "ok   sim tests: $(grep -oE "Passed: +[0-9]+" "$LOGS/tests" | grep -oE "[0-9]+") passed (${DUR} s)"
}

smoke() {
  command -v "$GODOT" > /dev/null || fail "no Godot binary ($GODOT); set GODOT=/path/to/godot" none
  [ -d game/.godot/imported ] || "$GODOT" --headless --path game --import > "$LOGS/import" 2>&1 || true
  timed "$GODOT" --headless --path game -- --smoke > "$LOGS/smoke" 2>&1
  local r=$?
  grep -q "SMOKE OK" "$LOGS/smoke" && [ $r -eq 0 ] || { grep -E " FAIL" "$LOGS/smoke" | head -10; fail "smoke test (exit $r)" smoke; }
  echo "ok   smoke: $(grep "SMOKE OK" "$LOGS/smoke" | cut -c1-110) (${DUR} s)"
}

docs() {
  local bad=0
  # size budgets: these files are read at the start of every session (SESSIONS.md, "Keep the notes small")
  while read -r f max; do
    local kb=$(( $(wc -c < "$f") / 1024 ))
    if [ "$kb" -gt "$max" ]; then echo "     $f is $kb KB, over its $max KB budget: move history to docs/archive/"; bad=1; fi
  done <<'EOF'
CLAUDE.md 15
docs/NEXT_SESSION.md 8
docs/BUILD_PLAN.md 36
EOF
  # links: every relative markdown link, and every doc named in backticks, must point at a file that exists
  local missing
  missing=$(python3 - <<'PY'
import os, re, subprocess
files = subprocess.run(["git", "ls-files", "--cached", "--others", "--exclude-standard", "*.md"], capture_output=True, text=True).stdout.split()
names = {os.path.basename(f) for f in files}
out = []
for f in files:
    if f.startswith("docs/archive/") or f == "TELO_GAMEPLAY_HANDOFF.md":
        continue  # history (and the handoff, which names an older repository's files)
    text = open(f, encoding="utf-8").read()
    for m in re.finditer(r"\]\(([^)#\s]+)(#[^)]*)?\)", text):
        link = m.group(1)
        if re.match(r"[a-z]+:", link):
            continue
        if not os.path.exists(os.path.normpath(os.path.join(os.path.dirname(f), link))):
            out.append(f"{f}: link to {link}")
    for m in re.finditer(r"`(?:[\w./-]*/)?([A-Z][A-Z0-9_]+\.md)`", text):
        if m.group(1) not in names:
            out.append(f"{f}: names {m.group(1)}")
print("\n".join(sorted(set(out))))
PY
)
  if [ -n "$missing" ]; then echo "$missing" | sed 's/^/     missing: /' | head -20; bad=1; fi
  [ $bad -eq 0 ] || fail "docs" none
  echo "ok   docs: within budget, links resolve"
}

case "$mode" in
  quick) build ;;
  docs)  docs ;;
  all)   build; tests; smoke; docs ;;
  nosmoke) build; tests; docs ;;
  *)     sed -n '2,9p' "$0"; exit 2 ;;
esac
rm -rf "$LOGS"
echo "CHECK OK"
