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
  private object? DispatchWithAlias(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (!IsDslBuilderMethod(invocationExpressionSyntax)) return null;

    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException(
        $"WithAlias() must be called on a route builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? alias = ExtractStringArgument(invocationExpressionSyntax);
    if (alias is null)
    {
      throw new InvalidOperationException(
        $"WithAlias() requires an alias string. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    return irRouteBuilder.WithAlias(alias);
  }

  private object? DispatchWithExample(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (!IsDslBuilderMethod(invocationExpressionSyntax)) return null;

    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException(
        $"WithExample() must be called on a route builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ArgumentSyntax? commandArgumentSyntax = ResolveArgumentAt(invocationExpressionSyntax, 0, "command");
    if (commandArgumentSyntax is null)
    {
      throw new InvalidOperationException(
        $"WithExample() requires a command string. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? command = ExtractLiteralStringValue(commandArgumentSyntax.Expression);
    if (command is null)
    {
      throw new InvalidOperationException(
        $"WithExample() requires a command string literal. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    if (command.Length == 0)
    {
      return irRouteBuilder;
    }

    string? description = ExtractStringArgumentAt(invocationExpressionSyntax, 1, "description");

    if (string.IsNullOrEmpty(description))
      description = null;

    return irRouteBuilder.WithExample(command, description);
  }

  private object? DispatchImplements(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException(
        $"Implements<T>() must be called on a route builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    InterfaceImplementationDefinition? interfaceImplementationDefinition = ImplementsExtractor.Extract(invocationExpressionSyntax, SemanticModel, CancellationToken);
    if (interfaceImplementationDefinition is null)
    {
      throw new InvalidOperationException(
        $"Could not extract interface implementation from Implements<T>(). Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    return irRouteBuilder.AddImplementation(interfaceImplementationDefinition);
  }

  private static object? DispatchAsQuery(object? receiver)
  {
    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException("AsQuery() must be called on a route builder.");
    }

    return irRouteBuilder.AsQuery();
  }

  private static object? DispatchAsCommand(object? receiver)
  {
    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException("AsCommand() must be called on a route builder.");
    }

    return irRouteBuilder.AsCommand();
  }

  private static object? DispatchAsIdempotentCommand(object? receiver)
  {
    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException("AsIdempotentCommand() must be called on a route builder.");
    }

    return irRouteBuilder.AsIdempotentCommand();
  }

  private static object? DispatchLocalOnly(object? receiver)
  {
    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException("LocalOnly() must be called on a route builder.");
    }

    return irRouteBuilder.LocalOnly();
  }

  private static object? DispatchExclusive(object? receiver)
  {
    if (receiver is not IIrRouteBuilder irRouteBuilder)
    {
      throw new InvalidOperationException("Exclusive() must be called on a route builder.");
    }

    return irRouteBuilder.Exclusive();
  }

  private object? DispatchDone(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    return receiver switch
    {
      IIrRouteBuilder irRouteBuilder => TryDoneRoute(invocationExpressionSyntax, irRouteBuilder),
      IIrGroupBuilder irGroupBuilder => irGroupBuilder.Done(),
      _ => throw new InvalidOperationException("Done() must be called on a route or group builder.")
    };
  }

  private object? TryDoneRoute(InvocationExpressionSyntax invocationExpressionSyntax, IIrRouteBuilder irRouteBuilder)
  {
    try
    {
      return irRouteBuilder.Done();
    }
    catch (HandlerParameterMismatchException handlerParameterMismatchException)
    {
      CollectedDiagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ParameterNameMismatchDiagnosticDescriptor,
        invocationExpressionSyntax.GetLocation(),
        handlerParameterMismatchException.ParameterName, handlerParameterMismatchException.AvailableSegments));
      return irRouteBuilder.DoneParent;
    }
  }

  private object? DispatchBuild(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is IIrRouteBuilder irRouteBuilder)
    {
      receiver = TryDoneRoute(invocationExpressionSyntax, irRouteBuilder);
    }

    if (receiver is not IrAppBuilder irAppBuilder)
    {
      return null;
    }

    irAppBuilder.Build(ExtractBuildInterceptSite(invocationExpressionSyntax));

    BuiltApps.Add(irAppBuilder);
    BuildCalls[invocationExpressionSyntax] = irAppBuilder;

    return new BuiltAppMarker(irAppBuilder);
  }

  private BuildInterceptSite? ExtractBuildInterceptSite(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    if (SemanticModel.GetSymbolInfo(invocationExpressionSyntax, CancellationToken).Symbol is not IMethodSymbol { ContainingType: INamedTypeSymbol containingNamedTypeSymbol })
      return null;

    InterceptSiteModel? interceptSiteModel = InterceptSiteExtractor.Extract(SemanticModel, invocationExpressionSyntax);
    return interceptSiteModel is null
      ? null
      : new BuildInterceptSite(interceptSiteModel, containingNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
  }

  private object? DispatchRunAsyncCall(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    IrAppBuilder? irAppBuilder = receiver switch
    {
      BuiltAppMarker builtAppMarker => (IrAppBuilder)builtAppMarker.IrAppBuilder,
      IrAppBuilder builderIrAppBuilder => builderIrAppBuilder,
      _ => null
    };

    if (irAppBuilder is null)
    {
      return null;
    }

    InterceptSiteModel? interceptSiteModel = InterceptSiteExtractor.Extract(SemanticModel, invocationExpressionSyntax);
    if (interceptSiteModel is not null)
    {
      irAppBuilder.AddInterceptSite("RunAsync", interceptSiteModel);
      BoundEntryPointCalls.Add(invocationExpressionSyntax);
    }

    return null;
  }

  private object? DispatchRunReplAsyncCall(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    IrAppBuilder? irAppBuilder = receiver switch
    {
      BuiltAppMarker builtAppMarker => (IrAppBuilder)builtAppMarker.IrAppBuilder,
      IrAppBuilder builderIrAppBuilder => builderIrAppBuilder,
      _ => null
    };

    if (irAppBuilder is null)
    {
      return null;
    }

    InterceptSiteModel? interceptSiteModel = InterceptSiteExtractor.Extract(SemanticModel, invocationExpressionSyntax);
    if (interceptSiteModel is not null)
    {
      irAppBuilder.AddInterceptSite("RunReplAsync", interceptSiteModel);
      BoundEntryPointCalls.Add(invocationExpressionSyntax);
    }

    return null;
  }
}
