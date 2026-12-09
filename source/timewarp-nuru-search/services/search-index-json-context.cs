#region Purpose
// Source-generated JSON context so the search tool stays AOT-compatible when storing endpoint JSON.
#endregion

#region Design
// Used for the endpoints.endpoint_json column. The search tool is AOT-compatible, so reflection-based
// JsonSerializer overloads must not be used. Default naming (PascalCase, unindented) is deliberate: it
// matches what the earlier reflection-based serializer wrote, so rows in an existing ~/.nuru/index.db
// stay readable.
#endregion

namespace TimeWarp.Nuru.Search.Services;

[JsonSerializable(typeof(EndpointCapability))]
internal sealed partial class SearchIndexJsonContext : JsonSerializerContext;
