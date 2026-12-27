# Dynamic PowerShell completion for {{APP_NAME}}
# Generated with absolute path: {{APP_PATH}}

Register-ArgumentCompleter -Native -CommandName {{APP_NAME}} -ScriptBlock {
    param($wordToComplete, $commandAst, $cursorPosition)
    # Tokenize via the AST so quoted arguments containing spaces stay intact
    # (splitting/joining on ' ' would corrupt e.g. "hello world").
    $words = @($commandAst.CommandElements | Where-Object {
        $_.Extent.StartOffset -lt $cursorPosition
    } | ForEach-Object {
        if ($_ -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $_.Value }
        else { $_.Extent.Text }
    })
    $position = if ($wordToComplete -ne '') { $words.Count - 1 } else { $words.Count }
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    # Single-quoted so path metacharacters ($ ` ") stay literal; generator doubles any '.
    $psi.FileName = '{{APP_PATH}}'
    # Re-quote each token into the Arguments string so spaces survive. Uses .Arguments (not
    # .ArgumentList) because ArgumentList is unavailable on Windows PowerShell 5.1 (.NET
    # Framework); this path works on both 5.1 and PowerShell Core.
    $escaped = @("__complete", "$position") + $words | ForEach-Object { '"' + ($_ -replace '"', '\"') + '"' }
    $psi.Arguments = $escaped -join ' '
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true

    try {
        $proc = [System.Diagnostics.Process]::Start($psi)
        $output = $proc.StandardOutput.ReadToEnd()
        $proc.WaitForExit()
        $completions = $output -split "`n" | Where-Object { $_ -ne '' }
    } catch {
        $completions = @()
    }

    # Parse completions and extract directive
    # Use ArrayList for O(1) append instead of array concatenation O(n)
    $directive = 0
    $results = [System.Collections.ArrayList]::new()

    foreach ($line in $completions) {
        # Skip the directive line (starts with :). Do NOT skip standalone numbers — no
        # exit-code line is printed to stdout, so a numeric filter would drop a legitimate
        # numeric candidate (e.g. "0").
        if ($line -match '^:([0-9]+)\s*$') {
            $directive = [int]$Matches[1]
            continue
        }

        $line = $line.TrimEnd("`r")
        # Parse value and description (tab-separated)
        $parts = $line -split "`t", 2
        if ($parts.Count -eq 2) {
            $value = $parts[0]
            $desc = $parts[1]
        } else {
            $value = $line
            $desc = $line
        }

        # Filter by wordToComplete prefix (PowerShell doesn't filter automatically like bash/zsh/fish)
        if (-not $wordToComplete -or $value -like "$wordToComplete*") {
            $insert = if ($value -match "\s") { "'" + $value.Replace("'", "''") + "'" } else { $value }
            [void]$results.Add([System.Management.Automation.CompletionResult]::new(
                $insert,
                $value,
                [System.Management.Automation.CompletionResultType]::ParameterValue,
                $desc
            ))
        }
    }

    # An empty pipeline asks PowerShell for filenames. An explicit empty
    # string tells it the completer handled the request.
    if ($results.Count -eq 0 -and ($directive -band 4)) { return '' }
    $results
}
