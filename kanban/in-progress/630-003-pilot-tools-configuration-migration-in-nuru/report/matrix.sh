#!/usr/bin/env bash
# usage: matrix.sh <repo-root> <subdir> <base> <head>
# Runs the dev.jsonc discovery matrix through classify.sh (beside this script).
# The DevCli executable is $DEV when set, else <repo-root>/bin/dev.
# Touches only .tools/devcli/dev.jsonc and .timewarp/dev.jsonc in <repo-root>.
# Both are saved first and restored on exit, including an interrupted run.
# Directories this script creates are removed again only when empty.
#
# Lock and backup: the saved copies live in <git-dir>/matrix-630-003-backup, created
# with one mkdir. That directory is the per-checkout lock: while it exists, a second
# run refuses to start, so it cannot save the first run's scratch files as originals.
# A run that cannot save both copies changes nothing and exits 2. A run that cannot
# restore both copies keeps the directory, prints how to recover, and exits 1.
# A directory left by a killed run (SIGKILL) holds the originals: restore from it, then
# remove it.
#
# Exits 1 when any classifier run fails or the restore fails, 2 on a setup error.
set -u
if [ $# -ne 4 ]; then
  echo "usage: matrix.sh <repo-root> <subdir> <base> <head>  (DevCli: \$DEV or <repo-root>/bin/dev)" >&2
  exit 2
fi
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
root=$(cd "$1" && pwd) || { echo "matrix.sh: no such directory: $1" >&2; exit 2; }
sub=$2; base=$3; head=$4
T=$root/.tools/devcli/dev.jsonc; L=$root/.timewarp/dev.jsonc
gitdir=$(git -C "$root" rev-parse --absolute-git-dir) || { echo "matrix.sh: not a git checkout: $root" >&2; exit 2; }
save=$gitdir/matrix-630-003-backup
if ! mkdir "$save"; then
  if [ -e "$save" ]; then
    echo "matrix.sh: $save exists: another matrix run is active in this checkout, or an earlier run did not restore." >&2
    echo "matrix.sh: when no run is active, restore from it (tools -> $T, legacy -> $L) and remove it." >&2
  else
    echo "matrix.sh: cannot create the backup directory $save" >&2
  fi
  exit 2
fi
# backup <file> <name>: save <file> as $save/<name> and check the copy.
backup() {
  [ -e "$1" ] || return 0
  cp -p "$1" "$save/$2" && cmp -s "$1" "$save/$2"
}
if ! backup "$T" tools || ! backup "$L" legacy; then
  echo "matrix.sh: cannot save $T and $L to $save; nothing changed" >&2
  rm -rf "$save"
  exit 2
fi
created=()
for d in "$root/.tools" "$root/.tools/devcli" "$root/.timewarp"; do
  [ -d "$d" ] || created+=("$d")
done
# put_back <name> <file>: write the saved copy back, or remove <file> when none was saved.
put_back() {
  if [ -e "$save/$1" ]; then
    mkdir -p "$(dirname "$2")" && cp -p "$save/$1" "$2" && cmp -s "$save/$1" "$2"
  else
    rm -f "$2" && [ ! -e "$2" ]
  fi
}
restore() {
  local rc=$? bad=0
  trap - EXIT INT TERM
  put_back tools "$T" || bad=1
  put_back legacy "$L" || bad=1
  for ((i = ${#created[@]} - 1; i >= 0; i--)); do rmdir "${created[i]}" 2>/dev/null || true; done
  if [ $bad -ne 0 ]; then
    echo "matrix.sh: restore failed. The originals are kept in $save:" >&2
    echo "matrix.sh:   tools -> $T, legacy -> $L (a missing name means that file did not exist); then remove $save" >&2
    exit 1
  fi
  rm -rf "$save" || { echo "matrix.sh: restored, but cannot remove $save; remove it by hand" >&2; exit 1; }
  exit $rc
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
