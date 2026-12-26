# Recommendations

- Written by: claude-opus-5-6 / fc74137b-4e82-493c-893e-f7f2703b4d29 (2026-12-26)
- Source checkout: 1bd08a7dd, identity in `drift-1.md`
- Built from the 156 findings with Disposition `Accept` or `Revise`: 122 Accept and 34 Revise.
- This list is a proposal. Nothing has been filed or changed, and nothing was built or tested for it.
- **Coverage:** partial. Some areas were sampled or skipped (`coverage.md`). The new release code in DevCli
  (`content/any/release/`) had no boundary review.

T1 to T70 can start without an answer from the owner. T71 to T76 cannot.

**Start with T1, T2, T3, T5 and T10.** They fix wrong results that ordinary use of a Nuru app produces today, and none of
them waits for another task.

**Answer Q5 and Q2 first.** Q5 makes T8 smaller if the answer is to remove the two lifetimes. Q2 decides how much is left of Q1.

## What was not fully checked

These are two separate groups. Neither counts as verified.

| Group | Count | Findings |
|-------|-------|----------|
| Not double-checked | 1 | RR-devcli-01 |
| Correction not confirmed | 29 | RR-emit-11, RR-extract-08, RR-extract-13, RR-core-07, RR-core-10, RR-hosts-08, RR-parsing-01, RR-parsing-10, RR-parsing-12, RR-parsing-13, RR-package-08, RR-package-11, RR-package-12, RR-repl-03, RR-repl-04, RR-repl-17, RR-repl-19, RR-devcli-03, RR-devcli-04, RR-devcli-11, RR-gen-model-08, RR-ci-tool-02, RR-ci-tool-08, RR-ci-tool-09, RR-surface-02, RR-surface-04, RR-surface-12, RR-x-04, RR-x-06 |

- **Not double-checked:** the code behind RR-devcli-01 changed after its only challenge. It is escalated, and no task here uses it.
  See "Left out" below.
- **Correction not confirmed:** a challenger changed the wording of these findings, and nobody challenged the last wording. The tables
  mark them with `*`. **A task with a marked finding starts by confirming that finding against the current code.** If it does not
  hold, drop that part and keep the rest.
- For RR-repl-03 the proposed fix itself is unconfirmed, not only the wording.

## How to read the tables

- `disposition.md` holds the text in force for 145 of the findings, and `disposition-drift-1.md` for the other 11. For an Accept row
  they point to the boundary file, which has the full locations, trigger, fix and recurrence. Read that text before starting.
- "Released" means that a package with the change is published, because the next task is in another repository.
- Finding IDs in the task details leave out the `RR-` prefix.

## Wrong behavior in ordinary use

Each task here has at least one finding with a real trigger, except T22, which is here because it follows T21.

| # | Repo | Task | Depends on | Findings |
|---|------|------|------------|----------|
| T1 | timewarp-nuru | Stop dropping arguments that the user typed | none | RR-surface-01, RR-gen-model-03 |
| T2 | timewarp-nuru | Return a failing exit code when a command fails | none | RR-hosts-02, RR-emit-12, RR-x-01 |
| T3 | timewarp-nuru | Give the state of the REPL line editor one owner | none | RR-repl-02, RR-repl-07, RR-repl-13 |
| T4 | timewarp-nuru | Redraw long, multiline and pasted REPL input correctly | T3 | RR-repl-01, RR-repl-10, RR-repl-16 |
| T5 | timewarp-nuru | Clear and save REPL history reliably, and keep tests out of it | none | RR-repl-05, RR-repl-06, RR-x-05 |
| T6 | timewarp-nuru | Bind the keys that Linux really sends | none | RR-repl-04*, RR-repl-03* |
| T7 | timewarp-nuru | Make shell completion offer and insert the right values | none | RR-emit-01, RR-x-02, RR-repl-12 |
| T8 | timewarp-nuru | Keep the state of each app on the app, not in statics | none | RR-emit-02, RR-emit-13 |
| T9 | timewarp-nuru | Give behaviors and services the right dependencies | T8 | RR-emit-03, RR-gen-model-05, RR-parsing-11 |
| T10 | timewarp-nuru | Start a new server when a library of the app changed | none | RR-hosts-01 |
| T11 | timewarp-nuru | Make the daemon report what really happened to a call | none | RR-hosts-05, RR-hosts-07, RR-hosts-08*, RR-hosts-09, RR-hosts-10 |
| T12 | timewarp-nuru | Repair the search index | none | RR-hosts-03, RR-hosts-04, RR-hosts-06, RR-hosts-13, RR-hosts-14 |
| T13 | timewarp-nuru | Stop testing on master what the pull request already proved | none | RR-ci-tool-01, RR-ci-tool-07, RR-ci-tool-09* |
| T14 | timewarp-nuru | Fix three faults in the CI pipeline | none | RR-ci-tool-04, RR-ci-tool-06, RR-ci-tool-12 |
| T15 | timewarp-nuru | Emit JSON calls that are safe for trimming and AOT | none | RR-package-02 |
| T16 | timewarp-nuru | Run the JSON context task only when needed, on the same code as the generator | none | RR-package-01, RR-package-06 |
| T17 | timewarp-nuru | Repair the DevCli package: readme, dependencies, packing | none | RR-package-03, RR-package-04, RR-package-12* |
| T18 | timewarp-nuru | Build when a local GitHub action changes | none | RR-devcli-06, RR-ci-tool-11 |
| T19 | timewarp-ganda | Make the same change in `WorkflowChangeFilter` | T18 released | RR-devcli-06 |
| T20 | timewarp-nuru | Give the right reason and advice when an attestation check fails | none | RR-devcli-07, RR-ci-tool-02* |
| T21 | timewarp-nuru | Correct two guards of `dev release` | none | RR-devcli-08, RR-devcli-09 |
| T22 | timewarp-nuru | Return the version check as one closed result | T21 | RR-devcli-10, RR-devcli-15 |
| T23 | timewarp-nuru | Correct the SDK and stale-binary checks of `dev doctor` | none | RR-devcli-02, RR-devcli-05 |
| T24 | timewarp-nuru | Make the benchmark tools fail cleanly | none | RR-package-05, RR-devcli-12 |
| T25 | timewarp-nuru | Keep route descriptions as written | none | RR-parsing-01*, RR-parsing-02 |
| T26 | timewarp-nuru | Correct the pattern error messages | none | RR-parsing-03, RR-parsing-14 |

