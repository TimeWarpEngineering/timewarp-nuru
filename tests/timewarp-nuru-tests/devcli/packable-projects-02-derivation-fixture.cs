#!/usr/bin/env -S dotnet --

#region Purpose
// Pins PackableProjectService.GetPackableProjectsAsync against throwaway repo-shaped temp directories.
#endregion

#region Design
// - Each test builds a throwaway repo-shaped tree under a unique temp path, shells out to real `dotnet msbuild` (no
//   build or restore is needed for -getProperty evaluation), and cleans up in `finally`.
// - Two-level default: source/Directory.Build.props sets IsPackable true for everything under source/ (mirroring the
//   real repo) and a csproj can override it to false. A project with an AssemblyName but no explicit PackageId is
//   included with the PackageId MSBuild itself derives from AssemblyName.
// - The blank-PackageId fixture deliberately does not use Microsoft.NET.Sdk: the SDK's NuGet pack targets backfill a
//   blank PackageId from AssemblyName, so no SDK-style project can evaluate to a blank PackageId. A bare <Project>
//   with no Sdk that imports Directory.Build.props is the only way to reproduce IsPackable=true with a blank PackageId.
// - The missing-source test deliberately does not create {root}/source.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class PackableProjectDerivationFixtureTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PackableProjectDerivationFixtureTests>();

  public static async Task Mixed_fixture_derives_expected_packable_set()
  {
    string root = CreateFixtureRoot();

    try
    {
      string sourceDir = Path.Combine(root, "source");
      Directory.CreateDirectory(sourceDir);

      await File.WriteAllTextAsync
      (
        Path.Combine(sourceDir, "Directory.Build.props"),
        """
        <Project>
          <PropertyGroup>
            <IsPackable>true</IsPackable>
          </PropertyGroup>
        </Project>
        """,
        CancellationToken.None
      ).ConfigureAwait(false);

      await WriteFixtureProjectAsync
      (
        sourceDir,
        "fake-a",
        """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <PackageId>Fake.A</PackageId>
          </PropertyGroup>
        </Project>
        """
      ).ConfigureAwait(false);

      await WriteFixtureProjectAsync
      (
        sourceDir,
        "fake-b",
        """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <IsPackable>false</IsPackable>
            <PackageId>Fake.B</PackageId>
          </PropertyGroup>
        </Project>
        """
      ).ConfigureAwait(false);

      await WriteFixtureProjectAsync
      (
        sourceDir,
        "fake-c",
        """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <AssemblyName>Fake.C</AssemblyName>
          </PropertyGroup>
        </Project>
        """
      ).ConfigureAwait(false);

      using TestTerminal testTerminal = new();
      PackableProjectService packableProjectService = new(testTerminal);
      IReadOnlyList<PackableProject> result = await packableProjectService
        .GetPackableProjectsAsync(root, CancellationToken.None)
        .ConfigureAwait(false);

      result.Select(packableProject => packableProject.PackageId).ShouldBe(["Fake.A", "Fake.C"]);
      testTerminal.ErrorContains("Evaluating 3 projects for IsPackable…").ShouldBeTrue();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  public static async Task Packable_project_with_blank_package_id_throws()
  {
    string root = CreateFixtureRoot();

    try
    {
      string sourceDir = Path.Combine(root, "source");
      Directory.CreateDirectory(sourceDir);

      await File.WriteAllTextAsync
      (
        Path.Combine(sourceDir, "Directory.Build.props"),
        """
        <Project>
          <PropertyGroup>
            <IsPackable>true</IsPackable>
          </PropertyGroup>
        </Project>
        """,
        CancellationToken.None
      ).ConfigureAwait(false);

      string projectDir = Path.Combine(sourceDir, "fake-blank");
      Directory.CreateDirectory(projectDir);
      await File.WriteAllTextAsync
      (
        Path.Combine(projectDir, "fake-blank.csproj"),
        """
        <Project>
          <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)'))" />
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <PackageId></PackageId>
          </PropertyGroup>
        </Project>
        """,
        CancellationToken.None
      ).ConfigureAwait(false);

      using TestTerminal testTerminal = new();
      PackableProjectService packableProjectService = new(testTerminal);

      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(async () =>
        await packableProjectService.GetPackableProjectsAsync(root, CancellationToken.None).ConfigureAwait(false));

      invalidOperationException.Message.ShouldContain("fake-blank.csproj");
      testTerminal.ErrorContains("Evaluating 1 project for IsPackable…").ShouldBeTrue();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  public static async Task Project_that_fails_evaluation_throws_naming_the_project()
  {
    string root = CreateFixtureRoot();

    try
    {
      string sourceDir = Path.Combine(root, "source");
      string projectDir = Path.Combine(sourceDir, "fake-broken");
      Directory.CreateDirectory(projectDir);
      await File.WriteAllTextAsync
      (
        Path.Combine(projectDir, "fake-broken.csproj"),
        """
        <Project>
          <Import Project="missing.targets" />
        </Project>
        """,
        CancellationToken.None
      ).ConfigureAwait(false);

      using TestTerminal testTerminal = new();
      PackableProjectService packableProjectService = new(testTerminal);

      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(async () =>
        await packableProjectService.GetPackableProjectsAsync(root, CancellationToken.None).ConfigureAwait(false));

      invalidOperationException.Message.ShouldContain("fake-broken.csproj");
      invalidOperationException.Message.ShouldContain("exit code");
      testTerminal.ErrorContains("Evaluating 1 project for IsPackable…").ShouldBeTrue();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  public static async Task Root_without_source_directory_returns_empty()
  {
    string root = CreateFixtureRoot();

    try
    {
      using TestTerminal testTerminal = new();
      PackableProjectService packableProjectService = new(testTerminal);
      IReadOnlyList<PackableProject> result = await packableProjectService
        .GetPackableProjectsAsync(root, CancellationToken.None)
        .ConfigureAwait(false);

      result.ShouldBeEmpty();
      testTerminal.ErrorContains("Evaluating").ShouldBeFalse();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  private static string CreateFixtureRoot()
  {
    string root = Path.Combine(Path.GetTempPath(), $"nuru-packable-fixture-{Guid.NewGuid():N}");
    Directory.CreateDirectory(root);
    return root;
  }

  private static async Task WriteFixtureProjectAsync(string sourceDir, string projectName, string csprojContent)
  {
    string projectDir = Path.Combine(sourceDir, projectName);
    Directory.CreateDirectory(projectDir);
    await File.WriteAllTextAsync(Path.Combine(projectDir, $"{projectName}.csproj"), csprojContent, CancellationToken.None).ConfigureAwait(false);
  }
}

}
