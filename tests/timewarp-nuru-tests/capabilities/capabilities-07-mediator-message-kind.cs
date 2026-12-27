#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Tests that [NuruRoute] endpoints classify their message kind from TimeWarp.Mediator interfaces.
// IIdempotentCommand<T> derives ICommand<T>, so a first-match scan of AllInterfaces could report
// an idempotent command as a plain Command. Precedence is Query, then IdempotentCommand, then Command.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Capabilities.MediatorMessageKind
{

[TestTag("Capabilities")]
[TestTag("Mediator")]
public class MediatorMessageKindTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MediatorMessageKindTests>();

  public static async Task Should_print_a_plain_request_result()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkPlainRequest>().Build();

    int exitCode = await nuruApp.RunAsync(["mk-plain"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("plain result");
  }

  public static async Task Should_report_query_for_iquery()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkQuery>().Build();
    int exitCode = await nuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);
    string kind = GetKind(testTerminal.Output, "mk-query");
    kind.ShouldBe("query");
  }

  public static async Task Should_report_command_for_icommand()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkCommand>().Build();
    int exitCode = await nuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);
    string kind = GetKind(testTerminal.Output, "mk-command");
    kind.ShouldBe("command");
  }

  public static async Task Should_report_idempotent_command_for_iidempotentcommand()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkIdempotentCommand>().Build();
    int exitCode = await nuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);
    string kind = GetKind(testTerminal.Output, "mk-idempotent");
    kind.ShouldBe("idempotentCommand");
  }

  public static async Task Should_report_idempotent_command_when_icommand_is_listed_first()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkIdempotentCommandListedAfterCommand>().Build();
    int exitCode = await nuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);
    string kind = GetKind(testTerminal.Output, "mk-idempotent-after-command");
    kind.ShouldBe("idempotentCommand");
  }

  public static async Task Should_report_idempotent_command_for_icommand_with_iidempotent_marker()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkIdempotentMarkerCommand>().Build();
    int exitCode = await nuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);
    string kind = GetKind(testTerminal.Output, "mk-idempotent-marker");
    kind.ShouldBe("idempotentCommand");
  }

  public static async Task Should_report_query_when_icommand_is_also_implemented()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder().UseTerminal(testTerminal).Map<MkCommandAndQuery>().Build();
    int exitCode = await nuruApp.RunAsync(["--capabilities"]);
    exitCode.ShouldBe(0);
    string kind = GetKind(testTerminal.Output, "mk-command-and-query");
    kind.ShouldBe("query");
  }

  public static async Task Should_run_idempotent_command_handler()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<MkIdempotentCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["mk-idempotent"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("mk-idempotent handled").ShouldBeTrue();
  }

  private static string GetKind(string capabilitiesJson, string pattern)
  {
    using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(capabilitiesJson);
    foreach (System.Text.Json.JsonElement endpoint in jsonDocument.RootElement.GetProperty("endpoints").EnumerateArray())
    {
      if (endpoint.GetProperty("pattern").GetString() == pattern)
        return endpoint.GetProperty("kind").GetString() ?? string.Empty;
    }

    throw new InvalidOperationException($"Endpoint '{pattern}' not found in --capabilities output.");
  }
}

[NuruRoute("mk-plain")]
public sealed class MkPlainRequest : IRequest<string>
{
  public sealed class Handler : IRequestHandler<MkPlainRequest, string>
  {
    public ValueTask<string> Handle(MkPlainRequest request, CancellationToken cancellationToken) => ValueTask.FromResult("plain result");
  }
}

[NuruRoute("mk-query", Description = "Query")]
public sealed class MkQuery : IQuery<string>
{
  public sealed class Handler : IRequestHandler<MkQuery, string>
  {
    public ValueTask<string> Handle(MkQuery query, CancellationToken cancellationToken) => ValueTask.FromResult("query");
  }
}

[NuruRoute("mk-command", Description = "Command")]
public sealed class MkCommand : ICommand<Unit>
{
  public sealed class Handler : IRequestHandler<MkCommand, Unit>
  {
    public ValueTask<Unit> Handle(MkCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("mk-idempotent", Description = "Idempotent command")]
public sealed class MkIdempotentCommand : IIdempotentCommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<MkIdempotentCommand, Unit>
  {
    public async ValueTask<Unit> Handle(MkIdempotentCommand command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync("mk-idempotent handled");
      return Unit.Value;
    }
  }
}

[NuruRoute("mk-idempotent-after-command", Description = "Idempotent command listing ICommand first")]
public sealed class MkIdempotentCommandListedAfterCommand : ICommand<Unit>, IIdempotentCommand<Unit>
{
  public sealed class Handler : IRequestHandler<MkIdempotentCommandListedAfterCommand, Unit>
  {
    public ValueTask<Unit> Handle(MkIdempotentCommandListedAfterCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("mk-idempotent-marker", Description = "Command with IIdempotent marker")]
public sealed class MkIdempotentMarkerCommand : ICommand<Unit>, IIdempotent
{
  public sealed class Handler : IRequestHandler<MkIdempotentMarkerCommand, Unit>
  {
    public ValueTask<Unit> Handle(MkIdempotentMarkerCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
  }
}

[NuruRoute("mk-command-and-query", Description = "Query that also implements ICommand")]
public sealed class MkCommandAndQuery : ICommand<string>, IQuery<string>
{
  public sealed class Handler : IRequestHandler<MkCommandAndQuery, string>
  {
    public ValueTask<string> Handle(MkCommandAndQuery query, CancellationToken cancellationToken) => ValueTask.FromResult("both");
  }
}

}
