#region Purpose
// Visitor interface for processing route pattern syntax nodes.
#endregion

namespace TimeWarp.Nuru;

internal interface ISyntaxVisitor<T>
{
  T VisitPattern(Syntax pattern);
  T VisitLiteral(LiteralSyntax literal);
  T VisitParameter(ParameterSyntax parameter);
  T VisitOption(OptionSyntax optionNode);
  T VisitEndOfOptions(EndOfOptionsSyntax endOfOptions);
}
