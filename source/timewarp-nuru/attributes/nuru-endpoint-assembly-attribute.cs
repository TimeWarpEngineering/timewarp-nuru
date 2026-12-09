#region Purpose
// Assembly attribute that opts a referenced assembly's endpoint types into discovery in this compilation.
#endregion

#region Design
// Discovery is opt-in per referenced assembly so that referencing a contracts package never
// silently adds commands. ReferencedEndpointLocator resolves the marker type to its assembly
// at compile time and extracts that assembly's endpoint types as if declared in this
// project. The marker is a Type, not a string, so the reference is checked by the compiler and
// survives assembly renames. Repeatable to name several assemblies.
// Every public [Operation] and [NuruRoute] endpoint type in the named assembly then behaves like one
// declared in this project: DiscoverEndpoints(), DiscoverEndpoints(typeof(...)) and Map<T>() all see
// it. Map<T>() on a referenced-assembly endpoint type works without this attribute and adds that
// endpoint to that app only.
// A referenced assembly has no property initializer syntax. An omitted option leaves the member to its
// compiled initializer, and --capabilities shows a default only from DefaultValueAttribute. Mark a
// member the caller must supply required.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
public sealed class NuruEndpointAssemblyAttribute : Attribute
{
  public NuruEndpointAssemblyAttribute(Type assemblyMarkerType)
  {
    AssemblyMarkerType = assemblyMarkerType;
  }

  public Type AssemblyMarkerType { get; }
}
