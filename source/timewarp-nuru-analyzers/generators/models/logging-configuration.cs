#region Purpose
// Generator model for logging configuration extracted from AddLogging(...) calls.
#endregion

#region Design
// - `ConfigurationLambdaBody` is emitted verbatim inside `LoggerFactory.Create()` (e.g.
//   `builder.AddConsole()`); empty for `AddLogging()` with no configure delegate, which builds a factory with
//   no providers.
// - `LambdaParameterName` is the user's lambda parameter name (e.g. `b`); defaults to `builder` when not extractable.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record LoggingConfiguration(
  string ConfigurationLambdaBody,
  string LambdaParameterName = "builder"
);
