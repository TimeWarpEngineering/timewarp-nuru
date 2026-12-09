#region Purpose
// Registry that maps parameter names and types to custom completion sources.
#endregion

#region Design
// Parameter-name sources are consulted before type sources (see DynamicCompletionHandler), so a
// name-specific source overrides a type-wide one. Registering again replaces silently. The registry
// is instance-owned by the app and holds only runtime-registered sources; static route data comes
// from the generated provider instead.
#endregion

namespace TimeWarp.Nuru;

public sealed class CompletionSourceRegistry
{
  private readonly Dictionary<string, ICompletionSource> ParameterSources = [];
  private readonly Dictionary<Type, ICompletionSource> TypeSources = [];

  public void RegisterForParameter(string parameterName, ICompletionSource source)
  {
    ArgumentNullException.ThrowIfNull(parameterName);
    ArgumentNullException.ThrowIfNull(source);

    ParameterSources[parameterName] = source;
  }

  public void RegisterForType(Type type, ICompletionSource source)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(source);

    TypeSources[type] = source;
  }

  public ICompletionSource? GetSourceForParameter(string parameterName)
  {
    ArgumentNullException.ThrowIfNull(parameterName);

    return ParameterSources.TryGetValue(parameterName, out ICompletionSource? source)
      ? source
      : null;
  }

  public ICompletionSource? GetSourceForType(Type type)
  {
    ArgumentNullException.ThrowIfNull(type);

    return TypeSources.TryGetValue(type, out ICompletionSource? source)
      ? source
      : null;
  }
}
