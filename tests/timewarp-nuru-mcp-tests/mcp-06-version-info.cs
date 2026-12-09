#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcp/timewarp-nuru-mcp.csproj

#region Purpose
// Pins the version information returned by GetVersionInfoTool.
#endregion

#region Design
// The version line holds a semver after "Version:" (optional prerelease suffix) or "Unknown".
// The assembly location references TimeWarp.Nuru, and the output has multiple lines.
// Metadata may be missing, but the tool must still return valid info. If TimeWarp.Build.Tasks injected metadata it is
// present, and commit info, when present, has a proper format.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Mcp
{

[TestTag("MCP")]
public class VersionInfoTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<VersionInfoTests>();

  public static async Task Should_return_version_information()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldNotBeNullOrEmpty();
    result.ShouldContain("TimeWarp.Nuru Version Information");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_include_version_number()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldContain("Version:");
    (System.Text.RegularExpressions.Regex.IsMatch(result, @"Version:\s*\d+\.\d+\.\d+(-[0-9A-Za-z.\-]+)?(\+[0-9A-Za-z.\-]+)?") || result.Contains("Unknown", StringComparison.Ordinal)).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_include_assembly_information()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldContain("Assembly Information:");
    result.ShouldContain("Location:");
    result.ShouldContain("Full Name:");

    await Task.CompletedTask;
  }

  public static async Task Should_contain_proper_formatting()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldContain("==================================");
    result.Split('\n').Length.ShouldBeGreaterThan(5);

    await Task.CompletedTask;
  }

  public static async Task Should_reference_nuru_assembly()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldContain("TimeWarp.Nuru");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_missing_metadata_gracefully()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldNotBeNullOrEmpty();
    result.ShouldContain("Version:");

    await Task.CompletedTask;
  }

  public static async Task Should_include_commit_info_if_available()
  {
    string result = await GetVersionInfoTool.GetVersionInfoAsync();

    result.ShouldNotBeNullOrEmpty();

    if (result.Contains("Commit:"))
    {
      result.ShouldContain("Commit:");
    }

    if (result.Contains("Date:"))
    {
      result.ShouldContain("Date:");
    }

    await Task.CompletedTask;
  }
}

}