## Defects that no org repository was found to hit

The Violations here have constructed triggers, except RR-emit-04 and RR-surface-02. Those two are here because their fix belongs with the others.

| # | Repo | Task | Depends on | Findings |
|---|------|------|------------|----------|
| T27 | timewarp-nuru | Emit nothing for an app that has a Nuru error | none | RR-emit-07, RR-x-04* |
| T28 | timewarp-nuru | Reject handlers that generated code cannot call | T27 | RR-surface-02*, RR-parsing-10* |
| T29 | timewarp-nuru | Choose the most specific route | none | RR-gen-model-01, RR-gen-model-04, RR-surface-04* |
| T30 | timewarp-nuru | Check attribute and fluent routes with one set of rules | none | RR-parsing-04, RR-parsing-05, RR-parsing-06, RR-extract-11 |
| T31 | timewarp-nuru | Correct the route overlap check | none | RR-parsing-07, RR-parsing-08, RR-parsing-09 |
| T32 | timewarp-nuru | Delete the runtime API from before the generator | none | RR-core-01, RR-core-02, RR-core-07* |
| T33 | timewarp-nuru | Read every builder call, or report it | T32 | RR-extract-04, RR-extract-05, RR-gen-model-02 |
| T34 | timewarp-nuru | Keep default values, and name the right parameter in errors | none | RR-extract-06, RR-extract-07 |
| T35 | timewarp-nuru | Read registrations correctly across files, namespaces and assemblies | none | RR-extract-01, RR-extract-02, RR-extract-03, RR-extract-10 |
| T36 | timewarp-nuru | Emit code that always compiles and is the same in every build | none | RR-emit-04, RR-emit-06, RR-extract-08*, RR-extract-09 |
| T37 | timewarp-nuru | Use one option scanner for normal and `--json-args` calls | T29 | RR-emit-05 |
| T38 | timewarp-nuru | Print the result of an endpoint on plain `IRequest<T>` | none | RR-x-03, RR-extract-12 |
| T39 | timewarp-nuru | Fix four small runtime faults | none | RR-core-03, RR-core-05, RR-core-06, RR-core-09 |
| T40 | timewarp-nuru | Let an app keep a route out of its MCP tools | none | RR-hosts-11 |

## Deletions and restructuring

