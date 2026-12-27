#!/usr/bin/env -S dotnet --

#region Purpose
// Check workflow stage parenting, tags and failure reporting without an OTLP collector.
#endregion

#region Design
// Filter stopped activities by parent so other tests can use the same source.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Diagnostics;
using global::DevCli;

[TestTag("DevCli")]
public class WorkflowStageSpanTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WorkflowStageSpanTests>();

  public static async Task Stages_report_success_and_abort_under_the_workflow()
  {
    using Activity pipelineActivity = new Activity("workflow").Start();
    List<Activity> stages = [];
    using ActivityListener activityListener = new()
    {
      ShouldListenTo = activitySource => activitySource.Name == "TimeWarp.Nuru",
      Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activity =>
      {
        if (activity.Parent == pipelineActivity)
        {
          stages.Add(activity);
        }
      }
    };
    ActivitySource.AddActivityListener(activityListener);
    WorkflowStageSpan.TagPipeline(pipelineActivity);
    pipelineActivity.GetTagItem("ProcessorCount").ShouldBe(Environment.ProcessorCount);

    bool continued = await WorkflowStageSpan.InStageAsync("pr", "clean",
      () => Task.FromResult(WorkflowStageSpan.Result.DoneResult));
    continued.ShouldBeTrue();
    bool continueAfterBuild = await WorkflowStageSpan.InStageAsync("pr", "build",
      () => Task.FromResult(WorkflowStageSpan.Result.Stop(WorkflowStageSpan.PipelineAbort)));
    continueAfterBuild.ShouldBeFalse();

    stages.Count.ShouldBe(2);
    stages[0].OperationName.ShouldBe("clean");
    stages[0].Status.ShouldBe(ActivityStatusCode.Ok);
    stages[0].GetTagItem("error.type").ShouldBeNull();
    Activity failedActivity = stages[1];
    failedActivity.OperationName.ShouldBe("build");
    failedActivity.Status.ShouldBe(ActivityStatusCode.Error);
    failedActivity.StatusDescription.ShouldBeNull();
    failedActivity.GetTagItem("ci.mode").ShouldBe("pr");
    failedActivity.GetTagItem("ci.stage").ShouldBe("build");
    failedActivity.GetTagItem("error.type").ShouldBe("PipelineAbort");
    failedActivity.TagObjects.Count().ShouldBe(3);
  }
}
}
