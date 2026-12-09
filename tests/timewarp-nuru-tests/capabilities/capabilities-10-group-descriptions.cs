#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins [NuruRouteGroup(Description = ...)] in the --capabilities groups list, in root help under the
// group heading, and in group help under the "<group> commands:" header.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesGroupDescriptions
{
using System.Text.Json;

[TestTag("Capabilities")]
public class CapabilitiesGroupDescriptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesGroupDescriptionTests>();

  public static async Task Should_list_group_descriptions_in_capabilities_json()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<T617BoardListQuery>()
      .Map<T617BoardColumnShowQuery>()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--capabilities"]);

    // Assert
    exitCode.ShouldBe(0);
    using JsonDocument document = JsonDocument.Parse(terminal.AllOutput);
    JsonElement groups = document.RootElement.GetProperty("groups");
    groups.GetArrayLength().ShouldBe(2);

    groups[0].GetProperty("path").EnumerateArray().Select(e => e.GetString()).ShouldBe(["t617board"]);
    groups[0].GetProperty("description").GetString().ShouldBe("Manage the t617 board");

    groups[1].GetProperty("path").EnumerateArray().Select(e => e.GetString()).ShouldBe(["t617board", "column"]);
    groups[1].GetProperty("description").GetString().ShouldBe("Work with board columns");
  }

  public static async Task Should_roundtrip_groups_and_tolerate_their_absence()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<T617BoardListQuery>()
      .Map<T617BoardColumnShowQuery>()
      .Build();
    string legacyJson =
      """
      {
        "name": "oldtool",
        "version": "0.1.0",
        "endpoints": []
      }
      """;

    // Act
    int exitCode = await app.RunAsync(["--capabilities"]);
    CapabilitiesResponse? loaded = JsonSerializer.Deserialize(terminal.AllOutput, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);
    CapabilitiesResponse? legacy = JsonSerializer.Deserialize(legacyJson, CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);

    // Assert
    exitCode.ShouldBe(0);
    loaded.ShouldNotBeNull();
    loaded.Groups.ShouldNotBeNull();
    loaded.Groups.Count.ShouldBe(2);
    loaded.Groups[0].Path.ShouldBe(["t617board"]);
    loaded.Groups[0].Description.ShouldBe("Manage the t617 board");
    loaded.Groups[1].Path.ShouldBe(["t617board", "column"]);
    loaded.Groups[1].Description.ShouldBe("Work with board columns");

    legacy.ShouldNotBeNull();
    legacy.Name.ShouldBe("oldtool");
    legacy.Groups.ShouldBeNull();
  }

  public static async Task Should_omit_groups_when_no_group_has_a_description()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<T617PlainPingQuery>()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--capabilities"]);

    // Assert
    exitCode.ShouldBe(0);
    terminal.OutputContains("\"groups\"").ShouldBeFalse("A catalog with no group description has no groups member");
    terminal.OutputContains("t617plain ping").ShouldBeTrue();
  }

  public static async Task Should_keep_only_groups_under_the_filter()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<T617BoardListQuery>()
      .Map<T617BoardColumnShowQuery>()
      .Build();

    // Act
    CapabilitiesResponse filtered = app.CapabilitiesResponse.FilterByGroup("t617board column");
    CapabilitiesResponse none = app.CapabilitiesResponse.FilterByGroup("missing");

    // Assert
    filtered.Groups.ShouldNotBeNull();
    filtered.Groups.Count.ShouldBe(1);
    filtered.Groups[0].Path.ShouldBe(["t617board", "column"]);
    filtered.Groups[0].Description.ShouldBe("Work with board columns");
    none.Groups.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_show_group_description_in_root_help()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<T617BoardListQuery>()
      .Map<T617BoardColumnShowQuery>()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--help"]);

    // Assert
    exitCode.ShouldBe(0);
    string output = terminal.AllOutput;
    int boardHeading = output.IndexOf("t617board:", StringComparison.Ordinal);
    int boardDescription = output.IndexOf("Manage the t617 board", StringComparison.Ordinal);
    int columnHeading = output.IndexOf("t617board column:", StringComparison.Ordinal);
    int columnDescription = output.IndexOf("Work with board columns", StringComparison.Ordinal);

    boardHeading.ShouldBeGreaterThanOrEqualTo(0, "Root help shows the t617board heading");
    boardDescription.ShouldBeGreaterThan(boardHeading, "The group description follows its heading");
    columnHeading.ShouldBeGreaterThan(boardDescription, "The nested group heading comes next");
    columnDescription.ShouldBeGreaterThan(columnHeading, "The nested group description follows its heading");
  }

  public static async Task Should_show_group_description_in_group_help()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<T617BoardListQuery>()
      .Map<T617BoardColumnShowQuery>()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["t617board", "column", "--help"]);

    // Assert
    exitCode.ShouldBe(0);
    string output = terminal.AllOutput;
    int header = output.IndexOf("t617board column commands:", StringComparison.Ordinal);
    int description = output.IndexOf("Work with board columns", StringComparison.Ordinal);
    header.ShouldBeGreaterThanOrEqualTo(0, "Group help shows its header");
    description.ShouldBeGreaterThan(header, "The group description follows the header");
  }

  public static async Task Should_key_descriptions_by_the_stripped_prefix_in_a_filtered_edition()
  {
    // Arrange: filtering by the root group strips its prefix, so "t617board column" becomes "column".
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .DiscoverEndpoints(typeof(T617BoardGroup))
      .Build();

    // Act
    CapabilitiesResponse catalog = app.CapabilitiesResponse;
    int exitCode = await app.RunAsync(["column", "--help"]);

    // Assert
    catalog.Groups.ShouldNotBeNull();
    catalog.Groups.Count.ShouldBe(1);
    catalog.Groups[0].Path.ShouldBe(["column"]);
    catalog.Groups[0].Description.ShouldBe("Work with board columns");

    exitCode.ShouldBe(0);
    terminal.OutputContains("column commands:").ShouldBeTrue();
    terminal.OutputContains("Work with board columns").ShouldBeTrue();
  }
}

[NuruRouteGroup("t617board", Description = "Manage the t617 board")]
public abstract class T617BoardGroup;

[NuruRouteGroup("column", Description = "Work with board columns")]
public abstract class T617BoardColumnGroup : T617BoardGroup;

[NuruRouteGroup("t617plain")]
public abstract class T617PlainGroup;

[NuruRoute("list", Description = "List board tasks")]
public sealed class T617BoardListQuery : T617BoardGroup, IQuery<string>
{
  public sealed class Handler : IRequestHandler<T617BoardListQuery, string>
  {
    public ValueTask<string> Handle(T617BoardListQuery request, CancellationToken cancellationToken) => new("listed");
  }
}

[NuruRoute("show", Description = "Show a board column")]
public sealed class T617BoardColumnShowQuery : T617BoardColumnGroup, IQuery<string>
{
  public sealed class Handler : IRequestHandler<T617BoardColumnShowQuery, string>
  {
    public ValueTask<string> Handle(T617BoardColumnShowQuery request, CancellationToken cancellationToken) => new("shown");
  }
}

[NuruRoute("ping", Description = "Ping without a group description")]
public sealed class T617PlainPingQuery : T617PlainGroup, IQuery<string>
{
  public sealed class Handler : IRequestHandler<T617PlainPingQuery, string>
  {
    public ValueTask<string> Handle(T617PlainPingQuery request, CancellationToken cancellationToken) => new("pong");
  }
}

} // namespace TimeWarp.Nuru.Tests.Core.CapabilitiesGroupDescriptions
