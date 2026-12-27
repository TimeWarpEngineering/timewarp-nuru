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

### Default Profile

Standard readline-compatible bindings that work across all platforms.

| Action | Key Binding |
|--------|-------------|
| Move left | `←` or `Ctrl+B` |
| Move right | `→` or `Ctrl+F` |
| Word left | `Ctrl+←` or `Alt+B` |
| Word right | `Ctrl+→` or `Alt+F` |
| Line start | `Home` or `Ctrl+A` |
| Line end | `End` or `Ctrl+E` |
| Delete char | `Delete` or `Ctrl+D` |
| Backspace | `Backspace` |
| Previous history | `↑` or `Ctrl+P` |
| Next history | `↓` or `Ctrl+N` |
| History start | `Alt+P` |
| History end | `Alt+N` |
| Prefix search back | `F8` |
| Prefix search forward | `Shift+F8` |
| Tab completion | `Tab` |
| Show completions | `Alt+M` |
| Clear line | `Escape` |
| Submit | `Enter` |
| EOF/Exit | `Ctrl+D` (empty line) |

On Linux, Default and Emacs accept `Ctrl+J` to submit, `Ctrl+_` to undo and `Ctrl+H` to erase one character. Terminals that send the same byte for `Ctrl+Backspace` and `Ctrl+H` get the same action. Use `Alt+P` and `Alt+N` for the start and end of history, `Alt+M` for completions and `Alt+.` to insert the last argument. All four profiles use `Ctrl+Z` for undo while editing. During command execution `Ctrl+C` still requests cancellation.

### Emacs Profile

GNU Readline/Bash-style bindings for users familiar with Emacs or bash shell.

| Action | Key Binding |
|--------|-------------|
| Move left | `Ctrl+B` (backward-char) |
| Move right | `Ctrl+F` (forward-char) |
| Word left | `Alt+B` (backward-word) |
| Word right | `Alt+F` (forward-word) |
| Line start | `Ctrl+A` (beginning-of-line) |
| Line end | `Ctrl+E` (end-of-line) |
| Delete to end | `Ctrl+K` (kill-line) |
| Delete to start | `Ctrl+U` (backward-kill-line) |
| Delete char | `Ctrl+D` (delete-char) |
| Backspace | `Backspace` |
| Previous history | `Ctrl+P` (previous-history) |
| Next history | `Ctrl+N` (next-history) |
| Tab completion | `Tab` |
| Clear line | `Escape` |
| Submit | `Enter` |

**Note:** Arrow keys also work for navigation.

### Vi Profile

Vi-inspired bindings for insert mode. This profile provides Vi-style shortcuts while remaining in insert mode (full modal Vi editing is a future enhancement).

| Action | Key Binding |
|--------|-------------|
| Move left | `←` or `Ctrl+B` |
| Move right | `→` or `Ctrl+F` |
| Word left | `Ctrl+←` or `Alt+B` |
| Word right | `Ctrl+→` or `Alt+F` |
| Line start | `Home` or `Ctrl+A` |
| Line end | `End` or `Ctrl+E` |
| Delete word backward | `Ctrl+W` |
| Delete to line start | `Ctrl+U` |
| Delete to line end | `Ctrl+K` |
| Delete char | `Delete` or `Ctrl+D` |
| Backspace | `Backspace` |
| Previous history | `↑` or `Ctrl+P` |
| Next history | `↓` or `Ctrl+N` |
| Tab completion | `Tab` |
| Clear line | `Escape` |
| Submit | `Enter` |

### VSCode Profile

Visual Studio Code-style bindings for users familiar with modern editors.

| Action | Key Binding |
|--------|-------------|
| Move left | `←` |
| Move right | `→` |
| Word left | `Ctrl+←` |
| Word right | `Ctrl+→` |
| Line start | `Home` |
| Line end | `End` |
| Delete to line end | `Ctrl+K` |
| Delete word backward | `Ctrl+Backspace` |
| Delete char | `Delete` |
| Backspace | `Backspace` |
| Previous history | `↑` |
| Next history | `↓` |
| Tab completion | `Tab` |
| Reverse tab completion | `Shift+Tab` |
| Clear line | `Escape` |
| Submit | `Enter` |

## Key Binding Comparison

| Action | Default | Emacs | Vi | VSCode |
|--------|---------|-------|-----|--------|
| Move left | `←`/`Ctrl+B` | `Ctrl+B` | `←`/`Ctrl+B` | `←` |
| Move right | `→`/`Ctrl+F` | `Ctrl+F` | `→`/`Ctrl+F` | `→` |
| Word left | `Ctrl+←`/`Alt+B` | `Alt+B` | `Ctrl+←`/`Alt+B` | `Ctrl+←` |
| Word right | `Ctrl+→`/`Alt+F` | `Alt+F` | `Ctrl+→`/`Alt+F` | `Ctrl+→` |
| Line start | `Home`/`Ctrl+A` | `Ctrl+A` | `Home`/`Ctrl+A` | `Home` |
| Line end | `End`/`Ctrl+E` | `Ctrl+E` | `End`/`Ctrl+E` | `End` |
| Delete to end | - | `Ctrl+K` | `Ctrl+K` | `Ctrl+K` |
| Delete to start | - | `Ctrl+U` | `Ctrl+U` | - |
| Delete word back | - | - | `Ctrl+W` | `Ctrl+Backspace` |
| Previous history | `↑`/`Ctrl+P` | `Ctrl+P` | `↑`/`Ctrl+P` | `↑` |
| Next history | `↓`/`Ctrl+N` | `Ctrl+N` | `↓`/`Ctrl+N` | `↓` |
| Tab completion | `Tab` | `Tab` | `Tab` | `Tab` |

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
- **Reverse History Search**: `Ctrl+R` incremental search (Emacs profile)
- **Profile Auto-Detection**: Suggest profile based on OS/shell environment
