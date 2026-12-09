#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the dynamic shell completion scripts that DynamicCompletionScriptGenerator emits for each shell.
#endregion

#region Design
// - Generated scripts register a callback command to the app and use the real app name, not a placeholder.
// - The bash script uses _init_completion, which sets the local variables cword and words (not COMP_CWORD and
//   COMP_WORDS), and passes both to __complete.
// - Suggestions must not go through unquoted $(compgen -W "${suggestions[*]}"); that word-splits spaced suggestions.
// - The script handles only the :directive line of the callback output; there is no exit-code stripping.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Completion.DynamicScriptGen
{

[TestTag("Completion")]
public class DynamicScriptGenTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DynamicScriptGenTests>();

  public static async Task Should_generate_bash_script_with_callback()
  {
    string appName = "myapp";

    string script = DynamicCompletionScriptGenerator.GenerateBash(appName);

    script.ShouldContain("myapp");
    script.ShouldContain("__complete");
    script.ShouldContain("complete -F");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_zsh_script_with_callback()
  {
    string appName = "myapp";

    string script = DynamicCompletionScriptGenerator.GenerateZsh(appName);

    script.ShouldContain("myapp");
    script.ShouldContain("__complete");
    script.ShouldContain("compdef");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_powershell_script_with_callback()
  {
    string appName = "myapp";

    string script = DynamicCompletionScriptGenerator.GeneratePowerShell(appName);

    script.ShouldContain("myapp");
    script.ShouldContain("__complete");
    script.ShouldContain("Register-ArgumentCompleter");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_fish_script_with_callback()
  {
    string appName = "myapp";

    string script = DynamicCompletionScriptGenerator.GenerateFish(appName);

    script.ShouldContain("myapp");
    script.ShouldContain("__complete");
    script.ShouldContain("complete -c");

    await Task.CompletedTask;
  }

  public static async Task Should_replace_app_name_placeholder()
  {
    string appName = "custom-cli-tool";

    string script = DynamicCompletionScriptGenerator.GenerateBash(appName);

    script.ShouldContain("custom-cli-tool");
    script.ShouldNotContain("{{APP_NAME}}");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_hyphenated_app_names()
  {
    string appName = "my-cli-app";

    string bashScript = DynamicCompletionScriptGenerator.GenerateBash(appName);
    string zshScript = DynamicCompletionScriptGenerator.GenerateZsh(appName);

    bashScript.ShouldContain("my-cli-app");
    zshScript.ShouldContain("my-cli-app");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_underscored_app_names()
  {
    string appName = "my_cli_app";

    string script = DynamicCompletionScriptGenerator.GenerateBash(appName);

    script.ShouldContain("my_cli_app");

    await Task.CompletedTask;
  }

  public static async Task Should_include_cursor_position_in_callback()
  {
    string appName = "testapp";

    string bashScript = DynamicCompletionScriptGenerator.GenerateBash(appName);

    bashScript.ShouldContain("cword");

    await Task.CompletedTask;
  }

  public static async Task Should_include_command_words_in_callback()
  {
    string appName = "testapp";

    string bashScript = DynamicCompletionScriptGenerator.GenerateBash(appName);

    bashScript.ShouldContain("words");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_script_that_parses_directive()
  {
    string appName = "testapp";

    string bashScript = DynamicCompletionScriptGenerator.GenerateBash(appName);

    bashScript.ShouldContain(":");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_all_shell_scripts_successfully()
  {
    string appName = "multitest";

    string bash = DynamicCompletionScriptGenerator.GenerateBash(appName);
    string zsh = DynamicCompletionScriptGenerator.GenerateZsh(appName);
    string pwsh = DynamicCompletionScriptGenerator.GeneratePowerShell(appName);
    string fish = DynamicCompletionScriptGenerator.GenerateFish(appName);

    bash.ShouldNotBeNullOrEmpty();
    zsh.ShouldNotBeNullOrEmpty();
    pwsh.ShouldNotBeNullOrEmpty();
    fish.ShouldNotBeNullOrEmpty();

    await Task.CompletedTask;
  }

  public static async Task Should_generate_scripts_with_different_lengths()
  {
    string appName = "testapp";

    string bash = DynamicCompletionScriptGenerator.GenerateBash(appName);
    string zsh = DynamicCompletionScriptGenerator.GenerateZsh(appName);
    string pwsh = DynamicCompletionScriptGenerator.GeneratePowerShell(appName);
    string fish = DynamicCompletionScriptGenerator.GenerateFish(appName);

    bash.Length.ShouldBeGreaterThan(0);
    zsh.Length.ShouldBeGreaterThan(0);
    pwsh.Length.ShouldBeGreaterThan(0);
    fish.Length.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Bash_template_avoids_unquoted_compgen_wordlist()
  {
    string script = DynamicCompletionScriptGenerator.GenerateBash("myapp");

    script.Contains("compgen -W \"${suggestions[*]}\"").ShouldBeFalse(
      "bash must not join suggestions with IFS then word-split via unquoted compgen -W"
    );
    script.Contains("COMPREPLY=($(compgen").ShouldBeFalse(
      "bash must not assign COMPREPLY from unquoted command substitution"
    );
    script.ShouldContain("COMPREPLY+=(\"$s\")");
    script.ShouldContain("[[ \"$s\" == \"$cur\"* ]]");

    await Task.CompletedTask;
  }

  public static async Task Zsh_template_does_not_strip_numeric_exit_code_line()
  {
    string script = DynamicCompletionScriptGenerator.GenerateZsh("myapp");

    script.Contains("^[0-9]+$").ShouldBeFalse(
      "zsh must not strip a trailing bare numeric line (handler never emits an exit code on stdout)"
    );
    script.ShouldContain("== :*");

    await Task.CompletedTask;
  }

  public static async Task Pwsh_app_path_is_single_quoted_and_apostrophes_escaped()
  {
    string script = DynamicCompletionScriptGenerator.GeneratePowerShell("myapp");
    string appPath = Environment.ProcessPath ?? "myapp";
    string escaped = DynamicCompletionScriptGenerator.EscapePowerShellSingleQuoted(appPath);

    script.ShouldContain($"$psi.FileName = '{escaped}'");
    script.Contains($"$psi.FileName = \"{appPath}\"").ShouldBeFalse(
      "APP_PATH must not sit unescaped inside a double-quoted PowerShell string"
    );

    DynamicCompletionScriptGenerator.EscapePowerShellSingleQuoted("O'Brien/app")
      .ShouldBe("O''Brien/app");

    await Task.CompletedTask;
  }
}

}
