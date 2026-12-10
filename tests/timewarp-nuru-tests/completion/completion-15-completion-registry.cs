#!/usr/bin/env -S dotnet --

#region Purpose
// Pins CompletionSourceRegistry registration and lookup of completion sources by parameter name and type.
#endregion

#region Design
// - Registering a second source for the same key overwrites the first; lookup returns the later registration.
// - A source registered for parameter "env" and one for type string are separate; lookup by parameter returns only the
//   parameter source.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Completion.Registry
{

[TestTag("Completion")]
public class CompletionRegistryTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CompletionRegistryTests>();

  public static async Task Should_register_and_retrieve_by_parameter_name()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource testCompletionSource = new("test-source");

    completionSourceRegistry.RegisterForParameter("env", testCompletionSource);
    ICompletionSource? retrievedCompletionSource = completionSourceRegistry.GetSourceForParameter("env");

    retrievedCompletionSource.ShouldNotBeNull();
    retrievedCompletionSource.ShouldBe(testCompletionSource);

    await Task.CompletedTask;
  }

  public static async Task Should_register_and_retrieve_by_type()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource testCompletionSource = new("enum-source");

    completionSourceRegistry.RegisterForType(typeof(TestEnum), testCompletionSource);
    ICompletionSource? retrievedCompletionSource = completionSourceRegistry.GetSourceForType(typeof(TestEnum));

    retrievedCompletionSource.ShouldNotBeNull();
    retrievedCompletionSource.ShouldBe(testCompletionSource);

    await Task.CompletedTask;
  }

  public static async Task Should_overwrite_existing_parameter_registration()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource source1TestCompletionSource = new("source1");
    TestCompletionSource source2TestCompletionSource = new("source2");

    completionSourceRegistry.RegisterForParameter("env", source1TestCompletionSource);
    completionSourceRegistry.RegisterForParameter("env", source2TestCompletionSource);
    ICompletionSource? retrievedCompletionSource = completionSourceRegistry.GetSourceForParameter("env");

    retrievedCompletionSource.ShouldBe(source2TestCompletionSource);

    await Task.CompletedTask;
  }

  public static async Task Should_overwrite_existing_type_registration()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource source1TestCompletionSource = new("source1");
    TestCompletionSource source2TestCompletionSource = new("source2");

    completionSourceRegistry.RegisterForType(typeof(TestEnum), source1TestCompletionSource);
    completionSourceRegistry.RegisterForType(typeof(TestEnum), source2TestCompletionSource);
    ICompletionSource? retrievedCompletionSource = completionSourceRegistry.GetSourceForType(typeof(TestEnum));

    retrievedCompletionSource.ShouldBe(source2TestCompletionSource);

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_unregistered_parameter_name()
  {
    CompletionSourceRegistry completionSourceRegistry = new();

    ICompletionSource? retrievedCompletionSource = completionSourceRegistry.GetSourceForParameter("unknown");

    retrievedCompletionSource.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_unregistered_type()
  {
    CompletionSourceRegistry completionSourceRegistry = new();

    ICompletionSource? retrievedCompletionSource = completionSourceRegistry.GetSourceForType(typeof(TestEnum));

    retrievedCompletionSource.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_parameter_name_on_register()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource testCompletionSource = new("test");

    Should.Throw<ArgumentNullException>(() =>
      completionSourceRegistry.RegisterForParameter(null!, testCompletionSource));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_parameter_name_on_get()
  {
    CompletionSourceRegistry completionSourceRegistry = new();

    Should.Throw<ArgumentNullException>(() =>
      completionSourceRegistry.GetSourceForParameter(null!));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_type_on_register()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource testCompletionSource = new("test");

    Should.Throw<ArgumentNullException>(() =>
      completionSourceRegistry.RegisterForType(null!, testCompletionSource));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_type_on_get()
  {
    CompletionSourceRegistry completionSourceRegistry = new();

    Should.Throw<ArgumentNullException>(() =>
      completionSourceRegistry.GetSourceForType(null!));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_source_on_register_parameter()
  {
    CompletionSourceRegistry completionSourceRegistry = new();

    Should.Throw<ArgumentNullException>(() =>
      completionSourceRegistry.RegisterForParameter("env", null!));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_source_on_register_type()
  {
    CompletionSourceRegistry completionSourceRegistry = new();

    Should.Throw<ArgumentNullException>(() =>
      completionSourceRegistry.RegisterForType(typeof(TestEnum), null!));

    await Task.CompletedTask;
  }

  public static async Task Should_handle_multiple_independent_registrations()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource envTestCompletionSource = new("env-source");
    TestCompletionSource tagTestCompletionSource = new("tag-source");
    TestCompletionSource enumTestCompletionSource = new("enum-source");
    TestCompletionSource stringTestCompletionSource = new("string-source");

    completionSourceRegistry.RegisterForParameter("env", envTestCompletionSource);
    completionSourceRegistry.RegisterForParameter("tag", tagTestCompletionSource);
    completionSourceRegistry.RegisterForType(typeof(TestEnum), enumTestCompletionSource);
    completionSourceRegistry.RegisterForType(typeof(string), stringTestCompletionSource);

    completionSourceRegistry.GetSourceForParameter("env").ShouldBe(envTestCompletionSource);
    completionSourceRegistry.GetSourceForParameter("tag").ShouldBe(tagTestCompletionSource);
    completionSourceRegistry.GetSourceForType(typeof(TestEnum)).ShouldBe(enumTestCompletionSource);
    completionSourceRegistry.GetSourceForType(typeof(string)).ShouldBe(stringTestCompletionSource);

    await Task.CompletedTask;
  }

  public static async Task Should_not_cross_contaminate_parameter_and_type_registrations()
  {
    CompletionSourceRegistry completionSourceRegistry = new();
    TestCompletionSource paramTestCompletionSource = new("param-source");
    TestCompletionSource typeTestCompletionSource = new("type-source");

    completionSourceRegistry.RegisterForParameter("env", paramTestCompletionSource);
    completionSourceRegistry.RegisterForType(typeof(string), typeTestCompletionSource);

    ICompletionSource? byParamCompletionSource = completionSourceRegistry.GetSourceForParameter("env");
    ICompletionSource? byTypeCompletionSource = completionSourceRegistry.GetSourceForType(typeof(string));

    byParamCompletionSource.ShouldBe(paramTestCompletionSource);
    byTypeCompletionSource.ShouldBe(typeTestCompletionSource);
    byParamCompletionSource.ShouldNotBe(typeTestCompletionSource);

    await Task.CompletedTask;
  }
}

enum TestEnum
{
  Value1,
  Value2,
  Value3
}

sealed class TestCompletionSource(string id) : ICompletionSource
{
  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext)
  {
    yield return new CompletionCandidate(
      Value: "test-value",
      Description: $"From {id}",
      CompletionType: CompletionType.Parameter
    );
  }

  public override string ToString() => $"TestCompletionSource({id})";
}

}
