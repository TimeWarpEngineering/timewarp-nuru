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
// - The emitted __ConfigureServices wrapper names its parameter `services`. An inlined body whose delegate
//   parameter has another name gets a local of that name bound to `services`, so the body compiles unchanged.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

public sealed partial class DslInterpreter
{
  private object? DispatchConfigureHelp(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"ConfigureHelp() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      BuilderOptionReader builderOptionReader = new(SemanticModel, ReportUnreadable, CancellationToken);
      irAppBuilder.ConfigureHelp(HelpOptionsExtractor.Extract(argumentListSyntax.Arguments[0].Expression, builderOptionReader));
      return irAppBuilder;
    }

    irAppBuilder.ConfigureHelp(HelpModel.DefaultHelpModel);
    return irAppBuilder;
  }

  private object? DispatchAddRepl(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"AddRepl() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      BuilderOptionReader builderOptionReader = new(SemanticModel, ReportUnreadable, CancellationToken);
      irAppBuilder.AddRepl(ReplOptionsExtractor.Extract(argumentListSyntax.Arguments[0].Expression, builderOptionReader));
      return irAppBuilder;
    }

    irAppBuilder.AddRepl();
    return irAppBuilder;
  }

  private static object? DispatchAddConfiguration(object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("AddConfiguration() must be called on an app builder.");
    }

    irAppBuilder.AddConfiguration();
    return irAppBuilder;
  }

  private static object? DispatchAddCheckUpdatesRoute(object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("AddCheckUpdatesRoute() must be called on an app builder.");
    }

    irAppBuilder.AddCheckUpdatesRoute();
    return irAppBuilder;
  }

  private object? DispatchAddMcpRoute(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"AddMcpRoute() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? instructions = ExtractConstantArgument<string>(invocationExpressionSyntax, 0, "instructions", "AddMcpRoute");
    string? groupFilter = ExtractConstantArgument<string>(invocationExpressionSyntax, 1, "groupFilter", "AddMcpRoute");
    int contentFormat = ExtractConstantArgument<int?>(invocationExpressionSyntax, 2, "nuruMcpContentFormat", "AddMcpRoute") ?? 0;

    irAppBuilder.AddMcpRoute(new McpRouteModel(instructions, groupFilter, contentFormat));
    return irAppBuilder;
  }

  private object? DispatchAddServeRoute(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"AddServeRoute() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    string? socketPath = ExtractConstantArgument<string>(invocationExpressionSyntax, 0, "socketPath", "AddServeRoute");
    int idleTimeoutSeconds = ExtractConstantArgument<int?>(invocationExpressionSyntax, 1, "idleTimeoutSeconds", "AddServeRoute") ?? DefaultServeIdleTimeoutSeconds;
    bool autoStart = ExtractConstantArgument<bool?>(invocationExpressionSyntax, 2, "autoStart", "AddServeRoute") ?? false;
    bool exclusiveCalls = ExtractConstantArgument<bool?>(invocationExpressionSyntax, 3, "exclusiveCalls", "AddServeRoute") ?? false;

    irAppBuilder.AddServeRoute(new ServeRouteModel(socketPath, idleTimeoutSeconds, autoStart, exclusiveCalls));
    return irAppBuilder;
  }

  private T? ExtractConstantArgument<T>(InvocationExpressionSyntax invocationExpressionSyntax, int index, string parameterName, string methodName)
  {
    ArgumentSyntax? argumentSyntax = ResolveArgumentAt(invocationExpressionSyntax, index, parameterName);
    if (argumentSyntax is null)
      return default;

    if (argumentSyntax.NameColon is not null && argumentSyntax.NameColon.Name.Identifier.Text != parameterName)
      return default;

    Optional<object?> constantOptional = SemanticModel.GetConstantValue(argumentSyntax.Expression, CancellationToken);
    if (!constantOptional.HasValue)
    {
      throw new InvalidOperationException(
        $"{methodName}() argument '{parameterName}' must be a compile-time constant. Location: {argumentSyntax.GetLocation().GetLineSpan()}");
    }

    return constantOptional.Value switch
    {
      null => default,
      T value => value,
      int intValue when typeof(T) == typeof(int?) => (T)(object)intValue,
      _ => throw new InvalidOperationException(
        $"{methodName}() argument '{parameterName}' has an unexpected type. Location: {argumentSyntax.GetLocation().GetLineSpan()}")
    };
  }

  private object? DispatchConfigureServices(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"ConfigureServices() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ServiceExtractionResult serviceExtractionResult = ServiceExtractor.Extract(
      invocationExpressionSyntax,
      SemanticModel,
      CancellationToken);

    foreach (ServiceDefinition serviceDefinition in serviceExtractionResult.ServicesEquatableArray)
    {
      irAppBuilder.AddService(serviceDefinition);
    }

    foreach (ExtensionMethodCall extensionMethodCall in serviceExtractionResult.ExtensionMethodsEquatableArray)
    {
      irAppBuilder.AddExtensionMethodCall(extensionMethodCall);
    }

    LoggingConfiguration? loggingConfiguration = ServiceExtractor.ExtractLoggingConfiguration(
      invocationExpressionSyntax,
      SemanticModel,
      CancellationToken);

    if (loggingConfiguration is not null)
    {
      irAppBuilder.SetLoggingConfiguration(loggingConfiguration);
    }

    ImmutableArray<HttpClientConfiguration> httpClientConfigs = ServiceExtractor.ExtractHttpClientConfigurations(
      invocationExpressionSyntax,
      SemanticModel,
      CancellationToken);

    foreach (HttpClientConfiguration httpClientConfiguration in httpClientConfigs)
    {
      irAppBuilder.AddHttpClientConfiguration(httpClientConfiguration);
    }

    string? lambdaBody = ExtractConfigureServicesLambdaBody(invocationExpressionSyntax);
    if (lambdaBody is not null)
    {
      irAppBuilder.AddConfigureServicesBody(lambdaBody);
    }
    else
    {
      ReportUnreadable(invocationExpressionSyntax.ArgumentList, "Use an inline ConfigureServices delegate or a resolvable method group");
    }

    return irAppBuilder;
  }

  private string? ExtractConfigureServicesLambdaBody(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      string? parameterName = lambdaExpressionSyntax switch
      {
        SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.Text,
        ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax when parenthesizedLambdaExpressionSyntax.ParameterList.Parameters.Count > 0
          => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.Text,
        _ => null
      };

      if (parameterName is null)
        return null;

      CSharpSyntaxNode bodyCSharpSyntaxNode = lambdaExpressionSyntax.Body;

      if (bodyCSharpSyntaxNode is BlockSyntax blockSyntax)
      {
        return BindServicesParameter(LambdaBodyQualifier.Qualify(blockSyntax, SemanticModel, CancellationToken), parameterName);
      }

      if (bodyCSharpSyntaxNode is ExpressionSyntax expressionSyntax)
      {
        return BindServicesParameter($"{{ {LambdaBodyQualifier.Qualify(expressionSyntax, SemanticModel, CancellationToken)}; }}", parameterName);
      }
    }

    if (configureExpressionSyntax is AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax)
    {
      if (anonymousMethodExpressionSyntax.Block is not null)
      {
        string? anonymousParameterName = anonymousMethodExpressionSyntax.ParameterList?.Parameters.FirstOrDefault()?.Identifier.Text;
        return BindServicesParameter(LambdaBodyQualifier.Qualify(anonymousMethodExpressionSyntax.Block, SemanticModel, CancellationToken), anonymousParameterName);
      }
    }

    if (configureExpressionSyntax is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(configureExpressionSyntax);
      IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
        ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

      if (methodSymbol is not null)
      {
        string? methodParameterName = methodSymbol.Parameters.FirstOrDefault()?.Name;
        foreach (SyntaxReference syntaxReference in methodSymbol.DeclaringSyntaxReferences)
        {
          RoslynSyntaxNode syntaxNode = syntaxReference.GetSyntax();

          if (syntaxNode is LocalFunctionStatementSyntax localFunctionStatementSyntax)
          {
            if (localFunctionStatementSyntax.Body is not null)
            {
              return BindServicesParameter(LambdaBodyQualifier.Qualify(localFunctionStatementSyntax.Body, SemanticModel, CancellationToken), methodParameterName);
            }

            if (localFunctionStatementSyntax.ExpressionBody is not null)
            {
              return BindServicesParameter($"{{ {LambdaBodyQualifier.Qualify(localFunctionStatementSyntax.ExpressionBody.Expression, SemanticModel, CancellationToken)}; }}", methodParameterName);
            }
          }

          if (syntaxNode is MethodDeclarationSyntax methodDeclarationSyntax)
          {
            if (methodDeclarationSyntax.Body is not null)
            {
              return BindServicesParameter(LambdaBodyQualifier.Qualify(methodDeclarationSyntax.Body, SemanticModel, CancellationToken), methodParameterName);
            }

            if (methodDeclarationSyntax.ExpressionBody is not null)
            {
              return BindServicesParameter($"{{ {LambdaBodyQualifier.Qualify(methodDeclarationSyntax.ExpressionBody.Expression, SemanticModel, CancellationToken)}; }}", methodParameterName);
            }
          }
        }

        if (configureExpressionSyntax is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
        {
          string qualifiedName = LambdaBodyQualifier.Qualify(memberAccessExpressionSyntax, SemanticModel, CancellationToken).Trim();
          return $"{{ {qualifiedName}(services); }}";
        }
      }
    }

    return null;
  }

  private static string BindServicesParameter(string body, string? parameterName)
  {
    if (parameterName is null or "services" or "@services" or "_")
      return body;

    return $"{{ global::Microsoft.Extensions.DependencyInjection.IServiceCollection {parameterName} = services; {body} }}";
  }
}
