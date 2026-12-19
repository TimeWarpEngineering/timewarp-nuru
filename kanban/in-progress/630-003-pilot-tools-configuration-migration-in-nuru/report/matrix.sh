#!/usr/bin/env bash
# usage: matrix.sh <repo-root> <run-dir-relative> <base> <head>
root=$1; sub=$2; base=$3; head=$4
T=$root/.tools/devcli/dev.jsonc; L=$root/.timewarp/dev.jsonc
orig=$(mktemp); cp "$T" "$orig"
reset() { rm -rf "$root/.tools/devcli" "$root/.timewarp"; }
noclaude() { sed 's#, ".claude/\*\*"##' "$orig"; }
run() { echo "### $1"; /tmp/630-003/classify.sh "$root" "$base" "$head" "$sub" | grep -v '^Detected\|^=\+$\|CI/CD Pipeline\|^$'; }
reset; mkdir -p "$(dirname "$T")"; cp "$orig" "$T"; run "new-only (expect skip)"
reset; mkdir -p "$(dirname "$L")"; cp "$orig" "$L"; run "legacy-only (expect skip)"
reset; mkdir -p "$(dirname "$T")" "$(dirname "$L")"; cp "$orig" "$T"; cp "$orig" "$L"; run "both identical (expect skip, no warning)"
reset; mkdir -p "$(dirname "$T")" "$(dirname "$L")"; cp "$orig" "$T"; noclaude > "$L"; run "both different, .tools has .claude (expect skip + warning)"
reset; mkdir -p "$(dirname "$T")" "$(dirname "$L")"; noclaude > "$T"; cp "$orig" "$L"; run "both different, legacy has .claude (expect build + warning: .tools wins)"
reset; run "absent (expect build: defaults)"
reset; mkdir -p "$(dirname "$T")" "$(dirname "$L")"; echo '{ "pullRequestBuild": ' > "$T"; cp "$orig" "$L"; run "malformed .tools, valid legacy (expect build naming .tools, no fallback)"
reset; mkdir -p "$(dirname "$T")"; cp "$orig" "$T"; rm -f "$orig"
(cd "$root" && git status --short)
