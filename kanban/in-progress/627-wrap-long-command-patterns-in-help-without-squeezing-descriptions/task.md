# Wrap long command patterns in help without squeezing descriptions

## Description

Run `ganda task --help` in a terminal about 190 columns wide. The `campaign {parent}` pattern includes enough optional flags to fill almost the entire table. The command ends in an ellipsis, the Description header becomes `D…`, and even “Walk” wraps as “Wa” and “lk”.

Task 616 protected short command names from truncation. The generated Command column uses `AddKeyColumn`, so a long pattern also gets priority over the entire description. Use TimeWarp.Terminal’s Flexbox sizing to let long patterns wrap while preserving readable space for descriptions. Check both `help-emitter.cs` and `route-help-emitter.cs` in the Nuru analyzer.

## Checklist

- [ ] Apply the same sizing policy to root and group command lists. Keep short commands at their natural width and let descriptions use spare space.
- [ ] When a pattern exceeds the available width, wrap it without losing trailing options. Give descriptions a minimum width that keeps the header and ordinary words intact when space permits.
- [ ] Add regression coverage in `tests/timewarp-nuru-tests/help/` at 60, 80 and 190 columns with a pattern longer than the terminal, a short sibling command and a multiword description. Verify the last option survives, the description remains readable and no line exceeds the terminal width.
- [ ] Preserve task 616 coverage for short names, options and parameters.

## Session

- Created: 912628 (2026-12-17)

## Notes

[Additional context]
