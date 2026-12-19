#!/usr/bin/env bash
# usage: verify.sh <checkout>
# Verifies Nuru 633 (pilot paths -> .tools/timewarp/) from <checkout>, which must hold the moved
# files at HEAD. <checkout> itself is never edited: every probe runs in a detached scratch linked
# worktree of the same repository (it shares origin/master) and in a scratch clone, both removed
# on exit. DevCli is $DEV, else <checkout>/bin/dev; ganda is the one on PATH.
# Prints PASS/FAIL per check and exits with the number of failures.
set -u
repo=$(cd "${1:?usage: verify.sh <checkout>}" && pwd)
classify="$repo/kanban/done/630-003-pilot-tools-configuration-migration-in-nuru/report/classify.sh"
export DEV=${DEV:-$repo/bin/dev}
[ -x "$DEV" ] || { echo "verify.sh: DevCli executable not found: $DEV" >&2; exit 2; }
V=.tools/timewarp/dev-cli/dev.jsonc; VA=.tools/timewarp/ganda/audit
P=.tools/devcli/dev.jsonc; PA=.tools/ganda/audit
base=$(git -C "$repo" merge-base origin/master HEAD)
head=$(git -C "$repo" rev-parse HEAD)
scratch=$(mktemp -d); wt=$scratch/linked; clone=$scratch/clone
cleanup() { git -C "$repo" worktree remove --force "$wt" >/dev/null 2>&1; rm -rf "$scratch"; }
trap cleanup EXIT
trap 'exit 130' INT TERM
fails=0
check() { # name, command (eval'd); prints PASS or FAIL
  if eval "$2" >/dev/null 2>&1; then echo "PASS $1"; else echo "FAIL $1"; fails=$((fails+1)); fi
}
cls() { bash "$classify" "$1" "$2" "$3" "${4:-.}" 2>&1; }
audit() { (cd "$1" && ganda repo audit --verbose 2>&1 | sed 's/\x1b\[[0-9;]*m//g'); }
commit() { git -C "$1" -c user.name=verify -c user.email=verify@invalid commit -q --no-verify -m "$2"; }

echo "env: ganda $(ganda --version 2>&1 | head -1); $("$DEV" --version 2>&1 | head -1); git $(git --version | cut -d' ' -f3)"
echo "base $base head $head"

