#region Purpose
// Emits handler invocation code based on handler kind (delegate, command, and method-based handlers).
// Delegate lambda bodies become local functions; command handlers instantiate the nested Handler
// class and call Handle().
#endregion
#region Design
// Return types are emitted from FullTypeName and UnwrappedTypeName, which are already global::-qualified.
// ShortTypeName is the simple name and is not emitted: two enums with that same simple name are CS0104
// in the generated compilation. Unit stays global::TimeWarp.Mediator.Unit because that
// is the stored name, not because of a special case at the emit site.
// - An async lambda's expression body already awaits what it needs, so it is emitted verbatim; only a
//   non-async Task-returning expression body is awaited.
// - Delegate handlers become local functions that keep the handler parameter names; block bodies are
//   re-indented to the target indentation.
#endregion

namespace TimeWarp.Nuru.Generators;

internal enum OutputStrategy
{
  None,
  Raw,
  Iso8601,
  Invariant,
  Json
}

internal static partial class HandlerInvokerEmitter
{
  public static void Emit(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, ImmutableArray<ServiceDefinition> services, int indent = 6, bool commandAlreadyCreated = false, string? loggerFactoryFieldName = null, bool useRuntimeDI = false, string runtimeDISuffix = "", ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, bool useDirectInvoke = false, bool hasGeneratedMediator = false, bool jsonArgsPath = false, string? captureResultInto = null, bool verbatimRendererOutput = false)
  {
    string indentStr = new(' ', indent);
    HandlerDefinition handlerDefinition = routeDefinition.HandlerDefinition;

    if (handlerDefinition.RequiresServiceProvider)
    {
      ServiceResolverEmitter.Emit(stringBuilder, handlerDefinition, services, indent, useRuntimeDI, runtimeDISuffix, loggerFactoryFieldName, httpClientConfigurations);
    }

    switch (handlerDefinition.HandlerKind)
    {
      case HandlerKind.Delegate:
        EmitDelegateInvocation(stringBuilder, routeDefinition, routeIndex, indentStr, captureResultInto);
        break;

      case HandlerKind.Command:
        EmitCommandInvocation(stringBuilder, routeDefinition, routeIndex, services, indentStr, commandAlreadyCreated, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, httpClientConfigurations, useDirectInvoke, hasGeneratedMediator, jsonArgsPath, captureResultInto, verbatimRendererOutput);
        break;

      case HandlerKind.Method:
        EmitMethodInvocation(stringBuilder, routeDefinition, indentStr, captureResultInto);
        break;
    }
  }

  private static void EmitDelegateInvocation(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, string indent, string? captureResultInto)
  {
    HandlerDefinition handlerDefinition = routeDefinition.HandlerDefinition;

    if (string.IsNullOrEmpty(handlerDefinition.LambdaBodySource))
    {
      stringBuilder.AppendLine(
        $"{indent}// ERROR: Lambda body was not captured for this handler");
      stringBuilder.AppendLine(
        $"{indent}throw new System.NotSupportedException(\"Handler code was not captured at compile time.\");");
      return;
    }

    string handlerName = $"__handler_{routeIndex}";

    if (handlerDefinition.IsExpressionBody)
    {
      EmitExpressionBodyHandler(stringBuilder, routeDefinition, routeIndex, handlerDefinition, handlerName, indent, captureResultInto);
    }
    else
    {
      EmitBlockBodyHandler(stringBuilder, routeDefinition, routeIndex, handlerDefinition, handlerName, indent, captureResultInto);
    }
  }

  private static void EmitExpressionBodyHandler(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, HandlerDefinition handlerDefinition, string handlerName, string indent, string? captureResultInto)
  {
    string returnTypeName = GetReturnTypeName(handlerDefinition);
    string asyncModifier = handlerDefinition.IsAsync ? "async " : "";
    string awaitKeyword = handlerDefinition.IsAsync ? "await " : "";

    string bodyAwaitKeyword = handlerDefinition.IsAsync && !handlerDefinition.HasAsyncModifier ? "await " : "";

    string paramList = BuildParameterList(handlerDefinition);
    string argList = BuildArgumentListFromRoute(routeDefinition, routeIndex, handlerDefinition);

    if (handlerDefinition.HandlerReturnType.HasValue)
    {
      stringBuilder.AppendLine(
        $"{indent}{asyncModifier}{returnTypeName} {handlerName}({paramList}) => {bodyAwaitKeyword}{handlerDefinition.LambdaBodySource};");

      string resultTypeName = handlerDefinition.HandlerReturnType.UnwrappedTypeName ?? handlerDefinition.HandlerReturnType.FullTypeName;
      stringBuilder.AppendLine(
        $"{indent}{GetUnwrappedReturnTypeName(handlerDefinition)} __result = {awaitKeyword}{handlerName}({argList});");

      EmitResultOrCapture(stringBuilder, indent, resultTypeName, handlerDefinition.HandlerReturnType.ResultValueKind, captureResultInto);
    }
    else
    {
      if (handlerDefinition.IsAsync)
      {
        stringBuilder.AppendLine(
          $"{indent}async Task {handlerName}({paramList}) => {bodyAwaitKeyword}{handlerDefinition.LambdaBodySource};");
        stringBuilder.AppendLine(
          $"{indent}await {handlerName}({argList});");
      }
      else
      {
        stringBuilder.AppendLine(
          $"{indent}void {handlerName}({paramList}) => {handlerDefinition.LambdaBodySource};");
        stringBuilder.AppendLine(
          $"{indent}{handlerName}({argList});");
      }
    }
  }

