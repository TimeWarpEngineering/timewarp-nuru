#region Purpose
// Mediator handler/renderer scanning and response shape discovery for [Operation] endpoints
// (EndpointExtractor partial).
#endregion

#region Design
// - TimeWarp.Mediator has one handler interface for every message kind, so the kind comes from the message
//   marker (IQuery<T>, ICommand<T>, IIdempotentCommand<T>), not from the handler.
// - A same-assembly symbol keeps the internal-accessibility rule; a referenced-assembly symbol must be
//   accessible, which honors [InternalsVisibleTo]. A non-public nested Handler in a referenced-assembly type
//   is not visible.
// - Bind failures and escaped exceptions render through the visible IResponseRenderer<SharedProblemDetails>,
//   chosen by the same rule a problem pair uses.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static ResponseShape DescribeResponse(Compilation compilation, INamedTypeSymbol requestNamedTypeSymbol)
  {
    string commandTypeName = requestNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    ITypeSymbol? responseTypeSymbol = MediatorResponseType(requestNamedTypeSymbol);
    string responseTypeName = responseTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
      ?? "global::TimeWarp.Mediator.Unit";

    bool problem = false;
    string successTypeName = responseTypeName;
    ResultValueKind successResultValueKind = ResultValueKinds.Of(responseTypeSymbol);
    if (responseTypeSymbol is INamedTypeSymbol oneOfNamedTypeSymbol
        && oneOfNamedTypeSymbol.Name == "OneOf"
        && oneOfNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "OneOf"
        && oneOfNamedTypeSymbol.TypeArguments.Length == 2
        && oneOfNamedTypeSymbol.TypeArguments[1] is INamedTypeSymbol problemNamedTypeSymbol
        && problemNamedTypeSymbol.Name == "SharedProblemDetails"
        && problemNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "TimeWarp.Foundation.Types")
    {
      problem = true;
      successTypeName = oneOfNamedTypeSymbol.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      successResultValueKind = ResultValueKinds.Of(oneOfNamedTypeSymbol.TypeArguments[0]);
    }

    string handlerInterface = $"global::TimeWarp.Mediator.IRequestHandler<{commandTypeName}, {responseTypeName}>";

    string? renderer = FindRenderer(compilation, successTypeName, requestNamedTypeSymbol);
    string? problemRenderer = problem ? FindRenderer(compilation, ProblemDetailsMetadataTypeName, requestNamedTypeSymbol) : null;
    return new ResponseShape(problem, successTypeName, renderer, handlerInterface, problemRenderer, successResultValueKind);
  }

  private static ITypeSymbol? MediatorResponseType(INamedTypeSymbol requestNamedTypeSymbol)
  {
    ITypeSymbol? idempotentTypeSymbol = null;
    ITypeSymbol? commandTypeSymbol = null;
    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in requestNamedTypeSymbol.AllInterfaces)
    {
      if (!interfaceNamedTypeSymbol.IsGenericType || !IsMediatorInterface(interfaceNamedTypeSymbol) || interfaceNamedTypeSymbol.TypeArguments.Length == 0)
        continue;

      if (interfaceNamedTypeSymbol.Name == "IQuery")
        return interfaceNamedTypeSymbol.TypeArguments[0];
      if (interfaceNamedTypeSymbol.Name == "IIdempotentCommand")
        idempotentTypeSymbol = interfaceNamedTypeSymbol.TypeArguments[0];
      else if (interfaceNamedTypeSymbol.Name == "ICommand")
        commandTypeSymbol = interfaceNamedTypeSymbol.TypeArguments[0];
    }

    return idempotentTypeSymbol ?? commandTypeSymbol;
  }

  private sealed class MediatorScan
  {
    public required List<(INamedTypeSymbol Handler, INamedTypeSymbol Request)> Handlers { get; init; }

    public required List<(INamedTypeSymbol Renderer, string SuccessTypeName, bool SameAssembly)> Renderers { get; init; }
  }

  private static MediatorScan ScanMediator(Compilation compilation) =>
    MediatorScansConditionalWeakTable.GetValue(compilation, static compilation => BuildMediatorScan(compilation));

  private static MediatorScan BuildMediatorScan(Compilation compilation)
  {
    List<(INamedTypeSymbol Handler, INamedTypeSymbol Request)> handlers = [];
    List<(INamedTypeSymbol Renderer, string SuccessTypeName, bool SameAssembly)> renderers = [];
    CollectMediatorTypes(compilation.Assembly.GlobalNamespace, publicOnly: false, sameAssembly: true, handlers, renderers);
    foreach (MetadataReference metadataReference in compilation.References)
    {
      if (compilation.GetAssemblyOrModuleSymbol(metadataReference) is not IAssemblySymbol assemblySymbol)
        continue;

      if (IsFrameworkAssembly(assemblySymbol.Name))
        continue;

      CollectMediatorTypes(assemblySymbol.GlobalNamespace, publicOnly: true, sameAssembly: false, handlers, renderers);
    }

    return new MediatorScan { Handlers = handlers, Renderers = renderers };
  }

  private static bool IsFrameworkAssembly(string? name) =>
    string.IsNullOrEmpty(name)
    || name.StartsWith("System", StringComparison.Ordinal)
    || name.StartsWith("Microsoft", StringComparison.Ordinal)
    || name is "mscorlib" or "netstandard";

  private static void CollectMediatorTypes(
    INamespaceSymbol namespaceSymbol,
    bool publicOnly,
    bool sameAssembly,
    List<(INamedTypeSymbol Handler, INamedTypeSymbol Request)> handlers,
    List<(INamedTypeSymbol Renderer, string SuccessTypeName, bool SameAssembly)> renderers)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
      CollectMediatorType(namedTypeSymbol, publicOnly, sameAssembly, handlers, renderers);

    foreach (INamespaceSymbol childNamespaceSymbol in namespaceSymbol.GetNamespaceMembers())
      CollectMediatorTypes(childNamespaceSymbol, publicOnly, sameAssembly, handlers, renderers);
  }

  private static void CollectMediatorType(
    INamedTypeSymbol namedTypeSymbol,
    bool publicOnly,
    bool sameAssembly,
    List<(INamedTypeSymbol Handler, INamedTypeSymbol Request)> handlers,
    List<(INamedTypeSymbol Renderer, string SuccessTypeName, bool SameAssembly)> renderers)
  {
    if (IsAccessibleHandler(namedTypeSymbol, publicOnly))
    {
      foreach (INamedTypeSymbol interfaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
      {
        if (interfaceNamedTypeSymbol.ContainingNamespace?.ToDisplayString() != MediatorNamespace)
          continue;

        if (!IsRequestHandlerInterface(interfaceNamedTypeSymbol))
          continue;

        if (interfaceNamedTypeSymbol.TypeArguments.Length > 0 && interfaceNamedTypeSymbol.TypeArguments[0] is INamedTypeSymbol requestNamedTypeSymbol)
          handlers.Add((namedTypeSymbol, requestNamedTypeSymbol));
      }
    }

    foreach (string successTypeName in RendererSuccessTypes(namedTypeSymbol, publicOnly))
      renderers.Add((namedTypeSymbol, successTypeName, sameAssembly));

    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
      CollectMediatorType(nestedNamedTypeSymbol, publicOnly, sameAssembly, handlers, renderers);
  }

  private static bool HasVisibleHandler(Compilation compilation, INamedTypeSymbol requestNamedTypeSymbol)
  {
    INamedTypeSymbol? nestedHandlerNamedTypeSymbol = FindNestedHandler(compilation, requestNamedTypeSymbol);
    if (nestedHandlerNamedTypeSymbol is not null && ImplementsRequestHandler(nestedHandlerNamedTypeSymbol, requestNamedTypeSymbol))
      return true;

    foreach ((INamedTypeSymbol _, INamedTypeSymbol handledRequestNamedTypeSymbol) in ScanMediator(compilation).Handlers)
    {
      if (SymbolEqualityComparer.Default.Equals(handledRequestNamedTypeSymbol, requestNamedTypeSymbol))
        return true;
    }

    return false;
  }

  private static INamedTypeSymbol? FindNestedHandler(Compilation compilation, INamedTypeSymbol requestNamedTypeSymbol)
  {
    INamedTypeSymbol? nestedHandlerNamedTypeSymbol = requestNamedTypeSymbol.GetTypeMembers("Handler").FirstOrDefault();
    if (nestedHandlerNamedTypeSymbol is null)
      return null;

    return IsAccessibleFrom(compilation, nestedHandlerNamedTypeSymbol) ? nestedHandlerNamedTypeSymbol : null;
  }

  internal static bool IsAccessibleFrom(Compilation? compilation, ISymbol symbol)
  {
    if (compilation is null || IsDeclaredIn(compilation, symbol))
      return true;

    return compilation.IsSymbolAccessibleWithin(symbol, compilation.Assembly);
  }

  internal static bool IsDeclaredIn(Compilation compilation, ISymbol symbol) =>
    SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, compilation.Assembly);

  private static bool IsAccessibleHandler(INamedTypeSymbol namedTypeSymbol, bool publicOnly)
  {
    if (namedTypeSymbol.TypeKind != TypeKind.Class || namedTypeSymbol.IsAbstract)
      return false;

    if (publicOnly)
      return namedTypeSymbol.DeclaredAccessibility == Accessibility.Public;

    return namedTypeSymbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal;
  }

  private static bool IsRequestHandlerInterface(INamedTypeSymbol interfaceNamedTypeSymbol) =>
    interfaceNamedTypeSymbol.Name == "IRequestHandler" && interfaceNamedTypeSymbol.TypeArguments.Length is 1 or 2;

  private static bool ImplementsRequestHandler(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol requestNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (interfaceNamedTypeSymbol.ContainingNamespace?.ToDisplayString() != MediatorNamespace)
        continue;

      if (!IsRequestHandlerInterface(interfaceNamedTypeSymbol))
        continue;

      if (interfaceNamedTypeSymbol.TypeArguments.Length > 0
          && SymbolEqualityComparer.Default.Equals(interfaceNamedTypeSymbol.TypeArguments[0], requestNamedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  internal static string? FindProblemRenderer(Compilation compilation) =>
    FindRenderer(compilation, ProblemDetailsMetadataTypeName, requestNamedTypeSymbol: null);

  private static string? FindRenderer(Compilation? compilation, string successTypeName, INamedTypeSymbol? requestNamedTypeSymbol)
  {
    _ = requestNamedTypeSymbol;
    if (compilation is null)
      return null;

    List<INamedTypeSymbol> sameAssembly = [];
    List<INamedTypeSymbol> referenced = [];
    foreach ((INamedTypeSymbol rendererNamedTypeSymbol, string success, bool same) in ScanMediator(compilation).Renderers)
    {
      if (success != successTypeName)
        continue;

      if (same)
        sameAssembly.Add(rendererNamedTypeSymbol);
      else
        referenced.Add(rendererNamedTypeSymbol);
    }

    if (sameAssembly.Count == 1)
      return sameAssembly[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (sameAssembly.Count > 1)
      return null;

    if (referenced.Count == 1 && HasParameterlessConstructor(referenced[0]))
      return referenced[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    return null;
  }

  private static List<string> RendererSuccessTypes(INamedTypeSymbol namedTypeSymbol, bool publicOnly)
  {
    List<string> successTypes = [];
    if (namedTypeSymbol.TypeKind != TypeKind.Class || namedTypeSymbol.IsAbstract || !HasParameterlessConstructor(namedTypeSymbol))
      return successTypes;

    if (publicOnly && namedTypeSymbol.DeclaredAccessibility != Accessibility.Public)
      return successTypes;

    if (!publicOnly && namedTypeSymbol.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
      return successTypes;

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (interfaceNamedTypeSymbol.Name != "IResponseRenderer" || !interfaceNamedTypeSymbol.IsGenericType || interfaceNamedTypeSymbol.TypeArguments.Length != 1)
        continue;

      if (interfaceNamedTypeSymbol.ContainingNamespace?.ToDisplayString() != "TimeWarp.Contracts")
        continue;

      successTypes.Add(interfaceNamedTypeSymbol.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
    }

    return successTypes;
  }
}
