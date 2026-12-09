#!/usr/bin/env -S dotnet --

#region Purpose
// Pins PropsVersionReader.Read: trims the Version element and treats a missing or blank element, file, or
// directory as no version (task 470-007).
#endregion

#region Design
// - Reads of `git show {sha}:source/Directory.Build.props` (the release target) keep the UTF-8 BOM, which must be handled.
// - The missing-directory test deliberately does not create {root}/source.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class PropsVersionReaderTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PropsVersionReaderTests>();

  public static async Task Whitespace_padded_version_is_trimmed()
  {
    string root = CreateFixtureRoot();

    try
    {
      WriteProps
      (
        root,
        """
        <Project>
          <PropertyGroup>
            <Version>
              1.2.3-beta.4
            </Version>
          </PropertyGroup>
        </Project>
        """
      );

      PropsVersionReader.Read(root).ShouldBe("1.2.3-beta.4");
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Parse_ignores_leading_byte_order_mark()
  {
    PropsVersionReader.Parse("﻿<Project><PropertyGroup><Version>4.0.0-beta.7</Version></PropertyGroup></Project>")
      .ShouldBe("4.0.0-beta.7");

    await Task.CompletedTask;
  }

  public static async Task Namespaced_props_version_is_read()
  {
    string root = CreateFixtureRoot();

    try
    {
      WriteProps
      (
        root,
        """
        <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
          <PropertyGroup>
            <Version> 2.0.0 </Version>
          </PropertyGroup>
        </Project>
        """
      );

      PropsVersionReader.Read(root).ShouldBe("2.0.0");
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Blank_version_yields_null()
  {
    string root = CreateFixtureRoot();

    try
    {
      WriteProps
      (
        root,
        """
        <Project>
          <PropertyGroup>
            <Version>   </Version>
          </PropertyGroup>
        </Project>
        """
      );

      PropsVersionReader.Read(root).ShouldBeNull();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Missing_version_element_yields_null()
  {
    string root = CreateFixtureRoot();

    try
    {
      WriteProps
      (
        root,
        """
        <Project>
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
          </PropertyGroup>
        </Project>
        """
      );

      PropsVersionReader.Read(root).ShouldBeNull();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Missing_props_file_yields_null()
  {
    string root = CreateFixtureRoot();

    try
    {
      Directory.CreateDirectory(Path.Combine(root, "source"));

      PropsVersionReader.Read(root).ShouldBeNull();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Missing_source_dir_yields_null()
  {
    string root = CreateFixtureRoot();

    try
    {
      PropsVersionReader.Read(root).ShouldBeNull();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Null_repo_root_yields_null()
  {
    PropsVersionReader.Read(null).ShouldBeNull();
    await Task.CompletedTask;
  }

  private static string CreateFixtureRoot()
  {
    string root = Path.Combine(Path.GetTempPath(), "nuru-470-007-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    return root;
  }

  private static void WriteProps(string root, string content)
  {
    string sourceDir = Path.Combine(root, "source");
    Directory.CreateDirectory(sourceDir);
    File.WriteAllText(Path.Combine(sourceDir, "Directory.Build.props"), content);
  }
}

}