| # | Repo | Task | Depends on | Findings |
|---|------|------|------------|----------|
| T41 | timewarp-nuru | Work out the words of a command once, on the route | T7, T29, T31 | RR-x-06*, RR-hosts-16 |
| T42 | timewarp-nuru | Filter endpoints once, and merge duplicate emitter code | T41 | RR-emit-10, RR-emit-11* |
| T43 | timewarp-nuru | Replace four service resolvers with one | T9 | RR-emit-09 |
| T44 | timewarp-nuru | Share "run one call" between the daemon and the MCP host | T11 | RR-hosts-12 |
| T45 | timewarp-nuru | Delete the frozen MCP server | none | RR-hosts-15 |
| T46 | timewarp-nuru | Take the route parser out of the runtime package | T32, T45 | RR-parsing-12*, RR-parsing-13* |
| T47 | timewarp-nuru | Delete dead generator and parser code | T26 | RR-extract-13*, RR-gen-model-06, RR-gen-model-07, RR-parsing-15 |
| T48 | timewarp-nuru | Trim the generator model | T34, T47 | RR-gen-model-08*, RR-gen-model-10 |
| T49 | timewarp-nuru | Write each builder method once | T33 | RR-core-08, RR-gen-model-09 |
| T50 | timewarp-nuru | Keep key bindings in one table | T6 | RR-repl-11, RR-repl-15, RR-repl-18 |
| T51 | timewarp-nuru | Delete dead REPL and completion code | T4, T50 | RR-repl-17* |
| T52 | timewarp-nuru | Use one completion provider for the shell and the REPL | T7 | RR-repl-14 |
| T53 | timewarp-nuru | Report a route that a built-in REPL command hides | none | RR-repl-09 |
| T54 | timewarp-nuru | Stop publishing the Analyzers package, and drop its logging library | none | RR-package-07, RR-package-09 |
| T55 | timewarp-nuru | Ship the JSON task without the DLLs it does not need | T16, T54 | RR-package-08* |
| T56 | timewarp-nuru | Compare the packages with the packable projects in every build | T54 | RR-ci-tool-08* |
| T57 | timewarp-nuru | Take code out of DevCli that one repository, or none, uses | T55 | RR-devcli-13, RR-devcli-14 |
| T58 | timewarp-nuru | Ship the green-key code from DevCli | T13 | RR-ci-tool-10 |
| T59 | timewarp-ganda, timewarp-architecture, timewarp-dev-tools-app | Use the shared green-key code, and delete the local copy | T58 released | RR-ci-tool-10 |
| T60 | timewarp-nuru | Delete three parts of the dev CLI | none | RR-ci-tool-03, RR-ci-tool-05, RR-ci-tool-13 |
| T61 | timewarp-nuru | Delete build settings for things that no longer exist | none | RR-package-11* |
| T62 | timewarp-nuru | Grant friend access to one test name, and keep one list of standalone tests | T45, T46 | RR-package-10, RR-surface-11 |
| T63 | timewarp-nuru | Turn the skipped tests back on | T1, T29 | RR-surface-10 |
| T64 | timewarp-nuru | Delete old scripts, reports and trials | T45 | RR-surface-12* |
| T65 | timewarp-amuru | Return "not found" as a result when a program does not exist | none | RR-x-07 |
| T66 | timewarp-nuru | Replace the hand-written catches with that result | T65 released | RR-x-07 |

## Documentation

| # | Repo | Task | Depends on | Findings |
|---|------|------|------------|----------|
| T67 | timewarp-nuru | Repair the first steps, the links and the performance numbers | none | RR-surface-05, RR-surface-07, RR-surface-08 |
| T68 | timewarp-nuru | Correct examples that do not compile, and check more documents | T28 | RR-surface-06, RR-surface-09 |
| T69 | timewarp-nuru | Correct old statements about discovery, attestation, doctor and the pipeline | none | RR-core-10*, RR-devcli-04*, RR-devcli-16, RR-ci-tool-14 |
| T70 | timewarp-nuru | Correct the pattern rules and the REPL guides | T6, T25, T46, T47, T50 | RR-parsing-16, RR-repl-19* |

## Questions for the owner

| # | Question | Recommended | Tasks that depend on it |
|---|----------|-------------|-------------------------|
| Q1 | May `dev doctor --fix` keep writing the GitHub token to your `NuGet.Config` in clear text? The token has the `admin:org` scope, and on this machine gh itself keeps it in the keyring, not on disk. (RR-devcli-03) | No. Print the command instead, and let the person use a token with `read:packages` only | T72 |
| Q2 | Should `dev doctor` ask for the GitHub Packages feed only in repositories that declare it? Today it asks everywhere. (RR-devcli-04) | Yes. It also removes most of the need behind Q1 | T71, T72 |
| Q3 | Should the AOT check in `dev doctor` accept `gcc` when `clang` is missing, and stop asking for the zlib headers? (RR-devcli-11) | No. No org machine without `clang` is known, so the finding can close with no change | T73 |
| Q4 | Should Ctrl+V in the REPL read the Wayland clipboard with `wl-paste` first, or should the system clipboard code be deleted, so that pasting is left to the terminal? On Wayland, Ctrl+V took 0.7 s and pasted one byte. (RR-repl-08) | Delete it. The clipboard is the only reason every Nuru app receives Amuru | T74, T75 |
| Q5 | Should Nuru keep the session and command service lifetimes (`AddSessionScoped`, `AddCommandScoped`)? No org repository was found to use them. (RR-core-04) | Remove them. That also closes RR-emit-08 | T76 |

## Tasks that wait for an answer

| # | Repo | Task | Depends on | Findings |
|---|------|------|------------|----------|
| T71 | timewarp-nuru | Q2, if yes: check the GitHub Packages feed only where a repository declares it | Q2 | RR-devcli-04* |
| T72 | timewarp-nuru | Q1: stop writing the token, or correct the reason given for it | Q1, Q2, T71 | RR-devcli-03* |
| T73 | timewarp-nuru | Q3, if yes: accept `gcc` and drop the zlib check | Q3 | RR-devcli-11* |
| T74 | timewarp-nuru | Q4: delete the system clipboard code, or try the Wayland tools first | Q4 | RR-repl-08 |
| T75 | timewarp-nuru | Record why each app gets Nuru's dependencies, or stop passing them on | T74 | RR-package-12* |
| T76 | timewarp-nuru | Q5: remove the session and command lifetimes, or repair their disposal | Q5 | RR-core-04, RR-emit-08 |

