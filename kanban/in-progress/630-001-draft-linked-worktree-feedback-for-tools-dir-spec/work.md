# Work: Draft linked-worktree feedback for tools-dir spec

## Goal (implementer restatement)

- Goal: prepare TimeWarp's first upstream contribution, based on Nuru 629, and send the proposal to the TimeWarp owner for review. Destination: tools-dir/spec.
- Item 1: recheck open and closed issues and discussions for linked-worktree discovery. If a matching thread exists, adapt the draft as feedback for that thread.
- Item 2: check the current specification section and share the final draft and proposed destination with the TimeWarp owner. Get explicit approval before posting to the external repository.

## Recheck (2026-12-18)

Checked tools-dir/spec with `gh`:

- Issues, open and closed: #1 Validation Script (closed), #3 static website (open), #4 Hugo scaffold (closed), #5 navigation (closed), #6 GitHub Pages deploy (open), #7 custom domain (open). None is about discovery or worktrees.
- Pull requests: #2 validation scripts, #8 Hugo scaffold, #9 navigation and Pages deploy. All merged, none about discovery.
- Discussions: the repository has discussions turned off (`hasDiscussionsEnabled: false`), so there are none.
- Search for `worktree`, `nested`, and `discovery` across issues and PRs: no results.
- There is no `.github/` folder, so the repo has no issue template. The README says: "Please use GitHub Issues and Discussions to help shape the specification". With discussions off, a new issue is the only path.

Result: no matching thread. The draft stays a new issue.

## Current specification (spec.md 0.1-draft, last changed 8ab4c5f7, 2026-08-25)

- §7 Repository Root: `.tools/` "resides at the root of the source repository". It then says: "The behavior of `.tools/` directories within nested projects, submodules, worktrees, or other repository structures is not currently defined by this specification."
- §8 Tool Discovery: tools SHOULD look for `.tools/{tool-name}/` "when operating within a repository". A tool that supports both a legacy location and `.tools/` "MUST document how conflicts and precedence are resolved". The spec "does not currently prescribe precedence between legacy and `.tools/` locations."
- §9 Migration: adoption SHOULD preserve existing behavior, and diagnostics are allowed.
- §14 Future Considerations lists "discovery rules for nested repositories or monorepos".
- §15 asks for "Feedback, edge cases, implementation experience, and proposals" through the GitHub repository.

Two changes to the task's draft follow from this (see `## Spec corrections`):

1. §7 does not leave worktrees out by accident. It says their behavior is undefined. The issue now quotes that sentence and asks to define the linked-worktree case only, leaving nested projects and submodules undefined.
2. §8 says precedence is up to each tool, which must document it. The migration example is now offered as non-normative text that meets that MUST. It no longer reads as a request to prescribe one order.

The issue also says plainly that "nested directory" means where the tool is invoked from. It does not mean nested `.tools/` directories, which §7 defers.

## Final draft

**Destination:** a new issue at https://github.com/tools-dir/spec/issues/new. There are no matching issues, discussions are off, and there is no issue template.

**Title:** Define `.tools/` discovery for linked Git worktrees

**Body:**

> Section 7 says that the behavior of `.tools/` "within nested projects, submodules, worktrees, or other repository structures is not currently defined". We'd like to propose wording for one of those cases, linked Git worktrees. Of the four, it is probably the simplest.
>
> **Why it matters to us.** TimeWarp uses one linked Git worktree per task, and our developer tools usually run from a subdirectory of that worktree. In a linked worktree, `.git` is a file (`gitdir: …`) and the shared Git metadata lives elsewhere. Our repositories are bare clones, so the common Git directory has no checkout at all. If a tool finds the "repository" through the shared metadata or the primary checkout, it reads `.tools/` from a different task's files, or finds none.
>
> **Proposed wording for Section 7.** When a tool looks for `.tools/{tool-name}/` from a directory inside a repository, the repository root is the top of the working tree that contains that directory: the current checkout or linked worktree. It is not the main worktree and not the shared Git directory. For Git, `git -C <invocation-directory> rev-parse --show-toplevel` gives the intended result.
>
> Example: a tool run from `/src/project-task/source/tool`, in a linked worktree whose main checkout is `/src/project`, reads `/src/project-task/.tools/{tool-name}/`. It does not read `/src/project/.tools/{tool-name}/`.
>
> This covers only where a tool starts from in the tree. It does not propose nested or hierarchical `.tools/` directories, and it leaves submodules and nested projects undefined.
>
> **A migration example for Sections 8 and 9 (non-normative).** Section 8 requires a tool that supports both locations to document its precedence. An example of a precedence that keeps behavior during a staged migration might help implementers:
>
> 1. configuration passed explicitly (command-line flag or environment variable);
> 2. `.tools/{tool-name}/`;
> 3. the tool's legacy repository location;
> 4. the tool's existing user-level settings and defaults.
>
> When both repository locations exist and differ, the tool reports a diagnostic and uses one of them; it does not silently merge them. With this order, old and new versions of a tool can both work in the same repository while it migrates.
>
> We are adding this discovery order to our own .NET developer CLI and will share what we learn from the migration.

