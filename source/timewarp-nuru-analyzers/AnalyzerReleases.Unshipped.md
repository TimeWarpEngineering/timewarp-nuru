; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NURU_P001 | RoutePattern.Syntax | Error | Invalid parameter syntax
NURU_P002 | RoutePattern.Syntax | Error | Unbalanced braces in route pattern
NURU_P004 | RoutePattern.Syntax | Error | Invalid type constraint
NURU_P005 | RoutePattern.Syntax | Error | Invalid character in route pattern
NURU_P006 | RoutePattern.Syntax | Error | Unexpected token in route pattern
NURU_P007 | RoutePattern.Syntax | Error | Null route pattern
NURU_P008 | RoutePattern.Syntax | Error | Invalid identifier in route pattern
NURU_P009 | RoutePattern.Syntax | Error | Invalid parameter modifier combination
NURU_P010 | RoutePattern.Syntax | Error | Adjacent parameters in route pattern
NURU_S001 | RoutePattern.Semantic | Error | Duplicate parameter names in route
NURU_S002 | RoutePattern.Semantic | Error | Conflicting optional parameters
NURU_S003 | RoutePattern.Semantic | Error | Catch-all parameter not at end of route
NURU_S004 | RoutePattern.Semantic | Error | Mixed catch-all with optional parameters
NURU_S005 | RoutePattern.Semantic | Error | Option with duplicate alias
NURU_S006 | RoutePattern.Semantic | Error | Optional parameter before required parameter
NURU_S007 | RoutePattern.Semantic | Error | Invalid end-of-options separator
NURU_S008 | RoutePattern.Semantic | Error | Options after end-of-options separator
NURU_S009 | RoutePattern.Semantic | Error | Unresolved type converter type
NURU_S010 | RoutePattern.Semantic | Error | Unknown type constraint
NURU_S011 | RoutePattern.Semantic | Error | Raw catch-all is not alone
NURU_A001 | Endpoints | Error | Multi-word route pattern requires [NuruRouteGroup]
NURU_A002 | Endpoints | Error | Multiple parameters require explicit Order
NURU_A003 | Endpoints | Warning | DiscoverEndpoints() pulls in endpoints meant for other apps
NURU_A004 | Endpoints | Error | IsRepeated requires a collection
NURU_A005 | Endpoints | Error | Parameter Name is not an identifier
NURU_H001 | Handler.Validation | Error | Instance method handler not supported
NURU_H002 | Handler.Validation | Error | Closure detected in handler
NURU_H003 | Handler.Validation | Error | Unsupported handler expression
NURU_H004 | Handler.Validation | Error | Handler not accessible from generated code
NURU_H005 | Handler.Validation | Error | Handler parameter name doesn't match route segment
NURU_H006 | Handler.Validation | Error | Discard parameter not supported in handler
NURU_H007 | Handler.Validation | Warning | ILogger<T> injected without logging configuration
NURU_H008 | Handler.Validation | Warning | No handler visible for operation
NURU_H009 | Handler.Validation | Error | Endpoint type has no callable constructor
NURU_H010 | Handler.Validation | Warning | Route result has no JSON registration
NURU_I001 | Interception | Warning | Entry point call is not intercepted
NURU_I002 | Interception | Warning | Top-level RunAsync() result is discarded
NURU_D001 | Nuru.Builder | Error | Unreadable builder argument
NURU_T001 | Telemetry | Warning | UseTelemetry option value is not a compile-time constant
NURU_T002 | Telemetry | Warning | UseTelemetry configure argument is not a lambda
NURU_R001 | RoutePattern.Overlap | Error | Overlapping routes with different type constraints
NURU_R002 | RoutePattern.Overlap | Error | Duplicate route pattern
NURU_R003 | RoutePattern.Overlap | Error | Unreachable route
NURU_R004 | RoutePattern.Overlap | Error | REPL AutoStartWhenEmpty conflicts with default route
NURU_R005 | RoutePattern.Overlap | Error | Option long form json-args is reserved
NURU_R006 | RoutePattern.Overlap | Warning | Built-in REPL command hides a route
NURU050 | Service.Validation | Error | Handler requires unregistered service
NURU051 | Service.Validation | Error | Service has constructor dependencies  
NURU052 | Service.Validation | Warning | Nuru did not instantiate anything this AddX registered
NURU053 | Service.Validation | Error | Factory or instance registration not supported
NURU054 | Service.Validation | Error | Internal type not accessible
NURU055 | Service.Validation | Error | Circular dependency detected
NURU056 | Service.Validation | Warning | Singleton depends on Transient service