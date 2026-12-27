# REPL Key Bindings

Customizable key binding profiles for the interactive REPL, allowing users to choose their preferred editing style.

## Overview

TimeWarp.Nuru REPL supports multiple key binding profiles to match your muscle memory from other editors and shells:

- **Default**: Standard readline-style bindings (arrows, Home/End, Ctrl combinations)
- **Emacs**: GNU Readline/Bash-style bindings (Ctrl+A/E, Ctrl+F/B, Alt+F/B)
- **Vi**: Vi-inspired bindings for insert mode (Ctrl+W, Ctrl+U, Ctrl+K)
- **VSCode**: Visual Studio Code-style bindings (Ctrl+Arrow for word movement)

**Key Benefits:**
- **User Choice**: Pick familiar key bindings from your preferred editor
- **Backward Compatible**: Default profile preserves existing behavior
- **Extensible**: Create custom profiles based on built-in ones

## Quick Start

### Using Default Profile

The default profile is used automatically - no configuration needed:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("greet {name}")
    .WithHandler((string name) => Console.WriteLine($"Hello, {name}!"))
    .AsCommand()
    .Done()
  .AddRepl(options =>
  {
    options.Prompt = "myapp> ";
  })
  .Build();

await app.RunReplAsync();
```

### Selecting a Profile

Choose a different profile via `KeyBindingProfileName`:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("greet {name}")
    .WithHandler((string name) => Console.WriteLine($"Hello, {name}!"))
    .AsCommand()
    .Done()
  .AddRepl(options =>
  {
    options.KeyBindingProfileName = KeyBindingProfileName.Emacs;
  })
  .Build();

await app.RunReplAsync();
```

## Key Binding Profiles

Default uses the arrow keys for movement and history. In Emacs, use `Ctrl+b` and `Ctrl+f` to move and `Ctrl+p` and `Ctrl+n` to browse history. Emacs leaves plain arrows unbound. Hold Shift with Left or Right to select text, or Ctrl+Shift to select by word.

### Terminal differences

The tables show registered bindings. Which keys reach the REPL depends on your terminal. On Linux with Default or Emacs:

- Use `Alt+p` and `Alt+n` for the first and last history items and `Alt+m` for completions if your terminal sends `Alt+<`, `Alt+>` or `Alt+'` as text. Use `Alt+.` to insert the last argument.
- `Ctrl+j` submits, `Ctrl+_` undoes and `Ctrl+h` erases one character. Terminals that send the same byte for `Ctrl+Backspace` and `Ctrl+h` get the same action.

All four profiles use `Ctrl+z` for undo while editing. During command execution `Ctrl+c` requests cancellation.

## Key Binding Comparison

Each column shows a built-in profile before customization. A dash means the profile has no binding for that action. Run `key-bindings` to see your active bindings.

<!-- Generated from KeyBindingCatalog.List for each ProfileNames entry. Regeneration instructions in task 722 work.md. -->
### Basic editing functions