# 1. Bytes preserved: each moved blob equals the pilot blob on the base.
for f in dev-cli/dev.jsonc:devcli/dev.jsonc ganda/audit/line-cap-baseline.json:ganda/audit/line-cap-baseline.json ganda/audit/suppression-baseline.json:ganda/audit/suppression-baseline.json; do
  new=.tools/timewarp/${f%%:*}; old=.tools/${f##*:}
  check "bytes $old -> $new" '[ "$(git -C "$repo" rev-parse "$base:$old")" = "$(git -C "$repo" rev-parse "$head:$new")" ]'
done
check "no pilot copy left at head" '! git -C "$repo" cat-file -e "$head:$P" && ! git -C "$repo" cat-file -e "$head:$PA/line-cap-baseline.json" && ! git -C "$repo" cat-file -e "$head:$PA/suppression-baseline.json"'

# 2. Linked worktree (scratch, at head): effective config from the vendor file, root and nested.
git -C "$repo" worktree add -q --detach "$wt" "$head"
echo probe > "$wt/.claude/vendor-probe.txt"; git -C "$wt" add .claude/vendor-probe.txt; commit "$wt" probe
probe=$(git -C "$wt" rev-parse HEAD)
out=$(cls "$wt" "$head" "$probe"); check "linked: .claude-only change skips (nonBuildPaths read from $V)" 'grep -q "code=false" <<<"$out"'
check "linked: no conflict warning" '! grep -q "exist and differ" <<<"$out"'
out=$(cls "$wt" "$head" "$probe" source/timewarp-nuru-devcli); check "linked nested dir: skips" 'grep -q "code=false" <<<"$out"'
git -C "$wt" reset -q --hard "$head"
# The move alone (no other edit) builds.
git -C "$wt" checkout -q --detach "$base"
mkdir -p "$wt/.tools/timewarp/dev-cli" "$wt/$VA"
git -C "$wt" mv "$P" "$V"; git -C "$wt" mv "$PA/line-cap-baseline.json" "$VA/"; git -C "$wt" mv "$PA/suppression-baseline.json" "$VA/"
commit "$wt" move-only; moveonly=$(git -C "$wt" rev-parse HEAD)
out=$(cls "$wt" "$base" "$moveonly"); check "move-only pull request builds" 'grep -q "code=true" <<<"$out" && grep -q "Build path changed: .tools/" <<<"$out"'
git -C "$wt" checkout -q --detach "$head"

# 3. Audit ratchets on the vendor baselines (the origin ref still has the pilot files).
out=$(audit "$wt"); check "linked: audit passes, suppressions and line cap" 'grep -q "analyzer-suppressions *│ *PASS" <<<"$out" && grep -q "source-file-line-cap *│ *PASS" <<<"$out"'
src=$(git -C "$wt" ls-files 'source/timewarp-nuru-analyzers/*.cs' | head -1)
doc=.agent/workspace/2025-12-24T21-30-00_opencode-session-archiver-design.md
printf '#pragma warning disable CA1822\n' >> "$wt/$src"; for i in $(seq 30); do echo "ratchet $i" >> "$wt/$doc"; done
out=$(audit "$wt")
check "ratchet: extra suppression fails and names $VA/suppression-baseline.json" 'grep -q "analyzer-suppressions *│ *FAIL" <<<"$out" && grep -q "$VA/suppression-baseline.json" <<<"$out"'
check "ratchet: over-cap file fails" 'grep -q "source-file-line-cap *│ *FAIL" <<<"$out"'
git -C "$wt" checkout -q -- "$src" "$doc"

# 4. Rollback to the pilot paths (same bytes) in the same linked worktree.
mkdir -p "$wt/.tools/devcli" "$wt/$PA"
git -C "$wt" mv "$V" "$P"; git -C "$wt" mv "$VA/line-cap-baseline.json" "$PA/"; git -C "$wt" mv "$VA/suppression-baseline.json" "$PA/"
commit "$wt" rollback; rb=$(git -C "$wt" rev-parse HEAD)
check "rollback: bytes equal base" '[ -z "$(git -C "$wt" diff --name-only "$base" "$rb" -- .tools)" ]'
echo probe > "$wt/.claude/vendor-probe.txt"; git -C "$wt" add .claude/vendor-probe.txt; commit "$wt" probe
out=$(cls "$wt" "$rb" "$(git -C "$wt" rev-parse HEAD)"); check "rollback: .claude-only change skips (nonBuildPaths read from $P)" 'grep -q "code=false" <<<"$out"'
git -C "$wt" reset -q --hard "$rb"
out=$(audit "$wt"); check "rollback: audit passes" 'grep -q "analyzer-suppressions *│ *PASS" <<<"$out" && grep -q "source-file-line-cap *│ *PASS" <<<"$out"'
printf '#pragma warning disable CA1822\n' >> "$wt/$src"
out=$(audit "$wt"); check "rollback ratchet: extra suppression fails and names $PA/suppression-baseline.json" 'grep -q "analyzer-suppressions *│ *FAIL" <<<"$out" && grep -q "$PA/suppression-baseline.json" <<<"$out"'
git -C "$wt" checkout -q -- "$src"

# 5. Clean (non-linked) clone at head.
git clone -q --no-local --no-checkout "$repo" "$clone"; git -C "$clone" checkout -q --detach "$head"
check "clean clone: .git is a directory" '[ -d "$clone/.git" ]'
echo probe > "$clone/.claude/vendor-probe.txt"; git -C "$clone" add .claude/vendor-probe.txt; commit "$clone" probe
out=$(cls "$clone" "$head" "$(git -C "$clone" rev-parse HEAD)" source); check "clean clone nested dir: skips (vendor config)" 'grep -q "code=false" <<<"$out"'
echo x >> "$clone/readme.md"; git -C "$clone" add readme.md; commit "$clone" readme
out=$(cls "$clone" "$head" "$(git -C "$clone" rev-parse HEAD)"); check "clean clone: readme.md builds (buildPaths from vendor config)" 'grep -q "code=true" <<<"$out" && grep -q "Build path changed: readme.md" <<<"$out"'

echo "failures: $fails"
exit $fails
