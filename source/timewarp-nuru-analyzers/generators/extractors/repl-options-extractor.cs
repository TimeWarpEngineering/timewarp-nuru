#region Purpose
// Extract the REPL flag used to generate entry-point dispatch.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReplOptionsExtractor
{
  public static ReplModel Extract(ExpressionSyntax configureExpressionSyntax, BuilderOptionReader builderOptionReader)
  {
    ReplModel replModel = ReplModel.DefaultReplModel;
    foreach ((string name, ExpressionSyntax valueExpressionSyntax) in builderOptionReader.Assignments(configureExpressionSyntax, repl: true))
    {
      if (name == "AutoStartWhenEmpty")
        replModel = replModel with { AutoStartWhenEmpty = builderOptionReader.Constant(valueExpressionSyntax, false) };
    }

    return replModel;
  }
}
