#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the built-in type converters, including the types added for issue #62.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.TypeConversion
{

[TestTag("TypeConversion")]
public class BuiltInTypeConversionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BuiltInTypeConversionTests>();

  public static async Task Should_convert_uri_absolute()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("https://example.com/path", "uri", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<Uri>();
    Uri uri = (Uri)result;
    uri.AbsoluteUri.ShouldBe("https://example.com/path");

    await Task.CompletedTask;
  }

  public static async Task Should_convert_uri_relative()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("/relative/path", "uri", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<Uri>();
    Uri uri = (Uri)result;
    uri.IsAbsoluteUri.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_convert_fileinfo()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("/tmp/test.txt", "fileinfo", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<FileInfo>();
    FileInfo fileInfo = (FileInfo)result;
    fileInfo.Name.ShouldBe("test.txt");

    await Task.CompletedTask;
  }

  public static async Task Should_convert_fileinfo_pascalcase()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("/tmp/data.json", "FileInfo", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<FileInfo>();

    await Task.CompletedTask;
  }

  public static async Task Should_convert_directoryinfo()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("/tmp/mydir", "directoryinfo", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<DirectoryInfo>();
    DirectoryInfo directoryInfo = (DirectoryInfo)result;
    directoryInfo.Name.ShouldBe("mydir");

    await Task.CompletedTask;
  }

  public static async Task Should_convert_ipaddress_ipv4()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("192.168.1.1", "ipaddress", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<IPAddress>();
    IPAddress ipAddress = (IPAddress)result;
    ipAddress.ToString().ShouldBe("192.168.1.1");

    await Task.CompletedTask;
  }

  public static async Task Should_convert_ipaddress_ipv6()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("::1", "ipaddress", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<IPAddress>();
    IPAddress ipAddress = (IPAddress)result;
    ipAddress.ToString().ShouldBe("::1");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_ipaddress()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("not-an-ip", "ipaddress", out object? result);

    success.ShouldBeFalse();
    result.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_convert_dateonly()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("2024-12-25", "dateonly", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<DateOnly>();
    DateOnly date = (DateOnly)result;
    date.Year.ShouldBe(2024);
    date.Month.ShouldBe(12);
    date.Day.ShouldBe(25);

    await Task.CompletedTask;
  }

  public static async Task Should_convert_timeonly()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("14:30:00", "timeonly", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<TimeOnly>();
    TimeOnly time = (TimeOnly)result;
    time.Hour.ShouldBe(14);
    time.Minute.ShouldBe(30);
    time.Second.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_dateonly()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("not-a-date", "dateonly", out object? result);

    success.ShouldBeFalse();
    result.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_timeonly()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("not-a-time", "timeonly", out object? result);

    success.ShouldBeFalse();
    result.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_convert_nullable_uri()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("https://example.com", "uri?", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<Uri>();

    await Task.CompletedTask;
  }

  public static async Task Should_convert_nullable_dateonly()
  {
    TypeConverterRegistry typeConverterRegistry = new();

    bool success = typeConverterRegistry.TryConvert("2024-01-01", "dateonly?", out object? result);

    success.ShouldBeTrue();
    result.ShouldNotBeNull();
    result.ShouldBeOfType<DateOnly>();

    await Task.CompletedTask;
  }
}

}
