#region Purpose
// Maps object diagram parts (instances and links) to Pele state-diagram statements that read as a UML object
// diagram, and maps a built object model to those parts.
#endregion
#region Design
// Pele has no object-diagram model, so the state renderer draws it (task 023 keeps it there). An instance
// is a state headed `name : Class` (UML underlines it; Pele cannot), with one compartment line per slot,
// `Attribute = value` (ObjectDiagramSlot.Format writes the value). A link is an edge from the End1 instance to
// the End2 instance labeled with both roles, and with «composition» or «aggregation» when the association is
// one, so the whole sits at the tail (ObjectDiagramLink.For). A link whose association did not resolve, or that
// names an instance the diagram does not have, is not drawn.
// Instance names such as je-1 are not Pele ids. PeleIds gives them a suffixed id.
//
// Parts:
// The parts of a built object model, so RamaniObjectDiagram draws a definition and a part list the same way.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

using static TimeWarp.Ramani.Classes.Pele.PeleStatements;

internal sealed class ObjectDiagramWriter
{
  private readonly IReadOnlyList<ObjectDiagramInstance> Instances;
  private readonly IReadOnlyList<ObjectDiagramLink> Links;
  private readonly PeleIds PeleIds = new();

  public ObjectDiagramWriter(IReadOnlyList<ObjectDiagramInstance> instances, IReadOnlyList<ObjectDiagramLink> links)
  {
    Instances = instances;
    Links = links;
    foreach (ObjectDiagramInstance objectDiagramInstance in instances)
    {
      PeleIds.Assign(objectDiagramInstance.Name);
    }
  }

  public List<Stmt> Write(ObjectDiagramOptions objectDiagramOptions)
  {
    List<Stmt> doc = [];
    if (objectDiagramOptions.Direction.Length > 0)
    {
      doc.Add(new DirectionStmt(Enum.Parse<TimeWarp.Pele.Direction>(objectDiagramOptions.Direction, ignoreCase: true)));
    }

    foreach (ObjectDiagramInstance objectDiagramInstance in Instances)
    {
      string id = PeleIds[objectDiagramInstance.Name];
      doc.Add(Declared(id, objectDiagramInstance.Name + " : " + objectDiagramInstance.ClassName));
      foreach (ObjectDiagramSlot objectDiagramSlot in objectDiagramInstance.Slots)
      {
        doc.Add(Line(id, Text(objectDiagramSlot.AttributeName + " = " + objectDiagramSlot.ValueText)));
      }
    }

    foreach (ObjectDiagramLink objectDiagramLink in Links)
    {
      if (!PeleIds.Contains(objectDiagramLink.End1Instance) || !PeleIds.Contains(objectDiagramLink.End2Instance))
      {
        continue;
      }

      doc.Add(Relation(PeleIds[objectDiagramLink.End1Instance], PeleIds[objectDiagramLink.End2Instance], Text(objectDiagramLink.Label)));
    }

    return doc;
  }

  internal static (List<ObjectDiagramInstance> Instances, List<ObjectDiagramLink> Links) Parts(ObjectModelDefinition objectModelDefinition)
  {
    List<ObjectDiagramInstance> instances = [];
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      List<ObjectDiagramSlot> slots = [];
      foreach (Slot slot in instanceSpecification.Slots)
      {
        slots.Add(new ObjectDiagramSlot(slot.AttributeName, ObjectDiagramSlot.Format(slot.Values)));
      }

      instances.Add(new ObjectDiagramInstance(instanceSpecification.Name, instanceSpecification.ClassName, slots));
    }

    List<ObjectDiagramLink> links = [];
    foreach (InstanceLink instanceLink in objectModelDefinition.Links)
    {
      if (instanceLink.Association is Association association)
      {
        links.Add
        (
          ObjectDiagramLink.For
          (
            instanceLink.End1Instance,
            instanceLink.End2Instance,
            association.End1AssociationEnd.Role,
            association.End2AssociationEnd.Role,
            association.AggregationKind
          )
        );
      }
    }

    return (instances, links);
  }
}
