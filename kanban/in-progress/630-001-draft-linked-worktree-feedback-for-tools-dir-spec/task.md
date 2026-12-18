# Draft linked-worktree feedback for tools-dir spec

## Description

Prepare TimeWarp's first upstream contribution based on Nuru 629 and send the proposal to the TimeWarp owner for review. The destination is [tools-dir/spec](https://github.com/tools-dir/spec). The filing-time scan of issues through #9 found no matching specification feedback.

## Checklist

- [x] Recheck open and closed issues and discussions for linked-worktree discovery. If a matching thread exists, adapt the draft as feedback for that thread.
- [x] Check the current specification section and share the final draft and proposed destination with the TimeWarp owner. Get explicit approval before posting to the external repository.

## Proposed issue

**Title:** Specify .tools discovery from linked Git worktrees

Section 7 would benefit from an explicit linked-worktree example. TimeWarp uses one Git worktree per task and often invokes developer tools from a nested directory. In a linked worktree, `.git` is a file and the shared Git metadata lives elsewhere. A tool that uses the primary checkout or the shared metadata directory can read configuration from a different task.

Would you add wording that repository-local discovery from a nested directory resolves `.tools/<tool>/` relative to the root of the **current checkout or worktree**? In Git, a command such as `git -C <invocation-directory> rev-parse --show-toplevel` illustrates the intended result. For example, a tool invoked under `/src/project-task/source/tool` would look in `/src/project-task/.tools/<tool>/`, even when the primary checkout is `/src/project`.

An accompanying migration example could show explicit configuration taking precedence over the tool-owned path, then the legacy repository location, then the tool's existing user or default settings. Tools can diagnose conflicting repository files without silently merging them. This allows old and new tool versions to coexist during a staged migration.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-18)

## Resume note

Steven approved the final draft and explicitly authorized posting it upstream on 2026-12-18. The approved issue was posted and its title and body verified at https://github.com/tools-dir/spec/issues/10. Record the existing issue URL and approval in the task results, tick the completed checklist item, and finish through the normal task walk. Do not create another upstream issue.
