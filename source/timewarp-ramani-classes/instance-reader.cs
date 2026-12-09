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
//
// InstanceName:
// Gets the name of the instance being read.
//
// Value:
// Reads a single-valued attribute or navigation.
//
// List:
// Reads a multi-valued attribute or navigation.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class InstanceReader
{
  private readonly ObjectMaterializer ObjectMaterializer;
  private readonly InstanceSpecification InstanceSpecification;
  private readonly bool IsShell;

  internal InstanceReader(ObjectMaterializer objectMaterializer, InstanceSpecification instanceSpecification, bool isShell)
  {
    ObjectMaterializer = objectMaterializer;
    InstanceSpecification = instanceSpecification;
    IsShell = isShell;
  }

  public string InstanceName => InstanceSpecification.Name;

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

    IReadOnlyList<string> targets = ObjectMaterializer.Targets(InstanceSpecification.Name, feature);
    return targets.Count == 0 ? default! : (T)Reference(targets[0], Shelled(feature))!;
  }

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

    IReadOnlyList<string> targets = ObjectMaterializer.Targets(InstanceSpecification.Name, feature);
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
    foreach (Slot slot in InstanceSpecification.Slots)
    {
      if (slot.AttributeName == feature)
      {
        return slot;
      }
    }

    return null;
  }

  private bool Shelled(string role) => IsShell || ObjectMaterializer.IsBack(InstanceSpecification.Name, role);

  private object? Resolve(object value) =>
    value is InstanceValue referenceInstanceValue ? Reference(referenceInstanceValue.InstanceName, IsShell) : value;

  private object? Reference(string name, bool asShell) =>
    asShell && ObjectMaterializer.IsBuildingShell(name) ? null : ObjectMaterializer.Resolve(name, asShell);
}
