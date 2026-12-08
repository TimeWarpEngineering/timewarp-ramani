#region Purpose
// Value-equality wrapper over ImmutableArray<T> for incremental generator models.
#endregion
#region Design
// Incremental caching compares pipeline outputs with Equals. ImmutableArray<T> compares by
// reference, so a model record holding one would never be cached. This wrapper compares element by
// element. Copied in spirit from Nuru's generator models (decision (c), 060-001: Ramani copies the
// pattern instead of sharing a package with Nuru).
#endregion

namespace TimeWarp.Ramani.Generators;

internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
  where T : IEquatable<T>
{
  private readonly ImmutableArray<T> Items;

  public EquatableArray(ImmutableArray<T> items)
  {
    Items = items;
  }

  public int Length => Items.IsDefault ? 0 : Items.Length;

  public T this[int index] => AsArray()[index];

  public bool Equals(EquatableArray<T> other) => AsArray().SequenceEqual(other.AsArray());

  public override bool Equals(object? obj) => obj is EquatableArray<T> otherEquatableArray && Equals(otherEquatableArray);

  public override int GetHashCode()
  {
    int hash = 17;
    foreach (T item in AsArray())
    {
      hash = unchecked((hash * 31) + item.GetHashCode());
    }

    return hash;
  }

  public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)AsArray()).GetEnumerator();

  IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

  private ImmutableArray<T> AsArray() => Items.IsDefault ? ImmutableArray<T>.Empty : Items;
}
