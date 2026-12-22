#region Purpose
// Detects NURU_A003: unfiltered DiscoverEndpoints() in a compilation that builds apps in more than
// one file.
#endregion

#region Design
// DiscoverEndpoints() adds every endpoint in the compilation to the app. In the Jaribu
// JARIBU_MULTI assembly every test file is one compilation, so each discovering app gets the
// endpoints of every other file and the emitted code grows with apps x endpoints.
//
// The trigger is "apps in more than one file", not "more than one app": a standalone test file
// builds many apps that share the endpoints declared in that file, which is intended, and a
// normal CLI builds one app. DiscoverEndpoints(typeof(Group)) is scoped and is not reported.
// An app that also calls Map<T>() takes only the mapped endpoints, so its discovery adds nothing.
// - Validate binds the location to its syntax tree through the Compilation so `#pragma warning disable`
//   applies.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class DiscoverEndpointsValidator
{
  public static int CountAppFiles(IEnumerable<AppModel> apps)
  {
    ArgumentNullException.ThrowIfNull(apps);

    return apps
      .Select(static appModel => appModel.BuildFilePath)
      .Where(static path => !string.IsNullOrEmpty(path))
      .Distinct(StringComparer.Ordinal)
      .Count();
  }

  public static ImmutableArray<Diagnostic> Validate(
    AppModel appModel,
    int endpointCount,
    int appFileCount,
    Compilation? compilation)
  {
    ArgumentNullException.ThrowIfNull(appModel);

    if (appFileCount < 2 || endpointCount == 0 || !appModel.DiscoverEndpoints)
      return [];

    if (!appModel.FilterGroupTypeNamesEquatableArray.IsDefaultOrEmpty || !appModel.ExplicitEndpointTypesEquatableArray.IsDefaultOrEmpty)
      return [];

    Location location = appModel.DiscoverEndpointsLocationInfo?.ToLocation(compilation) ?? Location.None;

    return
    [
      Diagnostic.Create(
        DiagnosticDescriptors.DiscoverEndpointsAcrossAppsDiagnosticDescriptor,
        location,
        endpointCount,
        appFileCount)
    ];
  }
}
