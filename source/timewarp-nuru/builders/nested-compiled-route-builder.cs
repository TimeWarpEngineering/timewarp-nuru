#region Purpose
// Nested variant of CompiledRouteBuilder that returns to its parent builder inside a fluent chain.
#endregion

#region Design
// Wraps a CompiledRouteBuilder so a route can be configured inline in a fluent chain: Done()
// builds the CompiledRoute, hands it to the parent-supplied OnBuild callback, and returns the
// parent. The constructor is internal: only the parent builder creates it, supplying OnBuild.
// NuruGenerator lists this type among its DSL receivers, but its WithLiteral, WithParameter,
// WithOption, WithCatchAll and WithMessageType methods have no dispatch case in the interpreter.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): NuruAppBuilder.Map(Func<NestedCompiledRouteBuilder<...>, ...>) is a
//     stub "extracted at compile time", but DispatchMap requires a string pattern and throws
//     otherwise, and the interpreter has no case for WithLiteral/WithParameter/WithOption. Does
//     this nested-builder route configuration work with the generator at all, or is it dead API?
#endregion

namespace TimeWarp.Nuru;

public sealed class NestedCompiledRouteBuilder<TParent> : INestedBuilder<TParent>
  where TParent : class
{
  private readonly CompiledRouteBuilder InnerCompiledRouteBuilder = new();
  private readonly TParent Parent;
  private readonly Action<CompiledRoute> OnBuild;

  internal NestedCompiledRouteBuilder(TParent parent, Action<CompiledRoute> onBuild)
  {
    Parent = parent;
    OnBuild = onBuild;
  }

  public NestedCompiledRouteBuilder<TParent> WithLiteral(string value)
  {
    InnerCompiledRouteBuilder.WithLiteral(value);
    return this;
  }

  public NestedCompiledRouteBuilder<TParent> WithParameter(
    string name,
    string? type = null,
    string? description = null,
    bool isOptional = false)
  {
    InnerCompiledRouteBuilder.WithParameter(name, type, description, isOptional);
    return this;
  }

  public NestedCompiledRouteBuilder<TParent> WithOption(
    string longForm,
    string? shortForm = null,
    string? parameterName = null,
    bool expectsValue = false,
    string? parameterType = null,
    bool parameterIsOptional = false,
    string? description = null,
    bool isOptionalFlag = false,
    bool isRepeated = false)
  {
    InnerCompiledRouteBuilder.WithOption(longForm, shortForm, parameterName, expectsValue, parameterType, parameterIsOptional, description, isOptionalFlag, isRepeated);
    return this;
  }

  public NestedCompiledRouteBuilder<TParent> WithCatchAll(
    string name,
    string? type = null,
    string? description = null)
  {
    InnerCompiledRouteBuilder.WithCatchAll(name, type, description);
    return this;
  }

  public NestedCompiledRouteBuilder<TParent> WithMessageType(MessageType messageType)
  {
    InnerCompiledRouteBuilder.WithMessageType(messageType);
    return this;
  }

  public TParent Done()
  {
    CompiledRoute compiledRoute = InnerCompiledRouteBuilder.Build();
    OnBuild(compiledRoute);
    return Parent;
  }
}
