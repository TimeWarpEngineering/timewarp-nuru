#region Purpose
// ServiceExtractor partial: constructor selection, dependencies and parameter default value formatting.
#endregion

#region Design
// - Constructor selection mirrors MS DI: among public non-static constructors, the one with the most
//   parameters wins.
// - Use the same C# literals as endpoint and delegate parameter defaults.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ServiceExtractor
{
  internal static ImmutableArray<ConstructorParameter> GetConstructorParameters(INamedTypeSymbol implementationNamedTypeSymbol, Compilation compilation)
  {
    IMethodSymbol? constructorMethodSymbol = FindBestConstructor(implementationNamedTypeSymbol);

    if (constructorMethodSymbol is null || constructorMethodSymbol.Parameters.Length == 0)
      return [];

    ImmutableArray<ConstructorParameter>.Builder parametersBuilder = ImmutableArray.CreateBuilder<ConstructorParameter>();

    foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
    {
      string typeName = parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      parametersBuilder.Add(new ConstructorParameter(
        ParameterBinding: HandlerExtractor.CreateServiceBinding(parameterSymbol, typeName, compilation),
        HasDefaultValue: parameterSymbol.HasExplicitDefaultValue,
        DefaultValue: EndpointExtractor.ParameterDefaultLiteral(parameterSymbol)));
    }

    return parametersBuilder.ToImmutable();
  }

  private static IMethodSymbol? FindBestConstructor(INamedTypeSymbol implementationNamedTypeSymbol)
  {
    return implementationNamedTypeSymbol.InstanceConstructors
      .Where(methodSymbol => methodSymbol.DeclaredAccessibility == Accessibility.Public && !methodSymbol.IsImplicitlyDeclared)
      .OrderByDescending(methodSymbol => methodSymbol.Parameters.Length)
      .FirstOrDefault();
  }
}
