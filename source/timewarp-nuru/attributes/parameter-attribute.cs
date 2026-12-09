#region Purpose
// Attribute that marks a request property as a positional route parameter.
#endregion

#region Design
// Read by EndpointExtractor from the request property. Optionality comes from nullability.
// Order is the positional order. Two or more parameters that omit it report NURU_A002.
// A single parameter may omit Order. Equal Order values keep declaration order.
// A catch-all is forced last. IsRaw requires IsCatchAll and means {**name}: every remaining
// token, with no option check. IsRaw without IsCatchAll, or a raw catch-all that shares the
// route with another parameter, an option, or a type constraint, reports NURU_S011.
// Name, when set, is the route segment name (lowercased)
// and the generated local. It must be an identifier. A name that is not reports NURU_A005
// and the property name is used. Description is help text.
// Parameters are required unless the type is nullable (string?). Order is required when a command has
// several parameters and lower values come first (default -1 means unset). The name defaults to the
// property name in camelCase. A catch-all must be last and should have an array type (string[]).
// A raw catch-all (IsRaw) allows leading literals only and delivers option-shaped tokens, `--`,
// `--key=value` and `--help` to the handler unchanged. For example, Source (Order 0) and Target
// (Order 1) on a route "tag" generate the route "tag {source} {target}".
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class ParameterAttribute : Attribute
{
  public int Order { get; set; } = -1;

  public string? Name { get; set; }

  public string? Description { get; set; }

  public bool IsCatchAll { get; set; }

  public bool IsRaw { get; set; }
}
