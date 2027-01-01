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
// - Attributes compartment: attributes, then the roles the class navigates (`role : Type [m]`). A derived
//   attribute is drawn `/name` (UML 2.5.1 9.5.4). A non-navigable end is owned by the association, so it
//   is not a line in its type's compartment; its role still labels the relation end.
//   Operations compartment: operations, invariant names, then operation condition names. An operation with
//   a precondition or postcondition carries a {pre, post} marker, plus guarded when the generated method
//   checks them.
// - An enumeration is a class annotated «enumeration» whose attributes are its literals. An abstract class
//   is annotated «abstract».
// - An association is one relation from End1's type to End2's type. Each end is labeled with the role and
//   multiplicity that navigate to it: End2's role sits at End1's type and End1's role at End2's type. A
//   composition or aggregation puts the filled or hollow diamond at End1, the whole. A generalization is a
//   relation from the specific class with the hollow triangle at the general class.
// - Navigability (UML 2.5.1 11.5.4): when every end is navigable, or none is, no arrowheads are drawn, as
//   before. When exactly one end is navigable, an open arrowhead (Pele's dependency end on a solid line)
//   points at the type that end navigates to. The diamond wins at End1: a composition whose only navigable
//   end is the part's role keeps its diamond and draws no arrowhead.
// - Profiles (UML 2.5.1 12.3.4): each stereotype applied to a class or enumeration is one annotation, drawn
//   `«Name»` above the name. Its non-default tags are lines of the tagged-value compartment Pele 1.0.0-beta.5
//   draws under the name, one `{name = value}` per tag. When two stereotypes on one element both have
//   non-default tags, each line starts with `«Name» ` so the tags stay apart. An attribute's stereotypes go
//   to ClassMember.Stereotypes, which Pele draws as `«A, B» ` before the line, and so do a navigable end's
//   on its role line. An end's stereotypes also prefix its relation end label, `«Owned» Permissions 0..*`.
//   An association or generalization shows its stereotypes as the relation label, `«A» «B»`.
//
// Source readers have names, constant tags and condition kinds without the target assembly's records or delegates.
//
// TaggedValueLines:
// The tagged-value compartment lines for one element.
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

internal sealed class ClassDiagramFacts
{
  public Dictionary<IStereotypedElement, string[]> RelationStereotypes { get; } = new(ReferenceEqualityComparer.Instance);
  public Dictionary<(string Owner, string? Attribute), string[]> Stereotypes { get; } = [];
  public Dictionary<string, List<string>> TaggedValues { get; } = new(StringComparer.Ordinal);
  public Dictionary<(string Owner, string Operation), OperationFacts> Operations { get; } = [];
}

internal sealed record OperationFacts(string[] Preconditions, string[] Postconditions, bool IsGuarded);

internal sealed class ClassDiagramWriter
{
  private readonly ClassDiagramFacts? ClassDiagramFacts;
  private readonly ClassModelDefinition ClassModelDefinition;

  public ClassDiagramWriter(ClassModelDefinition classModelDefinition, ClassDiagramFacts? classDiagramFacts)
  {
    ClassDiagramFacts = classDiagramFacts;
    ClassModelDefinition = classModelDefinition;
  }

