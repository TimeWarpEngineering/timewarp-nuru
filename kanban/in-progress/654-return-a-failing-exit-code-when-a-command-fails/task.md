# Return a failing exit code when a command fails

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-02:** The search tool reports every failure as success.
- [ ] **RR-emit-12:** Fixed runtime code is emitted as strings.
- [ ] **RR-x-01:** Samples, the skill and two readmes teach a main program that exits 0 when a command fails.

## What to do

- Return the result of `RunAsync` in the search tool and in the eleven places that x-01 names. In the search handlers, write errors to
  stderr and set exit code 1.
- In the same change, move the emitted search and update-check code into `TimeWarp.Nuru` as ordinary methods (emit-12). Today the
  search command would report every failure as "not installed" once the tool returns 1.
- Add the analyzer rule: a discarded `RunAsync` result in top-level statements is a warning.
- **Done when** a failed search returns 1 with its own message, and the samples build with the new rule on.

## Findings

### RR-hosts-02

- **Where:** `timewarp-nuru-search/program.cs:22`; `timewarp-nuru-search/endpoints/index-rebuild-command.cs:34-38`,
`:81`, `:88-92`, `:104`; `timewarp-nuru-search/endpoints/search-query.cs:51-55`, `:104`, `:113`
- **Fix:** `return await nuruApp.RunAsync(args)`. In the handlers, write errors with `WriteErrorLineAsync` and set
  `NuruCallContext.CurrentExitCode = 1`. `--all` should do the same when a CLI failed.

### RR-emit-12

- **Where:** `emitters/check-updates-emitter.cs` (333 lines); `emitters/capabilities-emitter.cs:55-97`
- **Fix:** move both into `TimeWarp.Nuru` as ordinary methods and emit one call. Consider deleting the update
  check, since no org CLI uses it.

### RR-x-01

- **Where:** `samples/endpoints/05-pipeline/basic/basic.cs:41`; `samples/endpoints/05-pipeline/combined/combined.cs:45`;
  `samples/endpoints/05-pipeline/exception/exception.cs:27`; `samples/endpoints/05-pipeline/filtered-auth/filtered-auth.cs:28`;
  `samples/endpoints/05-pipeline/retry/retry.cs:28`; `samples/endpoints/05-pipeline/telemetry/telemetry.cs:27`;
  `samples/fluent/01-hello-world/fluent-hello-world-lambda.cs:20`; `samples/fluent/03-syntax/fluent-syntax-examples.cs:178`;
  `samples/endpoints/readme.md:36`; `skills/tw-nuru/SKILL.md:391`; `source/timewarp-nuru-devcli/readme.md:441`.
- **Fix:** `return await app.RunAsync(args);` in the eleven places. Setting `Environment.ExitCode` in core is not
  proposed: it would leak from one app to the next in a process that runs several, as the tests do.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T2 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
