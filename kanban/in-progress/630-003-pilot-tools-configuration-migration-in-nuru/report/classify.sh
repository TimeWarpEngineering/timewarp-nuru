#!/usr/bin/env bash
# usage: classify.sh <repo-dir> <base> <head> [subdir]
repo=$1; base=$2; head=$3; sub=${4:-.}
ev=$(mktemp); printf '{"pull_request":{"base":{"sha":"%s"},"head":{"sha":"%s"}}}' "$base" "$head" > "$ev"
out=$(mktemp)
(cd "$repo/$sub" && env -u GITHUB_ACTIONS -u GH_TOKEN GITHUB_EVENT_NAME=pull_request GITHUB_EVENT_PATH="$ev" GITHUB_OUTPUT="$out" /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-nuru/task-630-003-pilot-tools-configuration-migration-in-nuru/bin/dev workflow --stage classify 2>&1 | grep -v '^green-key' ; echo "exit=$? output=$(grep code= $out)")
rm -f "$ev" "$out"
