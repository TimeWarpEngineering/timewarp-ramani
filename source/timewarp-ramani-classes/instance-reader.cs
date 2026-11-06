#region Purpose
// What a generated record's Materialize reads: one instance's slots and links, by feature name.
#endregion
#region Design
// The generator emits `Name = reader.Value<T>("Name")` for each single-valued attribute or navigation
// and `reader.List<T>("Name")` for each collection, with T the property's own type. An absent feature
// reads as default, which only an optional property can see: OM005 and OM007 reject a missing
// required one before anything is materialized.
// A slot wins over a link of the same name. CM007 keeps attribute and role names apart, so that only
// matters for a draft. An InstanceValue resolves to the referenced instance's record.
// A back navigation (an End2 role, see ObjectMaterializer) reads shells. On a shell a collection
// navigation is empty and a single navigation is a shell, or null when that shell is itself still
// being built.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Reads one instance specification for a generated record's <c>Materialize</c>. Used by generated code.
/// </summary>
public sealed class InstanceReader
{
  private readonly ObjectMaterializer Materializer;
  private readonly InstanceSpecification Instance;
  private readonly bool IsShell;

  internal InstanceReader(ObjectMaterializer materializer, InstanceSpecification instance, bool isShell)
  {
    Materializer = materializer;
    Instance = instance;
    IsShell = isShell;
  }

  /// <summary>Gets the name of the instance being read.</summary>
  public string InstanceName => Instance.Name;

  /// <summary>
  /// Reads a single-valued attribute or navigation.
  /// </summary>
  /// <typeparam name="T">The property type.</typeparam>
  /// <param name="feature">The attribute or role name.</param>
  /// <returns>The value, or default when the instance gives none.</returns>
  public T Value<T>(string feature)
  {
    if (FindSlot(feature) is Slot slot)
    {
      foreach (object? value in slot.Values)
      {
        if (value is not null)
        {
          return (T)Resolve(value)!;
        }
      }

      return default!;
    }

    IReadOnlyList<string> targets = Materializer.Targets(Instance.Name, feature);
    return targets.Count == 0 ? default! : (T)Reference(targets[0], Shelled(feature))!;
  }

  /// <summary>
  /// Reads a multi-valued attribute or navigation.
  /// </summary>
  /// <typeparam name="T">The element type.</typeparam>
  /// <param name="feature">The attribute or role name.</param>
  /// <returns>The values in declaration order. Empty when the instance gives none.</returns>
  public IReadOnlyList<T> List<T>(string feature)
  {
    if (FindSlot(feature) is Slot slot)
    {
      List<T> values = [];
      foreach (object? value in slot.Values)
      {
        if (value is not null && Resolve(value) is object resolved)
        {
          values.Add((T)resolved);
        }
      }

      return values.ToArray();
    }

    if (IsShell)
    {
      return [];
    }

    IReadOnlyList<string> targets = Materializer.Targets(Instance.Name, feature);
    bool shelled = Shelled(feature);
    List<T> records = [];
    foreach (string target in targets)
    {
      if (Reference(target, shelled) is object record)
      {
        records.Add((T)record);
      }
    }

    return records.ToArray();
  }

  private Slot? FindSlot(string feature)
  {
    foreach (Slot slot in Instance.Slots)
    {
      if (slot.AttributeName == feature)
      {
        return slot;
      }
    }

    return null;
  }

  private bool Shelled(string role) => IsShell || Materializer.IsBack(Instance.Name, role);

  private object? Resolve(object value) =>
    value is InstanceValue reference ? Reference(reference.InstanceName, IsShell) : value;

  private object? Reference(string name, bool asShell) =>
    asShell && Materializer.IsBuildingShell(name) ? null : Materializer.Resolve(name, asShell);
}
