#region Purpose
// Behavior, service, telemetry and feature-toggle DSL methods of IrAppBuilder (partial).
#endregion

#region Design
// - UseTerminal is a no-op because the terminal is runtime only.
// - AddConfigureServicesBody is used when UseMicrosoftDependencyInjection is enabled, so the user's delegate
//   runs at runtime.
// - AddExtensionMethodCall feeds NURU052 warnings about service registrations the generator cannot analyze.
// - UseDirectInvoke opts the app out of mediator dispatch: nested handlers are constructed and invoked
//   directly.
// - UseVerbatimRendererOutput writes renderer text with Write, so no newline is added.
#endregion

namespace TimeWarp.Nuru.Generators;

public partial class IrAppBuilder<TSelf> : IIrAppBuilder where TSelf : IrAppBuilder<TSelf>
{
  public TSelf AddBehavior(BehaviorDefinition behaviorDefinition)
  {
    Behaviors.Add(behaviorDefinition);
    return (TSelf)this;
  }

  public TSelf AddService(ServiceDefinition serviceDefinition)
  {
    Services.Add(serviceDefinition);
    return (TSelf)this;
  }

  public TSelf AddExtensionMethodCall(ExtensionMethodCall extensionMethodCall)
  {
    ExtensionMethods.Add(extensionMethodCall);
    return (TSelf)this;
  }

  public TSelf UseTerminal()
  {
    return (TSelf)this;
  }

  public TSelf UseTelemetry()
  {
    TelemetryEnabled = true;
    OptionsTelemetryModel = TelemetryModel.DefaultTelemetryModel;
    return (TSelf)this;
  }

  public TSelf UseTelemetry(TelemetryModel optionsTelemetryModel)
  {
    TelemetryEnabled = true;
    OptionsTelemetryModel = optionsTelemetryModel;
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

  public TSelf AddConfigureServicesBody(string lambdaBody)
  {
    ConfigureServicesBodies.Add(lambdaBody);
    return (TSelf)this;
  }

  public TSelf AddTypeConverter(CustomConverterDefinition customConverterDefinition)
  {
    CustomConverters.Add(customConverterDefinition);
    return (TSelf)this;
  }
}
