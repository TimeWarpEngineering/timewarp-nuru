# Proposed architecture

- Written by: claude-opus-5-6 / fc74137b-4e82-493c-893e-f7f2703b4d29 (2026-12-26)
- Source checkout: 1bd08a7dd, identity in `drift-1.md`
- Compare with the observed diagram in `architecture.md`. Edge numbers (E1 to E45) are the ones used there. T and Q numbers refer to
  `recommendations.md`.

The structure stays: one runtime package that carries its own generator, two optional hosts, one search tool, and one source-only
package for dev CLIs. The review found no forbidden edge and no cycle between projects. Most of the change is deletion.

## Proposed diagram

A solid line is a reference or source include in a manifest. A dotted line is a dependency that no manifest states, or one that waits for
an answer, as its label says.

```mermaid
flowchart TD
  subgraph shipped[Shipped packages]
    nuru[TimeWarp.Nuru]
    daemon[TimeWarp.Nuru.Daemon]
    mcphost[TimeWarp.Nuru.McpHost]
    search[TimeWarp.Nuru.Search]
    devcli[TimeWarp.Nuru.DevCli, source only]
  end
  subgraph internal[Not packed alone]
    analyzers["analyzers and generator (T54)"]
    parsing[parsing source]
    build[JSON context build task]
    devtool[tools/dev-cli]
  end
  subgraph siblings[Sibling packages]
    terminal[TimeWarp.Terminal]
    builder[TimeWarp.Builder]
    amuru[TimeWarp.Amuru]
    amurutools[TimeWarp.Amuru.Tools]
    contracts[TimeWarp.Contracts]
    mediator[TimeWarp.Mediator]
    mediatorgen[TimeWarp.Mediator.Generators]
  end

  nuru -->|analyzer, packed inside| analyzers
  nuru -->|build order, packed inside| build
  analyzers -->|compiles source| parsing
  build -->|library reference and friend access| analyzers
  daemon -->|"also: run one call (T44)"| nuru
  mcphost -->|"also: run one call (T44)"| nuru
  search --> nuru
  search -->|analyzer| analyzers
  search -->|build order| build
  devtool --> nuru
  devtool -->|analyzer| analyzers
  devtool -->|compiles source| devcli
  analyzers -.->|emits type names| nuru
  analyzers -.->|emits type names| daemon
  analyzers -.->|emits type names| mcphost

  nuru --> terminal
  nuru --> builder
  nuru -.->|"removed if the clipboard code goes (Q4, T74)"| amuru
  nuru --> contracts
  nuru --> mediator
  nuru --> mediatorgen
  analyzers -->|private| contracts
  search --> amuru
  search --> terminal
  devtool --> amuru
  devtool --> amurutools
  devcli -->|"declared (T17)"| nuru
  devcli -->|"declared (T17)"| terminal
  devcli -->|"declared (T17)"| mediator
  devcli -->|"declared (T17)"| amuru
  devcli -->|"declared (T17)"| amurutools
```

## What changes

| Edge or node | Change | Task | Findings |
|--------------|--------|------|----------|
| `Nuru.Mcp`, E8, E14, E28, and its parts of E16 and E20 | deleted | T45 | RR-hosts-15 |
| E3, nuru compiles the parsing source | deleted. The parsing types then exist in one assembly only | T46 | RR-parsing-12* |
| `TimeWarp.Nuru.Analyzers` as its own package | no longer published. `TimeWarp.Nuru` still carries the DLL (E1) | T54 | RR-package-07 |
| E45, DevCli content to the packages it uses | moves from undeclared to declared | T17 | RR-package-12* |
| E32, nuru to Amuru | deleted if the owner answers Q4 with "delete" | T74 | RR-repl-08 |
| E25 to E29, friend grants to 374 test names | one shared test name. The grant to the build task stays | T62 | RR-package-10 |
| E6 and E7, the two hosts to nuru | same edge. The shared "run one call" method and `ConsoleRedirect` move into nuru | T44 | RR-hosts-12 |
| Roslyn DLLs packed with the build task (E2) | loaded from the SDK instead, if the check in T55 passes | T55 | RR-package-08* |

`*` means that the correction of this finding is not confirmed. The task confirms it before the edge changes.

E31 stays. T32 and T51 delete some types that implement `TimeWarp.Builder` interfaces, but `GroupBuilder` and `GroupEndpointBuilder` still do.

## Inside the generator

No edge changes here. The tasks give each fact one owner.

```mermaid
flowchart LR
  source[Consumer source] --> extract["one walk per route (T30)"]
  extract --> model["route model: words, score, member names (T29, T30, T41)"]
  model --> rules["one set of rules (T30, T31)"]
  rules -->|Nuru error| stop["report, and emit nothing for this app (T27)"]
  rules -->|no error| resolver["one service resolver (T43)"]
  resolver --> emit["emitters: one matcher, one option scanner (T37, T42)"]
  emit --> state["state held per app (T8)"]
```

## Checks for rules that hold today

`architecture.md` lists these rules without a full machine check. No finding says that one is broken, so they are not tasks.

| Rule | Possible check |
|------|----------------|
| C3. The analyzer does not depend on logging | T54 adds one: CS8785 as an error in tests |
| C4. nuru does not reference the daemon | `PackageConformance.Check` in a test |
| C10. The idle timeout default is the same in the generator and in `NuruDaemonOptions` | a test that compares the two |
| C11. CsCheck is for tests only | the same kind of test as C4 |

The new edges need no direction rule yet. `architecture.md`, Evidence gaps, still holds for two questions: may the two hosts reference each
other, and may the generator name types from optional packages. T54 answers a third one, who the Analyzers package is for.

Status: complete
