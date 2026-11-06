#region Purpose
// Maps a built class model to Pele state-diagram statements that read as a UML class diagram.
#endregion
#region Design
// Pele 1.0.0-beta.1 draws state diagrams, and RenderResult can only be built by PeleRenderer.RenderState.
// A class is a state whose compartment lists the stereotype, attributes, roles and invariant names.
// An edge label carries the UML kind (association, aggregation, composition, generalization), both roles
// and both multiplicities. The role text is the navigation on the owning type; the drawing puts that
// text on the edge because Pele has no separate end labels. Generalization points from the specific
// to the general.
// Ids come from PeleIds and the statement helpers from PeleStatements, shared with ObjectDiagramWriter.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

using static TimeWarp.Ramani.Classes.Pele.PeleStatements;

internal sealed class ClassDiagramWriter
{
  private readonly ClassModelDefinition Definition;
  private readonly PeleIds Ids = new();

  public ClassDiagramWriter(ClassModelDefinition definition)
  {
    Definition = definition;
    foreach (ModelEnumeration enumeration in definition.Enumerations)
    {
      Ids.Assign(enumeration.Name);
    }

    foreach (ModelClass modelClass in definition.Classes)
    {
      Ids.Assign(modelClass.Name);
    }
  }

  public List<Stmt> Write(ClassDiagramOptions options)
  {
    List<Stmt> doc = [];
    if (options.Direction.Length > 0)
    {
      doc.Add(new DirectionStmt(options.Direction));
    }

    foreach (ModelEnumeration enumeration in Definition.Enumerations)
    {
      string id = Ids[enumeration.Name];
      doc.Add(Declared(id, enumeration.Name));
      doc.Add(Line(id, Text("«enumeration»")));
      foreach (string literal in enumeration.Literals)
      {
        doc.Add(Line(id, Text(literal)));
      }
    }

    foreach (ModelClass modelClass in Definition.Classes)
    {
      string id = Ids[modelClass.Name];
      doc.Add(Declared(id, modelClass.Name));
      if (modelClass.IsAbstract)
      {
        doc.Add(Line(id, Text("«abstract»")));
      }

      foreach (ModelAttribute attribute in modelClass.Attributes)
      {
        doc.Add(Line(id, Text(attribute.Name + " : " + attribute.TypeName + " [" + attribute.Multiplicity + "]")));
      }

      foreach (Association association in Definition.Associations)
      {
        if (association.End1.TypeName == modelClass.Name)
        {
          doc.Add(Line(id, Text(association.End1.Role + " : " + association.End2.TypeName + " [" + association.End1.Multiplicity + "]")));
        }

        if (association.End2.TypeName == modelClass.Name)
        {
          doc.Add(Line(id, Text(association.End2.Role + " : " + association.End1.TypeName + " [" + association.End2.Multiplicity + "]")));
        }
      }

      foreach (ClassInvariant invariant in modelClass.Invariants)
      {
        doc.Add(Line(id, Text("inv " + invariant.Name)));
      }
    }

    foreach (Generalization generalization in Definition.Generalizations)
    {
      if (Ids.Contains(generalization.Specific) && Ids.Contains(generalization.General))
      {
        doc.Add(Relation(Ids[generalization.Specific], Ids[generalization.General], Text("«generalization»")));
      }
    }

    foreach (Association association in Definition.Associations)
    {
      if (!Ids.Contains(association.End1.TypeName) || !Ids.Contains(association.End2.TypeName))
      {
        continue;
      }

      string kind = association.Kind switch
      {
        AggregationKind.Composite => "composition",
        AggregationKind.Shared => "aggregation",
        _ => "association",
      };
      string label = "«" + kind + "» " + association.End1.Role + " " + association.End1.Multiplicity
        + " — " + association.End2.Role + " " + association.End2.Multiplicity;
      doc.Add(Relation(Ids[association.End1.TypeName], Ids[association.End2.TypeName], Text(label)));
    }

    return doc;
  }
}
