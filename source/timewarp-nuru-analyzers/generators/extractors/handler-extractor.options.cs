#region Purpose
// Options type discovery, validator lookup and service binding creation (HandlerExtractor partial).
#endregion

#region Design
// - The IOptions<T> configuration key comes from a [ConfigurationKey] attribute on T, else from the class
//   name with the "Options" suffix stripped.
// - IValidateOptions<T> candidates must be concrete, non-generic and visible outside their file.
//   Generated code needs access to both the type and a parameterless constructor. Multiple eligible
//   validators for the same options type throw InvalidOperationException.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class HandlerExtractor
{
  private static bool TryGetOptionsInfo(
    ITypeSymbol typeSymbol,
    Compilation? compilation,
    out string? configurationKey,
    out string? validatorTypeName)
  {
    configurationKey = null;
    validatorTypeName = null;

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
      return false;

    string typeName = namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (!typeName.StartsWith("global::Microsoft.Extensions.Options.IOptions<", StringComparison.Ordinal))
      return false;

    if (namedTypeSymbol.TypeArguments.Length != 1)
      return false;

    ITypeSymbol innerTypeSymbol = namedTypeSymbol.TypeArguments[0];

    foreach (AttributeData attributeData in innerTypeSymbol.GetAttributes())
    {
      string? attrName = attributeData.AttributeClass?.Name;
      if (attrName is "ConfigurationKeyAttribute" or "ConfigurationKey")
      {
        if (attributeData.ConstructorArguments.Length > 0 &&
            attributeData.ConstructorArguments[0].Value is string key)
        {
          configurationKey = key;
          break;
        }
      }
    }

    if (configurationKey is null)
    {
      string innerTypeName = innerTypeSymbol.Name;
      const string OptionsSuffix = "Options";
      if (innerTypeName.EndsWith(OptionsSuffix, StringComparison.Ordinal) && innerTypeName.Length > OptionsSuffix.Length)
      {
        configurationKey = innerTypeName[..^OptionsSuffix.Length];
      }
      else
      {
        configurationKey = innerTypeName;
      }
    }

    if (compilation is not null)
    {
      validatorTypeName = FindValidatorForOptionsType(innerTypeSymbol, compilation);
    }

    return true;
  }

  private static string? FindValidatorForOptionsType(ITypeSymbol optionsTypeSymbol, Compilation compilation)
  {
    List<INamedTypeSymbol> validators = [];

    foreach (INamedTypeSymbol namedTypeSymbol in GetAllTypes(compilation.GlobalNamespace))
    {
      if (namedTypeSymbol.IsAbstract || namedTypeSymbol.TypeKind == TypeKind.Interface)
        continue;

      foreach (INamedTypeSymbol interfaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
      {
        if (interfaceNamedTypeSymbol.Name == "IValidateOptions" &&
            interfaceNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "Microsoft.Extensions.Options" &&
            interfaceNamedTypeSymbol.TypeArguments.Length == 1 &&
            SymbolEqualityComparer.Default.Equals(interfaceNamedTypeSymbol.TypeArguments[0], optionsTypeSymbol))
        {
          if (!namedTypeSymbol.IsGenericType && !namedTypeSymbol.IsFileLocal &&
              compilation.IsSymbolAccessibleWithin(namedTypeSymbol, compilation.Assembly) &&
              namedTypeSymbol.InstanceConstructors.Any(constructorMethodSymbol =>
                constructorMethodSymbol.Parameters.Length == 0 &&
                compilation.IsSymbolAccessibleWithin(constructorMethodSymbol, compilation.Assembly)))
          {
            validators.Add(namedTypeSymbol);
          }

          break;
        }
      }
    }

    if (validators.Count == 0)
      return null;

    if (validators.Count > 1)
    {
      string optionsTypeName = optionsTypeSymbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
      string validatorNames = string.Join(", ", validators.Select(eachNamedTypeSymbol => eachNamedTypeSymbol.Name));
      throw new InvalidOperationException(
        $"Multiple validators found for {optionsTypeName}: {validatorNames}. " +
        $"Only one IValidateOptions<{optionsTypeName}> implementation is allowed.");
    }

    return validators[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol namespaceSymbol)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
    {
      yield return namedTypeSymbol;

      foreach (INamedTypeSymbol nestedNamedTypeSymbol in GetNestedTypes(namedTypeSymbol))
      {
        yield return nestedNamedTypeSymbol;
      }
    }

    foreach (INamespaceSymbol childNamespaceSymbol in namespaceSymbol.GetNamespaceMembers())
    {
      foreach (INamedTypeSymbol typeNamedTypeSymbol in GetAllTypes(childNamespaceSymbol))
      {
        yield return typeNamedTypeSymbol;
      }
    }
  }

  private static IEnumerable<INamedTypeSymbol> GetNestedTypes(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      yield return nestedNamedTypeSymbol;

      foreach (INamedTypeSymbol deeplyNestedNamedTypeSymbol in GetNestedTypes(nestedNamedTypeSymbol))
      {
        yield return deeplyNestedNamedTypeSymbol;
      }
    }
  }

  internal static ParameterBinding CreateServiceBinding(IParameterSymbol parameterSymbol, string typeName, Compilation? compilation = null)
  {
    string? configurationKey = null;
    string? validatorTypeName = null;

    if (TryGetOptionsInfo(parameterSymbol.Type, compilation, out string? key, out string? validator))
    {
      configurationKey = key;
      validatorTypeName = validator;
    }

    return ParameterBinding.FromService(parameterSymbol.Name, typeName, configurationKey: configurationKey, validatorTypeName: validatorTypeName);
  }
}