## Task details: wrong behavior in ordinary use

### T1. Stop dropping arguments that the user typed

- First let `HasConfiguration` also come from the constructor dependencies in the model, so that a service in a referenced library
  counts (gen-model-03).
- Then emit the removal of configuration arguments only for an app that has configuration (surface-01). Keep the rewrite of a declared
  `--name:value`. Delete the slash form in all apps, so that a Linux path is never read as a setting.
- **Done when** the argument table in the surface-01 text passes as test cases, and the random-argument test no longer rewrites its
  input to avoid this.

### T2. Return a failing exit code when a command fails

- Return the result of `RunAsync` in the search tool and in the eleven places that x-01 names. In the search handlers, write errors to
  stderr and set exit code 1.
- In the same change, move the emitted search and update-check code into `TimeWarp.Nuru` as ordinary methods (emit-12). Today the
  search command would report every failure as "not installed" once the tool returns 1.
- Add the analyzer rule: a discarded `RunAsync` result in top-level statements is a warning.
- **Done when** a failed search returns 1 with its own message, and the samples build with the new rule on.

### T3. Give the state of the REPL line editor one owner

- The dispatch loop records the kind of the last command as a closed enum and clears everything else before the next handler runs.
- Build one reader per session, and reset only the state of the line (repl-07). Cut text and insert mode then survive a prompt.
- For Alt+., use `CommandLineParser.Parse`, and quote the inserted value when it needs it (repl-13). Leave the backslash rule alone. A test
  pins it.
- **Done when** a property test with random keys never throws and never moves the cursor outside the text.

### T4. Redraw long, multiline and pasted REPL input correctly

- Work out how many rows scrolled and move the start row by that number. Use the same redraw for search.
- Delete multiline editing if possible. No org app can reach it by default. If it stays, draw it with the same layout and escape line
  breaks in the history file.
- Draw pasted text once, not once per character. The timings in the repl-16 text are a hypothesis, so measure before and after.
- **Done when** a test terminal that scrolls shows one copy of a line longer than the screen is wide.

### T5. Clear and save REPL history reliably, and keep tests out of it

- `clear-history` deletes the file as well.
- Append each command when it is accepted. Trim on load, and replace the file through a temporary name.
- Give tests one shared default that does not use the real history folder.
- **Done when** a killed process keeps its last command, a cleared history stays cleared, and a test run leaves `~/.nuru/history`
  unchanged.

### T6. Bind the keys that Linux really sends

- **Confirm first:** the key codes that .NET reports for Ctrl+J, Ctrl+_, Ctrl+H and Alt with punctuation, in a pseudo-terminal.
- Bind `(D7, Control)` to undo. Bind `(Enter, Control)` to accept in the binding table and in `GetExitKeys`. Move the Alt actions to
  chords that have a key code.
- **Confirm the Ctrl+Z fix before writing it.** The proposal is to leave Ctrl+Z unbound on Unix and say so in the profile Design, because
  Ctrl+_ then does the undo. Ignoring the suspend signal does not work: the terminal discards the key. The round 2 challenger rejected
  the proposal, because the process still stops and the profile Design chose Undo for that key. The other way is to turn the
  terminal's signal keys off while the reader waits, but Ctrl+C then arrives as a key too.
- **Done when** a pseudo-terminal test sends the bytes of each documented chord and the documented action runs.

### T7. Make shell completion offer and insert the right values

- Remove the unfiltered endpoint list from both completion emitters.
- Cut the word list at the cursor once, at the start of the emitted method. Then send the real cursor position from PowerShell. x-02 was
  found by reading only, so start with a failing test.
- Quote values with spaces in bash and PowerShell, and handle colons in bash.
- **Done when** tests cover a filtered app, a cursor on a middle word, and values with a space and a colon.

### T8. Keep the state of each app on the app, not in statics

- Move the service provider, behaviors and logger factory from process statics to an object on the `NuruApp`.
- Write the rule for who disposes singletons in the services Design region (emit-13), and make that object the owner.
- **Done when** two runtime DI apps with different terminals, built in one process, each use their own.

### T9. Give behaviors and services the right dependencies

- Resolve behaviors from the app's provider, not with command scope.
- Compare framework types by full name, not by the start of the name.
- A service that takes `IOptionsMonitor<T>` or `IOptionsSnapshot<T>` gets a diagnostic, not null.

### T10. Start a new server when a library of the app changed

- Add the write times of the app's own assemblies to the build id. The entry file is enough for a single-file app.

### T11. Make the daemon report what really happened to a call

