#region Purpose
// Map, endpoint, and route-level dispatch handlers for the DSL interpreter.
#endregion

#region Design
// - DiscoverEndpoints with no arguments discovers all endpoints. NURU_A003 is reported at the method name,
//   not at the start of the builder chain, so a #pragma on the DiscoverEndpoints() line suppresses it.
// - DiscoverEndpoints reports NURU_D001 for arguments it cannot resolve as individual typeof expressions.
// - DispatchMethodCall checks the declaring type once before routing any DSL call by name.
// - Map reports syntax errors. ModelValidator checks the completed route pattern.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  private object? DispatchDiscoverEndpoints(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        "DiscoverEndpoints() must be called on an app builder.");
    }

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      ImmutableArray<string>.Builder typeNamesBuilder = ImmutableArray.CreateBuilder<string>();
      foreach (ArgumentSyntax argumentSyntax in argumentListSyntax.Arguments)
      {
        if (argumentSyntax.Expression is TypeOfExpressionSyntax typeOfExpressionSyntax)
        {
          SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(typeOfExpressionSyntax.Type);
          if (symbolInfo.Symbol is INamedTypeSymbol namedTypeSymbol)
          {
            string typeName = namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            typeNamesBuilder.Add(typeName);
            continue;
          }
        }

        ReportUnreadable(argumentSyntax.Expression, "DiscoverEndpoints requires individual typeof expressions");
      }

      irAppBuilder.DiscoverEndpoints(typeNamesBuilder.ToImmutable());
      return irAppBuilder;
    }

    LocationInfo? callLocationInfo = invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax
      ? LocationInfo.CreateFrom(Location.Create(
          invocationExpressionSyntax.SyntaxTree,
          TextSpan.FromBounds(memberAccessExpressionSyntax.Name.SpanStart, invocationExpressionSyntax.Span.End)))
      : LocationInfo.CreateFrom(invocationExpressionSyntax.GetLocation());

    irAppBuilder.DiscoverEndpoints(callLocationInfo);
    return irAppBuilder;
  }

  private object? DispatchMapEndpoint(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"Map<T>() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? typeName = ExtractGenericTypeArgument(invocationExpressionSyntax);
    if (typeName is null)
    {
      throw new InvalidOperationException(
        $"Map<T>() requires a type argument. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    irAppBuilder.MapEndpoint(typeName);
    return irAppBuilder;
  }

  private string? ExtractGenericTypeArgument(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return null;

    if (memberAccessExpressionSyntax.Name is not GenericNameSyntax genericNameSyntax)
      return null;

    TypeArgumentListSyntax? typeArgumentListSyntax = genericNameSyntax.TypeArgumentList;
    if (typeArgumentListSyntax.Arguments.Count != 1)
      return null;

    TypeSyntax typeSyntax = typeArgumentListSyntax.Arguments[0];
    ITypeSymbol? typeSymbol = TypeSyntaxResolver.ResolveType(SemanticModel, typeSyntax, CancellationToken);

    return typeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private object? DispatchMap(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrRouteSource irRouteSource)
    {
      throw new InvalidOperationException(
        $"Map() must be called on an app or group builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? pattern = ExtractStringArgument(invocationExpressionSyntax);
    if (pattern is null)
    {
      throw new InvalidOperationException(
        $"Map() requires a pattern string. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    Location patternLocation = GetPatternLocation(invocationExpressionSyntax);
    PatternParseResult patternParseResult = PatternStringExtractor.ExtractSegmentsWithErrors(pattern);

    if (!patternParseResult.Success)
    {
      if (patternParseResult.ParseErrors is not null)
      {
        foreach (ParseError parseError in patternParseResult.ParseErrors)
        {
          Diagnostic? diagnostic = MapParseErrorToDiagnostic(parseError, pattern, patternLocation);
          if (diagnostic is not null)
          {
            CollectedDiagnostics.Add(diagnostic);
          }
        }
      }
    }

    return irRouteSource.Map(pattern, patternParseResult);
  }

  private static Location GetPatternLocation(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      return argumentListSyntax.Arguments[0].Expression.GetLocation();
    }

    return invocationExpressionSyntax.GetLocation();
  }

  private static Diagnostic? MapParseErrorToDiagnostic(ParseError parseError, string pattern, Location location)
  {
    return parseError switch
    {
      InvalidParameterSyntaxError eInvalidParameterSyntaxError =>
        Diagnostic.Create(DiagnosticDescriptors.InvalidParameterSyntaxDiagnosticDescriptor, location, eInvalidParameterSyntaxError.InvalidSyntax, eInvalidParameterSyntaxError.Suggestion),

      UnbalancedBracesError eUnbalancedBracesError =>
        Diagnostic.Create(DiagnosticDescriptors.UnbalancedBracesDiagnosticDescriptor, location, eUnbalancedBracesError.Pattern),

      InvalidTypeConstraintError eInvalidTypeConstraintError =>
        Diagnostic.Create(DiagnosticDescriptors.InvalidTypeConstraintDiagnosticDescriptor, location, eInvalidTypeConstraintError.InvalidType),

      InvalidCharacterError eInvalidCharacterError =>
        Diagnostic.Create(DiagnosticDescriptors.InvalidCharacterDiagnosticDescriptor, location, eInvalidCharacterError.Character),

      UnexpectedTokenError eUnexpectedTokenError =>
        Diagnostic.Create(DiagnosticDescriptors.UnexpectedTokenDiagnosticDescriptor, location, eUnexpectedTokenError.Expected, eUnexpectedTokenError.Found),

      NullPatternError =>
        Diagnostic.Create(DiagnosticDescriptors.NullPatternDiagnosticDescriptor, location),

      InvalidIdentifierError eInvalidIdentifierError =>
        Diagnostic.Create(DiagnosticDescriptors.InvalidIdentifierDiagnosticDescriptor, location, eInvalidIdentifierError.InvalidIdentifier),

      InvalidModifierCombinationError eInvalidModifierCombinationError =>
        Diagnostic.Create(DiagnosticDescriptors.InvalidModifierCombinationDiagnosticDescriptor, location, eInvalidModifierCombinationError.ParameterName),

      AdjacentParametersError =>
        Diagnostic.Create(DiagnosticDescriptors.AdjacentParametersDiagnosticDescriptor, location, "{a} {b}", "{a}{b}"),

      _ => null
    };
  }

  private object? DispatchWithGroupPrefix(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrRouteSource irRouteSource)
    {
      throw new InvalidOperationException(
        $"WithGroupPrefix() must be called on an app or group builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? prefix = ExtractStringArgument(invocationExpressionSyntax);
    if (prefix is null)
    {
      throw new InvalidOperationException(
        $"WithGroupPrefix() requires a prefix string. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    return irRouteSource.WithGroupPrefix(prefix);
  }

  private object? DispatchWithHandler(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException(
        $"WithHandler() must be called on a route builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      ExpressionSyntax handlerExpressionSyntax = argumentListSyntax.Arguments[0].Expression;
      ImmutableArray<Diagnostic> handlerDiagnostics = Validation.HandlerValidator.Validate(
        handlerExpressionSyntax,
        SemanticModel,
        handlerExpressionSyntax.GetLocation());

      CollectedDiagnostics.AddRange(handlerDiagnostics);
    }

    HandlerDefinition? handlerDefinition = HandlerExtractor.Extract(invocationExpressionSyntax, SemanticModel, CancellationToken);
    if (handlerDefinition is null)
    {
      throw new InvalidOperationException(
        $"Could not extract handler from WithHandler(). Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    return irRouteBuilder.WithHandler(handlerDefinition);
  }

  private object? DispatchWithDescription(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    string? description = ExtractStringArgument(invocationExpressionSyntax);

    if (receiver is IrAppBuilder irAppBuilder)
    {
      irAppBuilder.WithDescription(description ?? "");
      return irAppBuilder;
    }

    if (receiver is IrRouteBuilder irRouteBuilder)
      return irRouteBuilder.WithDescription(description ?? "");

    throw new InvalidOperationException(
      $"WithDescription() must be called on an app or route builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
  }

  private object? DispatchWithName(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"WithName() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? name = ExtractStringArgument(invocationExpressionSyntax);
    irAppBuilder.WithName(name ?? "");
    return irAppBuilder;
  }

  private object? DispatchWithAiPrompt(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"WithAiPrompt() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? aiPrompt = ExtractStringArgument(invocationExpressionSyntax);
    irAppBuilder.WithAiPrompt(aiPrompt ?? "");
    return irAppBuilder;
  }
}
