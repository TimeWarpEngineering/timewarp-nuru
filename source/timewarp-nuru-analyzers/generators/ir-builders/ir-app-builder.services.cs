#region Purpose
// Behavior, service, telemetry and feature-toggle DSL methods of IrAppBuilder (partial).
#endregion

#region Design
// - AddConfigureServicesBody is used when UseMicrosoftDependencyInjection is enabled, so the user's delegate
//   runs at runtime.
// - AddExtensionMethodCall feeds NURU052 warnings about service registrations the generator cannot analyze.
// - UseDirectInvoke opts the app out of mediator dispatch: nested handlers are constructed and invoked
//   directly.
// - UseVerbatimRendererOutput writes renderer text with Write, so no newline is added.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed partial class IrAppBuilder : IrRouteSource
{
  public void AddBehavior(BehaviorDefinition behaviorDefinition)
  {
    Behaviors.Add(behaviorDefinition);
  }

  public void AddService(ServiceDefinition serviceDefinition)
  {
    Services.Add(serviceDefinition);
  }

  public void AddExtensionMethodCall(ExtensionMethodCall extensionMethodCall)
  {
    ExtensionMethods.Add(extensionMethodCall);
  }

  public void UseTelemetry()
  {
    TelemetryEnabled = true;
    OptionsTelemetryModel = TelemetryModel.DefaultTelemetryModel;
  }

  public void UseTelemetry(TelemetryModel optionsTelemetryModel)
  {
    TelemetryEnabled = true;
    OptionsTelemetryModel = optionsTelemetryModel;
  }

  public void EnableCompletion()
  {
    CompletionEnabled = true;
  }

  public void UseMicrosoftDependencyInjection()
  {
    MicrosoftDependencyInjectionEnabled = true;
  }

  public void UseDirectInvoke()
  {
    DirectInvokeEnabled = true;
  }

  public void UseVerbatimRendererOutput()
  {
    VerbatimRendererOutputEnabled = true;
  }

  public void UseProblemRendererForErrors()
  {
    ProblemRendererForErrorsEnabled = true;
  }

  public void AddConfigureServicesBody(string lambdaBody)
  {
    ConfigureServicesBodies.Add(lambdaBody);
  }

  public void AddTypeConverter(CustomConverterDefinition customConverterDefinition)
  {
    CustomConverters.Add(customConverterDefinition);
  }
}
