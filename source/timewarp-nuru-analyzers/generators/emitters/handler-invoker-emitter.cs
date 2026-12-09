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
  public static void Emit(StringBuilder sb, RouteDefinition route, int routeIndex, ImmutableArray<ServiceDefinition> services, int indent = 6, bool commandAlreadyCreated = false, string? loggerFactoryFieldName = null, bool useRuntimeDI = false, string runtimeDISuffix = "", ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, bool useDirectInvoke = false, bool hasGeneratedMediator = false, bool jsonArgsPath = false, string? captureResultInto = null, bool verbatimRendererOutput = false)
  {
    string indentStr = new(' ', indent);
    HandlerDefinition handler = route.Handler;

    if (handler.RequiresServiceProvider)
    {
      ServiceResolverEmitter.Emit(sb, handler, services, indent, useRuntimeDI, runtimeDISuffix, loggerFactoryFieldName, httpClientConfigurations);
    }

    switch (handler.HandlerKind)
    {
      case HandlerKind.Delegate:
        EmitDelegateInvocation(sb, route, routeIndex, indentStr, captureResultInto);
        break;

      case HandlerKind.Command:
        EmitCommandInvocation(sb, route, routeIndex, services, indentStr, commandAlreadyCreated, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, httpClientConfigurations, useDirectInvoke, hasGeneratedMediator, jsonArgsPath, captureResultInto, verbatimRendererOutput);
        break;

      case HandlerKind.Method:
        EmitMethodInvocation(sb, route, indentStr, captureResultInto);
        break;
    }
  }

  private static void EmitDelegateInvocation(StringBuilder sb, RouteDefinition route, int routeIndex, string indent, string? captureResultInto)
  {
    HandlerDefinition handler = route.Handler;

    if (string.IsNullOrEmpty(handler.LambdaBodySource))
    {
      sb.AppendLine(
        $"{indent}// ERROR: Lambda body was not captured for this handler");
      sb.AppendLine(
        $"{indent}throw new System.NotSupportedException(\"Handler code was not captured at compile time.\");");
      return;
    }

    string handlerName = $"__handler_{routeIndex}";

    if (handler.IsExpressionBody)
    {
      EmitExpressionBodyHandler(sb, route, routeIndex, handler, handlerName, indent, captureResultInto);
    }
    else
    {
      EmitBlockBodyHandler(sb, route, routeIndex, handler, handlerName, indent, captureResultInto);
    }
  }

  private static void EmitExpressionBodyHandler(StringBuilder sb, RouteDefinition route, int routeIndex, HandlerDefinition handler, string handlerName, string indent, string? captureResultInto)
  {
    string returnTypeName = GetReturnTypeName(handler);
    string asyncModifier = handler.IsAsync ? "async " : "";
    string awaitKeyword = handler.IsAsync ? "await " : "";

    string bodyAwaitKeyword = handler.IsAsync && !handler.HasAsyncModifier ? "await " : "";

    string paramList = BuildParameterList(handler);
    string argList = BuildArgumentListFromRoute(route, routeIndex, handler);

    if (handler.ReturnType.HasValue)
    {
      sb.AppendLine(
        $"{indent}{asyncModifier}{returnTypeName} {handlerName}({paramList}) => {bodyAwaitKeyword}{handler.LambdaBodySource};");

      string resultTypeName = handler.ReturnType.UnwrappedTypeName ?? handler.ReturnType.FullTypeName;
      sb.AppendLine(
        $"{indent}{GetUnwrappedReturnTypeName(handler)} result = {awaitKeyword}{handlerName}({argList});");

      EmitResultOrCapture(sb, indent, resultTypeName, handler.ReturnType.ValueKind, captureResultInto);
    }
    else
    {
      if (handler.IsAsync)
      {
        sb.AppendLine(
          $"{indent}async Task {handlerName}({paramList}) => {bodyAwaitKeyword}{handler.LambdaBodySource};");
        sb.AppendLine(
          $"{indent}await {handlerName}({argList});");
      }
      else
      {
        sb.AppendLine(
          $"{indent}void {handlerName}({paramList}) => {handler.LambdaBodySource};");
        sb.AppendLine(
          $"{indent}{handlerName}({argList});");
      }
    }
  }

  private static void EmitBlockBodyHandler(StringBuilder sb, RouteDefinition route, int routeIndex, HandlerDefinition handler, string handlerName, string indent, string? captureResultInto)
  {
    string returnTypeName = GetReturnTypeName(handler);
    string asyncModifier = handler.IsAsync ? "async " : "";
    string awaitKeyword = handler.IsAsync ? "await " : "";

    string paramList = BuildParameterList(handler);
    string argList = BuildArgumentListFromRoute(route, routeIndex, handler);

    sb.AppendLine(
      $"{indent}{asyncModifier}{returnTypeName} {handlerName}({paramList})");

    string reindentedBody = ReindentBlockBody(handler.LambdaBodySource ?? "{}", indent);
    sb.Append(reindentedBody);

    if (handler.ReturnType.HasValue)
    {
      string resultTypeName = handler.ReturnType.UnwrappedTypeName ?? handler.ReturnType.FullTypeName;
      sb.AppendLine(
        $"{indent}{GetUnwrappedReturnTypeName(handler)} result = {awaitKeyword}{handlerName}({argList});");

      EmitResultOrCapture(sb, indent, resultTypeName, handler.ReturnType.ValueKind, captureResultInto);
    }
    else
    {
      sb.AppendLine(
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

    StringBuilder result = new();
    foreach (string line in lines)
    {
      if (string.IsNullOrWhiteSpace(line))
      {
        result.AppendLine();
        continue;
      }

      string trimmedLine = line.Length > minIndent ? line[minIndent..] : line.TrimStart();
      result.AppendLine($"{targetIndent}{trimmedLine}");
    }

    return result.ToString();
  }

  private static string GetReturnTypeName(HandlerDefinition handler)
  {
    if (handler.ReturnType.IsVoid && !handler.IsAsync)
      return "void";

    return handler.ReturnType.FullTypeName;
  }

  private static string GetUnwrappedReturnTypeName(HandlerDefinition handler)
  {
    if (handler.IsAsync && handler.ReturnType.UnwrappedTypeName is not null)
      return handler.ReturnType.UnwrappedTypeName;

    return handler.ReturnType.FullTypeName;
  }

  private const string ProblemDetailsTypeName = "global::TimeWarp.Foundation.Types.SharedProblemDetails";

  private const string ProblemRendererServiceTypeName = $"global::TimeWarp.Contracts.IResponseRenderer<{ProblemDetailsTypeName}>";
}