- **Confirm first:** hosts-08. `StopAsync` returns true when the server still answers after its deadline.
- Return closed results: for a forwarded call (run here, completed, not started, lost after sending) and for a stop (not running,
  stopped, still answering).
- Count a connection from accept. Make "go idle" and "take a call" one step under a lock, and answer a late call with `stopping`.
- Keep serving after one failed connection or malformed request. Add the child's error output to the launch failure message.
- **Done when** a loop of calls around a short idle timeout never loses a call without saying so.

### T12. Repair the search index

- Treat a missing program as "no result" in `CapabilitiesClient`, so that `index rebuild --all` continues.
- Store the index time with its offset. Do this before the next step, which compares it.
- Index a CLI again when its file is newer than the index. Clear both tables in one transaction.
- Drop the two JSON columns that no command prints. The index is a cache and can be rebuilt.

### T13. Stop testing on master what the pull request already proved

- **Confirm first:** ci-tool-09. Only `GreenKeyShadow`, `StoreAvailable`, `carryArtifact` and the reads of `GREEN_KEY_PIPELINE` and
  `GREEN_KEY_RUNNER_IMAGE` are unused.
- Decide the run kind in one function that returns `GreenKeyRunKind`. An empty candidate list means pack only. A failed probe still
  means a full run.
- Trust a marker or package set only when its repository id is this repository.
- **Done when** a master push after a green pull request packs without testing, and the test for that case passes.

### T14. Fix three faults in the CI pipeline

- Find the repository root with `Git.FindRoot()`, and correct the Design text beside it.
- Add `continue-on-error` to the step that prunes old artifacts.
- Run the DevCli consumer check inside the samples stage, and delete the separate YAML step.

### T15. Emit JSON calls that are safe for trimming and AOT

- Emit the `Serialize` overload that takes a `JsonTypeInfo`, then remove the seven IL codes from the root `NoWarn`. Fix whatever appears.

### T16. Run the JSON context task only when needed, on the same code as the generator

- Write the file only when it differs, and give the target inputs and outputs.
- Find apps through the generator's own search. Pass the project constants and language version. Let unexpected errors fail the build.
- **Done when** a second build of a sample skips the compiler, and a route result with no JSON registration gives a diagnostic.

### T17. Repair the DevCli package: readme, dependencies, packing

- **Confirm first:** package-12. Put DevCli 4.0.0-beta.31 beside Roslynk's pins and check that the build fails in shipped source.
- Pack DevCli's own readme, with absolute links to files that are not in the package.
- Delete `SuppressDependenciesWhenPacking`, and reference Nuru, Terminal, Mediator, Amuru and Amuru.Tools.
- Delete `GeneratePackageOnBuild`.
- **Done when** `devcli-consumer-check` builds against the packed package. The Nuru half of package-12 is T75.

### T18 and T19. Build when a local GitHub action changes

- T18: let `.github/actions/` build by default in the classifier. Add a test that compares `paths-ignore` in the workflow with the
  manifest's list.
- T19: ganda holds the same list with a parity test, so it changes when it takes the new DevCli.
- timewarp-architecture lists the folder by hand and can delete that line when it takes the new version.

### T20. Give the right reason and advice when an attestation check fails

- **Confirm first:** ci-tool-02. On a pull request, the warning tells the author to attest master, which attests a different tree.
- Add a `FetchFailed` status with the first line of the git error and the advice to try again.
- On a pull request, leave out the two sentences of advice. Both texts are in DevCli, so every consumer gets the fix.

### T21. Correct two guards of `dev release`

- Give a tag that exists only on this machine its own reason and its own command.
- Refuse to release when `git status` fails.

### T22. Return the version check as one closed result

- One service returns: new, partly published, all published, lookup failed, no packages, or behind. `check-version`, `release` and the
  release job each switch on it.
- "Behind the latest version" fails. Widen the Purpose region of `check-version` to say so.

### T23. Correct the SDK and stale-binary checks of `dev doctor`

- A `global.json` without `sdk.version` passes. Only a file that does not parse fails.
- Compare the binary with `Directory.Packages.props`, `Directory.Build.props` and `global.json` too.

### T24. Make the benchmark tools fail cleanly

- `aot-benchmark.cs` stops when `hyperfine` is missing, and reports only results from its own run.
- A cancelled benchmark checkout removes its worktree.

### T25. Keep route descriptions as written

- **Confirm first:** parsing-01. Help text loses the punctuation of an inline description.
- Copy the raw text between the pipe and the token that ends it, and correct the parser Design sentence.
- Show the description of an option's value when the option has none of its own.

### T26. Correct the pattern error messages

- Store the bare parameter name, so that NURU_P001 shows one pair of braces.
- Keep one list of built-in type names, beside the conversions.

## Task details: defects that no org repository was found to hit

### T27. Emit nothing for an app that has a Nuru error

