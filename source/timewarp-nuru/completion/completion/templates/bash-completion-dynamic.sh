# Dynamic Bash completion for {{APP_NAME}}
# This completion script calls back to the application at Tab-press time
# to get context-aware completion suggestions.
# Works with plain bash: the bash-completion package (_init_completion, _filedir)
# is used when loaded, otherwise COMP_WORDS/COMP_CWORD and compgen are read directly.

_{{APP_NAME}}_completions()
{
    local cur prev words cword
    if declare -F _init_completion >/dev/null 2>&1; then
        _init_completion -n : || return
    else
        COMPREPLY=()
        words=("${COMP_WORDS[@]}")
        cword=$COMP_CWORD
        # Readline splits host:80 even in earlier arguments. Consume the
        # original line in order so whitespace around a colon stays significant.
        if [[ $COMP_WORDBREAKS == *:* && $COMP_LINE == *:* ]]; then
            local line=$COMP_LINE piece i
            cword=0
            line=${line#*"${words[0]}"}
            for (( i=1; i<=COMP_CWORD; i++ )); do
                piece=${COMP_WORDS[i]}
                if [[ -n $piece && $line == "$piece"* &&
                      ( $piece == +(:) || ${COMP_WORDS[i-1]} == +(:) ) ]]; then
                    words[cword]+=$piece
                else
                    (( ++cword ))
                    words[cword]=$piece
                fi
                line=${line#*"$piece"}
            done
            words=("${words[@]:0:cword+1}")
        fi
        cur=${words[cword]}
    fi

    # A previous Tab may have inserted backslash escapes in a common
    # prefix. Bash read removes those escapes without evaluating the input.
    if [[ $cur == *\\* ]]; then
        IFS= read cur <<< "$cur"
        words[cword]=$cur
    fi

    # Call application for dynamic completions
    # Format: {{APP_NAME}} __complete <cursor_index> <word1> <word2> ...
    local completions
    completions=$({{APP_NAME}} __complete "$cword" "${words[@]}" 2>/dev/null)

    # Parse completions (one per line, optional tab-separated description)
    local -a suggestions=()
    local directive=0

    while IFS=$'\t' read -r value desc; do
        # Check if this is a directive line (starts with :)
        if [[ "$value" == :* ]]; then
            directive="${value:1}"
            break
        fi
        [[ -n "$value" ]] && suggestions+=("$value")
    done <<< "$completions"

    # Directive bits (CompletionDirective): 4=NoFileComp 8=NoSpace 16=FilterDirs 64=KeepOrder.
    # Prefix-filter into COMPREPLY without unquoted $(compgen -W ...), which joins on
    # IFS and re-splits — corrupting spaced/glob candidates (M19 / 470-013).
    COMPREPLY=()
    # Readline replaces only the suffix after the last word-breaking colon.
    local s colon_prefix=
    if [[ $COMP_WORDBREAKS == *:* && $cur == *:* ]]; then
        colon_prefix=${cur%:*}:
    fi
    for s in "${suggestions[@]}"; do
        if [[ "$s" == "$cur"* ]]; then
            s="${s#"$colon_prefix"}"
            if (( directive & 4 )); then
                printf -v s '%q' "$s"
            fi
            COMPREPLY+=("$s")
        fi
    done

    # File/Directory candidates clear NoFileComp: add the shell's own path completion.
    if (( !(directive & 4) )); then
        if declare -F _filedir >/dev/null 2>&1; then
            if (( directive & 16 )); then
                _filedir -d
            else
                _filedir
            fi
        else
            local mode=-f path
            (( directive & 16 )) && mode=-d
            while IFS= read -r path; do
                COMPREPLY+=("$path")
            done < <(compgen "$mode" -- "$cur")
        fi
        # Readline quotes every reply in filename mode, even without path matches.
        compopt -o filenames 2>/dev/null
    fi

    if (( directive & 8 )); then
        compopt -o nospace 2>/dev/null
    fi
    if (( directive & 64 )); then
        compopt -o nosort 2>/dev/null
    fi

    return 0
}

complete -F _{{APP_NAME}}_completions {{APP_NAME}}
