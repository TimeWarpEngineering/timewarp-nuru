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
  public virtual T VisitPattern(Syntax pattern)
  {
    ArgumentNullException.ThrowIfNull(pattern, nameof(pattern));

    foreach (SegmentSyntax segment in pattern.Segments)
    {
      Visit(segment);
    }

    return default(T)!;
  }

  public abstract T VisitLiteral(LiteralSyntax literal);
  public abstract T VisitParameter(ParameterSyntax parameter);
  public abstract T VisitOption(OptionSyntax optionNode);
  public abstract T VisitEndOfOptions(EndOfOptionsSyntax endOfOptions);

  protected T Visit(SegmentSyntax node) => node switch
  {
    LiteralSyntax literal => VisitLiteral(literal),
    ParameterSyntax parameter => VisitParameter(parameter),
    OptionSyntax option => VisitOption(option),
    EndOfOptionsSyntax endOfOptions => VisitEndOfOptions(endOfOptions),
    _ => throw new ArgumentException($"Unknown segment node type: {node.GetType()}")
  };
}
