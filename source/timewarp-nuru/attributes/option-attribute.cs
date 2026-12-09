#region Purpose
// Attribute that marks a request property as a command-line option (flag or valued).
#endregion

#region Design
// Read by EndpointExtractor (and OperationEndpointExtractor) from the request property. Dashes
// are added by the generator, so the attribute carries bare names. Option shape comes from the
// property type: a nullable type is an optional value, an array or collection is repeatable.
// A non-nullable bool is a flag, except when its initializer is true: that bool is a value
// option so absence keeps true. IsRepeated = true on a non-collection reports NURU_A004.
// IsRepeated = false does not stop a collection from repeating. The property initializer is
// the default, and it applies only when the option is absent.
// Options are written --longForm and optionally -s. A bool initialized to true is a value option, so
// leaving it off stays true and `--name false` binds false. Other non-nullable types are valued
// options (a value must follow); nullable types (string?, int?) are optional valued options.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): EndpointExtractor reads the named arguments LongName, ShortName and
//     IsRequired, which this attribute does not define (it has constructor parameters
//     longForm/shortForm and no required flag). Are those dead branches to delete, or is an
//     IsRequired setting intended?
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class OptionAttribute : Attribute
{
  public string LongForm { get; }

  public string? ShortForm { get; }

  public string? Description { get; set; }

  public bool IsRepeated { get; set; }

  public OptionAttribute(string longForm, string? shortForm = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(longForm);
    LongForm = longForm;
    ShortForm = shortForm;
  }
}
