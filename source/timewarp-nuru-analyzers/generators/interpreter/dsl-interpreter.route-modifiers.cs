#region Purpose
// Route modifier, Done, Build, and RunAsync dispatch handlers for the DSL interpreter.
#endregion

#region Design
// - WithExample resolves the command argument itself so three cases stay distinct: missing (throws), present
//   but not a string literal (throws, as WithAlias does), and a literal but empty one (silently skipped,
//   mirroring the attribute extraction path in EndpointExtractor.ExtractNuruRouteExampleAttributes).
// - WithExample's description is lenient: absent or non-literal gives null, as WithDescription does. An empty
//   description is normalized to null so help and capabilities emitters see the same absent signal;
//   capabilities' `is not null` guard would otherwise emit an empty "description": "".
// - Build() on a chain that ends on an open route (`.Map("ping").WithHandler(...).Build()`, via
//   EndpointBuilder.Build) must complete that route exactly as Done() would before building the app, or the
//   route is silently dropped.
// - Build() and RunAsync()/RunReplAsync() on non-Nuru types (DotNet.Build().Build(),
//   CommandResult.RunAsync()) are ignored.
// - Build records the Build() call, so the emitter can attach the capabilities catalog, and returns a marker
//   so a chained RunAsync can be detected.
// - RunAsync and RunReplAsync receivers are either the Build marker (chained call) or an app builder reached
//   through a variable; each adds the call's intercept site, and the call returns null.
// - Done() catches a parameter mismatch on a route builder and emits a diagnostic.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  private object? DispatchWithAlias(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (!IsDslBuilderMethod(invocation)) return null;

    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException(
        $"WithAlias() must be called on a route builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    string? alias = ExtractStringArgument(invocation);
    if (alias is null)
    {
      throw new InvalidOperationException(
        $"WithAlias() requires an alias string. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    return routeBuilder.WithAlias(alias);
  }

  private object? DispatchWithExample(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (!IsDslBuilderMethod(invocation)) return null;

    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException(
        $"WithExample() must be called on a route builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    ArgumentSyntax? commandArgument = ResolveArgumentAt(invocation, 0, "command");
    if (commandArgument is null)
    {
      throw new InvalidOperationException(
        $"WithExample() requires a command string. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    string? command = ExtractLiteralStringValue(commandArgument.Expression);
    if (command is null)
    {
      throw new InvalidOperationException(
        $"WithExample() requires a command string literal. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    if (command.Length == 0)
    {
      return routeBuilder;
    }

    string? description = ExtractStringArgumentAt(invocation, 1, "description");

    if (string.IsNullOrEmpty(description))
      description = null;

    return routeBuilder.WithExample(command, description);
  }

  private object? DispatchImplements(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException(
        $"Implements<T>() must be called on a route builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    InterfaceImplementationDefinition? implementation = ImplementsExtractor.Extract(invocation, SemanticModel);
    if (implementation is null)
    {
      throw new InvalidOperationException(
        $"Could not extract interface implementation from Implements<T>(). Location: {invocation.GetLocation().GetLineSpan()}");
    }

    return routeBuilder.AddImplementation(implementation);
  }

  private static object? DispatchAsQuery(object? receiver)
  {
    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException("AsQuery() must be called on a route builder.");
    }

    return routeBuilder.AsQuery();
  }

  private static object? DispatchAsCommand(object? receiver)
  {
    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException("AsCommand() must be called on a route builder.");
    }

    return routeBuilder.AsCommand();
  }

  private static object? DispatchAsIdempotentCommand(object? receiver)
  {
    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException("AsIdempotentCommand() must be called on a route builder.");
    }

    return routeBuilder.AsIdempotentCommand();
  }

  private static object? DispatchLocalOnly(object? receiver)
  {
    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException("LocalOnly() must be called on a route builder.");
    }

    return routeBuilder.LocalOnly();
  }

  private static object? DispatchExclusive(object? receiver)
  {
    if (receiver is not IIrRouteBuilder routeBuilder)
    {
      throw new InvalidOperationException("Exclusive() must be called on a route builder.");
    }

    return routeBuilder.Exclusive();
  }

  private object? DispatchDone(InvocationExpressionSyntax invocation, object? receiver)
  {
    return receiver switch
    {
      IIrRouteBuilder routeBuilder => TryDoneRoute(invocation, routeBuilder),
      IIrGroupBuilder groupBuilder => groupBuilder.Done(),
      _ => throw new InvalidOperationException("Done() must be called on a route or group builder.")
    };
  }

  private object? TryDoneRoute(InvocationExpressionSyntax invocation, IIrRouteBuilder routeBuilder)
  {
    try
    {
      return routeBuilder.Done();
    }
    catch (HandlerParameterMismatchException ex)
    {
      CollectedDiagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ParameterNameMismatch,
        invocation.GetLocation(),
        ex.ParameterName, ex.AvailableSegments));
      return routeBuilder.DoneParent;
    }
  }

  private object? DispatchBuild(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is IIrRouteBuilder routeBuilder)
    {
      receiver = TryDoneRoute(invocation, routeBuilder);
    }

    if (receiver is not IrAppBuilder appBuilder)
    {
      return null;
    }

    appBuilder.Build(ExtractBuildInterceptSite(invocation));

    BuiltApps.Add(appBuilder);
    BuildCalls[invocation] = appBuilder;

    return new BuiltAppMarker(appBuilder);
  }

  private BuildInterceptSite? ExtractBuildInterceptSite(InvocationExpressionSyntax invocation)
  {
    if (SemanticModel.GetSymbolInfo(invocation, CancellationToken).Symbol is not IMethodSymbol { ContainingType: INamedTypeSymbol containingType })
      return null;

    InterceptSiteModel? site = InterceptSiteExtractor.Extract(SemanticModel, invocation);
    return site is null
      ? null
      : new BuildInterceptSite(site, containingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
  }

  private object? DispatchRunAsyncCall(InvocationExpressionSyntax invocation, object? receiver)
  {
    IrAppBuilder? appBuilder = receiver switch
    {
      BuiltAppMarker marker => (IrAppBuilder)marker.Builder,
      IrAppBuilder builder => builder,
      _ => null
    };

    if (appBuilder is null)
    {
      return null;
    }

    InterceptSiteModel? site = InterceptSiteExtractor.Extract(SemanticModel, invocation);
    if (site is not null)
    {
      appBuilder.AddInterceptSite("RunAsync", site);
      BoundEntryPointCalls.Add(invocation);
    }

    return null;
  }

  private object? DispatchRunReplAsyncCall(InvocationExpressionSyntax invocation, object? receiver)
  {
    IrAppBuilder? appBuilder = receiver switch
    {
      BuiltAppMarker marker => (IrAppBuilder)marker.Builder,
      IrAppBuilder builder => builder,
      _ => null
    };

    if (appBuilder is null)
    {
      return null;
    }

    InterceptSiteModel? site = InterceptSiteExtractor.Extract(SemanticModel, invocation);
    if (site is not null)
    {
      appBuilder.AddInterceptSite("RunReplAsync", site);
      BoundEntryPointCalls.Add(invocation);
    }

    return null;
  }
}
