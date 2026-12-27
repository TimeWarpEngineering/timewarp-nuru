#region Purpose
// Extract the REPL flag used to generate entry-point dispatch.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReplOptionsExtractor
{
  public static ReplModel Extract(ExpressionSyntax configureExpressionSyntax, BuilderOptionReader builderOptionReader)
  {
    ReplModel replModel = ReplModel.DefaultReplModel;
    foreach ((string _, ExpressionSyntax valueExpressionSyntax) in builderOptionReader.Assignments(
      configureExpressionSyntax, static name => name == "AutoStartWhenEmpty", ignoreRuntimeOptions: true))
    {
      replModel = replModel with { AutoStartWhenEmpty = builderOptionReader.Constant(valueExpressionSyntax, false) };
    }

    return replModel;
  }
}
