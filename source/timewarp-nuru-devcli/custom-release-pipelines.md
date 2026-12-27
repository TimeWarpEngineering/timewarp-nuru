# Custom release pipelines

Part of [TimeWarp.Nuru.DevCli](readme.md) for versions after 4.0.0-beta.31.

`CheckVersionAbort`, `CheckVersionCommand.Handler.LastCheckVersionOutcome` and
`Handler.GitHubPackageFeedUnreadableException` were removed. Replace the handler call and
exit-code check with one service call. `LookupFailed` covers the old `NuGetOrgLookupFailed`,
`GitHubPackagesUnreadable` and `InvalidInput` outcomes. There is no `NotRun` state.

```csharp
CheckVersionConfig? config = repoConfig.CheckVersionConfig;
CheckVersionService service = new(nuGetVersionService, packableProjectService);
CheckVersionResult result = await service.CheckAsync(repoRoot, propsVersion, config?.Packages,
  PackageFeedsResolver.Resolve(config?.Feeds), cancellationToken).ConfigureAwait(false);
CheckVersionReport.Write(terminal, result);
string? abortReason = result.CheckVersionOutcome switch
{
  CheckVersionOutcome.NewVersion or CheckVersionOutcome.PartiallyPublished => null,
  _ => result.AbortReason
};
```

Stop the job when `abortReason` is non-null. This example assumes the pipeline already
verified the commit for a partial push. `Behind` fails when any selected package has a
higher version on a declared feed, even during a partial push or a tagged symbol retry.
