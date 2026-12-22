#region Purpose
// Completion source that suggests every value of an enum type.
#endregion

#region Design
// Offers enum names for a type registered with CompletionSourceRegistry.RegisterForType. The type
// parameter keeps all members (DynamicallyAccessedMembers) so Enum.GetValues and the Description
// lookup survive trimming. The description comes from DescriptionAttribute, else the decimal value;
// the "D" format is used because it is safe for every underlying type, including wide [Flags]
// enums.
// - includeCaseInsensitive adds a lowercase duplicate for each name that has uppercase letters.
// - Candidates are sorted by value with ordinal comparison. The context argument is not used, since
//   every enum value is always offered.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): This source tags candidates CompletionType.Parameter, while the
//     generator-emitted enum candidates (completion-emitter.cs, repl-emitter.cs) use
//     CompletionType.Enum. Is the difference intended, or should this source use Enum?
#endregion

namespace TimeWarp.Nuru;

public sealed class EnumCompletionSource<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TEnum> : ICompletionSource
  where TEnum : struct, Enum
{
  private readonly bool IncludeCaseInsensitive;

  public EnumCompletionSource(bool includeCaseInsensitive = false)
  {
    IncludeCaseInsensitive = includeCaseInsensitive;
  }

  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext)
  {
    _ = completionContext;

    List<CompletionCandidate> candidates = [];

    TEnum[] values = Enum.GetValues<TEnum>();

    foreach (TEnum value in values)
    {
      string name = value.ToString();

      candidates.Add(new CompletionCandidate(
        Value: name,
        Description: GetEnumDescription(value),
        CompletionType: CompletionType.Parameter
      ));

      if (IncludeCaseInsensitive && !name.Equals(name.ToLowerInvariant(), StringComparison.Ordinal))
      {
        candidates.Add(new CompletionCandidate(
          Value: name.ToLowerInvariant(),
          Description: GetEnumDescription(value),
          CompletionType: CompletionType.Parameter
        ));
      }
    }

    return candidates.OrderBy(completionCandidate => completionCandidate.Value, StringComparer.Ordinal);
  }

  private static string? GetEnumDescription(TEnum value)
  {
    System.Reflection.MemberInfo[] memberInfo = typeof(TEnum).GetMember(value.ToString());
    if (memberInfo.Length > 0)
    {
      object[] attributes = memberInfo[0].GetCustomAttributes(
        typeof(System.ComponentModel.DescriptionAttribute),
        inherit: false
      );

      if (attributes.Length > 0 &&
          attributes[0] is System.ComponentModel.DescriptionAttribute descriptionAttribute)
      {
        return descriptionAttribute.Description;
      }
    }

    return $"Value: {value:D}";
  }
}
