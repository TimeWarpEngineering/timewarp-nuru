#region Purpose
// The machine-readable `dev doctor --json` report (kanban task 611).
#endregion
#region Design
// Plain classes with JsonPropertyName, serialized through DevCliJsonContext so the AOT dev CLI
// needs no reflection. Status and fix are lowercase strings ("pass", "warn", "fail"; "none",
// "local", "needs-human"), not enums, so the JSON needs no converter and reads the same as the
// table. Null fields are written as null, so every entry has the same keys. Error is set only
// when --only or --skip named an area no check has; then Checks is empty and ExitCode is 1.
#endregion

namespace DevCli;

internal sealed class DevDoctorReport
{
  [System.Text.Json.Serialization.JsonPropertyName("passed")]
  public int Passed { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("warned")]
  public int Warned { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("failed")]
  public int Failed { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("error")]
  public string? Error { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("exitCode")]
  public int ExitCode => Failed > 0 || Error is not null ? 1 : 0;

  [System.Text.Json.Serialization.JsonPropertyName("checks")]
  public IReadOnlyList<DevDoctorReportEntry> Checks { get; init; } = [];
}

internal sealed class DevDoctorReportEntry
{
  [System.Text.Json.Serialization.JsonPropertyName("name")]
  public required string Name { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("area")]
  public required string Area { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("status")]
  public required string Status { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("detail")]
  public required string Detail { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("remedy")]
  public string? Remedy { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("fix")]
  public required string Fix { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("fixAttempted")]
  public bool FixAttempted { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("fixDetail")]
  public string? FixDetail { get; init; }

  public static string StatusText(DevDoctorStatus devDoctorStatus) => devDoctorStatus switch
  {
    DevDoctorStatus.Pass => "pass",
    DevDoctorStatus.Warn => "warn",
    _ => "fail"
  };

  public static string FixText(DevDoctorFix devDoctorFix) => devDoctorFix switch
  {
    DevDoctorFix.Local => "local",
    DevDoctorFix.NeedsHuman => "needs-human",
    _ => "none"
  };
}
