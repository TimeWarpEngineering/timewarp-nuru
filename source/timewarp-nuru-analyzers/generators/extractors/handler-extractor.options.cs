#region Purpose
// Options type discovery, validator lookup and service binding creation (HandlerExtractor partial).
#endregion

#region Design
// - The IOptions<T> configuration key comes from a [ConfigurationKey] attribute on T, else from the class
//   name with the "Options" suffix stripped.
// - The IValidateOptions<T> validator is searched across all non-abstract, non-interface types in the
//   compilation; more than one validator for the same options type throws InvalidOperationException.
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

    if (typeSymbol is not INamedTypeSymbol namedType)
      return false;

    string typeName = namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (!typeName.StartsWith("global::Microsoft.Extensions.Options.IOptions<", StringComparison.Ordinal))
      return false;

    if (namedType.TypeArguments.Length != 1)
      return false;

    ITypeSymbol innerType = namedType.TypeArguments[0];

    foreach (AttributeData attribute in innerType.GetAttributes())
    {
      string? attrName = attribute.AttributeClass?.Name;
      if (attrName is "ConfigurationKeyAttribute" or "ConfigurationKey")
      {
        if (attribute.ConstructorArguments.Length > 0 &&
            attribute.ConstructorArguments[0].Value is string key)
        {
          configurationKey = key;
          break;
        }
      }
    }

    if (configurationKey is null)
    {
      string innerTypeName = innerType.Name;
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
      validatorTypeName = FindValidatorForOptionsType(innerType, compilation);
    }

    return true;
  }

  private static string? FindValidatorForOptionsType(ITypeSymbol optionsType, Compilation compilation)
  {
    List<INamedTypeSymbol> validators = [];

    foreach (INamedTypeSymbol type in GetAllTypes(compilation.GlobalNamespace))
    {
      if (type.IsAbstract || type.TypeKind == TypeKind.Interface)
        continue;

      foreach (INamedTypeSymbol iface in type.AllInterfaces)
      {
        if (iface.Name == "IValidateOptions" &&
            iface.ContainingNamespace?.ToDisplayString() == "Microsoft.Extensions.Options" &&
            iface.TypeArguments.Length == 1 &&
            SymbolEqualityComparer.Default.Equals(iface.TypeArguments[0], optionsType))
        {
          validators.Add(type);
          break;
        }
      }
    }

    if (validators.Count == 0)
      return null;

    if (validators.Count > 1)
    {
      string optionsTypeName = optionsType.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
      string validatorNames = string.Join(", ", validators.Select(v => v.Name));
      throw new InvalidOperationException(
        $"Multiple validators found for {optionsTypeName}: {validatorNames}. " +
        $"Only one IValidateOptions<{optionsTypeName}> implementation is allowed.");
    }

    return validators[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol namespaceSymbol)
  {
    foreach (INamedTypeSymbol type in namespaceSymbol.GetTypeMembers())
    {
      yield return type;

      foreach (INamedTypeSymbol nestedType in GetNestedTypes(type))
      {
        yield return nestedType;
      }
    }

    foreach (INamespaceSymbol childNamespace in namespaceSymbol.GetNamespaceMembers())
    {
      foreach (INamedTypeSymbol type in GetAllTypes(childNamespace))
      {
        yield return type;
      }
    }
  }

  private static IEnumerable<INamedTypeSymbol> GetNestedTypes(INamedTypeSymbol type)
  {
    foreach (INamedTypeSymbol nestedType in type.GetTypeMembers())
    {
      yield return nestedType;

      foreach (INamedTypeSymbol deeplyNested in GetNestedTypes(nestedType))
      {
        yield return deeplyNested;
      }
    }
  }

  internal static ParameterBinding CreateServiceBinding(IParameterSymbol param, string typeName, Compilation? compilation = null)
  {
    string? configurationKey = null;
    string? validatorTypeName = null;

    if (TryGetOptionsInfo(param.Type, compilation, out string? key, out string? validator))
    {
      configurationKey = key;
      validatorTypeName = validator;
    }

    return ParameterBinding.FromService(param.Name, typeName, configurationKey: configurationKey, validatorTypeName: validatorTypeName);
  }
}
