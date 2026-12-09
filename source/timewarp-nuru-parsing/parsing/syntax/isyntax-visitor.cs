#region Purpose
// Visitor interface for processing route pattern syntax nodes.
#endregion

namespace TimeWarp.Nuru;

internal interface ISyntaxVisitor<T>
{
  T VisitPattern(Syntax patternSyntax);
  T VisitLiteral(LiteralSyntax literalSyntax);
  T VisitParameter(ParameterSyntax parameterSyntax);
  T VisitOption(OptionSyntax nodeOptionSyntax);
  T VisitEndOfOptions(EndOfOptionsSyntax endOfOptionsSyntax);
}
