#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 470-015: TelemetryBehavior must not export Exception.Message. Task 552 removed the
// emitter twin: UseTelemetry() now gets its spans from TelemetryBehavior (see telemetry-05).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Telemetry
{
  using System.Diagnostics;
  using System.Diagnostics.Metrics;

  [TestTag("Telemetry")]
  public class ErrorMessageRedactionTests
  {
    internal const string SecretInMessage = "secret-token-xyz argv=/tmp/passwd";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<ErrorMessageRedactionTests>();

    public static async Task Should_record_error_type_without_error_message_or_status_detail()
    {
      int invocations = 0;
      using MeterListener meterListener = new()
      {
        InstrumentPublished = (instrument, publishedMeterListener) =>
        {
          if (instrument.Meter.Name == "TimeWarp.Nuru.Behavior" && instrument.Name == "nuru.behavior.commands.invoked")
            publishedMeterListener.EnableMeasurementEvents(instrument);
        }
      };
      meterListener.SetMeasurementEventCallback<int>((_, count, tags, _) =>
      {
        foreach (KeyValuePair<string, object?> tagKeyValuePair in tags)
        {
          if (tagKeyValuePair.Key == "command" && tagKeyValuePair.Value is "tel02-fail")
            invocations += count;
        }
      });
      meterListener.Start();

      Activity? capturedActivity = null;

      using ActivityListener activityListener = new()
      {
        ShouldListenTo = activitySource => activitySource.Name == "TimeWarp.Nuru.Behavior",
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        ActivityStopped = activity => capturedActivity = activity
      };
      ActivitySource.AddActivityListener(activityListener);

      TelemetryBehavior telemetryBehavior = new();
      BehaviorContext behaviorContext = new()
      {
        CommandName = "tel02-fail",
        CommandTypeName = nameof(ErrorMessageRedactionTests),
        CancellationToken = CancellationToken.None
      };

      InvalidOperationException? thrownInvalidOperationException = null;
      try
      {
        await telemetryBehavior.HandleAsync(behaviorContext, static () =>
          throw new InvalidOperationException(SecretInMessage));
      }
      catch (InvalidOperationException invalidOperationException)
      {
        thrownInvalidOperationException = invalidOperationException;
      }

      invocations.ShouldBe(1);
      thrownInvalidOperationException.ShouldNotBeNull();
      thrownInvalidOperationException!.Message.ShouldBe(SecretInMessage);
      capturedActivity.ShouldNotBeNull();
      capturedActivity!.Status.ShouldBe(ActivityStatusCode.Error);
      capturedActivity.StatusDescription.ShouldBeNull();
      capturedActivity.GetTagItem("error.type").ShouldBe(nameof(InvalidOperationException));
      capturedActivity.GetTagItem("error.message").ShouldBeNull();
    }
  }
}
