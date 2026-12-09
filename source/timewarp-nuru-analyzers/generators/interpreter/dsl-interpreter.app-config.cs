#region Purpose
// App configuration dispatch handlers (help, REPL, MCP, serve, services) for the DSL interpreter.
#endregion

#region Design
// - ExtractConstantArgument reads an argument by name first, then by position; an absent argument or a `null`
//   constant yields default, any other non-constant expression throws.
// - A positional slot that holds a named argument for a different parameter counts as absent.
// - AddMcpRoute and AddServeRoute arguments must be compile-time constants because the generated route and
//   forwarding client embed them.
// - AddRepl falls back to default options when there is no lambda or its options cannot be extracted.
// - ConfigureServices records extension method calls for validation (NURU052), logging from AddLogging, and
//   HttpClient configurations, and keeps the raw lambda body so UseMicrosoftDependencyInjection can invoke
//   the user's delegate at runtime.
// - A ConfigureServices method group argument is inlined by finding its declaration (local function or static
//   method); only a static method can fall back to being called by name.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

public sealed partial class DslInterpreter
{
  private object? DispatchConfigureHelp(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException(
        $"ConfigureHelp() must be called on an app builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args?.Arguments.Count > 0)
    {
      HelpModel? customOptions = HelpOptionsExtractor.Extract(invocation, SemanticModel, CancellationToken);
      if (customOptions is not null)
      {
        return appBuilder.ConfigureHelp(customOptions);
      }
    }

    return appBuilder.ConfigureHelp(HelpModel.Default);
  }

  private object? DispatchAddRepl(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException(
        $"AddRepl() must be called on an app builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args?.Arguments.Count > 0)
    {
      ReplModel? customOptions = ReplOptionsExtractor.Extract(invocation, SemanticModel, CancellationToken);
      if (customOptions is not null)
      {
        return appBuilder.AddRepl(customOptions);
      }
    }

    return appBuilder.AddRepl();
  }

  private static object? DispatchAddConfiguration(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("AddConfiguration() must be called on an app builder.");
    }

    return appBuilder.AddConfiguration();
  }

  private static object? DispatchAddCheckUpdatesRoute(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("AddCheckUpdatesRoute() must be called on an app builder.");
    }

    return appBuilder.AddCheckUpdatesRoute();
  }

