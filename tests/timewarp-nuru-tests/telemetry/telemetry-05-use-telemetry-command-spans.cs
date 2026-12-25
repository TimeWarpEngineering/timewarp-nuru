#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 552: UseTelemetry() on its own emits one command span per run. The generator registers
// TelemetryBehavior as the outermost behavior; an app that also adds it gets one span, not two;
// the span nests under the caller's Activity.Current. OTLP export of the span is telemetry-04.
#endregion

#region Design
// Either outcome of the command is fine in the span test: the span is what is checked.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Telemetry
{
  using System.Collections.Concurrent;
  using System.Diagnostics;

  [TestTag("Telemetry")]
  public class UseTelemetryCommandSpanTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<UseTelemetryCommandSpanTests>();

    public static async Task Should_emit_one_ok_span_per_command_from_UseTelemetry_alone()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel05-ok")
          .WithHandler(Tel05Handlers.Ok)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel05-ok"]);

      exitCode.ShouldBe(0);
      Activity[] spans = tel05SpanRecorder.Named("tel05-ok");
      spans.Length.ShouldBe(1);
      Activity spanActivity = spans[0];
      spanActivity.Source.Name.ShouldBe("TimeWarp.Nuru.Behavior");
      spanActivity.Kind.ShouldBe(ActivityKind.Internal);
      spanActivity.Status.ShouldBe(ActivityStatusCode.Ok);
      spanActivity.GetTagItem("command.name").ShouldBe("tel05-ok");
      spanActivity.GetTagItem("command.type").ShouldNotBeNull();
    }

    public static async Task Should_emit_error_span_with_error_type_on_failure()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel05-fail")
          .WithHandler(Tel05Handlers.Fail)
          .AsCommand()
          .Done()
        .Build();

      try
      {
        int exitCode = await nuruApp.RunAsync(["tel05-fail"]);
        exitCode.ShouldNotBe(0);
      }
      catch (InvalidOperationException)
      {
      }

      Activity[] spans = tel05SpanRecorder.Named("tel05-fail");
      spans.Length.ShouldBe(1);
      Activity spanActivity = spans[0];
      spanActivity.Status.ShouldBe(ActivityStatusCode.Error);
      spanActivity.StatusDescription.ShouldBeNull();
      spanActivity.GetTagItem("error.type").ShouldBe(nameof(InvalidOperationException));
      spanActivity.GetTagItem("error.message").ShouldBeNull();
    }

    public static async Task Should_emit_one_span_when_app_also_adds_TelemetryBehavior()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .AddBehavior(typeof(TelemetryBehavior))
        .Map("tel05-dup")
          .WithHandler(Tel05Handlers.Ok)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel05-dup"]);

      exitCode.ShouldBe(0);
      tel05SpanRecorder.Named("tel05-dup").Length.ShouldBe(1);
    }

    public static async Task Should_parent_command_span_under_ambient_activity()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel05-child")
          .WithHandler(Tel05Handlers.Ok)
          .AsQuery()
          .Done()
        .Build();

      using Activity? hostActivity = Tel05SpanRecorder.HostActivitySource.StartActivity("tel05-host");
      hostActivity.ShouldNotBeNull();
      string? previousParent = Environment.GetEnvironmentVariable("TRACEPARENT");
      try
      {
        Environment.SetEnvironmentVariable("TRACEPARENT", "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01");
        int exitCode = await nuruApp.RunAsync(["tel05-child"]);
        exitCode.ShouldBe(0);

        Activity[] spans = tel05SpanRecorder.Named("tel05-child");
        spans.Length.ShouldBe(1);
        spans[0].TraceId.ShouldBe(hostActivity!.TraceId);
        spans[0].ParentSpanId.ShouldBe(hostActivity.SpanId);
      }
      finally
      {
        Environment.SetEnvironmentVariable("TRACEPARENT", previousParent);
      }
    }

    public static async Task Should_join_the_remote_trace_from_TRACEPARENT()
    {
      Activity spanActivity = await RunWithParentAsync("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01");
      spanActivity.TraceId.ToHexString().ShouldBe("4bf92f3577b34da6a3ce929d0e0e4736");
      spanActivity.ParentSpanId.ToHexString().ShouldBe("00f067aa0ba902b7");
      spanActivity.HasRemoteParent.ShouldBeTrue();
      spanActivity.TraceStateString.ShouldBe("vendor=value");
    }

    public static async Task Should_start_a_trace_without_TRACEPARENT()
    {
      Activity spanActivity = await RunWithParentAsync(null);
      spanActivity.ParentId.ShouldBeNull();
    }

    public static async Task Should_ignore_malformed_TRACEPARENT()
    {
      Activity spanActivity = await RunWithParentAsync("invalid");
      spanActivity.ParentId.ShouldBeNull();
      Activity zeroSpanActivity = await RunWithParentAsync("00-4bf92f3577b34da6a3ce929d0e0e4736-0000000000000000-01");
      zeroSpanActivity.ParentId.ShouldBeNull();
    }

    private static async Task<Activity> RunWithParentAsync(string? traceParent)
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      Activity? previousActivity = Activity.Current;
      string? previousParent = Environment.GetEnvironmentVariable("TRACEPARENT");
      string? previousState = Environment.GetEnvironmentVariable("TRACESTATE");
      try
      {
        Activity.Current = null;
        Environment.SetEnvironmentVariable("TRACEPARENT", traceParent);
        Environment.SetEnvironmentVariable("TRACESTATE", "vendor=value");
        TelemetryBehavior telemetryBehavior = new();
        BehaviorContext behaviorContext = new()
        {
          CommandName = "tel05-remote",
          CommandTypeName = nameof(UseTelemetryCommandSpanTests),
          CancellationToken = CancellationToken.None
        };
        await telemetryBehavior.HandleAsync(behaviorContext, static () => ValueTask.CompletedTask);
        return tel05SpanRecorder.Named("tel05-remote").Single();
      }
      finally
      {
        Environment.SetEnvironmentVariable("TRACEPARENT", previousParent);
        Environment.SetEnvironmentVariable("TRACESTATE", previousState);
        Activity.Current = previousActivity;
      }
    }

    public static async Task Should_compile_and_span_short_only_flag_route()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel05-build -v")
          .WithHandler((bool v) => v ? "verbose" : "quiet")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel05-build", "-v"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("verbose").ShouldBeTrue();
      tel05SpanRecorder.Named("tel05-build -v").Length.ShouldBe(1);
    }

    public static async Task Should_compile_and_span_several_short_only_flags()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel05-docker run -i -t")
          .WithHandler((bool i, bool t) => $"i={i} t={t}")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel05-docker", "run", "-i", "-t"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("i=True t=True").ShouldBeTrue();
      tel05SpanRecorder.Named("tel05-docker run -i -t").Length.ShouldBe(1);
    }

    public static async Task Should_compile_and_span_short_and_camel_case_value_options()
    {
      using Tel05SpanRecorder tel05SpanRecorder = new();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseTelemetry()
        .Map("tel05-commit -m {message} --target-name {targetName?}")
          .WithHandler((string message, string? targetName) => $"{message}/{targetName}")
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["tel05-commit", "-m", "hi", "--target-name", "main"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("hi/main").ShouldBeTrue();
      tel05SpanRecorder.Named("tel05-commit -m {message} --target-name {targetName?}").Length.ShouldBe(1);
    }
  }

  public static class Tel05Handlers
  {
    public static string Ok() => "ok";

    public static void Fail() => throw new InvalidOperationException("tel05 secret argv");
  }

  public sealed class Tel05SpanRecorder : IDisposable
  {
    public static readonly ActivitySource HostActivitySource = new("TimeWarp.Nuru.Tests.Tel05Host");

    private readonly ConcurrentQueue<Activity> StoppedConcurrentQueue = new();
    private readonly ActivityListener ActivityListener;

    public Tel05SpanRecorder()
    {
      ActivityListener = new ActivityListener
      {
        ShouldListenTo = activitySource => activitySource.Name is "TimeWarp.Nuru.Behavior" or "TimeWarp.Nuru.Tests.Tel05Host",
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        ActivityStopped = StoppedConcurrentQueue.Enqueue
      };
      ActivitySource.AddActivityListener(ActivityListener);
    }

    public Activity[] Named(string name) => [.. StoppedConcurrentQueue.Where(activity => activity.DisplayName == name)];

    public void Dispose() => ActivityListener.Dispose();
  }
}
