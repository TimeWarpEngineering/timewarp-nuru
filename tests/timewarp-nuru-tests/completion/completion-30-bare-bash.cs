#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:package TimeWarp.Amuru

#region Purpose
// Pins that the generated bash completion script works under plain bash without the bash-completion
// package (task 492). Exercises insertion in bash and PowerShell (task 659).
#endregion

#region Design
// - The PowerShell test uses TabExpansion2 when pwsh is installed. Bash exit 77 means it is unavailable.
// - Sources the generated script in `bash --norc --noprofile` with a stub `app` standing in for the __complete
//   callback, then invokes the completion function for `app dep`.
#endregion

using TimeWarp.Amuru;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Completion.BareBash
{

[TestTag("Completion")]
public class BareBashTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BareBashTests>();

  public static async Task Should_complete_deploy_under_bare_bash_with_no_file_comp()
  {
    (int exitCode, string stdout, string stderr) = await RunBareBash(directive: 4);

    stderr.ShouldNotContain("command not found");
    exitCode.ShouldBe(0, stderr);
    stdout.Split('\n').ShouldContain("deploy");
    stdout.Split('\n').ShouldNotContain("status");
  }

  public static async Task Should_fall_back_to_compgen_for_file_candidates_under_bare_bash()
  {
    (int exitCode, string stdout, string stderr) = await RunBareBash(directive: 0);

    stderr.ShouldNotContain("command not found");
    exitCode.ShouldBe(0, stderr);
    stdout.Split('\n').ShouldContain("deploy");
    stdout.Split('\n').ShouldContain("deploy-notes.txt");
  }

  public static async Task Should_escape_spaces_and_replace_only_the_suffix_after_a_colon()
  {
    (int exitCode, string stdout, string stderr) = await RunBareBash(directive: 4, specialValues: true);

    exitCode.ShouldBe(0, stderr);
    stdout.Trim().ShouldBe("two\\ words\n80\nlater\nseparate\ntwo\\ words\ntwo\\ wards");
  }

  public static async Task Should_leave_spaced_candidates_raw_for_readline_in_filename_mode()
  {
    (int exitCode, string stdout, string stderr) = await RunBareBash(directive: 0, specialValues: true);

    exitCode.ShouldBe(0, stderr);
    stdout.Split('\n').ShouldContain("two words");
  }

  public static async Task PowerShell_should_quote_values_and_suppress_file_fallback()
  {
    string dir = Path.Combine(Path.GetTempPath(), $"nuru-659-pwsh-{Guid.NewGuid():N}");
    Directory.CreateDirectory(dir);
    try
    {
      string script = DynamicCompletionScriptGenerator.GeneratePowerShell("app")
        .Replace(DynamicCompletionScriptGenerator.EscapePowerShellSingleQuoted(Environment.ProcessPath ?? "app"),
          DynamicCompletionScriptGenerator.EscapePowerShellSingleQuoted(Path.Combine(dir, "app")), StringComparison.Ordinal);
      await File.WriteAllTextAsync(Path.Combine(dir, "test.ps1"), script + "\n" + """
        (TabExpansion2 'app tw later' 6).CompletionMatches.CompletionText
        (TabExpansion2 'app host:8' 10).CompletionMatches.CompletionText
        (TabExpansion2 'app ap' 6).CompletionMatches.Count
        """);

      string driver = $$"""
        command -v pwsh >/dev/null || exit 77
        cd '{{dir}}' || exit 3
        cat >app <<'EOF'
        #!/bin/bash
        if [[ $2 == 1 ]]; then printf 'two words\nhost:80\n'; fi
        printf ':4\n'
        EOF
        chmod +x app
        PATH="$PWD:$PATH" pwsh -NoProfile -File test.ps1
        """;
      CommandOutput commandOutput = await Shell.Builder("bash")
        .WithArguments("--norc", "--noprofile", "-c", driver)
        .WithNoValidation()
        .CaptureAsync();
      if (commandOutput.ExitCode == 77) return;

      commandOutput.ExitCode.ShouldBe(0, commandOutput.Stderr);
      commandOutput.Stdout.Trim().ShouldBe("'two words'\nhost:80\n0");
    }
    finally
    {
      Directory.Delete(dir, recursive: true);
    }
  }

  private static async Task<(int ExitCode, string Stdout, string Stderr)> RunBareBash(int directive, bool specialValues = false)
  {
    string dir = Path.Combine(Path.GetTempPath(), $"nuru-492-bare-bash-{Guid.NewGuid():N}");
    Directory.CreateDirectory(dir);
    try
    {
      string scriptPath = Path.Combine(dir, "app-completion.bash");
      await File.WriteAllTextAsync(scriptPath, DynamicCompletionScriptGenerator.GenerateBash("app"));
      await File.WriteAllTextAsync(Path.Combine(dir, "deploy-notes.txt"), "");

      string driver = specialValues ? $$"""
        cd '{{dir}}' || exit 3
        source ./app-completion.bash
        app() {
            case "$# $*" in
                "4 __complete 1 app tw") printf 'two words\n:{{directive}}\n' ;;
                "4 __complete 1 app two w") printf 'two words\ntwo wards\n:4\n' ;;
                "4 __complete 1 app host:8") printf 'host:80\n:4\n' ;;
                "6 __complete 3 app connect host:80 la") printf 'later\n:4\n' ;;
                "8 __complete 5 app connect host : 80 se") printf 'separate\n:4\n' ;;
            esac
        }
        probe() {
            COMP_LINE=$1
            COMP_POINT=${#COMP_LINE}
            shift
            COMP_WORDS=("$@")
            COMP_CWORD=$(($# - 1))
            _app_completions
            printf '%s\n' "${COMPREPLY[@]}"
        }
        probe 'app tw' app tw
        probe 'app host:8' app host : 8
        probe 'app connect host:80 la' app connect host : 80 la
        probe 'app connect host : 80 se' app connect host : 80 se
        probe 'app two\ w' app 'two\ w'
        """ : $$"""
        cd '{{dir}}' || exit 3
        app() { printf 'deploy\tDeploy it\nstatus\n:{{directive}}\n'; }
        source ./app-completion.bash
        COMP_WORDS=(app dep)
        COMP_CWORD=1
        _app_completions
        printf '%s\n' "${COMPREPLY[@]}"
        """;

      CommandOutput commandOutput = await Shell.Builder("bash")
        .WithArguments("--norc", "--noprofile", "-c", driver)
        .WithNoValidation()
        .CaptureAsync();
      return (commandOutput.ExitCode, commandOutput.Stdout, commandOutput.Stderr);
    }
    finally
    {
      Directory.Delete(dir, recursive: true);
    }
  }
}

}
