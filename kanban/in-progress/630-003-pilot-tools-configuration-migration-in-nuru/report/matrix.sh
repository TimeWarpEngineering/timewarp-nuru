#!/usr/bin/env bash
# usage: matrix.sh <repo-root> <subdir> <base> <head>
# Runs the dev.jsonc discovery matrix through classify.sh (beside this script).
# The DevCli executable is $DEV when set, else <repo-root>/bin/dev.
# Touches only .tools/devcli/dev.jsonc and .timewarp/dev.jsonc in <repo-root>.
# Both are saved first and restored on exit, including an interrupted run.
# Directories this script creates are removed again only when empty.
# Exits non-zero when any classifier run fails.
# Run one matrix per checkout at a time: a second run would save the first run's scratch files.
set -u
if [ $# -ne 4 ]; then
  echo "usage: matrix.sh <repo-root> <subdir> <base> <head>  (DevCli: \$DEV or <repo-root>/bin/dev)" >&2
  exit 2
fi
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
root=$(cd "$1" && pwd) || { echo "matrix.sh: no such directory: $1" >&2; exit 2; }
sub=$2; base=$3; head=$4
T=$root/.tools/devcli/dev.jsonc; L=$root/.timewarp/dev.jsonc
save=$(mktemp -d)
created=()
for d in "$root/.tools" "$root/.tools/devcli" "$root/.timewarp"; do
  [ -d "$d" ] || created+=("$d")
done
[ -e "$T" ] && cp -p "$T" "$save/tools"
[ -e "$L" ] && cp -p "$L" "$save/legacy"
restore() {
  rm -f "$T" "$L"
  if [ -e "$save/tools" ]; then mkdir -p "$(dirname "$T")"; cp -p "$save/tools" "$T"; fi
  if [ -e "$save/legacy" ]; then mkdir -p "$(dirname "$L")"; cp -p "$save/legacy" "$L"; fi
  for ((i = ${#created[@]} - 1; i >= 0; i--)); do rmdir "${created[i]}" 2>/dev/null || true; done
  rm -rf "$save"
}
trap restore EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
# The matrix source is the saved .tools copy, else the saved legacy copy.
if [ -e "$save/tools" ]; then orig=$save/tools
elif [ -e "$save/legacy" ]; then orig=$save/legacy
else echo "matrix.sh: neither $T nor $L exists" >&2; exit 2; fi
failed=0
reset() { rm -f "$T" "$L"; }
put() { mkdir -p "$(dirname "$2")"; cp "$1" "$2"; }
noclaude() { sed 's#, ".claude/\*\*"##' "$orig"; }
run() {
  echo "### $1"
  local out rc
  out=$(bash "$here/classify.sh" "$root" "$base" "$head" "$sub"); rc=$?
  printf '%s\n' "$out" | grep -v '^Detected\|^=\+$\|CI/CD Pipeline\|^$' || true
  if [ $rc -ne 0 ]; then echo "matrix.sh: classifier failed (exit $rc) for: $1" >&2; failed=1; fi
}
reset; put "$orig" "$T"; run "new-only (expect skip)"
reset; put "$orig" "$L"; run "legacy-only (expect skip)"
reset; put "$orig" "$T"; put "$orig" "$L"; run "both identical (expect skip, no warning)"
reset; put "$orig" "$T"; mkdir -p "$(dirname "$L")"; noclaude > "$L"; run "both different, .tools has .claude (expect skip + warning)"
reset; mkdir -p "$(dirname "$T")"; noclaude > "$T"; put "$orig" "$L"; run "both different, legacy has .claude (expect build + warning: .tools wins)"
reset; run "absent (expect build: defaults)"
reset; mkdir -p "$(dirname "$T")"; echo '{ "pullRequestBuild": ' > "$T"; put "$orig" "$L"; run "malformed .tools, valid legacy (expect build naming .tools, no fallback)"
exit $failed
