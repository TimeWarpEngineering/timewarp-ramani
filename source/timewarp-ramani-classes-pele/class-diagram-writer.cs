#region Purpose
// Fills a Pele ClassDb from a built class model, so PeleRenderer.RenderClass draws a UML class diagram.
#endregion
#region Design
// Task 023 moved this writer from state statements to Pele 1.0.0-beta.2's class-diagram model.
// - Ids are the model names. The class model builder only takes C# identifiers, so no name carries the `~`
//   that ClassDb reads as a generic type, and none needs the suffixing PeleIds does for the state parser.
// - A class label goes through Pele's label layout (markdown), so it is escaped with PeleStatements.Text.
//   Member lines are not: Pele decodes entities and escapes the text itself.
// - Every compartment line is a ClassMember whose Id is the whole line and whose MemberType is attribute.
//   Pele then draws the line as written. Parsing `Post(...) : T [1] {pre}` as a method would print the
//   return type after a second colon, and a leading `-` or a trailing `*` would turn into visibility or
//   an abstract classifier.
// - Attributes compartment: attributes, then the roles the class navigates (`role : Type [m]`).
//   Operations compartment: operations, invariant names, then operation condition names. An operation with
//   a precondition or postcondition carries a {pre, post} marker, plus guarded when the generated method
//   checks them (task 004).
// - An enumeration is a class annotated «enumeration» whose attributes are its literals. An abstract class
//   is annotated «abstract».
// - An association is one relation from End1's type to End2's type. Each end is labeled with the role and
//   multiplicity that navigate to it: End2's role sits at End1's type and End1's role at End2's type. A
//   composition or aggregation puts the filled or hollow diamond at End1, the whole. A generalization is a
//   relation from the specific class with the hollow triangle at the general class.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

internal sealed class ClassDiagramWriter
{
  private readonly ClassModelDefinition Definition;

  public ClassDiagramWriter(ClassModelDefinition definition)
  {
    Definition = definition;
  }

  public ClassDb Write(ClassDiagramOptions options)
  {
    ClassDb db = new();
    if (options.Direction.Length > 0)
    {
      db.SetDirection(options.Direction);
    }

    foreach (ModelEnumeration enumeration in Definition.Enumerations)
    {
      ClassNode node = Declare(db, enumeration.Name);
      node.Annotations.Add("enumeration");
      foreach (string literal in enumeration.Literals)
      {
        node.Members.Add(Line(literal));
      }
    }

    foreach (ModelClass modelClass in Definition.Classes)
    {
      ClassNode node = Declare(db, modelClass.Name);
      if (modelClass.IsAbstract)
      {
        node.Annotations.Add("abstract");
      }

      foreach (ModelAttribute attribute in modelClass.Attributes)
      {
        node.Members.Add(Line(attribute.Name + " : " + attribute.TypeName + " [" + attribute.Multiplicity + "]"));
      }

      foreach (Association association in Definition.Associations)
      {
        if (association.End1.TypeName == modelClass.Name)
        {
          node.Members.Add(Line(association.End1.Role + " : " + association.End2.TypeName + " [" + association.End1.Multiplicity + "]"));
        }

        if (association.End2.TypeName == modelClass.Name)
        {
          node.Members.Add(Line(association.End2.Role + " : " + association.End1.TypeName + " [" + association.End2.Multiplicity + "]"));
        }
      }

      foreach (ModelOperation operation in modelClass.Operations)
      {
        node.Methods.Add(Line(Signature(operation)));
      }

      foreach (ClassInvariant invariant in modelClass.Invariants)
      {
        node.Methods.Add(Line("inv " + invariant.Name));
      }

      foreach (ModelOperation operation in modelClass.Operations)
      {
        foreach (OperationCondition condition in operation.Preconditions)
        {
          node.Methods.Add(Line("pre " + operation.Name + "." + condition.Name));
        }

        foreach (OperationCondition condition in operation.Postconditions)
        {
          node.Methods.Add(Line("post " + operation.Name + "." + condition.Name));
        }
      }
    }

    foreach (Generalization generalization in Definition.Generalizations)
    {
      if (db.Classes.ContainsKey(generalization.Specific) && db.Classes.ContainsKey(generalization.General))
      {
        db.AddRelation
        (
          new ClassRelation
          {
            Id1 = generalization.Specific,
            Id2 = generalization.General,
            Relation = new ClassRelationEnds
            {
              Type1 = RelationEnd.None,
              Type2 = new RelationEnd(ClassDb.RelationExtension),
              LineType = ClassDb.LineSolid,
            },
          }
        );
      }
    }

    foreach (Association association in Definition.Associations)
    {
      if (!db.Classes.ContainsKey(association.End1.TypeName) || !db.Classes.ContainsKey(association.End2.TypeName))
      {
        continue;
      }

      RelationEnd whole = association.Kind switch
      {
        AggregationKind.Composite => new RelationEnd(ClassDb.RelationComposition),
        AggregationKind.Shared => new RelationEnd(ClassDb.RelationAggregation),
        _ => RelationEnd.None,
      };
      db.AddRelation
      (
        new ClassRelation
        {
          Id1 = association.End1.TypeName,
          Id2 = association.End2.TypeName,
          RelationTitle1 = association.End2.Role + " " + association.End2.Multiplicity,
          RelationTitle2 = association.End1.Role + " " + association.End1.Multiplicity,
          Relation = new ClassRelationEnds
          {
            Type1 = whole,
            Type2 = RelationEnd.None,
            LineType = ClassDb.LineSolid,
          },
        }
      );
    }

    return db;
  }

  /// <summary>
  /// The operations compartment line: <c>Post(period : AccountingPeriod [1]) : JournalEntry [1] {pre, post}</c>.
  /// The braces are the constrained-operation marker. They list the kinds of condition and whether the
  /// generated method guards them.
  /// </summary>
  internal static string Signature(ModelOperation operation)
  {
    StringBuilder text = new();
    text.Append(operation.Name).Append('(');
    text.AppendJoin(", ", operation.Parameters.Select(static parameter => parameter.Name + " : " + parameter.TypeName + " [" + parameter.Multiplicity + "]"));
    text.Append(')');
    if (operation.ReturnTypeName is string returnType)
    {
      text.Append(" : ").Append(returnType).Append(" [").Append(operation.ReturnMultiplicity).Append(']');
    }

    List<string> marker = [];
    if (operation.Preconditions.Count > 0)
    {
      marker.Add("pre");
    }

    if (operation.Postconditions.Count > 0)
    {
      marker.Add("post");
    }

    if (operation.IsGuarded && marker.Count > 0)
    {
      marker.Add("guarded");
    }

    if (marker.Count > 0)
    {
      text.Append(" {").AppendJoin(", ", marker).Append('}');
    }

    return text.ToString();
  }

  private static ClassNode Declare(ClassDb db, string name)
  {
    db.AddClass(name);
    db.SetClassLabel(name, PeleStatements.Text(name));
    return db.Classes[name];
  }

  /// <summary>A compartment line drawn exactly as <paramref name="text"/> reads.</summary>
  private static ClassMember Line(string text) => new("", "attribute") { Id = text };
}
