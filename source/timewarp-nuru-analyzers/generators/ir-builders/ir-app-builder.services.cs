#region Purpose
// Behavior, service, telemetry and feature-toggle DSL methods of IrAppBuilder (partial).
#endregion

#region Design
// - UseTerminal is a no-op because the terminal is runtime only.
// - SetConfigureServicesBody is used when UseMicrosoftDependencyInjection is enabled, so the user's delegate
//   runs at runtime.
// - AddExtensionMethodCall feeds NURU052 warnings about service registrations the generator cannot analyze.
// - UseDirectInvoke opts the app out of mediator dispatch: nested handlers are constructed and invoked
//   directly.
// - UseVerbatimRendererOutput writes renderer text with Write, so no newline is added.
#endregion

namespace TimeWarp.Nuru.Generators;

public partial class IrAppBuilder<TSelf> : IIrAppBuilder where TSelf : IrAppBuilder<TSelf>
{
  public TSelf AddBehavior(BehaviorDefinition behavior)
  {
    Behaviors.Add(behavior);
    return (TSelf)this;
  }

  public TSelf AddService(ServiceDefinition service)
  {
    Services.Add(service);
    return (TSelf)this;
  }

  public TSelf AddExtensionMethodCall(ExtensionMethodCall extensionMethod)
  {
    ExtensionMethods.Add(extensionMethod);
    return (TSelf)this;
  }

  public TSelf UseTerminal()
  {
    return (TSelf)this;
  }

  public TSelf UseTelemetry()
  {
    TelemetryEnabled = true;
    TelemetryOptions = TelemetryModel.Default;
    return (TSelf)this;
  }

  public TSelf UseTelemetry(TelemetryModel telemetryOptions)
  {
    TelemetryEnabled = true;
    TelemetryOptions = telemetryOptions;
    return (TSelf)this;
  }

  public TSelf EnableCompletion()
  {
    CompletionEnabled = true;
    return (TSelf)this;
  }

  public TSelf UseMicrosoftDependencyInjection()
  {
    MicrosoftDependencyInjectionEnabled = true;
    return (TSelf)this;
  }

  public TSelf UseDirectInvoke()
  {
    DirectInvokeEnabled = true;
    return (TSelf)this;
  }

  public TSelf UseVerbatimRendererOutput()
  {
    VerbatimRendererOutputEnabled = true;
    return (TSelf)this;
  }

  public TSelf UseProblemRendererForErrors()
  {
    ProblemRendererForErrorsEnabled = true;
    return (TSelf)this;
  }

  public TSelf SetConfigureServicesBody(string lambdaBody)
  {
    ConfigureServicesBody = lambdaBody;
    return (TSelf)this;
  }

  public TSelf AddTypeConverter(CustomConverterDefinition converter)
  {
    CustomConverters.Add(converter);
    return (TSelf)this;
  }
}
