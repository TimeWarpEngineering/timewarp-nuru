#region Purpose
// Derives a Nuru endpoint from TimeWarp.Contracts.OperationAttribute plus a mediator kind.
#endregion

#region Design
// The route literal is the operation name. Each public settable member is an option,
// including init members and members inherited from a base that is not a [NuruRouteGroup].
// A derived declaration hides the base property of the same name.
// [NuruRoute], [Parameter], and [Option] stay CLI overrides.
// An [Operation] type with no mediator kind is not an endpoint.
// A type with no parameterless constructor is built from the constructor whose
// parameters match property names. A type with neither is NURU_H009 and is skipped.
// JSON capability types omit global:: inside type arguments.
// Group path: a non-blank [Operation(Group)] wins. It is metadata only: it becomes the catalog
// groupPath, split on '.' or space, and adds no route or command prefix. It also replaces any
// [NuruRouteGroup] prefix and [NuruCliBinding(Group)]; the group type hierarchy stays for
// DiscoverEndpoints(typeof(...)) filtering. Otherwise a containing [NuruRouteGroup] prefix wins,
// then [NuruCliBinding(Group)], otherwise the endpoint is ungrouped.
// Handler and renderer lookups are cached per compilation and skip framework assemblies.
// A registered IResponseRenderer<T> wins; otherwise one visible parameterless renderer.
// A problem pair looks up IResponseRenderer<SharedProblemDetails> the same way.
// Roslyn skips attribute setters, so blank operation Description and Details count as missing here.
// An absent [NuruRoute] description keeps the [Operation] description. Empty clears it.
// A referenced-assembly constructor or nested Handler counts only when this compilation can access it.
// Title is OperationAttribute.Title. Blank or whitespace is no title. [DisplayName] is not a title
// source on an operation. A [NuruRoute] class with no [Operation] still reads [DisplayName].
// Destructive and OpenWorld are TimeWarp.Contracts attributes on every endpoint class. Route
// endpoints use them too, so the short names exist once. Fluent Map() routes have no attribute target.
// - An absent [NuruRoute] description keeps the [Operation] description; an explicit empty one clears it. A
//   [NuruRoute] pattern and description override the operation's when both are present.
// - [NuruCliBinding(Group)] applies only when no [NuruRouteGroup] prefix is present.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private const string OperationAttributeMetadataName = "TimeWarp.Contracts.OperationAttribute";
  private const string NuruRouteAttributeMetadataName = "TimeWarp.Nuru.NuruRouteAttribute";
  private const string NuruRouteGroupAttributeMetadataName = "TimeWarp.Nuru.NuruRouteGroupAttribute";
  private const string NuruCliBindingAttributeMetadataName = "TimeWarp.Nuru.NuruCliBindingAttribute";
  private const string ParameterAttributeMetadataName = "TimeWarp.Nuru.ParameterAttribute";
  private const string OptionAttributeMetadataName = "TimeWarp.Nuru.OptionAttribute";
  private const string GroupOptionAttributeMetadataName = "TimeWarp.Nuru.GroupOptionAttribute";
  private const string DescriptionAttributeMetadataName = "System.ComponentModel.DescriptionAttribute";
  private const string ProblemDetailsMetadataTypeName = "global::TimeWarp.Foundation.Types.SharedProblemDetails";

  private readonly record struct RouteIdentity(
    string? Pattern,
    string? Description,
    Location Location,
    bool HasNuruRoute,
    bool HasOperation,
    string? OperationGroup = null,
    string? Details = null);

  private readonly record struct ResponseShape(
    HandlerReturnType HandlerReturnType,
    bool ReturnsProblemPair,
    string? SuccessTypeName,
    string? RendererTypeName,
    string? HandlerInterfaceName,
    string? ProblemRendererTypeName,
    ResultValueKind SuccessResultValueKind);

  private static bool IsMetadataAttribute(AttributeData attributeData, string metadataName) =>
    attributeData.AttributeClass?.ToDisplayString() == metadataName;

  private static string? OperationText(AttributeData attributeData, string name)
  {
    string? value = NamedString(attributeData, name);
    return string.IsNullOrWhiteSpace(value) ? null : value;
  }

  private static RouteIdentity ResolveRouteIdentity(INamedTypeSymbol classNamedTypeSymbol, Compilation compilation, Location fallbackLocation)
  {
    string? routePattern = null;
    string? routeDescription = null;
    Location routeLocation = Location.None;
    bool hasNuruRoute = false;
    string? operationName = null;
    string? operationDescription = null;
    string? details = null;
    string? operationGroup = null;
    Location operationLocation = Location.None;
    bool hasOperation = false;

    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      if (IsMetadataAttribute(attributeData, NuruRouteAttributeMetadataName))
      {
        hasNuruRoute = true;
        if (attributeData.ConstructorArguments.Length > 0)
          routePattern = attributeData.ConstructorArguments[0].Value as string;
        routeDescription = NamedString(attributeData, "Description");
        routeLocation = AttributeLocation(attributeData, compilation, fallbackLocation);
      }
      else if (IsMetadataAttribute(attributeData, OperationAttributeMetadataName))
      {
        hasOperation = true;
        if (attributeData.ConstructorArguments.Length > 0)
          operationName = attributeData.ConstructorArguments[0].Value as string;
        operationDescription = OperationText(attributeData, "Description");
        details = OperationText(attributeData, "Details");
        operationGroup = NamedString(attributeData, "Group");
        operationLocation = AttributeLocation(attributeData, compilation, fallbackLocation);
      }
    }

    if (hasNuruRoute)
    {
      return new RouteIdentity(routePattern, routeDescription ?? operationDescription, routeLocation, true, hasOperation, operationGroup, details);
    }

    if (hasOperation)
      return new RouteIdentity(operationName, operationDescription, operationLocation, false, true, operationGroup, details);

    return new RouteIdentity(null, null, Location.None, false, false);
  }

  private static EquatableArray<string> SplitOperationGroup(string? group)
  {
    if (string.IsNullOrWhiteSpace(group))
      return [];

    return ImmutableArray.Create(group.Split(['.', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries));
  }

  private static GroupInfo WithoutRoutePrefix(GroupInfo groupInfo) =>
    groupInfo with
    {
      TypeHierarchy = [.. groupInfo.TypeHierarchy.Select(group => (group.TypeName, ""))],
      FullPrefix = null,
      GroupAliases = [],
      GroupPrefixes = [],
      GroupDescriptions = []
    };

  private static GroupInfo ApplyCliBindingGroup(GroupInfo groupInfo, INamedTypeSymbol classNamedTypeSymbol)
  {
    if (!string.IsNullOrEmpty(groupInfo.FullPrefix))
      return groupInfo;

    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      if (!IsMetadataAttribute(attributeData, NuruCliBindingAttributeMetadataName))
        continue;

      string? group = NamedString(attributeData, "Group");
      if (string.IsNullOrWhiteSpace(group))
        return groupInfo;

      return groupInfo with { FullPrefix = group.Trim() };
    }

    return groupInfo;
  }

  private static readonly global::System.Runtime.CompilerServices.ConditionalWeakTable<Compilation, MediatorScan> MediatorScansConditionalWeakTable = [];

  private static readonly SymbolDisplayFormat OmittedGlobalSymbolDisplayFormat =
    SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted);
}
