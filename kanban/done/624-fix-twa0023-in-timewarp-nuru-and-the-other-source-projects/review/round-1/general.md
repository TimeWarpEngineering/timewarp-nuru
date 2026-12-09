# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/624-fix-twa0023-in-timewarp-nuru-and-the-other-source` vs `master`. Shipped-source rename for TWA0023, the six `[TypeStemIdentifier]` opt-outs, the public-break changelog, and the generator, sample, test, and user-doc updates that follow those names.

## Summary

The change renames identifiers in the shipped source projects so each ends with its type stem, and it keeps six names that a serialized JSON member or the `NuruAppBuilder.Services` guard must keep. Public breaks are listed under `## [Unreleased]` in `changelog.md`, which is the section that becomes `4.0.0-beta.22`. Samples, user docs, the `tw-nuru` skill, the generator emitters, and the linked parsing property `OptionSyntax.ParameterSyntax` use the new names. `.editorconfig`, `Directory.Build.props`, and the suppression baseline are unchanged. The diff outside identifier renames is the new attribute, the attribute applications, the changelog entry, and parentheses in `daemon-05-lazy-singletons.cs` for RCS1123.

`## Results` and `### How to validate` cover the build, the rule-at-warning solution build, the sample verify, the DevCli consumer check, and the edited tests, including which files were not run standalone and why. No package readme names a renamed member, and the readme diff is empty.

A scratch project against TimeWarp.SourceGenerators 1.0.0-beta.22 checked one suspected leftover: `Where(e =>` on `EndpointCapability` and `Where(symbol =>` on `ITypeSymbol` in shipped source. Command: `dotnet build /tmp/twa0023-probe/twa0023-probe.csproj` (isolated project, package 1.0.0-beta.22, no repo `.editorconfig`). A plain parameter `endpoint` and a local `local` of type `EndpointCapability` reported TWA0023. Those two lambdas did not. The analyzer does not report that lambda shape, so the short names are not open diagnostics. The same probe compiled a property whose name matches its enum type and a use of `NuruBindErrorKind.InvalidValue` beside that property, which is the pattern in `NuruBindError` and `NuruMcpHostOptions`.

## Issues

<!-- None. -->
