#region Purpose
// Continue an app route without an explicit Done() call.
#endregion

#region Design
// Only app endpoints can build the app or map another top-level route directly.
// Group endpoints return to their own group through Done().
#endregion

namespace TimeWarp.Nuru;

public static partial class NuruAppBuilderExtensions
{
  public static EndpointBuilder<NuruAppBuilder> Map(this EndpointBuilder<NuruAppBuilder> endpointBuilder, string pattern)
  {
    ArgumentNullException.ThrowIfNull(endpointBuilder);
    return endpointBuilder.Builder.Map(pattern);
  }

  public static NuruApp Build(this EndpointBuilder<NuruAppBuilder> endpointBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointBuilder);
    return endpointBuilder.Builder.Build();
  }
}
