#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-search/timewarp-nuru-search.csproj

#region Purpose
// Pins that the `nuru search --version` header prints the CLI version from clis.version (task 470-008,
// M11).
#endregion

#region Design
// The `nuru search --version` flag is documented as "Show CLI version in results", so the header formatter must
// print clis.version, never EndpointCapability.Kind.
// The catalog pattern already holds any route-group prefix and an [Operation(Group)] path is metadata, so the header
// never prepends groupPath.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Search
{

using TimeWarp.Nuru.Search.Endpoints;
using TimeWarp.Nuru.Search.Services;

[TestTag("Search")]
public class SearchVersionFormatterTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SearchVersionFormatterTests>();

  private static SearchResult CreateResult(string? cliVersion, string groupPath = "", EndpointKind endpointKind = EndpointKind.Command) =>
    new()
    {
      CliName = "mycli",
      CliVersion = cliVersion,
      Pattern = "deploy {env}",
      Description = "Deploy the thing",
      GroupPath = groupPath,
      EndpointCapability = new EndpointCapability
      {
        Pattern = "deploy {env}",
        GroupPath = [],
        Kind = endpointKind,
        Parameters = [],
        Options = []
      }
    };

  public static async Task Should_print_cli_name_only_without_version_flag()
  {
    string line = SearchQuery.Handler.FormatResultHeader(CreateResult("1.2.3"), showVersion: false);

    line.ShouldBe("  deploy {env} [mycli]");

    await Task.CompletedTask;
  }

  public static async Task Should_print_cli_version_with_version_flag()
  {
    string line = SearchQuery.Handler.FormatResultHeader(CreateResult("1.2.3"), showVersion: true);

    line.ShouldBe("  deploy {env} [mycli@1.2.3]");

    await Task.CompletedTask;
  }

  public static async Task Should_not_print_endpoint_kind_as_version()
  {
    string line = SearchQuery.Handler.FormatResultHeader(CreateResult("1.2.3", endpointKind: EndpointKind.Query), showVersion: true);

    line.ShouldNotContain("Query");
    line.ShouldNotContain("Command");
    line.ShouldContain("@1.2.3");

    await Task.CompletedTask;
  }

  public static async Task Should_print_unknown_when_version_is_missing()
  {
    string line = SearchQuery.Handler.FormatResultHeader(CreateResult(cliVersion: null), showVersion: true);

    line.ShouldBe("  deploy {env} [mycli@unknown]");

    await Task.CompletedTask;
  }

  public static async Task Should_not_prefix_group_path_to_pattern()
  {
    string line = SearchQuery.Handler.FormatResultHeader(CreateResult("2.0.0", groupPath: "index"), showVersion: true);

    line.ShouldBe("  deploy {env} [mycli@2.0.0]");

    await Task.CompletedTask;
  }
}

}