- **Confirm first:** x-04. NURU055 says that runtime DI "handles cycles via lazy resolution", and nothing here does that.
- Stop emitting an app that has a Nuru error. Today a cycle of transient services makes the generator recurse without end.
- Delete the sentence. The validation that runtime DI skips is the Design and stays.
- Give `Should_resolve_circular_dependency_with_runtime_di` a real cycle. Today it has none.

### T28. Reject handlers that generated code cannot call

- **Confirm first:** both findings. A local function, and a public method in a private nested class, should each fail to compile today.
- Use one accessibility check over the method and its containing types. Reject every local function with its own text.
- Make NURU_H004 an error, and delete the promise of a fallback from its text. Leave `nameof` alone. That rule is the Design.
- Remove the advice to use a local function from NURU_H001, NURU_H003, the Design region and the AOT guide.

### T29. Choose the most specific route

- **Confirm first:** surface-04, with the pair `ship now --ratio {ratio:double}` and `zoom --ratio fast`. The older pair does not fail.
- Compute the score from the group words and the route words together, in one place.
- Convert option values only after the word and count checks.
- Stop reserving a lone `-s` or `--search`.

### T30. Check attribute and fluent routes with one set of rules

- Extract each segment and its binding in one walk, as one record.
- Run the pattern rules on the route model, where both styles meet, and delete `SemanticValidator`.
- Report a required segment after an optional value, and two names that become the same C# member.

### T31. Correct the route overlap check

- Call a route unreachable only when the first route also accepts everything the second one does.
- Compare options by position. Include aliases. T41 gives aliases their final form, and this task does not wait for it.

### T32. Delete the runtime API from before the generator

- **Confirm first:** core-07. Search the org repositories once more for each type.
- Move any conversion case that no route test covers to a real route. Then delete the registry, `ExecutionStrategy`, the suppress
  attribute, the unread option members and both compiled route builders.
- Delete the three dead entry points of core-02, `path-extensions.cs` and `app-context-extensions.cs`.
- Keep `BooleanConverter`, the public `HelpOptions` properties, `AddConfiguration` and `CompiledRoute`.

### T33. Read every builder call, or report it

- Check once, before the switch, that a call is a Nuru builder call.
- Read values with `GetConstantValue`, and report a diagnostic when there is no constant.
- Delete the `ConfigureServices` overload with two parameters, which no org app uses, or carry both names.
- **Done when** a reflection test proves that every public builder member is interpreted or reported.

### T34. Keep default values, and name the right parameter in errors

- Carry a C# default value of a delegate parameter through to the emitted code, with the formatter that endpoints use.
- Bind each parameter by itself, so that NURU_H005 names the one that failed.

### T35. Read registrations correctly across files, namespaces and assemblies

- Use one helper that returns the semantic model of a node's own file.
- Pass service types as symbols, not names. Add an "instance" kind of registration, reported like a factory.
- Match a method in the `lib/` assembly by type, name and parameters, not by its number in the reference assembly.

### T36. Emit code that always compiles and is the same in every build

- **Confirm first:** extract-08. A validator that is not accessible, or that needs constructor arguments, is emitted with `new`.
- Use the index of the alias in its label, and ban `string.GetHashCode` in the analyzer project. This part is small and can go first.
- Prefix emitted locals, use one name sanitizer, and qualify every piece of copied source.
- Require an options validator to be accessible, with an accessible constructor without parameters.
- **Done when** a table test compiles the emitted code for each case.

### T37. Use one option scanner for normal and `--json-args` calls

- Emit the normal scanner in both paths. Run one table of arguments through both.

### T38. Print the result of an endpoint on plain `IRequest<T>`

- Read the response type from `IRequest<T>` in one method that both extractors use. An `[Operation]` type with no mediator kind stays
  "not an endpoint".
- Give literal formatting, bindable types and options reading one owner each (extract-12).

### T39. Fix four small runtime faults

- Remember which app's exclusive gate a call holds, not only that it holds one.
- Reject a comma list for an enum without `[Flags]`.
- Let `SafeExceptionConverter` accept derived exception types.
- Count a command before it runs, so that "commands invoked" includes failures. No source says which was meant. Record the choice in the
  Design region.

### T40. Let an app keep a route out of its MCP tools

- Add a route filter to `NuruMcpHostOptions`, applied where the tool list is built. Roslynk can then delete its own copy.

## Task details: deletions and restructuring

### T41. Work out the words of a command once, on the route

- **Confirm first:** x-06, at the places its corrected text lists.
- Give the route one list of word forms: the main form and each alias, each with its own score. The matcher, overlap check, help,
  completion and tool catalog all read it.
- Name MCP tools from that list (hosts-16). Do not use `PatternParser`, which T46 removes from the runtime.

### T42. Filter endpoints once, and merge duplicate emitter code

- **Confirm first:** emit-11, as corrected.
- Filter each app's endpoints when the model is built. Treat an alias as a route with other words. Share one table writer between the
  two help emitters, and one `global::` helper.
- Keep the subscriptions to `TimeWarp.Nuru` in the telemetry emitter. The workflow spans use that name.

