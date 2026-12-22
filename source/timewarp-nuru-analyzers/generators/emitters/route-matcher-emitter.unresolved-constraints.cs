#region Purpose
// Declares route values whose type constraint NURU_S010 reports, so the generated code still compiles.
#endregion

#region Design
// NURU_S010 stops the build at the route, but Stage B still emits from the model. A value with no
// conversion must still be declared with a type the handler call accepts, or the build also reports
// CS0103 (an undeclared positional) or CS0029 (a string assigned to the handler's type) inside
// generated code. The declaration takes the bound handler parameter's type and
// `default!`. A value that no handler parameter binds keeps the raw capture (string? or string[]).
// UnknownTypeConstraintValidator.IsUnresolved decides which values take this path, so the emitters
// and the diagnostic agree.
// - A handler parameter takes the first option whose parameter name, long form, short form or camel-cased
//   long form equals its name; this must stay in sync with
//   `HandlerInvokerEmitter.BuildArgumentListFromRoute`, as must positional binding by position.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitUnresolvedParameter(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    ParameterDefinition parameterDefinition,
    string varName,
    string uniqueVarName,
    string indentStr)
  {
    string rawType = parameterDefinition.IsCatchAll ? "string[]" : "string?";
    EmitUnresolvedDeclaration(stringBuilder, indentStr, parameterDefinition.TypeConstraint!, FindPositionalBinding(routeDefinition, parameterDefinition), varName, rawType, uniqueVarName);
  }

  private static void EmitUnresolvedOption(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    OptionDefinition optionDefinition,
    string varName,
    string rawType,
    string rawExpression)
  {
    EmitUnresolvedDeclaration(stringBuilder, "      ", optionDefinition.TypeConstraint!, FindOptionBinding(routeDefinition, optionDefinition), varName, rawType, rawExpression);
  }

  private static void EmitUnresolvedDeclaration(
    StringBuilder stringBuilder,
    string indentStr,
    string typeConstraint,
    ParameterBinding? handlerParameterBinding,
    string varName,
    string rawType,
    string rawExpression)
  {
    stringBuilder.AppendLine($"{indentStr}// NURU_S010: no conversion for type constraint '{typeConstraint.TrimEnd('?')}'. The build reports the route;");
    stringBuilder.AppendLine($"{indentStr}// this declaration only keeps the generated code compiling.");
    if (handlerParameterBinding is not null)
      stringBuilder.AppendLine($"{indentStr}{handlerParameterBinding.ParameterTypeName} {varName} = default!;");
    else
      stringBuilder.AppendLine($"{indentStr}{rawType} {varName} = {rawExpression};");
  }

  private static ParameterBinding? FindPositionalBinding(RouteDefinition routeDefinition, ParameterDefinition parameterDefinition)
  {
    int routeIndex = -1;
    int index = 0;
    foreach (ParameterDefinition candidateParameterDefinition in routeDefinition.Parameters)
    {
      if (ReferenceEquals(candidateParameterDefinition, parameterDefinition))
      {
        routeIndex = index;
        break;
      }

      index++;
    }

    if (routeIndex < 0)
      return null;

    int position = 0;
    foreach (ParameterBinding parameterBinding in routeDefinition.HandlerDefinition.ParametersEquatableArray)
    {
      if (parameterBinding.BindingSource is not (BindingSource.Parameter or BindingSource.CatchAll))
        continue;

      if (position == routeIndex)
        return parameterBinding;

      position++;
    }

    return null;
  }

  private static ParameterBinding? FindOptionBinding(RouteDefinition routeDefinition, OptionDefinition optionDefinition) =>
    routeDefinition.HandlerDefinition.ParametersEquatableArray.FirstOrDefault(parameterBinding =>
      parameterBinding.BindingSource is BindingSource.Option or BindingSource.Flag &&
      ReferenceEquals(routeDefinition.Options.FirstOrDefault(eachOptionDefinition => OptionNamesMatch(eachOptionDefinition, parameterBinding.ParameterName)), optionDefinition));

  private static bool OptionNamesMatch(OptionDefinition optionDefinition, string parameterName) =>
    string.Equals(optionDefinition.ParameterName, parameterName, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(optionDefinition.LongForm, parameterName, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(optionDefinition.ShortForm, parameterName, StringComparison.OrdinalIgnoreCase) ||
    ToCamelCase(optionDefinition.LongForm ?? "").Equals(parameterName, StringComparison.OrdinalIgnoreCase);
}
