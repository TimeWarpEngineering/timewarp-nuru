#region Purpose
// Base visitor class with default implementations for route pattern syntax nodes.
#endregion

#region Design
// Default implementations return default; subclasses override only the node kinds they care about.
// Visit dispatches on the node type.
#endregion

namespace TimeWarp.Nuru;

internal abstract class SyntaxVisitor<T> : ISyntaxVisitor<T>
{
  public virtual T VisitPattern(Syntax patternSyntax)
  {
    ArgumentNullException.ThrowIfNull(patternSyntax, nameof(patternSyntax));

    foreach (SegmentSyntax segmentSyntax in patternSyntax.Segments)
    {
      Visit(segmentSyntax);
    }

    return default(T)!;
  }

  public abstract T VisitLiteral(LiteralSyntax literalSyntax);
  public abstract T VisitParameter(ParameterSyntax parameterSyntax);
  public abstract T VisitOption(OptionSyntax nodeOptionSyntax);
  public abstract T VisitEndOfOptions(EndOfOptionsSyntax endOfOptionsSyntax);

  protected T Visit(SegmentSyntax segmentSyntax) => segmentSyntax switch
  {
    LiteralSyntax literalSyntax => VisitLiteral(literalSyntax),
    ParameterSyntax parameterSyntax => VisitParameter(parameterSyntax),
    OptionSyntax optionSyntax => VisitOption(optionSyntax),
    EndOfOptionsSyntax endOfOptionsSyntax => VisitEndOfOptions(endOfOptionsSyntax),
    _ => throw new ArgumentException($"Unknown segment node type: {segmentSyntax.GetType()}")
  };
}
