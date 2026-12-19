#!/usr/bin/env bash
# usage: classify.sh <repo-dir> <base> <head> [subdir]
# Runs `dev workflow --stage classify` for a pull request from <base> to <head>,
# with the working directory <repo-dir>/<subdir>.
# The DevCli executable is $DEV when set, else <repo-dir>/bin/dev.
# Prints the classifier output, then `exit=<dev exit code> output=<code= line>`.
# Exits with the DevCli exit code, or 2 on a usage error.
set -u
if [ $# -lt 3 ]; then
  echo "usage: classify.sh <repo-dir> <base> <head> [subdir]  (DevCli: \$DEV or <repo-dir>/bin/dev)" >&2
  exit 2
fi
repo=$(cd "$1" && pwd) || { echo "classify.sh: no such directory: $1" >&2; exit 2; }
base=$2; head=$3; sub=${4:-.}
dev=${DEV:-$repo/bin/dev}
if [ ! -x "$dev" ]; then
  echo "classify.sh: DevCli executable not found: $dev (set DEV to a built dev binary)" >&2
  exit 2
fi
ev=$(mktemp); out=$(mktemp); log=$(mktemp)
trap 'rm -f "$ev" "$out" "$log"' EXIT
printf '{"pull_request":{"base":{"sha":"%s"},"head":{"sha":"%s"}}}' "$base" "$head" > "$ev"
(cd "$repo/$sub" && env -u GITHUB_ACTIONS -u GH_TOKEN GITHUB_EVENT_NAME=pull_request \
  GITHUB_EVENT_PATH="$ev" GITHUB_OUTPUT="$out" "$dev" workflow --stage classify) > "$log" 2>&1
rc=$?
grep -v '^green-key' "$log" || true
echo "exit=$rc output=$(grep code= "$out" || true)"
exit $rc
