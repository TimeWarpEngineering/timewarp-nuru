# Custom Completion Sources

The shell and REPL Tab use the same sources registered with `EnableCompletion`. You can also control the shell’s fallback behavior. For enabling and installing completion, see [Shell Completion](shell-completion.md).

## Registering Completion Sources

Pass a `configure` callback to `EnableCompletion` to register custom completion sources:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("deploy {env} --version {tag}")
    .WithHandler((string env, string tag) => Deploy(env, tag))
    .AsCommand()
    .Done()
  .EnableCompletion(configure: registry =>
  {
    // Complete "env" from your ICompletionSource. The package has no StaticCompletionSource.
    registry.RegisterForParameter("env", new EnvironmentCompletionSource());

    // Complete "tag" parameter dynamically (could query Git, Docker registry, etc.)
    registry.RegisterForParameter("tag", new TagCompletionSource());
  })
  .Build();

sealed class EnvironmentCompletionSource : ICompletionSource
{
  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext)
  {
    _ = completionContext;
    yield return new CompletionCandidate("dev", "Development", CompletionType.Parameter);
    yield return new CompletionCandidate("staging", "Staging", CompletionType.Parameter);
    yield return new CompletionCandidate("prod", "Production", CompletionType.Parameter);
  }
}

// Another ICompletionSource you write. This one is a stand-in for a Git or registry query.
sealed class TagCompletionSource : ICompletionSource
{
  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext)
  {
    _ = completionContext;
    yield return new CompletionCandidate("v1.2.3", "Current release", CompletionType.Parameter);
  }
}
```

## Completion Directives

A custom `ICompletionSource` can steer the shell through `CompletionCandidate.CompletionDirective`.
`CompletionDirective` is a flags enum. The flags from all candidates are combined and written as
the final `:<n>` line of the `__complete` output.

| Directive | Value | Effect |
|-----------|-------|--------|
| `None` | 0 | Allow the shell's file completion as a fallback |
| `NoFileComp` | 4 | Do not fall back to file or directory completion (for values such as environment names) |
| `NoSpace` | 8 | Do not add a space after the completion (for completing a prefix) |
| `FilterDirs` | 16 | Restrict the file fallback to directories |
| `KeepOrder` | 64 | Keep the candidates in the order given instead of sorting |

`NoFileComp` is added unless a `CompletionType.File` or `CompletionType.Directory` candidate is
present. `FilterDirs` is added when only `Directory` candidates request path completion. A `File`
or `Directory` candidate with an empty `Value` is only a marker that hands path completion to the
shell.

## Related Documentation

- **[Shell Completion](shell-completion.md)** - Enable, install and troubleshoot completion