### T43. Replace four service resolvers with one

- It returns an expression or "not registered", and the second is a diagnostic. The validator asks the same resolver.

### T44. Share "run one call" between the daemon and the MCP host

- One method in `TimeWarp.Nuru` returns the closed result of T11. Move the one `ConsoleRedirect` there too.

### T45. Delete the frozen MCP server

- Delete the project, its tests, its build and CI entries, `samples/examples.json`, and the parts of `samples/overview.md`, the McpHost
  readme and `.agent/local/nuru-specific.md` that describe it.

### T46. Take the route parser out of the runtime package

- **Confirm first:** after T32 and T45, only tests call `PatternParser` from the runtime package.
- Move the parser tests to the parsing project. Then remove the `Compile Include` and the `PatternException` JSON registrations.
- Return the syntax tree from the first parse, so that the generator stops parsing twice. Delete `Compiler`, `CompiledRoute` and the
  matchers only if no caller is left.
- One result is that no type is defined in two assemblies, which is what forces most standalone test runs today.

### T47. Delete dead generator and parser code

- **Confirm first:** extract-13, from the list in `challenge/drift-1/rr-extract-13.md`. Keep `AnalyzableMethods` and
  `IsServiceTypeRegistered`.
- Delete the 22 unused locators and the three unused `Extract` methods in the live ones. The challenger checked only a sample of the
  locators, so search for each one.
- Let `RunAsyncLocator` cover `RunReplAsync`, so that NURU_I001 does too. The separate REPL locator is one of the 22.
- Raise NURU_P002 where a closing brace is missing, and delete NURU_P003 and the unused log messages.

### T48. Trim the generator model

- **Confirm first:** gen-model-08, from the list in `challenge/drift-1/rr-gen-model-08.md`. Keep `AutoStartWhenEmpty` and `HasRepl`.
- T34 comes first because it may start to read `DefaultValueExpression`.
- Move the readers of `ConstructorDependencyTypesEquatableArray` before deleting it. Make the message type an enum.

### T49. Write each builder method once

- Seal `NuruAppBuilder`, and use one endpoint builder. Then use one sealed `IrAppBuilder`, and delete the abstractions folder.

### T50. Keep key bindings in one table

- One table of profile, chord and action. Listing a custom profile then works. Type `KeyBindingProfile` as the interface.

### T51. Delete dead REPL and completion code

- **Confirm first:** repl-17, from the list in `challenge/drift-1/rr-repl-17.md`. Keep `EmptyShellCompletionProvider`.

### T52. Use one completion provider for the shell and the REPL

- The REPL then also sees registered completion sources. Delete the second emitted method.

### T53. Report a route that a built-in REPL command hides

- Add the check to the existing REPL validator, and rename the sample route `history`. That the built-in command wins is the Design and
  stays.
- Remove `help` from the list of built-in commands, or handle it.

### T54. Stop publishing the Analyzers package, and drop its logging library

- Set `IsPackable` to false. `TimeWarp.Nuru` already carries the DLL. Unlisting the published versions is a separate manual step.
- Delete the packed logging DLL, its references and the warning exceptions. Make CS8785 an error in tests. Give the comment in
  `nupkg-layout-check.cs` another example.

### T55. Ship the JSON task without the DLLs it does not need

- **Confirm first:** build one consumer app against a package without the six support files, and compare the generated JSON context.
  Stop here if it differs.
- Then try loading Roslyn from the SDK, and time several builds. The gain of 0.4 s was measured once. The size, 12.2 MB, was measured
  twice.

### T56. Compare the packages with the packable projects in every build

- **Confirm first:** ci-tool-08. A packable project that is missing from the build list still gives a green build.
- Compare in the build stage. Keep the hand-written list, because two of its projects are not packable.

### T57. Take code out of DevCli that one repository, or none, uses

- Delete `DevAuditTreeStamp`, the wrapper and the two old config paths. Move the two nuru-only package checks to `tools/dev-cli/`.
- `ReadAssemblyBuildInfo` stays, because the new release check uses it. Move Roslynk's config file when it takes the new version.
- The runner's Design says that a throwing cache counts as no key, and the code does not catch it. Fix one of the two.

### T58 and T59. Share the green-key code

- T58 ships it from DevCli, with the excluded paths as configuration. T59 is one task in each of the three repositories.

### T60. Delete three parts of the dev CLI

- `dev build --clean` cleans Debug while the build makes Release, and `dev clean` already does the job.
- `dev analyze` needs a tool that nothing installs. Delete the tool manifest with it.
- Nothing runs the telemetry proof. If its rules matter, test them with an `ActivityListener` in the normal suite.

### T61. Delete build settings for things that no longer exist

- **Confirm first:** package-11. Use only the rows of the table in `reverify/1-opus-2591b6ec-7e51-44a7-af66-86f1963d10f1.md`.

### T62. Grant friend access to one test name, and keep one list of standalone tests