  public ClassDb Write(ClassDiagramOptions classDiagramOptions)
  {
    ClassDb classDb = new();
    if (classDiagramOptions.Direction.Length > 0)
    {
      classDb.SetDirection(Enum.Parse<TimeWarp.Pele.Direction>(classDiagramOptions.Direction, ignoreCase: true));
    }

    foreach (ModelEnumeration modelEnumeration in ClassModelDefinition.Enumerations)
    {
      ClassNode classNode = Declare(classDb, modelEnumeration.Name);
      classNode.Annotations.Add("enumeration");
      AddStereotypes(classNode, modelEnumeration);
      classNode.Annotations.AddRange(ClassDiagramFacts?.Stereotypes.GetValueOrDefault((modelEnumeration.Name, null)) ?? []);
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

      AddStereotypes(classNode, modelClass);
      classNode.Annotations.AddRange(ClassDiagramFacts?.Stereotypes.GetValueOrDefault((modelClass.Name, null)) ?? []);

      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        ClassMember attributeClassMember = Line((modelAttribute.IsDerived ? "/" : "") + modelAttribute.Name + " : " + modelAttribute.TypeName + " [" + modelAttribute.Multiplicity + "]");
        foreach (AppliedStereotype appliedStereotype in modelAttribute.Stereotypes)
        {
          attributeClassMember.Stereotypes.Add(appliedStereotype.Name);
        }

        attributeClassMember.Stereotypes.AddRange(ClassDiagramFacts?.Stereotypes.GetValueOrDefault((modelClass.Name, modelAttribute.Name)) ?? []);
        classNode.Members.Add(attributeClassMember);
      }

      foreach (Association association in ClassModelDefinition.Associations)
      {
        if (association.End1AssociationEnd.TypeName == modelClass.Name && association.End1AssociationEnd.IsNavigable)
        {
          classNode.Members.Add(RoleLine(association.End1AssociationEnd, association.End2AssociationEnd.TypeName));
        }

        if (association.End2AssociationEnd.TypeName == modelClass.Name && association.End2AssociationEnd.IsNavigable)
        {
          classNode.Members.Add(RoleLine(association.End2AssociationEnd, association.End1AssociationEnd.TypeName));
        }
      }

      List<ClassMember> conditionLines = [];
      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        OperationFacts operationFacts = ClassDiagramFacts?.Operations.GetValueOrDefault((modelClass.Name, modelOperation.Name))
          ?? new OperationFacts
          (
            [.. modelOperation.Preconditions.Select(static operationCondition => operationCondition.Name)],
            [.. modelOperation.Postconditions.Select(static operationCondition => operationCondition.Name)],
            modelOperation.IsGuarded
          );
        classNode.Methods.Add(Line(Signature(modelOperation, operationFacts)));
        foreach (string name in operationFacts.Preconditions)
        {
          conditionLines.Add(Line("pre " + modelOperation.Name + "." + name));
        }

        foreach (string name in operationFacts.Postconditions)
        {
          conditionLines.Add(Line("post " + modelOperation.Name + "." + name));
        }
      }

      foreach (ClassInvariant classInvariant in modelClass.Invariants)
      {
        classNode.Methods.Add(Line("inv " + classInvariant.Name));
      }

      classNode.Methods.AddRange(conditionLines);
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
            Title = RelationTitle(generalization),
            ClassRelationEnds = new ClassRelationEnds
            {
              Type1EndMarker = EndMarker.None,
              Type2EndMarker = EndMarker.Extension,
              RelationLine = RelationLine.Solid,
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

      bool oneWay = association.End1AssociationEnd.IsNavigable != association.End2AssociationEnd.IsNavigable;
      EndMarker wholeEndMarker = association.AggregationKind switch
      {
        AggregationKind.Composite => EndMarker.Composition,
        AggregationKind.Shared => EndMarker.Aggregation,
        _ when oneWay && association.End2AssociationEnd.IsNavigable => EndMarker.Dependency,
        _ => EndMarker.None,
      };
      EndMarker partEndMarker = oneWay && association.End1AssociationEnd.IsNavigable
        ? EndMarker.Dependency
        : EndMarker.None;
      classDb.AddRelation
      (
        new ClassRelation
        {
          Id1 = association.End1AssociationEnd.TypeName,
          Id2 = association.End2AssociationEnd.TypeName,
          RelationTitle1 = EndLabel(association.End2AssociationEnd),
          RelationTitle2 = EndLabel(association.End1AssociationEnd),
          Title = RelationTitle(association),
          ClassRelationEnds = new ClassRelationEnds
          {
            Type1EndMarker = wholeEndMarker,
            Type2EndMarker = partEndMarker,
            RelationLine = RelationLine.Solid,
          },
        }
      );
    }

