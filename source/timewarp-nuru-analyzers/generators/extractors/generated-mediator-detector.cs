#region Purpose
// Detects whether the TimeWarp.Mediator source generator emits AddGeneratedMediator() into this
// compilation, and in which namespace.
#endregion

#region Design
// A generator cannot see another generator's output, so the [assembly: GeneratedMediator] attribute
// that TimeWarp.Mediator 15 emits is not visible here. Detection uses the compiler-visible properties
// that the TimeWarp.Mediator.Generators buildTransitive props set instead:
// - TimeWarpMediatorGenerator is true only when the generator package is referenced. In 15 the
//   generator always emits AddGeneratedMediator() when it runs; TimeWarpMediatorAssembly=false is
//   analyzer membership only and does not stop emission, and there is no Aot/Link profile.
// - TimeWarpMediatorNamespace is the generated namespace (default TimeWarp.Mediator.Generated).
//   The registration class is that namespace with '.' removed plus ServiceCollectionExtensions.
// TimeWarp.Mediator.ISender must also resolve, so the contracts are referenced.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class GeneratedMediatorDetector
{
  private const string GeneratorPropertyName = "build_property.TimeWarpMediatorGenerator";
  private const string NamespacePropertyName = "build_property.TimeWarpMediatorNamespace";
  private const string SenderMetadataName = "TimeWarp.Mediator.ISender";

  public const string DefaultNamespace = "TimeWarp.Mediator.Generated";

  public static string? Detect(Compilation compilation, AnalyzerConfigOptionsProvider analyzerConfigOptionsProvider)
  {
    AnalyzerConfigOptions analyzerConfigOptions = analyzerConfigOptionsProvider.GlobalOptions;

    if (!analyzerConfigOptions.TryGetValue(GeneratorPropertyName, out string? isGenerator) ||
        !string.Equals(isGenerator, "true", StringComparison.OrdinalIgnoreCase))
    {
      return null;
    }

    if (compilation.GetTypeByMetadataName(SenderMetadataName) is null)
      return null;

    return analyzerConfigOptions.TryGetValue(NamespacePropertyName, out string? generatedNamespace) &&
      !string.IsNullOrWhiteSpace(generatedNamespace)
        ? generatedNamespace.Trim()
        : DefaultNamespace;
  }

  public static string RegistrationMethod(string generatedNamespace) =>
    $"global::{generatedNamespace}.{string.Concat(generatedNamespace.Split('.'))}ServiceCollectionExtensions.AddGeneratedMediator";
}
