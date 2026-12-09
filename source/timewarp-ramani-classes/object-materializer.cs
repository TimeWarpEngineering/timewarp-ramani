#region Purpose
// Builds the generated records for an object model, one record per instance.
#endregion
#region Design
// The records are immutable, and their required init members cannot point at a record that is still
// being built. A JournalEntry and its JournalLines point at each other, so a full graph with both
// back-references cannot exist. The materializer does what the 001 ledger trace does by hand: one
// direction of each link holds the full record, the other holds a shell.
// The full direction is the association's declared one, End1 to End2: whole to part, and the side the
// author wrote first for a plain association (JournalLine.Account). The End2 navigation (part to whole,
// Account.Postings) is the back-reference and holds shells, or the full record when it already exists.
// A forward navigation that reaches an instance still being built (a cycle of End1 navigations) also
// gets a shell.
// A shell has the same attribute values, empty collection navigations, and shells for its
// single-valued navigations. Shells only reach shells, so they always end. Where single-valued
// links loop (a one-to-one pair of required ends), the innermost shell's reference back to a shell
// still being built is null: no immutable record can hold it.
// Full records are memoized, so two lines posted to one account share that account's record.
// A non-navigable end has no property, so the generated Materialize never reads it, no navigation is
// recorded for it, and no shell is built for it. Marking a composition's part end NonNavigable is how a
// part avoids the back-reference shell. The End2 navigation is a back-reference only while End1 is
// navigable too: when End1 is non-navigable, End2's role is the association's only navigation, so it is
// the full direction and holds full records.
#endregion

namespace TimeWarp.Ramani.Classes;

internal sealed class ObjectMaterializer
{
  private readonly Dictionary<string, InstanceSpecification> Instances = new(StringComparer.Ordinal);
  private readonly Dictionary<(string Instance, string Role), List<string>> Navigations = [];
  private readonly HashSet<(string Instance, string Role)> BackNavigations = [];
  private readonly Dictionary<string, object> Full = new(StringComparer.Ordinal);
  private readonly Dictionary<string, object> Shells = new(StringComparer.Ordinal);
  private readonly HashSet<string> Building = new(StringComparer.Ordinal);
  private readonly HashSet<string> BuildingShells = new(StringComparer.Ordinal);

  public ObjectMaterializer(ObjectModelDefinition objectModelDefinition)
  {
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      Instances[instanceSpecification.Name] = instanceSpecification;
    }

    foreach (InstanceLink instanceLink in objectModelDefinition.Links)
    {
      if (instanceLink.Association is not Association association)
      {
        continue;
      }

      AssociationEnd end1AssociationEnd = association.End1AssociationEnd;
      AssociationEnd end2AssociationEnd = association.End2AssociationEnd;
      if (end1AssociationEnd.IsNavigable)
      {
        Add(instanceLink.End1Instance, end1AssociationEnd.Role, instanceLink.End2Instance);
      }

      if (end2AssociationEnd.IsNavigable)
      {
        Add(instanceLink.End2Instance, end2AssociationEnd.Role, instanceLink.End1Instance);
        if (end1AssociationEnd.IsNavigable)
        {
          BackNavigations.Add((instanceLink.End2Instance, end2AssociationEnd.Role));
        }
      }
    }
  }

  public InstanceSpecification Instance(string name) =>
    Instances.TryGetValue(name, out InstanceSpecification? instanceSpecification)
      ? instanceSpecification
      : throw new InvalidOperationException($"No instance named '{name}' is declared.");

  public bool IsBuildingShell(string name) => BuildingShells.Contains(name);

  public bool IsBack(string instance, string role) => BackNavigations.Contains((instance, role));

  public IReadOnlyList<string> Targets(string instance, string role) =>
    Navigations.TryGetValue((instance, role), out List<string>? targets) ? targets : [];

  public object Resolve(string name, bool asShell)
  {
    if (Full.TryGetValue(name, out object? record))
    {
      return record;
    }

    InstanceSpecification instanceSpecification = Instance(name);
    if (!asShell && Building.Add(name))
    {
      try
      {
        record = instanceSpecification.MaterializeRecord(new InstanceReader(this, instanceSpecification, isShell: false));
      }
      finally
      {
        Building.Remove(name);
      }

      Full[name] = record;
      return record;
    }

    if (Shells.TryGetValue(name, out record))
    {
      return record;
    }

    if (!BuildingShells.Add(name))
    {
      throw new InvalidOperationException
      (
        $"Instance '{name}' cannot be materialized: its single-valued links lead back to it, and an immutable record cannot hold a reference to itself before it exists."
      );
    }

    try
    {
      record = instanceSpecification.MaterializeRecord(new InstanceReader(this, instanceSpecification, isShell: true));
    }
    finally
    {
      BuildingShells.Remove(name);
    }

    Shells[name] = record;
    return record;
  }

  private void Add(string instance, string role, string target)
  {
    if (!Navigations.TryGetValue((instance, role), out List<string>? targets))
    {
      targets = [];
      Navigations[(instance, role)] = targets;
    }

    targets.Add(target);
  }
}
