# Ship shared build and dotnet test commands in TimeWarp.Nuru.DevCli

## Description

About 25 of our repositories carry their own copy of `dev build` and `dev test`, so every fix has to be made in each copy. The `build --clean` bug was in about 20 of them. TimeWarp.Nuru.DevCli already ships `clean`, `self-install` and a `test` command for Jaribu runfiles. Add the two that are missing.

## Checklist

- [ ] Compare the copies in our repositories first. Write in `work.md` what they share, what differs, and which differences the shared commands support
- [ ] Add a shared `build`: Release, the repository's solution, the full output with `--verbose`. No clean option, because `dev clean` does that
- [ ] Add a test runner for repositories that use `dotnet test`, beside the Jaribu one, under the same `dev test` command
- [ ] One test class can be run alone, with `--filter-class`
- [ ] Both are opt-in, so a repository with its own command keeps it until it switches
- [ ] Tests for both commands, and documentation that says how a repository switches
- [ ] File a timewarp-ganda task for the option name: its check of a failed CI test looks for `--class` on `dev test` (`services/red-ci-local-check.cs`), and its own dev CLI uses that name too

## Constraints

- **Option name:** keep `--filter-class`. The shared command already has it, and so do timewarp-architecture and timewarp-dev-tools-app. Only ganda uses `--class`.
- `workflow` is not included. It differs more between repositories.
- Size it to what our own repositories need.
- Do not switch other repositories here. timewarp-build-tasks task 039 is the first to switch.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-25), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven approved filing this on 2026-12-25. It is recommendation T11 of the repository review in timewarp-build-tasks task 030, finding RR-dev-cli-02: read `repo-review/recommendations.md` and `repo-review/boundaries/dev-cli/` there. Related: timewarp-ganda task 117 (backlog) is an older plan to share `clean`, `self-install` and `check-version`, which this package already ships. Its checklist does not cover these two commands.
