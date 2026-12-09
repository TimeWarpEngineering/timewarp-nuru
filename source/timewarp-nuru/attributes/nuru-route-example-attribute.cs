#region Purpose
// Attribute that declares a usage example shown in per-route help and in the capabilities JSON.
#endregion

#region Design
// Declared per example and repeatable, mirroring the fluent .WithExample(). EndpointExtractor
// reads each attribute into an ExampleDefinition in declaration order, skipping empty commands.
// Examples are captured at compile time, so per-route help and the capabilities JSON need no
// reflection at runtime.
// Examples render in the "Examples:" section of per-route help and in the --capabilities JSON for AI
// agent discovery, in the order declared. The command text is verbatim: write it exactly as a user
// types it after the executable name, for example "deploy prod --dry-run". Description optionally
// says what the example demonstrates.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class NuruRouteExampleAttribute : Attribute
{
  public string Command { get; }

  public string? Description { get; set; }

  public NuruRouteExampleAttribute(string command)
  {
    Command = command;
  }
}