## Results

This walk drafted TimeWarp's first proposal to tools-dir/spec, got the owner's approval, and the approved issue is now posted as https://github.com/tools-dir/spec/issues/10 ("Define `.tools/` discovery for linked Git worktrees"). A recheck of the repository on 2026-12-18 found no matching issue or pull request, and discussions are turned off, so the destination was a new issue. Against the current spec.md (0.1-draft), the draft quotes Section 7, which says worktree behavior is undefined, and asks to define the linked-worktree case only. The precedence order is offered as a non-normative example that meets Section 8's requirement that tools document their precedence; Section 8 says the spec itself sets none. Steven approved the final draft under `## Final draft` and authorized posting it on 2026-12-18. The issue was opened 2026-12-18T00:59:45Z by StevenTCramer and is open; the resume pass checked it with `gh issue view` and did not post another.

No product change: this task drafts and files an external issue. Its only repository change is this kanban task folder (`work.md` and the ticked checklist in `task.md`).

### How to validate

- Smoke: `gh issue view 10 -R tools-dir/spec --json title,state,url`
- Expect: title "Define `.tools/` discovery for linked Git worktrees", state OPEN, URL https://github.com/tools-dir/spec/issues/10, and the body matches `## Final draft`.
- Smoke: `gh issue list -R tools-dir/spec --state all` and `gh api graphql -f query='query{repository(owner:"tools-dir",name:"spec"){hasDiscussionsEnabled}}'`
- Expect: #10 is the only issue about worktrees or discovery, and `hasDiscussionsEnabled: false`.
- Smoke: `gh api repos/tools-dir/spec/contents/spec.md --jq .content | base64 -d | sed -n '/^## 7/,/^## 9/p'`
- Expect: §7 says worktrees are "not currently defined", and §8 says the spec "does not currently prescribe precedence". These match what the final draft quotes.
- Smoke: `diff` the body of `gh issue view 10 -R tools-dir/spec --json body --jq .body` against the quoted body under `## Final draft`, ignoring blank lines and the `> ` quote prefix.
- Expect: no difference. The resume pass ran this on 2026-12-18 and the bodies matched.

Gates:

- `./bin/dev build`: not run. There is no code change, only kanban markdown files.
- Test files: none added or edited, and no production code changed.
- `ganda repo audit --fix` (resume pass, 2026-12-18): exit 0, "45 passed, 0 failed, 0 warnings", with no fixes applied.

## Approval

- 2026-12-18: Steven approved the final draft and explicitly authorized posting it to tools-dir/spec. Posted as https://github.com/tools-dir/spec/issues/10. The resume pass recorded this and ticked checklist item 2; it did not post another issue. This resolves the `## Blocked` entry below.

## Spec corrections

- Original (Proposed issue, first line): "Section 7 would benefit from an explicit linked-worktree example." Change: §7 already says worktree behavior is "not currently defined". The issue now asks to define the linked-worktree case and quotes that sentence. The goal is the same.
- Original (Proposed issue, third paragraph): "An accompanying migration example could show explicit configuration taking precedence over the tool-owned path…". Change: since §8 says the spec "does not currently prescribe precedence" and makes tools document their own, the example is labeled non-normative and tied to that requirement. The order is unchanged.
- Original title: "Specify .tools discovery from linked Git worktrees". Change: "Define `.tools/` discovery for linked Git worktrees", which matches §7's "not currently defined". The meaning is the same.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7ba4fe61-2432-48db-88c8-0c6fc090f2a5, max-turns 500, Blocked — 2026-12-18T00:56:45Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2225cbb6-bf28-48be-8d89-1d18d99cf401, max-turns 500, Done — 2026-12-18T01:02:21Z

## Blocked

2026-12-18: The TimeWarp owner (Steven) needs to approve, or ask for changes to, the final issue draft under "## Final draft" in kanban/in-progress/630-001-draft-linked-worktree-feedback-for-tools-dir-spec/work.md. It would go to a new issue at https://github.com/tools-dir/spec/issues/new. Checklist item 2 requires explicit approval before anything is posted to the external repository.

- https://github.com/tools-dir/spec/issues/new
