# RR-surface-02 by grok-4.7 (reviewer-grok)

RR-surface-02 Revise
`handler-validator.cs:169-175` reports NURU_H001 for every non-static method group. A local function is static only when the source says `static`. Roslyn 5.12's `LocalFunctionSymbol` always ORs `DeclarationModifiers.Private` into its modifiers and reports that through `DeclaredAccessibility`, so a static local function takes the next branch (`:176-181`) and gets NURU_H004, a warning. H001's message and description (`diagnostic-descriptors.handler.cs:29`, `:33`) and the descriptor Design (`:11`) tell the author to use a local function. H003 says the same (`:47`, `:51`). H004's text says generation will be skipped and the delegate invoker will run. No generator code reads H004. `ExtractFromMethodGroup` stores the method as a type member, and `EmitMethodInvocation` (`handler-invoker-emitter.command.cs:356-376`) emits `ContainingType.MethodName`. A local function is not that member. The guide example (`aot-compilation.md:180` and `:186`) is two non-static local functions, `Add` and `Greet`.
The claim that adding `static` makes the analyzer silent is false. It warns, and the generated call still does not compile.
Corrected claim: Violation. A non-static local function gets NURU_H001, whose text recommends a local function. A static one gets NURU_H004 and is still emitted as a type member, so the generated code does not compile. The guide example is two non-static local functions. Fix: reject `MethodKind.LocalFunction` with text that does not recommend one, take "local function" out of the H001 and H003 messages and the descriptor Design, and change the example to a lambda or a static class method.


Status: complete