    return classDb;
  }

  private static string Signature(ModelOperation modelOperation, OperationFacts operationFacts)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append(modelOperation.Name).Append('(');
    stringBuilder.AppendJoin(", ", modelOperation.Parameters.Select(static operationParameter => operationParameter.Name + " : " + operationParameter.TypeName + " [" + operationParameter.Multiplicity + "]"));
    stringBuilder.Append(')');
    if (modelOperation.ReturnTypeName is string returnType)
    {
      stringBuilder.Append(" : ").Append(returnType).Append(" [").Append(modelOperation.ReturnMultiplicity).Append(']');
    }

    List<string> marker = [];
    if (operationFacts.Preconditions.Length > 0)
    {
      marker.Add("pre");
    }

    if (operationFacts.Postconditions.Length > 0)
    {
      marker.Add("post");
    }

    if (operationFacts.IsGuarded && marker.Count > 0)
    {
      marker.Add("guarded");
    }

    if (marker.Count > 0)
    {
      stringBuilder.Append(" {").AppendJoin(", ", marker).Append('}');
    }

    return stringBuilder.ToString();
  }

  internal static List<string> TaggedValueLines(IEnumerable<(string Name, string[] Tags)> stereotypes)
  {
    (string Name, string[] Tags)[] tagged = [.. stereotypes.Where(static stereotype => stereotype.Tags.Length > 0)];
    List<string> lines = [];
    foreach ((string name, string[] tags) in tagged)
    {
      foreach (string tag in tags)
      {
        lines.Add((tagged.Length > 1 ? "«" + name + "» " : "") + "{" + tag + "}");
      }
    }

    return lines;
  }

  private void AddStereotypes(ClassNode classNode, IStereotypedElement stereotypedElement)
  {
    foreach (AppliedStereotype appliedStereotype in stereotypedElement.Stereotypes)
    {
      classNode.Annotations.Add(appliedStereotype.Name);
    }

    classNode.TaggedValues.AddRange(TaggedValueLines(stereotypedElement.Stereotypes.Select(static appliedStereotype =>
      (appliedStereotype.Name, appliedStereotype.TaggedValues.Where(static taggedValue => !taggedValue.IsDefault)
        .Select(static taggedValue => taggedValue.ToString()).ToArray()))));
    classNode.TaggedValues.AddRange(ClassDiagramFacts?.TaggedValues.GetValueOrDefault(classNode.Id) ?? []);
  }

  private IEnumerable<string> RelationNames(IStereotypedElement stereotypedElement) =>
    ClassDiagramFacts?.RelationStereotypes.GetValueOrDefault(stereotypedElement)
      ?? stereotypedElement.Stereotypes.Select(static appliedStereotype => appliedStereotype.Name);

  private ClassMember RoleLine(AssociationEnd associationEnd, string typeName)
  {
    ClassMember roleClassMember = Line(associationEnd.Role + " : " + typeName + " [" + associationEnd.Multiplicity + "]");
    roleClassMember.Stereotypes.AddRange(RelationNames(associationEnd));
    return roleClassMember;
  }

  private string EndLabel(AssociationEnd associationEnd) =>
    string.Concat(RelationNames(associationEnd).Select(static name => "«" + name + "» "))
      + associationEnd.Role + " " + associationEnd.Multiplicity;

  private string? RelationTitle(IStereotypedElement stereotypedElement)
  {
    string title = string.Join(" ", RelationNames(stereotypedElement).Select(static name => "«" + name + "»"));
    return title.Length == 0 ? null : PeleStatements.Text(title);
  }

  private static ClassNode Declare(ClassDb classDb, string name)
  {
    classDb.AddClass(name);
    classDb.SetClassLabel(name, PeleStatements.Text(name));
    return classDb.ClassesOrderedDictionary[name];
  }

  private static ClassMember Line(string text) => new("", MemberKind.Attribute) { Id = text };
}
