#!/usr/bin/env -S dotnet --

#region Purpose
// Pins option-description boundaries, parameter-name shape, and built-in type error text.
#endregion

#region Design
// The corrupt parse treated an unterminated description as success: description "a b" and {x} as --opt's value.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class OptionDescriptionBoundaryTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionDescriptionBoundaryTests>();

  private static readonly string[] BuiltInTypes =
  [
    "string",
    "int",
    "byte",
    "sbyte",
    "short",
    "ushort",
    "uint",
    "ulong",
    "long",
    "float",
    "double",
    "decimal",
    "bool",
    "char",
    "DateTime",
    "Guid",
    "TimeSpan",
    "uri",
    "Uri",
    "fileinfo",
    "FileInfo",
    "directoryinfo",
    "DirectoryInfo",
    "ipaddress",
    "IPAddress",
    "dateonly",
    "DateOnly",
    "timeonly",
    "TimeOnly"
  ];

  public static async Task Should_keep_end_of_options_after_option_description()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run --flag|desc -- {*args}");

    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher flagOptionMatcher = compiledRoute.OptionMatchers[0];
    flagOptionMatcher.MatchPattern.ShouldBe("--flag");
    flagOptionMatcher.Description.ShouldBe("desc");
    flagOptionMatcher.ExpectsValue.ShouldBeFalse();
    flagOptionMatcher.ParameterName.ShouldBe("flag");

    await Task.CompletedTask;
  }

  public static async Task Should_keep_multi_word_description_and_end_of_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run --flag|hello world -- {*args}");

    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");

    OptionMatcher flagOptionMatcher = compiledRoute.OptionMatchers.Single();
    flagOptionMatcher.Description.ShouldBe("hello world");
    flagOptionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_preserve_inline_descriptions_and_prefer_the_options_own_text()
  {
    CompiledRoute compiledRoute = PatternParser.Parse(
      "run {name|Name: first,  last.} --input {file|Input: a/b.txt} --mode|Pick: fast,  slow! {mode|Ignored}");

    ParameterMatcher nameParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    nameParameterMatcher.Description.ShouldBe("Name: first,  last.");
    compiledRoute.OptionMatchers[0].Description.ShouldBe("Input: a/b.txt");
    compiledRoute.OptionMatchers[1].Description.ShouldBe("Pick: fast,  slow!");

    await Task.CompletedTask;
  }

  public static async Task Should_not_swallow_end_of_options_into_option_description()
  {
    bool parsed = PatternParser.TryParse
    (
      "cmd --opt | a -- b {x}",
      out CompiledRoute? compiledRoute,
      out IReadOnlyList<ParseError>? parseErrors,
      out IReadOnlyList<SemanticError>? semanticErrors
    );

    parsed.ShouldBeFalse();
    compiledRoute.ShouldBeNull();
    parseErrors.ShouldBeNull();
    semanticErrors.ShouldNotBeNull();
    semanticErrors.ShouldContain(semanticError => semanticError is InvalidEndOfOptionsSeparatorError);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_hyphenated_parameter_names()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {my-param}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    InvalidIdentifierError invalidIdentifierError = patternException.ParseErrors.OfType<InvalidIdentifierError>().Single();
    invalidIdentifierError.InvalidIdentifier.ShouldBe("my-param");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_hyphenated_option_value_parameter_names()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run --opt {my-param}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.OfType<InvalidIdentifierError>().Single().InvalidIdentifier.ShouldBe("my-param");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_hyphenated_option_names()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run --my-param {file}");

    compiledRoute.OptionMatchers.Count.ShouldBe(1);
    OptionMatcher optionMatcher = compiledRoute.OptionMatchers[0];
    optionMatcher.MatchPattern.ShouldBe("--my-param");
    optionMatcher.ExpectsValue.ShouldBeTrue();
    optionMatcher.ParameterName.ShouldBe("file");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_identifier_shaped_parameter_names()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run {_ok} {name_2}");

    ParameterMatcher firstParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    ParameterMatcher secondParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    firstParameterMatcher.Name.ShouldBe("_ok");
    secondParameterMatcher.Name.ShouldBe("name_2");

    await Task.CompletedTask;
  }

  public static async Task Should_list_every_built_in_type_on_invalid_constraint()
  {
    foreach (string typeName in BuiltInTypes)
    {
      Should.NotThrow(() => PatternParser.Parse($"use {{value:{typeName}}}"));
    }

    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("use {value:not-a-type}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    InvalidTypeConstraintError invalidTypeConstraintError = patternException.ParseErrors.OfType<InvalidTypeConstraintError>().Single();
    string message = invalidTypeConstraintError.ToString();
    const string Marker = "Built-in types: ";
    int start = message.IndexOf(Marker, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0);
    string remainder = message[(start + Marker.Length)..];
    int end = remainder.IndexOf('.', StringComparison.Ordinal);
    end.ShouldBeGreaterThan(0);
    string[] listed = remainder[..end].Split(", ");
    listed.ShouldBe(BuiltInTypes);

    await Task.CompletedTask;
  }
}

}
