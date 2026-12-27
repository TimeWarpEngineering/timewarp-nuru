#region Purpose
// Extract the REPL flag used to generate entry-point dispatch.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReplOptionsExtractor
{
  public static bool Extract(ExpressionSyntax configureExpressionSyntax, BuilderOptionReader builderOptionReader)
  {
    bool autoStartWhenEmpty = false;
    foreach ((string _, ExpressionSyntax valueExpressionSyntax) in builderOptionReader.Assignments(
      configureExpressionSyntax, static name => name == "AutoStartWhenEmpty", ignoreRuntimeOptions: true))
    {
      autoStartWhenEmpty = builderOptionReader.Constant(valueExpressionSyntax, false);
    }

    return autoStartWhenEmpty;
  }
}