| Action | Default | Emacs | Vi | VSCode |
|---|---|---|---|---|
| Insert a new line without submitting. | `Shift+Enter` | `Shift+Enter` | `Shift+Enter` | `Shift+Enter` |
| Delete the character before the cursor. | `Backspace`, `Ctrl+h` | `Backspace`, `Ctrl+h` | `Backspace` | `Backspace` |
| Delete the word before the cursor. | `Ctrl+Backspace` | `Ctrl+Backspace` | — | — |
| Delete from the start of the line to the cursor. | `Ctrl+u` | `Ctrl+u` | `Ctrl+u` | `Ctrl+u` |
| Delete from the start of the word to the cursor. | `Alt+Backspace` | `Alt+Backspace` | `Alt+Backspace` | `Ctrl+Backspace` |
| Capitalize the word at the cursor. | `Alt+c` | `Alt+c` | — | — |
| Copy the selection, or cancel the line when nothing is selected. | `Ctrl+c` | `Ctrl+c` | `Ctrl+c` | `Ctrl+c` |
| Cut the selection to the clipboard. | `Ctrl+x` | `Ctrl+x` | `Ctrl+x` | `Ctrl+x` |
| Delete the character at the cursor. | `Delete` | `Delete` | `Delete` | `Delete` |
| Delete the character at the cursor, or exit when the line is empty. | `Ctrl+d` | `Ctrl+d` | `Ctrl+d` | — |
| Lowercase the word at the cursor. | `Alt+l` | `Alt+l` | — | — |
| Submit the input. | `Enter`, `Ctrl+m`, `Ctrl+j`, `Ctrl+Enter` | `Enter`, `Ctrl+m`, `Ctrl+j`, `Ctrl+Enter` | `Enter` | `Enter` |
| Delete from the cursor to the end of the line. | `Ctrl+k` | `Ctrl+k` | `Ctrl+k` | `Ctrl+k` |
| Delete from the cursor to the end of the word. | `Alt+d` | `Alt+d` | `Alt+d` | — |
| Paste the clipboard at the cursor. | `Ctrl+v` | `Ctrl+v` | `Ctrl+v` | `Ctrl+v` |
| Redo the last undone edit. | `Ctrl+Shift+z` | `Ctrl+Shift+z` | `Ctrl+Shift+z` | `Ctrl+Shift+z` |
| Restore the line to its original text. | `Alt+r` | `Alt+r` | — | — |
| Swap the characters around the cursor. | `Ctrl+t` | `Ctrl+t` | — | — |
| Undo the last edit. | `Ctrl+z`, `Ctrl+-`, `Ctrl+7` | `Ctrl+-`, `Ctrl+7`, `Ctrl+z` | `Ctrl+z` | `Ctrl+z` |
| Delete the previous whitespace-delimited word. | `Ctrl+w` | `Ctrl+w` | `Ctrl+w` | — |
| Uppercase the word at the cursor. | `Alt+u` | `Alt+u` | — | — |
| Insert the most recent kill-ring entry. | `Ctrl+y` | `Ctrl+y` | `Ctrl+y` | `Ctrl+y` |
| Insert the last argument from the previous command. | `Alt+.`, `Alt+_` | `Alt+.`, `Alt+_` | `Alt+.`, `Alt+_` | `Alt+.`, `Alt+_` |
| Insert an argument from the previous command. | `Ctrl+Alt+y` | `Ctrl+Alt+y` | `Ctrl+Alt+y` | `Ctrl+Alt+y` |
| Replace the last yank with the previous kill-ring entry. | `Alt+y` | `Alt+y` | `Alt+y` | `Alt+y` |

### Completion functions

| Action | Default | Emacs | Vi | VSCode |
|---|---|---|---|---|
| Show the available completions. | `Alt+'`, `Alt+m` | `Alt+'`, `Alt+m` | — | — |
| Complete the input using the next completion. | `Tab` | `Tab` | `Tab` | `Tab` |
| Complete the input using the previous completion. | `Shift+Tab` | `Shift+Tab` | `Shift+Tab` | `Shift+Tab` |

### Cursor movement functions

| Action | Default | Emacs | Vi | VSCode |
|---|---|---|---|---|
| Move the cursor back one character. | `LeftArrow`, `Ctrl+b` | `Ctrl+b` | `Ctrl+b`, `LeftArrow` | `LeftArrow` |
| Move the cursor back one word. | `Ctrl+LeftArrow`, `Alt+b` | `Alt+b` | `Ctrl+LeftArrow` | `Ctrl+LeftArrow` |
| Move the cursor to the beginning of the line. | `Home`, `Ctrl+a` | `Ctrl+a` | `Ctrl+a`, `Home` | `Home` |
| Move the cursor to the end of the line. | `End`, `Ctrl+e` | `Ctrl+e` | `Ctrl+e`, `End` | `End` |
| Move the cursor forward one character. | `RightArrow`, `Ctrl+f` | `Ctrl+f` | `Ctrl+f`, `RightArrow` | `RightArrow` |
| Move the cursor forward one word. | `Ctrl+RightArrow`, `Alt+f` | `Alt+f` | `Ctrl+RightArrow` | `Ctrl+RightArrow` |

### History functions

| Action | Default | Emacs | Vi | VSCode |
|---|---|---|---|---|
| Replace the input with the first history item. | `Alt+<`, `Alt+p` | `Alt+<`, `Alt+p` | — | `Ctrl+Home` |
| Replace the input with the last history item. | `Alt+>`, `Alt+n` | `Alt+>`, `Alt+n` | — | `Ctrl+End` |
| Search history forward interactively. | `Ctrl+s` | `Ctrl+s` | `Ctrl+s` | `Ctrl+s` |
| Search history backward for the current prefix. | `F8` | — | — | — |
| Search history forward for the current prefix. | `Shift+F8` | — | — | — |
| Replace the input with the next history item. | `DownArrow`, `Ctrl+n` | `Ctrl+n` | `Ctrl+n`, `DownArrow` | `DownArrow` |
| Replace the input with the previous history item. | `UpArrow`, `Ctrl+p` | `Ctrl+p` | `Ctrl+p`, `UpArrow` | `UpArrow` |
| Search history backward interactively. | `Ctrl+r` | `Ctrl+r` | `Ctrl+r` | `Ctrl+r` |