  private static void EmitBlockBodyHandler(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, HandlerDefinition handlerDefinition, string handlerName, string indent, string? captureResultInto)
  {
    string returnTypeName = GetReturnTypeName(handlerDefinition);
    string asyncModifier = handlerDefinition.IsAsync ? "async " : "";
    string awaitKeyword = handlerDefinition.IsAsync ? "await " : "";

    string paramList = BuildParameterList(handlerDefinition);
    string argList = BuildArgumentListFromRoute(routeDefinition, routeIndex, handlerDefinition);

    stringBuilder.AppendLine(
      $"{indent}{asyncModifier}{returnTypeName} {handlerName}({paramList})");

    string reindentedBody = ReindentBlockBody(handlerDefinition.LambdaBodySource ?? "{}", indent);
    stringBuilder.Append(reindentedBody);

    if (handlerDefinition.HandlerReturnType.HasValue)
    {
      string resultTypeName = handlerDefinition.HandlerReturnType.UnwrappedTypeName ?? handlerDefinition.HandlerReturnType.FullTypeName;
      stringBuilder.AppendLine(
        $"{indent}{GetUnwrappedReturnTypeName(handlerDefinition)} __result = {awaitKeyword}{handlerName}({argList});");

      EmitResultOrCapture(stringBuilder, indent, resultTypeName, handlerDefinition.HandlerReturnType.ResultValueKind, captureResultInto);
    }
    else
    {
      stringBuilder.AppendLine(
        $"{indent}{awaitKeyword}{handlerName}({argList});");
    }
  }

  private static string ReindentBlockBody(string blockBody, string targetIndent)
  {
    if (string.IsNullOrEmpty(blockBody))
      return $"{targetIndent}{{}}\n";

    string[] lines = blockBody.Split('\n');
    if (lines.Length == 0)
      return $"{targetIndent}{{}}\n";

    int minIndent = int.MaxValue;
    foreach (string line in lines)
    {
      if (string.IsNullOrWhiteSpace(line))
        continue;

      int lineIndent = 0;
      foreach (char c in line)
      {
        if (c == ' ')
          lineIndent++;
        else if (c == '\t')
          lineIndent += 2;
        else
          break;
      }

      if (lineIndent < minIndent)
        minIndent = lineIndent;
    }

    if (minIndent == int.MaxValue)
      minIndent = 0;

    StringBuilder resultStringBuilder = new();
    foreach (string line in lines)
    {
      if (string.IsNullOrWhiteSpace(line))
      {
        resultStringBuilder.AppendLine();
        continue;
      }

      string trimmedLine = line.Length > minIndent ? line[minIndent..] : line.TrimStart();
      resultStringBuilder.AppendLine($"{targetIndent}{trimmedLine}");
    }

    return resultStringBuilder.ToString();
  }

  private static string GetReturnTypeName(HandlerDefinition handlerDefinition)
  {
    if (handlerDefinition.HandlerReturnType.IsVoid && !handlerDefinition.IsAsync)
      return "void";

    return handlerDefinition.HandlerReturnType.FullTypeName;
  }

  private static string GetUnwrappedReturnTypeName(HandlerDefinition handlerDefinition)
  {
    if (handlerDefinition.IsAsync && handlerDefinition.HandlerReturnType.UnwrappedTypeName is not null)
      return handlerDefinition.HandlerReturnType.UnwrappedTypeName;

    return handlerDefinition.HandlerReturnType.FullTypeName;
  }

  private const string ProblemDetailsTypeName = "global::TimeWarp.Foundation.Types.SharedProblemDetails";

  private const string ProblemRendererServiceTypeName = $"global::TimeWarp.Contracts.IResponseRenderer<{ProblemDetailsTypeName}>";
}
