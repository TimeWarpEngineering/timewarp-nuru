#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parallel evaluation of packable projects: ordering, named failures, and the progress line.
#endregion

#region Design
// - The evaluator is a stub, so finish order, a named failure, and the progress line are asserted without starting
//   MSBuild. Real `dotnet msbuild` coverage stays in packable-projects-02-derivation-fixture.cs.
// - Results keep input order, not finish order: Z is released only after A and M have returned so it finishes last,
//   and when b returns before a the failure still names a first.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class PackableProjectParallelTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PackableProjectParallelTests>();

  public static async Task Parallel_completions_still_sort_by_package_id()
  {
    StringWriter progressStringWriter = new();

    TaskCompletionSource aAndMReturnedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int finishedEarly = 0;

    IReadOnlyList<PackableProject> result = await PackableProjectService.EvaluateProjectsAsync
    (
      ["source/z/z.csproj", "source/m/m.csproj", "source/a/a.csproj"],
      async (path, cancellationToken) =>
      {
        string packageId;
        if (path.Contains("/z/", StringComparison.Ordinal))
        {
          packageId = "Z";
          await aAndMReturnedTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        else if (path.Contains("/m/", StringComparison.Ordinal))
        {
          packageId = "M";
        }
        else
        {
          packageId = "A";
        }

        CommandOutput commandOutput = Packable(packageId);
        if (packageId != "Z" && Interlocked.Increment(ref finishedEarly) == 2)
        {
          aAndMReturnedTaskCompletionSource.SetResult();
        }

        return commandOutput;
      },
      progressStringWriter.WriteLine,
      CancellationToken.None,
      maxDegreeOfParallelism: 3
    ).ConfigureAwait(false);

    result.Select(project => project.PackageId).ShouldBe(["A", "M", "Z"]);
    progressStringWriter.ToString().ShouldContain("Evaluating 3 projects for IsPackable…");
  }

  public static async Task Duplicate_package_id_names_paths_in_input_order_when_the_first_finishes_last()
  {
    TaskCompletionSource aStartedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    TaskCompletionSource bFinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await PackableProjectService.EvaluateProjectsAsync
      (
        ["source/a/a.csproj", "source/b/b.csproj"],
        async (path, cancellationToken) =>
        {
          if (path.EndsWith("a.csproj", StringComparison.Ordinal))
          {
            aStartedTaskCompletionSource.TrySetResult();
            await bFinishedTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
          }
          else
          {
            await aStartedTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            bFinishedTaskCompletionSource.TrySetResult();
          }

          return Packable("Same.Id");
        },
        _ => { },
        CancellationToken.None,
        maxDegreeOfParallelism: 2
      ).ConfigureAwait(false)
    ).ConfigureAwait(false);

    invalidOperationException.Message.ShouldContain("both 'source/a/a.csproj' and 'source/b/b.csproj'");
  }

  public static async Task Failing_project_throws_invalid_operation_naming_the_project()
  {
    StringWriter progressStringWriter = new();

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await PackableProjectService.EvaluateProjectsAsync
      (
        ["source/ok/ok.csproj", "source/bad/bad.csproj"],
        (path, _) =>
        {
          if (path.EndsWith("bad.csproj", StringComparison.Ordinal))
          {
            return Task.FromResult(new CommandOutput("", "MSB4019 missing", 1));
          }

          return Task.FromResult(NotPackable());
        },
        progressStringWriter.WriteLine,
        CancellationToken.None,
        maxDegreeOfParallelism: 2
      ).ConfigureAwait(false)
    ).ConfigureAwait(false);

    invalidOperationException.Message.ShouldContain("source/bad/bad.csproj");
    invalidOperationException.Message.ShouldContain("exit code 1");
    progressStringWriter.ToString().ShouldContain("Evaluating 2 projects for IsPackable…");
  }

  public static async Task Two_failing_projects_throw_naming_both()
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await PackableProjectService.EvaluateProjectsAsync
      (
        ["source/a/a.csproj", "source/b/b.csproj"],
        (path, _) => Task.FromResult(new CommandOutput("", "failed " + path, 1)),
        _ => { },
        CancellationToken.None,
        maxDegreeOfParallelism: 2
      ).ConfigureAwait(false)
    ).ConfigureAwait(false);

    invalidOperationException.Message.ShouldContain("source/a/a.csproj");
    invalidOperationException.Message.ShouldContain("source/b/b.csproj");
    AggregateException aggregateException = invalidOperationException.InnerException.ShouldBeOfType<AggregateException>();
    aggregateException.InnerExceptions.Count.ShouldBe(2);
    aggregateException.InnerExceptions.ShouldContain(failure => failure.Message.Contains("source/a/a.csproj", StringComparison.Ordinal));
    aggregateException.InnerExceptions.ShouldContain(failure => failure.Message.Contains("source/b/b.csproj", StringComparison.Ordinal));
  }

  public static async Task Unparseable_output_throws_naming_the_project()
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await PackableProjectService.EvaluateProjectsAsync
      (
        ["source/odd/odd.csproj"],
        (_, _) => Task.FromResult(new CommandOutput("not json", "", 0)),
        _ => { },
        CancellationToken.None,
        maxDegreeOfParallelism: 1
      ).ConfigureAwait(false)
    ).ConfigureAwait(false);

    invalidOperationException.Message.ShouldContain("source/odd/odd.csproj");
    invalidOperationException.Message.ShouldContain("unparseable");
  }

  public static async Task Blank_package_id_throws_naming_the_project()
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await PackableProjectService.EvaluateProjectsAsync
      (
        ["source/blank/blank.csproj"],
        (_, _) => Task.FromResult(new CommandOutput("""{"Properties":{"IsPackable":"true","PackageId":"  "}}""", "", 0)),
        _ => { },
        CancellationToken.None,
        maxDegreeOfParallelism: 1
      ).ConfigureAwait(false)
    ).ConfigureAwait(false);

    invalidOperationException.Message.ShouldContain("source/blank/blank.csproj");
    invalidOperationException.Message.ShouldContain("empty PackageId");
  }

  public static async Task Not_packable_projects_are_excluded()
  {
    IReadOnlyList<PackableProject> result = await PackableProjectService.EvaluateProjectsAsync
    (
      ["source/no/no.csproj", "source/yes/yes.csproj"],
      (path, _) => Task.FromResult(path.Contains("/yes/", StringComparison.Ordinal) ? Packable("Yes") : NotPackable()),
      _ => { },
      CancellationToken.None,
      maxDegreeOfParallelism: 2
    ).ConfigureAwait(false);

    result.Select(project => project.PackageId).ShouldBe(["Yes"]);
  }

  public static async Task No_projects_writes_no_progress_and_returns_empty()
  {
    StringWriter progressStringWriter = new();

    IReadOnlyList<PackableProject> result = await PackableProjectService.EvaluateProjectsAsync
    (
      [],
      (_, _) => Task.FromResult(NotPackable()),
      progressStringWriter.WriteLine,
      CancellationToken.None
    ).ConfigureAwait(false);

    result.ShouldBeEmpty();
    progressStringWriter.ToString().ShouldBeEmpty();
  }

  private static CommandOutput Packable(string packageId) =>
    new("{\"Properties\":{\"IsPackable\":\"true\",\"PackageId\":\"" + packageId + "\"}}", "", 0);

  private static CommandOutput NotPackable() =>
    new("""{"Properties":{"IsPackable":"false","PackageId":"Skipped"}}""", "", 0);
}

}
