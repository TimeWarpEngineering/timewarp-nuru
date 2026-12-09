#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of complex route patterns combining many features.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// Tests real-world CLI patterns that combine multiple features.
// A description for a repeated option is on the parameter, not parsed in the pattern.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class ComplexIntegrationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ComplexIntegrationTests>();

  public static async Task Should_parse_docker_style_command()
  {
    CompiledRoute route = PatternParser.Parse("docker run -i -t --env {e}* -- {*cmd}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBeGreaterThan(0);
    route.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher? iOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "-i");
    iOption.ShouldNotBeNull();
    iOption.ExpectsValue.ShouldBeFalse();

    OptionMatcher? tOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "-t");
    tOption.ShouldNotBeNull();
    tOption.ExpectsValue.ShouldBeFalse();

    OptionMatcher? envOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--env");
    envOption.ShouldNotBeNull();
    envOption.ExpectsValue.ShouldBeTrue();
    envOption.IsRepeated.ShouldBeTrue();

    route.HasCatchAll.ShouldBeTrue();
    route.CatchAllParameterName.ShouldBe("cmd");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_git_style_with_aliases()
  {
    CompiledRoute route = PatternParser.Parse("git commit --message,-m {msg} --amend --no-verify");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher? msgOption = route.OptionMatchers.FirstOrDefault(o =>
      o.MatchPattern == "--message" || o.AlternateForm == "-m"
    );
    msgOption.ShouldNotBeNull();
    msgOption.MatchPattern.ShouldBe("--message");
    msgOption.AlternateForm.ShouldBe("-m");
    msgOption.ExpectsValue.ShouldBeTrue();

    OptionMatcher? amendOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--amend");
    amendOption.ShouldNotBeNull();
    amendOption.ExpectsValue.ShouldBeFalse();

    OptionMatcher? noVerifyOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--no-verify");
    noVerifyOption.ShouldNotBeNull();
    noVerifyOption.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_kubectl_style_imperative()
  {
    CompiledRoute route = PatternParser.Parse("kubectl create {resource:string} {name} --namespace,-n {ns?}");

    route.ShouldNotBeNull();

    ParameterMatcher? resourceParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "resource");
    resourceParam.ShouldNotBeNull();
    resourceParam.Constraint.ShouldBe("string");

    ParameterMatcher? nameParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "name");
    nameParam.ShouldNotBeNull();

    OptionMatcher? nsOption = route.OptionMatchers.FirstOrDefault(o =>
      o.MatchPattern == "--namespace" || o.AlternateForm == "-n"
    );
    nsOption.ShouldNotBeNull();
    nsOption.MatchPattern.ShouldBe("--namespace");
    nsOption.AlternateForm.ShouldBe("-n");
    nsOption.ExpectsValue.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_progressive_enhancement_pattern()
  {
    CompiledRoute route = PatternParser.Parse("build {project?} --config {cfg?} --verbose --watch");

    route.ShouldNotBeNull();

    ParameterMatcher? projectParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "project");
    projectParam.ShouldNotBeNull();
    projectParam.IsOptional.ShouldBeTrue();

    route.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher? configOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--config");
    configOption.ShouldNotBeNull();
    configOption.ExpectsValue.ShouldBeTrue();

    OptionMatcher? verboseOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--verbose");
    verboseOption.ShouldNotBeNull();
    verboseOption.ExpectsValue.ShouldBeFalse();

    OptionMatcher? watchOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--watch");
    watchOption.ShouldNotBeNull();
    watchOption.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_passthrough_pattern()
  {
    CompiledRoute catchAllRoute = PatternParser.Parse("npm {*args}");
    CompiledRoute specificRoute = PatternParser.Parse("npm install {pkg}");

    catchAllRoute.ShouldNotBeNull();
    catchAllRoute.HasCatchAll.ShouldBeTrue();

    specificRoute.ShouldNotBeNull();
    specificRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "pkg")
      .ShouldNotBeNull();

    specificRoute.Specificity.ShouldBeGreaterThan(catchAllRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multi_valued_options_with_types()
  {
    CompiledRoute route = PatternParser.Parse("process --id {id:int}* --tag {t}* {script}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(2);

    OptionMatcher? idOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--id");
    idOption.ShouldNotBeNull();
    idOption.ExpectsValue.ShouldBeTrue();
    idOption.IsRepeated.ShouldBeTrue();
    idOption.ParameterName.ShouldBe("id");

    OptionMatcher? tagOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--tag");
    tagOption.ShouldNotBeNull();
    tagOption.ExpectsValue.ShouldBeTrue();
    tagOption.IsRepeated.ShouldBeTrue();

    ParameterMatcher? scriptParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "script");
    scriptParam.ShouldNotBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_description_rich_pattern()
  {
    CompiledRoute route = PatternParser.Parse("deploy {env|Environment} --dry-run,-d|Preview mode --tag {t|Version}*");

    route.ShouldNotBeNull();

    ParameterMatcher? envParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "env");
    envParam.ShouldNotBeNull();
    envParam.Description.ShouldBe("Environment");

    OptionMatcher? dryRunOption = route.OptionMatchers.FirstOrDefault(o =>
      o.MatchPattern == "--dry-run" || o.AlternateForm == "-d"
    );
    dryRunOption.ShouldNotBeNull();
    dryRunOption.MatchPattern.ShouldBe("--dry-run");
    dryRunOption.AlternateForm.ShouldBe("-d");
    dryRunOption.Description.ShouldBe("Preview mode");

    OptionMatcher? tagOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--tag");
    tagOption.ShouldNotBeNull();
    tagOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
