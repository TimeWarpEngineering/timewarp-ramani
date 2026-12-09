#region Purpose
// Maps a built object model to Pele state-diagram statements that read as a UML object diagram.
#endregion
#region Design
// Pele has no object-diagram model, so the state renderer draws it (task 023 keeps it there). An instance
// is a state headed `name : Class` (UML underlines it; Pele cannot), with one compartment line per slot,
// `Attribute = value`. A string value is quoted, a date is ISO 8601, a number is invariant culture, and an
// InstanceValue is the referenced instance name.
// A link is an edge from the End1 instance to the End2 instance labeled with both roles, and with
// «composition» or «aggregation» when the association is one, so the whole sits at the tail.
// Instance names such as je-1 are not Pele ids. PeleIds gives them a suffixed id.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

using static TimeWarp.Ramani.Classes.Pele.PeleStatements;

internal sealed class ObjectDiagramWriter
{
  private readonly ObjectModelDefinition ObjectModelDefinition;
  private readonly PeleIds PeleIds = new();

  public ObjectDiagramWriter(ObjectModelDefinition objectModelDefinition)
  {
    ObjectModelDefinition = objectModelDefinition;
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      PeleIds.Assign(instanceSpecification.Name);
    }
  }

  public List<Stmt> Write(ObjectDiagramOptions objectDiagramOptions)
  {
    List<Stmt> doc = [];
    if (objectDiagramOptions.Direction.Length > 0)
    {
      doc.Add(new DirectionStmt(objectDiagramOptions.Direction));
    }

    foreach (InstanceSpecification instanceSpecification in ObjectModelDefinition.Instances)
    {
      string id = PeleIds[instanceSpecification.Name];
      doc.Add(Declared(id, instanceSpecification.Name + " : " + instanceSpecification.ClassName));
      foreach (Slot slot in instanceSpecification.Slots)
      {
        doc.Add(Line(id, Text(slot.AttributeName + " = " + Format(slot.Values))));
      }
    }

    foreach (InstanceLink instanceLink in ObjectModelDefinition.Links)
    {
      if (instanceLink.Association is not Association association || !PeleIds.Contains(instanceLink.End1Instance) || !PeleIds.Contains(instanceLink.End2Instance))
      {
        continue;
      }

      string kind = association.AggregationKind switch
      {
        AggregationKind.Composite => "«composition» ",
        AggregationKind.Shared => "«aggregation» ",
        _ => "",
      };
      string label = kind + association.End1AssociationEnd.Role + " — " + association.End2AssociationEnd.Role;
      doc.Add(Relation(PeleIds[instanceLink.End1Instance], PeleIds[instanceLink.End2Instance], Text(label)));
    }

    return doc;
  }

  internal static string Format(IReadOnlyList<object?> values)
  {
    if (values.Count == 1)
    {
      return Format(values[0]);
    }

    StringBuilder stringBuilder = new("[");
    for (int index = 0; index < values.Count; index++)
    {
      if (index > 0)
      {
        stringBuilder.Append(", ");
      }

      stringBuilder.Append(Format(values[index]));
    }

    return stringBuilder.Append(']').ToString();
  }

  private static string Format(object? value) => value switch
  {
    null => "null",
    string text => "\"" + text + "\"",
    bool flag => flag ? "true" : "false",
    DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
    DateTime moment => moment.ToString("O", CultureInfo.InvariantCulture),
    DateTimeOffset moment => moment.ToString("O", CultureInfo.InvariantCulture),
    IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
    _ => value.ToString() ?? "",
  };
}
