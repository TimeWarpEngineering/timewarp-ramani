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
//   checks them.
// - An enumeration is a class annotated «enumeration» whose attributes are its literals. An abstract class
//   is annotated «abstract».
// - An association is one relation from End1's type to End2's type. Each end is labeled with the role and
//   multiplicity that navigate to it: End2's role sits at End1's type and End1's role at End2's type. A
//   composition or aggregation puts the filled or hollow diamond at End1, the whole. A generalization is a
//   relation from the specific class with the hollow triangle at the general class.
//
// Signature:
// The operations compartment line: `Post(period: AccountingPeriod [1]): JournalEntry [1] {pre,
// post}`. The braces are the constrained-operation marker. They list the kinds of condition and
// whether the generated method guards them.
//
// Line:
// A compartment line drawn exactly as text reads.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

internal sealed class ClassDiagramWriter
{
  private readonly ClassModelDefinition ClassModelDefinition;

  public ClassDiagramWriter(ClassModelDefinition classModelDefinition)
  {
    ClassModelDefinition = classModelDefinition;
  }

  public ClassDb Write(ClassDiagramOptions classDiagramOptions)
  {
    ClassDb classDb = new();
    if (classDiagramOptions.Direction.Length > 0)
    {
      classDb.SetDirection(classDiagramOptions.Direction);
    }

    foreach (ModelEnumeration modelEnumeration in ClassModelDefinition.Enumerations)
    {
      ClassNode classNode = Declare(classDb, modelEnumeration.Name);
      classNode.Annotations.Add("enumeration");
      foreach (string literal in modelEnumeration.Literals)
      {
        classNode.Members.Add(Line(literal));
      }
    }

    foreach (ModelClass modelClass in ClassModelDefinition.Classes)
    {
      ClassNode classNode = Declare(classDb, modelClass.Name);
      if (modelClass.IsAbstract)
      {
        classNode.Annotations.Add("abstract");
      }

      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        classNode.Members.Add(Line(modelAttribute.Name + " : " + modelAttribute.TypeName + " [" + modelAttribute.Multiplicity + "]"));
      }

      foreach (Association association in ClassModelDefinition.Associations)
      {
        if (association.End1AssociationEnd.TypeName == modelClass.Name)
        {
          classNode.Members.Add(Line(association.End1AssociationEnd.Role + " : " + association.End2AssociationEnd.TypeName + " [" + association.End1AssociationEnd.Multiplicity + "]"));
        }

        if (association.End2AssociationEnd.TypeName == modelClass.Name)
        {
          classNode.Members.Add(Line(association.End2AssociationEnd.Role + " : " + association.End1AssociationEnd.TypeName + " [" + association.End2AssociationEnd.Multiplicity + "]"));
        }
      }

      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        classNode.Methods.Add(Line(Signature(modelOperation)));
      }

      foreach (ClassInvariant classInvariant in modelClass.Invariants)
      {
        classNode.Methods.Add(Line("inv " + classInvariant.Name));
      }

      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        foreach (OperationCondition operationCondition in modelOperation.Preconditions)
        {
          classNode.Methods.Add(Line("pre " + modelOperation.Name + "." + operationCondition.Name));
        }

        foreach (OperationCondition operationCondition in modelOperation.Postconditions)
        {
          classNode.Methods.Add(Line("post " + modelOperation.Name + "." + operationCondition.Name));
        }
      }
    }

    foreach (Generalization generalization in ClassModelDefinition.Generalizations)
    {
      if (classDb.ClassesOrderedDictionary.ContainsKey(generalization.Specific) && classDb.ClassesOrderedDictionary.ContainsKey(generalization.General))
      {
        classDb.AddRelation
        (
          new ClassRelation
          {
            Id1 = generalization.Specific,
            Id2 = generalization.General,
            ClassRelationEnds = new ClassRelationEnds
            {
              Type1RelationEnd = RelationEnd.NoneRelationEnd,
              Type2RelationEnd = new RelationEnd(ClassDb.RelationExtension),
              LineType = ClassDb.LineSolid,
            },
          }
        );
      }
    }

    foreach (Association association in ClassModelDefinition.Associations)
    {
      if (!classDb.ClassesOrderedDictionary.ContainsKey(association.End1AssociationEnd.TypeName) || !classDb.ClassesOrderedDictionary.ContainsKey(association.End2AssociationEnd.TypeName))
      {
        continue;
      }

      RelationEnd wholeRelationEnd = association.AggregationKind switch
      {
        AggregationKind.Composite => new RelationEnd(ClassDb.RelationComposition),
        AggregationKind.Shared => new RelationEnd(ClassDb.RelationAggregation),
        _ => RelationEnd.NoneRelationEnd,
      };
      classDb.AddRelation
      (
        new ClassRelation
        {
          Id1 = association.End1AssociationEnd.TypeName,
          Id2 = association.End2AssociationEnd.TypeName,
          RelationTitle1 = association.End2AssociationEnd.Role + " " + association.End2AssociationEnd.Multiplicity,
          RelationTitle2 = association.End1AssociationEnd.Role + " " + association.End1AssociationEnd.Multiplicity,
          ClassRelationEnds = new ClassRelationEnds
          {
            Type1RelationEnd = wholeRelationEnd,
            Type2RelationEnd = RelationEnd.NoneRelationEnd,
            LineType = ClassDb.LineSolid,
          },
        }
      );
    }

    return classDb;
  }

  internal static string Signature(ModelOperation modelOperation)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append(modelOperation.Name).Append('(');
    stringBuilder.AppendJoin(", ", modelOperation.Parameters.Select(static parameter => parameter.Name + " : " + parameter.TypeName + " [" + parameter.Multiplicity + "]"));
    stringBuilder.Append(')');
    if (modelOperation.ReturnTypeName is string returnType)
    {
      stringBuilder.Append(" : ").Append(returnType).Append(" [").Append(modelOperation.ReturnMultiplicity).Append(']');
    }

    List<string> marker = [];
    if (modelOperation.Preconditions.Count > 0)
    {
      marker.Add("pre");
    }

    if (modelOperation.Postconditions.Count > 0)
    {
      marker.Add("post");
    }

    if (modelOperation.IsGuarded && marker.Count > 0)
    {
      marker.Add("guarded");
    }

    if (marker.Count > 0)
    {
      stringBuilder.Append(" {").AppendJoin(", ", marker).Append('}');
    }

    return stringBuilder.ToString();
  }

  private static ClassNode Declare(ClassDb classDb, string name)
  {
    classDb.AddClass(name);
    classDb.SetClassLabel(name, PeleStatements.Text(name));
    return classDb.ClassesOrderedDictionary[name];
  }

  private static ClassMember Line(string text) => new("", "attribute") { Id = text };
}
