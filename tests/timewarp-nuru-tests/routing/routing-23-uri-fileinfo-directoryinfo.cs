#!/usr/bin/env -S dotnet --

#region Purpose
// Pins source-generated binding of Uri, FileInfo and DirectoryInfo parameters, which have no TryParse.
#endregion

#region Design
// Uri, FileInfo and DirectoryInfo have no TryParse. Uri uses Uri.TryCreate; FileInfo and DirectoryInfo use the
// constructor inside try/catch for Exception (ArgumentException, PathTooLongException, NotSupportedException
// and the other documented constructor failures).
// Regression: the generator emitted no conversion code for these types, causing CS0103 for undefined
// variables.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class UriFileInfoDirectoryInfoTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UriFileInfoDirectoryInfoTests>();

  public static async Task Should_bind_uri_parameter_absolute()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fetch {uri:Uri}").WithHandler((Uri uri) => $"scheme:{uri.Scheme},host:{uri.Host}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["fetch", "https://example.com/path"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("scheme:https").ShouldBeTrue();
    testTerminal.OutputContains("host:example.com").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_uri_parameter_relative()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("open {uri:Uri}").WithHandler((Uri uri) => $"isAbsolute:{uri.IsAbsoluteUri}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["open", "/relative/path"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("isAbsolute:False").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_optional_uri_parameter_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("link {uri:Uri?}").WithHandler((Uri? uri) => $"host:{uri?.Host ?? "none"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["link", "https://example.com"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("host:example.com").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_uri_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("download --url {uri:Uri}").WithHandler((Uri uri) => $"host:{uri.Host}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["download", "--url", "https://files.example.com/data.zip"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("host:files.example.com").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_optional_uri_option_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("upload --callback {uri:Uri?}").WithHandler((Uri? uri) => $"callback:{uri?.Host ?? "none"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["upload", "--callback", "https://webhook.example.com"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("callback:webhook.example.com").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_fileinfo_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("read {fileInfo:FileInfo}").WithHandler((FileInfo fileInfo) => $"name:{fileInfo.Name},ext:{fileInfo.Extension}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["read", "/tmp/test.txt"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:test.txt").ShouldBeTrue();
    testTerminal.OutputContains("ext:.txt").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_optional_fileinfo_parameter_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("edit {fileInfo:FileInfo?}").WithHandler((FileInfo? fileInfo) => $"name:{fileInfo?.Name ?? "none"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["edit", "/tmp/document.md"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:document.md").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_fileinfo_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("process --input {fileInfo:FileInfo}").WithHandler((FileInfo fileInfo) => $"input:{fileInfo.Name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["process", "--input", "/data/input.csv"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("input:input.csv").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_optional_fileinfo_option_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("compile --config {fileInfo:FileInfo?}").WithHandler((FileInfo? fileInfo) => $"config:{fileInfo?.Name ?? "default"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["compile", "--config", "/etc/app.conf"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("config:app.conf").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_directoryinfo_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("list {directoryInfo:DirectoryInfo}").WithHandler((DirectoryInfo directoryInfo) => $"name:{directoryInfo.Name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["list", "/tmp/mydir"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:mydir").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_optional_directoryinfo_parameter_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("scan {directoryInfo:DirectoryInfo?}").WithHandler((DirectoryInfo? directoryInfo) => $"name:{directoryInfo?.Name ?? "none"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["scan", "/var/log"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:log").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_directoryinfo_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("backup --dest {directoryInfo:DirectoryInfo}").WithHandler((DirectoryInfo directoryInfo) => $"dest:{directoryInfo.Name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["backup", "--dest", "/mnt/backup"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("dest:backup").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_optional_directoryinfo_option_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("sync --target {directoryInfo:DirectoryInfo?}").WithHandler((DirectoryInfo? directoryInfo) => $"target:{directoryInfo?.Name ?? "current"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["sync", "--target", "/home/user/docs"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("target:docs").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_mixed_uri_fileinfo_directoryinfo_parameters()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {directoryInfo:DirectoryInfo} {uri:Uri}").WithHandler((DirectoryInfo directoryInfo, Uri uri) =>
        $"source:{directoryInfo.Name},target:{uri.Host}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "/app/dist", "https://cdn.example.com"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("source:dist").ShouldBeTrue();
    testTerminal.OutputContains("target:cdn.example.com").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_directoryinfo_with_fileinfo_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("archive {directoryInfo:DirectoryInfo} --manifest {fileInfo:FileInfo?}").WithHandler((DirectoryInfo directoryInfo, FileInfo? fileInfo) =>
        $"dir:{directoryInfo.Name},manifest:{fileInfo?.Name ?? "none"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["archive", "/data/project", "--manifest", "/data/manifest.json"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("dir:project").ShouldBeTrue();
    testTerminal.OutputContains("manifest:manifest.json").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_uri_with_lowercase_constraint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("get {uri:uri}").WithHandler((Uri uri) => $"scheme:{uri.Scheme}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["get", "http://test.local"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("scheme:http").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_fileinfo_with_mixed_case_constraint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("cat {fileInfo:FILEINFO}").WithHandler((FileInfo fileInfo) => $"name:{fileInfo.Name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["cat", "/etc/hosts"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:hosts").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_bind_directoryinfo_with_mixed_case_constraint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ls {directoryInfo:directoryInfo}").WithHandler((DirectoryInfo directoryInfo) => $"name:{directoryInfo.Name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["ls", "/usr/local"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:local").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