### Miscellaneous functions

| Action | Default | Emacs | Vi | VSCode |
|---|---|---|---|---|
| Clear the terminal screen. | `Ctrl+l` | `Ctrl+l` | `Ctrl+l` | `Ctrl+l` |
| Pass 0 as the numeric argument for the next operation. | `Alt+0` | `Alt+0` | `Alt+0` | `Alt+0` |
| Pass 1 as the numeric argument for the next operation. | `Alt+1` | `Alt+1` | `Alt+1` | `Alt+1` |
| Pass 2 as the numeric argument for the next operation. | `Alt+2` | `Alt+2` | `Alt+2` | `Alt+2` |
| Pass 3 as the numeric argument for the next operation. | `Alt+3` | `Alt+3` | `Alt+3` | `Alt+3` |
| Pass 4 as the numeric argument for the next operation. | `Alt+4` | `Alt+4` | `Alt+4` | `Alt+4` |
| Pass 5 as the numeric argument for the next operation. | `Alt+5` | `Alt+5` | `Alt+5` | `Alt+5` |
| Pass 6 as the numeric argument for the next operation. | `Alt+6` | `Alt+6` | `Alt+6` | `Alt+6` |
| Pass 7 as the numeric argument for the next operation. | `Alt+7` | `Alt+7` | `Alt+7` | `Alt+7` |
| Pass 8 as the numeric argument for the next operation. | `Alt+8` | `Alt+8` | `Alt+8` | `Alt+8` |
| Pass 9 as the numeric argument for the next operation. | `Alt+9` | `Alt+9` | `Alt+9` | `Alt+9` |
| Cancel the line or the current search. | `Escape` | `Escape` | `Escape` | `Escape` |
| Toggle between insert and overwrite. | `Insert` | `Insert` | — | `Insert` |

### Selection functions

| Action | Default | Emacs | Vi | VSCode |
|---|---|---|---|---|
| Select the whole line. | `Ctrl+Shift+a` | `Ctrl+Shift+a` | — | `Ctrl+a` |
| Extend the selection back one character. | `Shift+LeftArrow` | `Shift+LeftArrow` | `Shift+LeftArrow` | `Shift+LeftArrow` |
| Extend the selection back one word. | `Ctrl+Shift+LeftArrow`, `Alt+Shift+b` | `Ctrl+Shift+LeftArrow`, `Alt+Shift+b` | `Ctrl+Shift+LeftArrow` | `Ctrl+Shift+LeftArrow` |
| Extend the selection to the beginning of the line. | `Shift+Home` | `Shift+Home` | `Shift+Home` | `Shift+Home` |
| Extend the selection forward one character. | `Shift+RightArrow` | `Shift+RightArrow` | `Shift+RightArrow` | `Shift+RightArrow` |
| Extend the selection to the end of the line. | `Shift+End` | `Shift+End` | `Shift+End` | `Shift+End` |
| Extend the selection forward one word. | `Ctrl+Shift+RightArrow`, `Alt+Shift+f` | `Ctrl+Shift+RightArrow`, `Alt+Shift+f` | `Ctrl+Shift+RightArrow` | `Ctrl+Shift+RightArrow` |

<!-- End generated catalog -->

## Custom Key Bindings

Create personalized key bindings using `CustomKeyBindingProfile`:

```csharp
using TimeWarp.Nuru;

// Start from any built-in profile and customize
CustomKeyBindingProfile customProfile = new CustomKeyBindingProfile(new EmacsKeyBindingProfile())
  .WithName("MyCustomProfile")

  // Add a custom binding (Ctrl+G for bell)
  .Add
  (
    ConsoleKey.G,
    ConsoleModifiers.Control,
    reader => () => reader.Write("\a")
  )

  // Remove a binding (disable Ctrl+D EOF)
  .Remove(ConsoleKey.D, ConsoleModifiers.Control);

NuruApp app = NuruApp.CreateBuilder()
  .Map("greet {name}")
    .WithHandler((string name) => Console.WriteLine($"Hello, {name}!"))
    .AsCommand()
    .Done()
  .AddRepl(options =>
  {
    options.Prompt = "custom> ";
    options.KeyBindingProfile = customProfile;
  })
  .Build();

await app.RunReplAsync();
```

