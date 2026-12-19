#!/usr/bin/env bash
# usage: matrix-check.sh <checkout>
# Scratch check for matrix.sh (beside this script): clones <checkout> into a temporary
# directory and checks that the matrix never loses the original dev.jsonc files.
#   1. normal run: exit 0, both files unchanged
#   2. backup fails (unreadable .tools/devcli/dev.jsonc): exit 2, nothing changed, no backup left
#   3. restore fails (DevCli stub makes the file read-only): exit 1, backup kept with the
#      original bytes, a second run refuses (exit 2), recovery from the backup gives the originals
#   4. overlapping runs: the second exits 2 while the first runs, the first exits 0, files unchanged
# DevCli is $DEV when set, else <checkout>/bin/dev. Exits 1 when any check fails.
set -u
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
src=$(cd "${1:?usage: matrix-check.sh <checkout>}" && pwd) || exit 2
DEV=${DEV:-$src/bin/dev}
[ -x "$DEV" ] || { echo "matrix-check.sh: DevCli executable not found: $DEV" >&2; exit 2; }
work=$(mktemp -d) || exit 2
trap 'chmod -R u+rwX "$work" 2>/dev/null; rm -rf "$work"' EXIT
c=$work/clone
git clone -q "$src" "$c" || exit 2
base=$(git -C "$c" rev-parse HEAD)
mkdir -p "$c/.claude" && echo pilot > "$c/.claude/pilot.txt"
git -C "$c" add .claude/pilot.txt && git -C "$c" -c user.name=check -c user.email=check@invalid commit -qm pilot || exit 2
head=$(git -C "$c" rev-parse HEAD)
git -C "$c" checkout -q "$base" || exit 2
T=$c/.tools/devcli/dev.jsonc; L=$c/.timewarp/dev.jsonc
# Give the checkout both files, the legacy one different, so each check covers two originals.
mkdir -p "$(dirname "$L")" && sed 's#, ".claude/\*\*"##' "$T" > "$L"
bak=$(git -C "$c" rev-parse --absolute-git-dir)/matrix-630-003-backup
sums() { sha1sum "$T" "$L" 2>&1; }
want=$(sums)
fail=0
check() { if eval "$2"; then echo "PASS $1"; else echo "FAIL $1"; fail=1; fi; }
matrix() { DEV=$1 bash "$here/matrix.sh" "$c" . "$base" "$head" > "$work/out.txt" 2> "$work/err.txt"; }

matrix "$DEV"; rc=$?
check "1 normal run exits 0 (got $rc)" '[ $rc -eq 0 ]'
check "1 files unchanged" '[ "$(sums)" = "$want" ]'
check "1 no backup left" '[ ! -e "$bak" ]'

chmod 000 "$T"
matrix "$DEV"; rc=$?
chmod 644 "$T"
check "2 backup failure exits 2 (got $rc)" '[ $rc -eq 2 ]'
check "2 files unchanged" '[ "$(sums)" = "$want" ]'
check "2 no backup left" '[ ! -e "$bak" ]'

stub=$work/dev-lock-file
printf '#!/usr/bin/env bash\nchmod 444 "%s" 2>/dev/null\nchmod 555 "%s"\nexit 0\n' "$T" "$(dirname "$T")" > "$stub"
chmod +x "$stub"
matrix "$stub"; rc=$?
check "3 restore failure exits 1 (got $rc)" '[ $rc -eq 1 ]'
check "3 backup kept with the original .tools bytes" 'cmp -s "$bak/tools" <(git -C "$c" show HEAD:.tools/devcli/dev.jsonc)'
check "3 backup kept with the original legacy bytes" '[ "$(sha1sum < "$bak/legacy")" = "$(sed "s#, \".claude/\\*\\*\"##" "$bak/tools" | sha1sum)" ]'
check "3 message names the backup" 'grep -q "restore failed" "$work/err.txt"'
matrix "$DEV"; rc=$?
check "3 a second run refuses (got $rc)" '[ $rc -eq 2 ] && [ -e "$bak/tools" ]'
chmod 755 "$(dirname "$T")"; chmod 644 "$T"
cp -p "$bak/tools" "$T" && cp -p "$bak/legacy" "$L" && rm -rf "$bak"
check "3 recovery from the backup gives the originals" '[ "$(sums)" = "$want" ]'

slow=$work/dev-slow
printf '#!/usr/bin/env bash\nsleep 2\nexec "%s" "$@"\n' "$DEV" > "$slow"
chmod +x "$slow"
DEV=$slow bash "$here/matrix.sh" "$c" . "$base" "$head" > "$work/a.txt" 2>&1 &
apid=$!
until [ -e "$bak" ] || ! kill -0 $apid 2>/dev/null; do sleep 0.1; done
matrix "$DEV"; brc=$?
wait $apid; arc=$?
check "4 overlapping run refuses (got $brc)" '[ $brc -eq 2 ] && grep -q "another matrix run is active" "$work/err.txt"'
check "4 first run exits 0 (got $arc)" '[ $arc -eq 0 ]'
check "4 files unchanged" '[ "$(sums)" = "$want" ]'
check "4 no backup left" '[ ! -e "$bak" ]'
exit $fail