  private object? DispatchAddMcpRoute(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException(
        $"AddMcpRoute() must be called on an app builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    string? instructions = ExtractConstantArgument<string>(invocation, 0, "instructions", "AddMcpRoute");
    string? groupFilter = ExtractConstantArgument<string>(invocation, 1, "groupFilter", "AddMcpRoute");
    int contentFormat = ExtractConstantArgument<int?>(invocation, 2, "contentFormat", "AddMcpRoute") ?? 0;

    return appBuilder.AddMcpRoute(new McpRouteModel(instructions, groupFilter, contentFormat));
  }

  private object? DispatchAddServeRoute(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException(
        $"AddServeRoute() must be called on an app builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    string? socketPath = ExtractConstantArgument<string>(invocation, 0, "socketPath", "AddServeRoute");
    int idleTimeoutSeconds = ExtractConstantArgument<int?>(invocation, 1, "idleTimeoutSeconds", "AddServeRoute") ?? DefaultServeIdleTimeoutSeconds;
    bool autoStart = ExtractConstantArgument<bool?>(invocation, 2, "autoStart", "AddServeRoute") ?? false;
    bool exclusiveCalls = ExtractConstantArgument<bool?>(invocation, 3, "exclusiveCalls", "AddServeRoute") ?? false;

    return appBuilder.AddServeRoute(new ServeRouteModel(socketPath, idleTimeoutSeconds, autoStart, exclusiveCalls));
  }

  private T? ExtractConstantArgument<T>(InvocationExpressionSyntax invocation, int index, string parameterName, string methodName)
  {
    ArgumentSyntax? argument = ResolveArgumentAt(invocation, index, parameterName);
    if (argument is null)
      return default;

    if (argument.NameColon is not null && argument.NameColon.Name.Identifier.Text != parameterName)
      return default;

    Optional<object?> constant = SemanticModel.GetConstantValue(argument.Expression, CancellationToken);
    if (!constant.HasValue)
    {
      throw new InvalidOperationException(
        $"{methodName}() argument '{parameterName}' must be a compile-time constant. Location: {argument.GetLocation().GetLineSpan()}");
    }

    return constant.Value switch
    {
      null => default,
      T value => value,
      int intValue when typeof(T) == typeof(int?) => (T)(object)intValue,
      _ => throw new InvalidOperationException(
        $"{methodName}() argument '{parameterName}' has an unexpected type. Location: {argument.GetLocation().GetLineSpan()}")
    };
  }

  private object? DispatchConfigureServices(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException(
        $"ConfigureServices() must be called on an app builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    ServiceExtractionResult extraction = ServiceExtractor.Extract(
      invocation,
      SemanticModel,
      CancellationToken);

    foreach (ServiceDefinition service in extraction.Services)
    {
      appBuilder.AddService(service);
    }

    foreach (ExtensionMethodCall extensionMethod in extraction.ExtensionMethods)
    {
      appBuilder.AddExtensionMethodCall(extensionMethod);
    }

    LoggingConfiguration? loggingConfig = ServiceExtractor.ExtractLoggingConfiguration(
      invocation,
      SemanticModel,
      CancellationToken);

    if (loggingConfig is not null)
    {
      appBuilder.SetLoggingConfiguration(loggingConfig);
    }

    ImmutableArray<HttpClientConfiguration> httpClientConfigs = ServiceExtractor.ExtractHttpClientConfigurations(
      invocation,
      SemanticModel,
      CancellationToken);

    foreach (HttpClientConfiguration httpClientConfig in httpClientConfigs)
    {
      appBuilder.AddHttpClientConfiguration(httpClientConfig);
    }

    string? lambdaBody = ExtractConfigureServicesLambdaBody(invocation);
    if (lambdaBody is not null)
    {
      appBuilder.SetConfigureServicesBody(lambdaBody);
    }

    return appBuilder;
  }

  private string? ExtractConfigureServicesLambdaBody(InvocationExpressionSyntax invocation)
  {
    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpression = args.Arguments[0].Expression;

    if (configureExpression is LambdaExpressionSyntax lambda)
    {
      string? parameterName = lambda switch
      {
        SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.Text,
        ParenthesizedLambdaExpressionSyntax paren when paren.ParameterList.Parameters.Count > 0
          => paren.ParameterList.Parameters[0].Identifier.Text,
        _ => null
      };

      if (parameterName is null)
        return null;

      CSharpSyntaxNode body = lambda.Body;

      if (body is BlockSyntax block)
      {
        return block.ToFullString();
      }

      if (body is ExpressionSyntax expr)
      {
        return $"{{ {expr.ToFullString()}; }}";
      }
    }

    if (configureExpression is AnonymousMethodExpressionSyntax anonymousMethod)
    {
      if (anonymousMethod.Block is not null)
      {
        return anonymousMethod.Block.ToFullString();
      }
    }

    if (configureExpression is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(configureExpression);
      IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
        ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

      if (methodSymbol is not null)
      {
        foreach (SyntaxReference syntaxRef in methodSymbol.DeclaringSyntaxReferences)
        {
          RoslynSyntaxNode syntax = syntaxRef.GetSyntax();

          if (syntax is LocalFunctionStatementSyntax localFunction)
          {
            if (localFunction.Body is not null)
            {
              return localFunction.Body.ToFullString();
            }

            if (localFunction.ExpressionBody is not null)
            {
              return $"{{ {localFunction.ExpressionBody.Expression.ToFullString()}; }}";
            }
          }

          if (syntax is MethodDeclarationSyntax methodDecl)
          {
            if (methodDecl.Body is not null)
            {
              return methodDecl.Body.ToFullString();
            }

            if (methodDecl.ExpressionBody is not null)
            {
              return $"{{ {methodDecl.ExpressionBody.Expression.ToFullString()}; }}";
            }
          }
        }

        if (configureExpression is MemberAccessExpressionSyntax memberAccess)
        {
          string qualifiedName = memberAccess.ToFullString().Trim();
          return $"{{ {qualifiedName}(services); }}";
        }
      }
    }

    return null;
  }
}
