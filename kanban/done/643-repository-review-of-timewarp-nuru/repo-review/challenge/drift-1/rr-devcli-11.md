# RR-devcli-11 by grok-4.7 (reviewer-grok)

RR-devcli-11 Revise
The Design (`dev-doctor-dotnet-checks.cs:11-14`) says Linux needs `clang` on `PATH` and `zlib.h` in a system include folder. The check fails unless both are present (`:124-147`). ILCompiler 11.0.1 `Microsoft.NETCore.Native.Unix.targets` defaults the linker to `clang`, sets the alternative to `gcc` (`:18-19`), and switches when the `clang` probe fails and the `gcc` probe succeeds (`:339-351`). System `z` is linked only when `IlcFrameworkNativePath` has no `libz.a` (`:37`, `:244`). `microsoft.netcore.app.runtime.nativeaot.linux-x64` 11.0.1 ships that `libz.a`. The SDK pack list for native AOT is `Microsoft.NETCore.App.Runtime.NativeAOT.**RID**`. This machine has `/usr/bin/clang`, `/usr/bin/gcc`, and `/usr/include/zlib.h`, so the "gcc and no clang" setup was not run. The finding already marks that trigger constructed. No org machine without `clang` is named.
Corrected claim: Not a Violation. The doctor implements the Design it states. That Design is stricter than ILCompiler 11.0.1, which can link with `gcc` and the NativeAOT pack's `libz.a`. Accepting `gcc` and dropping the zlib header check is a decision to change the Design. The trigger stays constructed.

Status: complete