See [samples/endpoints/10-repl/custom-keys/custom-keys.cs](../../../samples/endpoints/10-repl/custom-keys/custom-keys.cs) for a complete example.

## Usage Examples

### Interactive Application with Emacs Bindings

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("add {a:int} {b:int}")
    .WithHandler((int a, int b) => Console.WriteLine($"{a} + {b} = {a + b}"))
    .AsQuery()
    .Done()
  .Map("sub {a:int} {b:int}")
    .WithHandler((int a, int b) => Console.WriteLine($"{a} - {b} = {a - b}"))
    .AsQuery()
    .Done()
  .AddRepl(options =>
  {
    options.Prompt = "calc> ";
    options.KeyBindingProfileName = KeyBindingProfileName.Emacs;
    options.EnableColors = true;
  })
  .Build();

await app.RunReplAsync();
```

### Global JSON profiles

Users can save one profile for every Nuru app. `NURU_KEYBINDINGS` is a path to a JSON file, not a profile name. When `KeyBindingProfile` is unset and `KeyBindingProfileName` is still `KeyBindingProfileName.Default`, the REPL loads the first file that exists:

1. `$NURU_KEYBINDINGS`
2. `./.nuru/keybindings.json`
3. `~/.nuru/keybindings.json`

An explicit profile selection such as `KeyBindingProfileName.Emacs` skips those files. See [Global Key Binding Profiles](global-key-binding-profiles.md).

### Available Profile Names

| Name | Description |
|------|-------------|
| `"Default"` | Standard readline-style bindings |
| `"Emacs"` | GNU Readline/Bash-style |
| `"Vi"` | Vi-inspired insert mode bindings |
| `"VSCode"` | Visual Studio Code-style |

Profile names are case-sensitive.

## More Examples

See [samples/endpoints/10-repl/](../../../samples/endpoints/10-repl/) for complete working examples:

- [Basic REPL](../../../samples/endpoints/10-repl/basic/)
- [Custom key binding profiles](../../../samples/endpoints/10-repl/custom-keys/)
- [CLI and REPL dual mode](../../../samples/endpoints/10-repl/dual-mode/)
- [ReplOptions configuration](../../../samples/endpoints/10-repl/options/)

## Listing bindings

In the REPL, `key-bindings` prints the active profile. Bindings are grouped by category. Each table has three columns: Key, Function, and Description.

```text
key-bindings
key-bindings Emacs
key-bindings --profile Vi --detailed
key-bindings --function BeginningOfLine
key-bindings --key Ctrl+a
key-bindings --key LeftArrow
```

| Flag | Short | Meaning |
|------|-------|---------|
| `--profile` | `-p` | Built-in profile: `Default`, `Emacs`, `Vi`, or `VSCode`. A positional known name (`key-bindings Emacs`) does the same when `--profile` is absent. |
| `--key` | `-k` | A chord the parser accepts (`Ctrl+a`, `Control+a`, `Left`) matches that combination. `Ctrl+a` does not include `Ctrl+Shift+a`. Text the parser rejects (`Arrow`) is a case-insensitive substring of the displayed chord. |
| `--function` | `-f` | Case-insensitive substring of the function name. |
| `--detailed` | `-d` | One block per binding (`Function`, `Category`, `Description`) instead of the table. |

A missing flag value or an unknown argument prints usage on the error stream and leaves the REPL running. The command does not change the process exit code.

With no profile argument, `key-bindings` shows the active bindings, including additions, overrides and removals from custom or JSON profiles. Handlers outside the action registry appear as `Custom`. Pass `--profile Default` to inspect the original built-in bindings.

`Alt+'` is `PossibleCompletions`. That chord is Alt plus the quote key (`ConsoleKey.Oem7`).

The same listing is available outside the REPL. Running the tool with no arguments lists Default. An unknown `--profile` exits with code 1.

```bash
dotnet run tools/nuru-key-bindings/nuru-key-bindings.cs -- key-bindings
dotnet run tools/nuru-key-bindings/nuru-key-bindings.cs -- key-bindings --profile Emacs --function BackwardChar
dotnet run tools/nuru-key-bindings/nuru-key-bindings.cs -- key-bindings --key Ctrl+a --detailed
```

See [key-bindings tool](../tools/key-bindings.md).

## Future Enhancements

- **Full Vi Modal Editing**: Normal, insert, and visual modes
- **Profile Auto-Detection**: Suggest profile based on OS/shell environment
