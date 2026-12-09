#region Purpose
// Immutable array wrapper with sequence equality so generator models cache correctly in the incremental
// pipeline.
#endregion

#region Design
// - Plain `ImmutableArray<T>` uses reference equality, so each pipeline transform would yield an unequal
//   array and force the emit stage to re-run on every keystroke; this wrapper compares by sequence.
// - It is a drop-in for `ImmutableArray<T>`: `IReadOnlyList<T>`, `[CollectionBuilder]` support, and two-way
//   implicit conversion, so collection expressions and ImmutableArray-typed helpers need no changes.
// - A default (uninitialized) value behaves as empty: `Length` is 0 and `ToImmutableArray()` never returns default.
// - `GetEnumerator()` returns the struct enumerator so foreach does not allocate.
#endregion

namespace TimeWarp.Nuru.Generators;

[CollectionBuilder(typeof(EquatableArray), nameof(EquatableArray.Create))]
public readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IReadOnlyList<T>
  where T : IEquatable<T>
{
  private readonly ImmutableArray<T> Array;

  public EquatableArray(ImmutableArray<T> array)
  {
    Array = array;
  }

  public static readonly EquatableArray<T> EmptyEquatableArray = new([]);

  public bool IsDefault => Array.IsDefault;

  public bool IsDefaultOrEmpty => Array.IsDefaultOrEmpty;

  public int Length => Array.IsDefault ? 0 : Array.Length;

  int IReadOnlyCollection<T>.Count => Length;

  public T this[int index] => Array[index];

  public ImmutableArray<T> ToImmutableArray() => Array.IsDefault ? [] : Array;

  public EquatableArray<T> AddRange(IEnumerable<T> items) => new(ToImmutableArray().AddRange(items));

  public bool Equals(EquatableArray<T> other)
  {
    ReadOnlySpan<T> left = Array.IsDefault ? default : Array.AsSpan();
    ReadOnlySpan<T> right = other.Array.IsDefault ? default : other.Array.AsSpan();
    return left.SequenceEqual(right);
  }

  public override bool Equals(object? obj) => obj is EquatableArray<T> otherEquatableArray && Equals(otherEquatableArray);

  public override int GetHashCode()
  {
    if (Array.IsDefaultOrEmpty)
      return 0;

    HashCode hashCode = new();
    foreach (T item in Array)
    {
      hashCode.Add(item);
    }

    return hashCode.ToHashCode();
  }

  public ImmutableArray<T>.Enumerator GetEnumerator() => ToImmutableArray().GetEnumerator();

  IEnumerator<T> IEnumerable<T>.GetEnumerator() => ((IEnumerable<T>)ToImmutableArray()).GetEnumerator();

  IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)ToImmutableArray()).GetEnumerator();

  [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA2225:Operator overloads have named alternates", Justification = "ToImmutableArray() is the named alternate for both directions; the implicit conversions are deliberately frictionless.")]
  public static implicit operator EquatableArray<T>(ImmutableArray<T> array) => new(array);

  public static implicit operator ImmutableArray<T>(EquatableArray<T> equatableArray) => equatableArray.Array.IsDefault ? [] : equatableArray.Array;

  public static bool operator ==(EquatableArray<T> leftEquatableArray, EquatableArray<T> rightEquatableArray) => leftEquatableArray.Equals(rightEquatableArray);

  public static bool operator !=(EquatableArray<T> leftEquatableArray, EquatableArray<T> rightEquatableArray) => !leftEquatableArray.Equals(rightEquatableArray);
}

public static class EquatableArray
{
  public static EquatableArray<T> Create<T>(ReadOnlySpan<T> items) where T : IEquatable<T> =>
    new(ImmutableArray.Create(items));
}
