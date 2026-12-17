#region Purpose
// Emits the Command and Description column declarations shared by every generated command list:
// the root --help command tables, the REPL command table, and group-level --help tables.
#endregion

#region Design
// Task 627: one sizing policy for root and group command lists.
// - Command is a key column (Shrink false) with word wrap. It keeps its natural width while the
//   Description column is above its floor, so short commands are not wrapped. A pattern wider than
//   the space left wraps at spaces onto continuation lines instead of being truncated, so the
//   trailing options are still printed.
// - Description grows into spare width and has a floor (minWidth). The TimeWarp.Terminal Flexbox
//   pass holds that floor while the Command column narrows, and takes Description below it only
//   when the floors themselves do not fit.
// - The floor is min(natural, max(readable, WindowWidth / 3)):
//   natural is the widest description or the header, so a table of short descriptions never
//   reserves more than it prints and the Command column keeps the rest;
//   readable is the longest description word, kept between MinimumReadableWidth and
//   MaximumReadableWidth, so the header and ordinary words stay whole (the cap keeps one very long
//   token, such as a URL, from claiming a narrow terminal);
//   WindowWidth / 3 gives long descriptions a fair share of a wide terminal instead of a sliver
//   beside a long pattern. The generator knows natural and readable; the window is read at run time.
// - Redirected output renders at natural width (TimeWarp.Terminal), so the floor only matters on a
//   terminal.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class HelpCommandTableColumns
{
  internal const int MinimumReadableWidth = 20;

  internal const int MaximumReadableWidth = 30;

  internal const int WindowShareDivisor = 3;

  private const string DescriptionHeader = "Description";

  public static void Emit(
    StringBuilder stringBuilder,
    string indent,
    string terminalExpression,
    IEnumerable<string> descriptions)
  {
    stringBuilder.AppendLine($"{indent}.AddKeyColumn(\"Command\", wordWrap: true)");
    stringBuilder.AppendLine($"{indent}.AddTextColumn(\"{DescriptionHeader}\", minWidth: {DescriptionFloorExpression(terminalExpression, descriptions)})");
  }

  private static string DescriptionFloorExpression(string terminalExpression, IEnumerable<string> descriptions)
  {
    int natural = DescriptionHeader.Length;
    int longestWord = DescriptionHeader.Length;
    foreach (string description in descriptions)
    {
      foreach (string line in description.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
      {
        natural = Math.Max(natural, line.Length);
      }

      foreach (string word in description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
      {
        longestWord = Math.Max(longestWord, word.Length);
      }
    }

    int readable = Math.Clamp(longestWord, MinimumReadableWidth, MaximumReadableWidth);
    if (natural <= readable)
    {
      return natural.ToString(CultureInfo.InvariantCulture);
    }

    return $"global::System.Math.Min({natural}, global::System.Math.Max({readable}, {terminalExpression}.WindowWidth / {WindowShareDivisor}))";
  }
}
