#region Purpose
// Value-equality wrapper over ImmutableArray for incremental generator models.
#endregion
#region Design
// ImmutableArray compares by reference, so a model record holding one would never be cached.
// Copied from the state-machine generator, which copies it from Nuru rather than sharing a package.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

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
      hash = unchecked((hash * 31) + (item is null ? 0 : item.GetHashCode()));
    }

    return hash;
  }

  public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)AsArray()).GetEnumerator();

  IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

  public ImmutableArray<T> AsArray() => Items.IsDefault ? ImmutableArray<T>.Empty : Items;
}
