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
    CompiledRoute compiledRoute = PatternParser.Parse("docker run -i -t --env {e}* -- {*cmd}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBeGreaterThan(0);
    compiledRoute.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher? iOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "-i");
    iOptionMatcher.ShouldNotBeNull();
    iOptionMatcher.ExpectsValue.ShouldBeFalse();

    OptionMatcher? tOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "-t");
    tOptionMatcher.ShouldNotBeNull();
    tOptionMatcher.ExpectsValue.ShouldBeFalse();

    OptionMatcher? envOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--env");
    envOptionMatcher.ShouldNotBeNull();
    envOptionMatcher.ExpectsValue.ShouldBeTrue();
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("cmd");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_git_style_with_aliases()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("git commit --message,-m {msg} --amend --no-verify");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher? msgOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o =>
      o.MatchPattern == "--message" || o.AlternateForm == "-m"
    );
    msgOptionMatcher.ShouldNotBeNull();
    msgOptionMatcher.MatchPattern.ShouldBe("--message");
    msgOptionMatcher.AlternateForm.ShouldBe("-m");
    msgOptionMatcher.ExpectsValue.ShouldBeTrue();

    OptionMatcher? amendOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--amend");
    amendOptionMatcher.ShouldNotBeNull();
    amendOptionMatcher.ExpectsValue.ShouldBeFalse();

    OptionMatcher? noVerifyOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--no-verify");
    noVerifyOptionMatcher.ShouldNotBeNull();
    noVerifyOptionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_kubectl_style_imperative()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("kubectl create {resource:string} {name} --namespace,-n {ns?}");

    compiledRoute.ShouldNotBeNull();

    ParameterMatcher? resourceParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "resource");
    resourceParameterMatcher.ShouldNotBeNull();
    resourceParameterMatcher.Constraint.ShouldBe("string");

    ParameterMatcher? nameParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "name");
    nameParameterMatcher.ShouldNotBeNull();

    OptionMatcher? nsOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o =>
      o.MatchPattern == "--namespace" || o.AlternateForm == "-n"
    );
    nsOptionMatcher.ShouldNotBeNull();
    nsOptionMatcher.MatchPattern.ShouldBe("--namespace");
    nsOptionMatcher.AlternateForm.ShouldBe("-n");
    nsOptionMatcher.ExpectsValue.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_progressive_enhancement_pattern()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build {project?} --config {cfg?} --verbose --watch");

    compiledRoute.ShouldNotBeNull();

    ParameterMatcher? projectParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "project");
    projectParameterMatcher.ShouldNotBeNull();
    projectParameterMatcher.IsOptional.ShouldBeTrue();

    compiledRoute.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher? configOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--config");
    configOptionMatcher.ShouldNotBeNull();
    configOptionMatcher.ExpectsValue.ShouldBeTrue();

    OptionMatcher? verboseOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--verbose");
    verboseOptionMatcher.ShouldNotBeNull();
    verboseOptionMatcher.ExpectsValue.ShouldBeFalse();

    OptionMatcher? watchOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--watch");
    watchOptionMatcher.ShouldNotBeNull();
    watchOptionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_passthrough_pattern()
  {
    CompiledRoute catchAllCompiledRoute = PatternParser.Parse("npm {*args}");
    CompiledRoute specificCompiledRoute = PatternParser.Parse("npm install {pkg}");

    catchAllCompiledRoute.ShouldNotBeNull();
    catchAllCompiledRoute.HasCatchAll.ShouldBeTrue();

    specificCompiledRoute.ShouldNotBeNull();
    specificCompiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "pkg")
      .ShouldNotBeNull();

    specificCompiledRoute.Specificity.ShouldBeGreaterThan(catchAllCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multi_valued_options_with_types()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("process --id {id:int}* --tag {t}* {script}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(2);

    OptionMatcher? idOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--id");
    idOptionMatcher.ShouldNotBeNull();
    idOptionMatcher.ExpectsValue.ShouldBeTrue();
    idOptionMatcher.IsRepeated.ShouldBeTrue();
    idOptionMatcher.ParameterName.ShouldBe("id");

    OptionMatcher? tagOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--tag");
    tagOptionMatcher.ShouldNotBeNull();
    tagOptionMatcher.ExpectsValue.ShouldBeTrue();
    tagOptionMatcher.IsRepeated.ShouldBeTrue();

    ParameterMatcher? scriptParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "script");
    scriptParameterMatcher.ShouldNotBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_description_rich_pattern()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("deploy {env|Environment} --dry-run,-d|Preview mode --tag {t|Version}*");

    compiledRoute.ShouldNotBeNull();

    ParameterMatcher? envParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "env");
    envParameterMatcher.ShouldNotBeNull();
    envParameterMatcher.Description.ShouldBe("Environment");

    OptionMatcher? dryRunOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o =>
      o.MatchPattern == "--dry-run" || o.AlternateForm == "-d"
    );
    dryRunOptionMatcher.ShouldNotBeNull();
    dryRunOptionMatcher.MatchPattern.ShouldBe("--dry-run");
    dryRunOptionMatcher.AlternateForm.ShouldBe("-d");
    dryRunOptionMatcher.Description.ShouldBe("Preview mode");

    OptionMatcher? tagOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--tag");
    tagOptionMatcher.ShouldNotBeNull();
    tagOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
