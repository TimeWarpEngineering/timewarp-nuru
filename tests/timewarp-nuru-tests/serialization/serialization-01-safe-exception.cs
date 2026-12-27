#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Verify that concrete exception metadata uses the safe diagnostic format.
#endregion

using System.Text.Json;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Serialization
{
  [TestTag("Serialization")]
  public class SafeExceptionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SafeExceptionTests>();

    public static Task Should_serialize_a_derived_exception_with_its_generated_type_info()
    {
      InvalidOperationException invalidOperationException = new("outer", new ArgumentException("inner"));
      JsonElement result = JsonSerializer.SerializeToElement(invalidOperationException, NuruJsonSerializerContext.Default.InvalidOperationException);

      result.GetProperty("type").GetString().ShouldBe(nameof(InvalidOperationException));
      result.GetProperty("message").GetString().ShouldBe("outer");
      result.GetProperty("innerException").GetProperty("type").GetString().ShouldBe(nameof(ArgumentException));
      result.TryGetProperty("targetSite", out _).ShouldBeFalse();
      return Task.CompletedTask;
    }
  }
}
