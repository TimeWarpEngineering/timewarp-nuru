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
    CompletionSourceRegistry registry = new();
    TestCompletionSource source = new("test-source");

    registry.RegisterForParameter("env", source);
    ICompletionSource? retrieved = registry.GetSourceForParameter("env");

    retrieved.ShouldNotBeNull();
    retrieved.ShouldBe(source);

    await Task.CompletedTask;
  }

  public static async Task Should_register_and_retrieve_by_type()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource source = new("enum-source");

    registry.RegisterForType(typeof(TestEnum), source);
    ICompletionSource? retrieved = registry.GetSourceForType(typeof(TestEnum));

    retrieved.ShouldNotBeNull();
    retrieved.ShouldBe(source);

    await Task.CompletedTask;
  }

  public static async Task Should_overwrite_existing_parameter_registration()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource source1 = new("source1");
    TestCompletionSource source2 = new("source2");

    registry.RegisterForParameter("env", source1);
    registry.RegisterForParameter("env", source2);
    ICompletionSource? retrieved = registry.GetSourceForParameter("env");

    retrieved.ShouldBe(source2);

    await Task.CompletedTask;
  }

  public static async Task Should_overwrite_existing_type_registration()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource source1 = new("source1");
    TestCompletionSource source2 = new("source2");

    registry.RegisterForType(typeof(TestEnum), source1);
    registry.RegisterForType(typeof(TestEnum), source2);
    ICompletionSource? retrieved = registry.GetSourceForType(typeof(TestEnum));

    retrieved.ShouldBe(source2);

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_unregistered_parameter_name()
  {
    CompletionSourceRegistry registry = new();

    ICompletionSource? retrieved = registry.GetSourceForParameter("unknown");

    retrieved.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_return_null_for_unregistered_type()
  {
    CompletionSourceRegistry registry = new();

    ICompletionSource? retrieved = registry.GetSourceForType(typeof(TestEnum));

    retrieved.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_parameter_name_on_register()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource source = new("test");

    Should.Throw<ArgumentNullException>(() =>
      registry.RegisterForParameter(null!, source));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_parameter_name_on_get()
  {
    CompletionSourceRegistry registry = new();

    Should.Throw<ArgumentNullException>(() =>
      registry.GetSourceForParameter(null!));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_type_on_register()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource source = new("test");

    Should.Throw<ArgumentNullException>(() =>
      registry.RegisterForType(null!, source));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_type_on_get()
  {
    CompletionSourceRegistry registry = new();

    Should.Throw<ArgumentNullException>(() =>
      registry.GetSourceForType(null!));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_source_on_register_parameter()
  {
    CompletionSourceRegistry registry = new();

    Should.Throw<ArgumentNullException>(() =>
      registry.RegisterForParameter("env", null!));

    await Task.CompletedTask;
  }

  public static async Task Should_throw_ArgumentNullException_for_null_source_on_register_type()
  {
    CompletionSourceRegistry registry = new();

    Should.Throw<ArgumentNullException>(() =>
      registry.RegisterForType(typeof(TestEnum), null!));

    await Task.CompletedTask;
  }

  public static async Task Should_handle_multiple_independent_registrations()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource envSource = new("env-source");
    TestCompletionSource tagSource = new("tag-source");
    TestCompletionSource enumSource = new("enum-source");
    TestCompletionSource stringSource = new("string-source");

    registry.RegisterForParameter("env", envSource);
    registry.RegisterForParameter("tag", tagSource);
    registry.RegisterForType(typeof(TestEnum), enumSource);
    registry.RegisterForType(typeof(string), stringSource);

    registry.GetSourceForParameter("env").ShouldBe(envSource);
    registry.GetSourceForParameter("tag").ShouldBe(tagSource);
    registry.GetSourceForType(typeof(TestEnum)).ShouldBe(enumSource);
    registry.GetSourceForType(typeof(string)).ShouldBe(stringSource);

    await Task.CompletedTask;
  }

  public static async Task Should_not_cross_contaminate_parameter_and_type_registrations()
  {
    CompletionSourceRegistry registry = new();
    TestCompletionSource paramSource = new("param-source");
    TestCompletionSource typeSource = new("type-source");

    registry.RegisterForParameter("env", paramSource);
    registry.RegisterForType(typeof(string), typeSource);

    ICompletionSource? byParam = registry.GetSourceForParameter("env");
    ICompletionSource? byType = registry.GetSourceForType(typeof(string));

    byParam.ShouldBe(paramSource);
    byType.ShouldBe(typeSource);
    byParam.ShouldNotBe(typeSource);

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
