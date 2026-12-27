# Source-Only Packages Explained

## What is a Source-Only Package?

A source-only package is a NuGet package that contains ONLY source code files (.cs files), not compiled DLLs. When you reference a source-only package, the source files are copied into your project and compiled as part of YOUR assembly.

## How Nuru shares parser sources

Nuru shares parser source files directly within the repository. The [parsing project](../../../source/timewarp-nuru-parsing/timewarp-nuru-parsing.csproj) sets `IsPackable` to `false`, so there is no separate NuGet package to install.

Of the assemblies shipped with Nuru, only the [analyzer](../../../source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj) compiles the parsing sources. Its `Compile` item includes the C# files under `source/timewarp-nuru-parsing` and excludes `bin` and `obj`. This lets the generator validate route patterns at build time.

`TimeWarp.Nuru.dll` neither contains the parser nor depends on `TimeWarp.Nuru.Parsing.dll`. Tests that call the parser directly use a project reference to the parsing project.
