# RR-repl-03 by grok-4.7 (reviewer-grok)

RR-repl-03 Revise
Independence: same model, fresh context. The round-1 corrected claim was checked against current master and against `KeyParser.ParseFromSingleChar` in dotnet/runtime.
Idle Ctrl+C matches the session Design at `repl-session.cs:24-25`. `OnCancelKeyPress` (`:361-380`) sets `Cancel`, cancels a running command, and writes a newline. It does not clear the buffer. `TreatControlCAsInput` is only a pass-through on `NuruCallTerminal`; the reader never sets it. `CopyOrCancelLine` therefore does not run for the signal. That half of the original finding is the Design working.
Ctrl+Z is different. All four profiles bind `(ConsoleKey.Z, Control)` to `HandleUndoAsync`, and the Emacs Design (`emacs-key-binding-profile.cs:11`) says that chord undoes. `Console.ReadKey` on Unix leaves `ISIG` on. Nothing in the session handles `SIGTSTP`, so the kernel stops the process and `ReadKey` never returns `(Z, Control)`.
The round-1 remedy, "on Unix, do not bind Ctrl+Z," leaves that signal in place. The process still stops. The profile Design already chose Undo for this chord.
Corrected claim: Violation. Idle Ctrl+C keeps the line on purpose. Ctrl+Z never reaches Undo, because `SIGTSTP` suspends the process first. Fix: ignore `SIGTSTP` while the session runs so the existing `(Z, Control)` binding runs. Leave the idle Ctrl+C behavior as the session Design states it.


Status: complete