- Give all test runfiles one assembly name, grant that name, and delete the generated lists and their script.
- Let the standalone runner read the props file. Only the three files that run in both phases stay in its own list.

### T63. Turn the skipped tests back on

- Enable the skipped tests whose reason ended, and delete the old comment in `repl-16-enum-completion.cs`.

### T64. Delete old scripts, reports and trials

- **Confirm first:** surface-12, from the list in its row of `disposition.md`.
- Move the glossary terms that still hold to the root `glossary.md`, and change the links. Read the test plans before deciding on them.

### T65 and T66. A missing program as a result

- T65 adds the result to TimeWarp.Amuru. T66 deletes the 16 catches in 11 files. T12 and T24 fix the two callers that forgot and do not
  wait for this.

## Task details: documentation

### T67. Repair the first steps, the links and the performance numbers

- Install with `--prerelease` until 4.0.0 is stable. Repair the links, and add a link check to the samples stage. Replace the
  performance tables with a link to the newest result file.
- The count of 27 other documents with old links was not repeated. Count again before deleting a page.

### T68. Correct examples that do not compile, and check more documents

- Correct the five examples. The fifth is the local function of T28. Correct the three statements in the `tw-nuru` skill.
- Add `skills/`, the sample readmes and the developer guides to the snippet check.

### T69. Correct old statements about discovery, attestation, doctor and the pipeline

- **Confirm first:** core-10 and the devcli-04 sentence.
- Correct the Design region in `nuru-route-attribute.cs` and the sample `endpoint-discovery-basic.cs`.
- The option is `--attestation`, not `--attestation-mode`.
- `check-version` and `release` need no token in a repository that uses only nuget.org. The rest of devcli-04 is T71.
- Correct the three texts of ci-tool-14.

### T70. Correct the pattern rules and the REPL guides

- **Confirm first:** repl-19, as corrected. The key table on the page is the Default table.
- Do it after the code it describes has settled. Generate the key page from the table in T50.

## Task details: tasks that wait for an answer

### T71. Check the GitHub Packages feed only where a repository declares it

- **Confirm first:** devcli-04. Both checks follow the doctor Design today, so this is a change of Design.
- **If yes:** run both checks only when `PackageFeedsResolver` returns GitHub Packages or the `nuget.config` lists the feed.
  **If no:** nothing to do.

### T72. Stop writing the token, or correct the reason given for it

- **Confirm first:** devcli-03. The Design says gh already keeps the token on disk, which is false on this machine.
- **If the answer is no:** delete the token part of the fix, and print the command. **If yes:** correct that sentence in the Design.
- It follows T71 when Q2 is yes. When Q2 is no, it needs only the answer to Q1.

### T73. Accept `gcc` and drop the zlib check

- **Confirm first:** devcli-11. The SDK's targets were read, and no build with `gcc` alone was run.
- **If yes:** do it, and name the checked ILCompiler version in the Design region. **If no:** nothing to do.

### T74. Delete the system clipboard code, or try the Wayland tools first

- **If deleted:** Ctrl+V goes too, and the text for cut and copy says that they stay inside the REPL. `TimeWarp.Nuru` then drops its
  reference to Amuru.
- **If kept:** use `wl-paste` and `wl-copy` first when `WAYLAND_DISPLAY` is set, and try `pwsh` last on Linux.

### T75. Record why each app gets Nuru's dependencies, or stop passing them on

- This is the evidence gap in package-12. **Confirm first** that no Design region or check gives a reason.
- For each package group at `timewarp-nuru.csproj:31-67`, write the reason in a Design region, or keep the group out of the package's
  dependencies. The Amuru group depends on Q4, so this follows T74.

### T76. Remove the session and command lifetimes, or repair their disposal

- **If removed:** delete the two caches, the construction provider, the registrations and the emitter paths. The REPL keeps its scope for
  `AddScoped`. emit-08 closes with it.
- **If kept:** map the command lifetime to `AddScoped` with a scope for every run, and give the session its own scope. Then dispose every
  service even when one throws (emit-08).
- T8 edits the same emitters. If both are planned, do this one first.

## Left out

**RR-devcli-01** is escalated with the reason "no independent challenge", so no task uses it. Its claim was that DevCli ships the
decisions of the release job but not the job. Task 647 has since added the job to DevCli. A challenge should judge this newer claim: the
remaining work is to adopt the shared job in the other repositories and delete their copies, and
`release-attestation-guard.cs` still promises a gate that a repository may not have. `disposition.md`, Escalated, has the evidence.
Reviewer needed: any model other than claude-opus-5-6. No task here depends on it.

**Proposed `ganda repo audit` checks**, named in the findings and too small or too general for this list:

- a skipped test names an open task (RR-surface-10)
- a friend grant, a `Compile Remove` or a path property that matches nothing (RR-package-11)
- a public DevCli member has a caller in an org repository (RR-devcli-14)

**Rules that hold today** are in `proposed-architecture.md`. They are not tasks.

Status: complete
