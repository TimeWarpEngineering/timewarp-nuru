# Review framework

## Budget (by-diff)

- Lines changed: 135
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

# Review framework — task 618

**Date:** 2026-12-08
**Host task:** kanban/in-progress/618-use-generated-regex-in-nupkg-layout-check-to-avoid-syslib1045/
**Diff scope:** branch `task/618-use-generated-regex-in-nupkg-layout-check-to-avoid` vs `master` (product commit `91d015a6`); one product file, `source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs`
**Plan / brief:** replace the runtime `Regex` field in `NupkgLayoutCheck` with a `[GeneratedRegex]` partial method so consumer dev CLIs that raise `SYSLIB1045` to an error compile the shipped content file
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** reviewer claude `760b8331-c085-47fa-9df4-d265d8823875`; implementer claude `2bdcde41-1ab8-4916-8195-3ff104dab84c`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
