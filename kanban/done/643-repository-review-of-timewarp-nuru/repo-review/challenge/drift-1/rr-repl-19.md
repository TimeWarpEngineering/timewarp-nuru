# RR-repl-19 by grok-4.7 (reviewer-grok)

RR-repl-19 Revise
`using-repl-mode.md:182` sets `HistoryFilePath = "~/.myapp_history"`. `GetHistoryFilePath` returns that string unchanged (`repl-history.cs:183-186`). `Save` passes `Path.GetDirectoryName` to `EnsureOwnerOnlyDirectory` (`repl-history.cs:135-138`). The relative path creates a directory named `~` in the current directory and writes `.myapp_history` there.

`repl-key-bindings.md:63` is the Default profile sentence "work across all platforms". Lines 77-82 list Alt+`<`, Alt+`>`, and Alt+= on that Default table. The Emacs note at line 109 says arrow keys also work for navigation. `emacs-key-binding-profile.cs:10` omits plain arrows on purpose. That profile binds Shift and Ctrl+Shift arrows for selection at lines 94-97.

Both profiles bind history-start, history-end, and possible-completions as `(OemComma, Alt|Shift)`, `(OemPeriod, Alt|Shift)`, and `(Oem7, Alt)` (`default-key-binding-profile.cs:31`, `:53-54`; `emacs-key-binding-profile.cs:32`, `:46-47`). The catalog maps `Oem7` to apostrophe and `OemPlus` to `=` (`key-binding-catalog.cs:44`, `:51`). The checked Linux result for these tuples is that Alt+punctuation arrives with no `ConsoleKey` and is inserted as text. The Default "all platforms" sentence and the three Alt rows disagree with the bound keys and with that result. The Emacs navigation sentence disagrees with the profile on its own.

Following the guide is a produced trigger. History lands beside the process, and the listed chords do not perform the listed actions. Edit the documents: use a path with no tilde, remove the Emacs navigation-arrow sentence, and make the Default Alt rows name the chords the code delivers. Generate the key-binding page from the binding table so the page stays aligned. The arrow sentence is independent of the Linux binding change.

Corrected claim: The tilde example stores history in a directory named `~` under the current directory. The Emacs page says plain arrows navigate, while that profile binds only Shift and Ctrl+Shift arrows, and those select text. The "all platforms" sentence and the Alt+`<`, Alt+`>`, and Alt+= rows belong to the Default table. Those rows name `=` where the binding is `Oem7` (apostrophe in the catalog), and on Linux the Alt+punctuation tuples are inserted as text. Correct the guide and the Default and Emacs sections in the documents.

ORACLE_RESULT: Done

Status: complete
