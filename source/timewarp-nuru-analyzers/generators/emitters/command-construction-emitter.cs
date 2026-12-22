#region Purpose
// Builds an endpoint instance so an omitted option keeps the property initializer.
#endregion

#region Design
// default! means the generator cannot copy the initializer. Capabilities omit it,
// and the object initializer leaves it out until the caller supplies a value, so the
// declared initializer runs. A required member is always in the object initializer:
// the route already rejects omission, and C# requires it there (CS9035).
// A settable member is assigned after construction when supplied. An init-only member
// reads a second instance built only for its defaults: P = supplied ? p : __commandDefaults.P.
// One extra instance keeps the emitted code linear in the number of such members.
// A type with no parameterless constructor is new(args) for constructor parameters
// that match bound properties.
// A member is written as declared (ParameterName holds the property identifier), so a
// camelCase contract property such as solutionId is assigned as solutionId. Locals stay
// lowercase because the route matcher declares them that way.
// On --json-args the supplied test is __supplied_{id}. That flag is declared in
// the route case and assigned inside the bind attempt, where __av_ and __jsonMap
// are still in scope.
// - Parameter and catch-all locals follow the route segment name, so a [Parameter(Name = ...)] override
//   matches the matcher variable; option locals stay the property name.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CommandConstructionEmitter
{
  private const string DefaultsVariable = "__commandDefaults";

  private readonly record struct Member(string Property, string Value, bool Required);

  internal static void Emit(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    string indent,
    bool jsonArgsPath)
  {
    HandlerDefinition handlerDefinition = routeDefinition.HandlerDefinition;
    string commandTypeName = handlerDefinition.FullTypeName ?? "UnknownCommand";
    HashSet<string> constructorProperties = [with(StringComparer.Ordinal)];
    List<string> constructorLocals = [];
    if (!handlerDefinition.ConstructorArgumentsEquatableArray.IsDefaultOrEmpty)
    {
      foreach (string propertyName in handlerDefinition.ConstructorArgumentsEquatableArray)
      {
        ParameterBinding? parameterBinding = handlerDefinition.RouteParameters.FirstOrDefault(eachParameterBinding =>
          string.Equals(eachParameterBinding.ParameterName, propertyName, StringComparison.Ordinal));
        if (parameterBinding is null)
          continue;

        constructorProperties.Add(propertyName);
        constructorLocals.Add(LocalName(parameterBinding, routeIndex));
      }
    }

    List<Member> initialized = [];
    List<(string Property, string Variable, string Supplied)> assignedAfter = [];
    List<string> discards = [];
    bool needsDefaults = false;
    foreach (ParameterBinding parameterBinding in handlerDefinition.RouteParameters)
    {
      if (constructorProperties.Contains(parameterBinding.ParameterName))
        continue;

      string property = CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName);
      string variable = LocalName(parameterBinding, routeIndex);
      OptionDefinition? optionDefinition = OptionBindingMatcher.Match(routeDefinition, parameterBinding);
      bool required = optionDefinition?.IsRequiredMember == true;
      if (optionDefinition?.DefaultValueLiteral != EndpointExtractor.UnemittableDefaultLiteral || required)
      {
        initialized.Add(new Member(property, variable, required));
        continue;
      }

      string supplied = Supplied(routeDefinition, optionDefinition, routeIndex, jsonArgsPath);
      if (supplied == "false")
      {
        discards.Add(variable);
        continue;
      }

      if (optionDefinition.IsInitOnly)
      {
        initialized.Add(new Member(property, $"{supplied} ? {variable} : {DefaultsVariable}.{property}", false));
        needsDefaults = true;
        continue;
      }

      assignedAfter.Add((property, variable, supplied));
    }

    stringBuilder.AppendLine($"{indent}// Create command instance with bound properties");
    if (needsDefaults)
    {
      stringBuilder.AppendLine($"{indent}// Declared initializers for init-only members the caller did not supply");
      EmitOne(stringBuilder, indent, commandTypeName, DefaultsVariable, constructorLocals, [.. initialized.Where(member => member.Required)]);
    }

    EmitOne(stringBuilder, indent, commandTypeName, "__command", constructorLocals, initialized);

    foreach ((string property, string variable, string supplied) in assignedAfter)
    {
      stringBuilder.AppendLine($"{indent}if ({supplied})");
      stringBuilder.AppendLine($"{indent}  __command.{property} = {variable};");
    }

    foreach (string discard in discards)
      stringBuilder.AppendLine($"{indent}_ = {discard};");

    stringBuilder.AppendLine();
  }

  private static void EmitOne(
    StringBuilder stringBuilder,
    string indent,
    string commandTypeName,
    string variable,
    List<string> constructorLocals,
    List<Member> members)
  {
    string arguments = string.Join(", ", constructorLocals);
    string target = $"{commandTypeName} {variable} = ";
    if (members.Count == 0)
    {
      stringBuilder.AppendLine($"{indent}{target}new({arguments});");
      return;
    }

    stringBuilder.AppendLine($"{indent}{target}new({arguments})");
    stringBuilder.AppendLine($"{indent}{{");
    foreach (Member member in members)
      stringBuilder.AppendLine($"{indent}  {member.Property} = {member.Value},");

    stringBuilder.AppendLine($"{indent}}};");
  }

  private static string Supplied(RouteDefinition routeDefinition, OptionDefinition optionDefinition, int routeIndex, bool jsonArgsPath)
  {
    if (jsonArgsPath)
    {
      string id = JsonArgsEmitter.OptionSlotId(routeDefinition, optionDefinition);
      return $"__supplied_{id}";
    }

    if (optionDefinition.IsJsonValue)
      return "false";

    string rawName = optionDefinition.ParameterName ?? CSharpIdentifierUtils.ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "value");
    if (optionDefinition.IsFlag)
      return CSharpIdentifierUtils.EscapeIfKeyword(CSharpIdentifierUtils.ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "flag"));

    if (optionDefinition.IsRepeated)
      return $"__{rawName}_list_{routeIndex}.Count > 0";

    return $"__{rawName}_flagFound_{routeIndex}";
  }

  private static string LocalName(ParameterBinding parameterBinding, int routeIndex) =>
    parameterBinding.BindingSource switch
    {
      BindingSource.CatchAll => $"__{CSharpIdentifierUtils.ToCamelCase(parameterBinding.SourceName)}_{routeIndex}",
      BindingSource.Parameter => CSharpIdentifierUtils.EscapeIfKeyword(CSharpIdentifierUtils.ToCamelCase(parameterBinding.SourceName)),
      BindingSource.Flag => CSharpIdentifierUtils.EscapeIfKeyword(CSharpIdentifierUtils.ToCamelCase(parameterBinding.SourceName)),
      _ => CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName.ToLowerInvariant())
    };
}
