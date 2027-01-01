#region Purpose
// Turns a statically read ClassModelModel into a run-time ClassModelDefinition and a Pele ClassDb.
#endregion
#region Design
// ToDefinition replays the model into ClassModelBuilder with records off, because a statically read model has
// no generated records: every operation becomes an untyped operation (name, parameters, return), which records
// off allows (CM018 applies only with records on). Classes, abstract classes, enumerations, attributes
// (derived or not), invariants, associations, aggregations and compositions with their navigability, and
// generalizations carry over. What needs the target's types does not: applied stereotypes and profiles (a
// stereotype is a record in the target assembly) and operation conditions (lambdas over generated records).
// ToClassDb supplies stereotype names, class and enumeration tags and operation conditions alongside the
// replayed definition. Enum constants already hold the member name, so they need no string quotes.
// Replay preserves declaration order. Match each relation by index and keep its names on the replayed
// objects so parallel associations between the same types retain distinct labels.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class ClassModelConversion
{
  public static ClassModelDefinition ToDefinition(ClassModelModel classModelModel)
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named(classModelModel.Name).Records(RecordEmission.Off);
    foreach (ClassModelEnum classModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      classModelBuilder.Enumeration(classModelEnum.Name, enumerationBuilder =>
      {
        foreach (string literal in classModelEnum.LiteralsEquatableArray)
        {
          enumerationBuilder.Literal(literal);
        }
      });
    }

    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      Action<ClassBuilder> configure = classBuilder => Configure(classBuilder, classModelClass);
      if (classModelClass.IsAbstract)
      {
        classModelBuilder.Abstract(classModelClass.Name, configure);
      }
      else
      {
        classModelBuilder.Class(classModelClass.Name, configure);
      }
    }

    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      Action<AssociationEndBuilder>? end1 = classModelAssociation.IsNavigable1 ? null : static associationEndBuilder => associationEndBuilder.NonNavigable();
      Action<AssociationEndBuilder>? end2 = classModelAssociation.IsNavigable2 ? null : static associationEndBuilder => associationEndBuilder.NonNavigable();
      switch (classModelAssociation.ClassModelAssociationKind)
      {
        case ClassModelAssociationKind.Composite:
          classModelBuilder.Composition(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.FirstClassModelMultiplicity.Text, classModelAssociation.Type2, classModelAssociation.Role2, classModelAssociation.SecondClassModelMultiplicity.Text, end1, end2);
          break;
        case ClassModelAssociationKind.Shared:
          classModelBuilder.Aggregation(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.FirstClassModelMultiplicity.Text, classModelAssociation.Type2, classModelAssociation.Role2, classModelAssociation.SecondClassModelMultiplicity.Text, end1, end2);
          break;
        default:
          classModelBuilder.Association(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.FirstClassModelMultiplicity.Text, classModelAssociation.Type2, classModelAssociation.Role2, classModelAssociation.SecondClassModelMultiplicity.Text, end1, end2);
          break;
      }
    }

    foreach (ClassModelGeneralization classModelGeneralization in classModelModel.GeneralizationsEquatableArray)
    {
      classModelBuilder.Generalization(classModelGeneralization.Specific, classModelGeneralization.General);
    }

    return classModelBuilder.Build();
  }

  public static ClassDb ToClassDb(ClassModelDefinition classModelDefinition, ClassModelModel classModelModel, ClassDiagramOptions? classDiagramOptions)
  {
    ClassDiagramFacts classDiagramFacts = new();
    foreach (ClassModelEnum classModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      AddClassifier(classDiagramFacts, classModelEnum.Name, classModelEnum.StereotypesEquatableArray);
    }

    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      AddClassifier(classDiagramFacts, classModelClass.Name, classModelClass.StereotypesEquatableArray);
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        classDiagramFacts.Stereotypes[(classModelClass.Name, classModelAttribute.Name)] = Names(classModelAttribute.StereotypesEquatableArray);
      }

      foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
      {
        classDiagramFacts.Operations[(classModelClass.Name, classModelOperation.Name)] = new OperationFacts
        (
          Conditions(classModelOperation, ClassModelConditionKind.Pre),
          Conditions(classModelOperation, ClassModelConditionKind.Post),
          classModelOperation.IsGuarded
        );
      }
    }

    for (int index = 0; index < classModelDefinition.Associations.Count; index++)
    {
      Classes.Uml.Association association = classModelDefinition.Associations[index];
      ClassModelAssociation classModelAssociation = classModelModel.AssociationsEquatableArray[index];
      classDiagramFacts.RelationStereotypes[association] = Names(classModelAssociation.StereotypesEquatableArray);
      classDiagramFacts.RelationStereotypes[association.End1AssociationEnd] = Names(classModelAssociation.Stereotypes1EquatableArray);
      classDiagramFacts.RelationStereotypes[association.End2AssociationEnd] = Names(classModelAssociation.Stereotypes2EquatableArray);
    }

    for (int index = 0; index < classModelDefinition.Generalizations.Count; index++)
    {
      classDiagramFacts.RelationStereotypes[classModelDefinition.Generalizations[index]] =
        Names(classModelModel.GeneralizationsEquatableArray[index].StereotypesEquatableArray);
    }

    return RamaniClassDiagram.ToClassDb(classModelDefinition, classDiagramOptions, classDiagramFacts);
  }

  private static void AddClassifier(ClassDiagramFacts classDiagramFacts, string name, EquatableArray<ClassModelStereotype> stereotypesEquatableArray)
  {
    classDiagramFacts.Stereotypes[(name, null)] = Names(stereotypesEquatableArray);
    classDiagramFacts.TaggedValues[name] = ClassDiagramWriter.TaggedValueLines(stereotypesEquatableArray.Select(static classModelStereotype =>
      (classModelStereotype.Name, classModelStereotype.TagsEquatableArray.Where(static classModelTag => !classModelTag.IsDefault)
        .Select(static classModelTag => classModelTag.IsEnum && classModelTag.Value is string member
          ? classModelTag.Name + " = " + member
          : new Classes.Uml.TaggedValue(classModelTag.Name, classModelTag.Value, false).ToString()).ToArray())));
  }

  private static string[] Names(EquatableArray<ClassModelStereotype> stereotypesEquatableArray) =>
    [.. stereotypesEquatableArray.Select(static classModelStereotype => classModelStereotype.Name)];

  private static string[] Conditions(ClassModelOperation classModelOperation, ClassModelConditionKind classModelConditionKind) =>
    [.. classModelOperation.ConditionsEquatableArray.Where(classModelCondition => classModelCondition.ClassModelConditionKind == classModelConditionKind).Select(static classModelCondition => classModelCondition.Name)];

  private static void Configure(ClassBuilder classBuilder, ClassModelClass classModelClass)
  {
    foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
    {
      bool isDerived = classModelAttribute.IsDerived;
      classBuilder.Attribute(classModelAttribute.Name, classModelAttribute.TypeName, classModelAttribute.ClassModelMultiplicity.Text, attributeBuilder =>
      {
        if (isDerived)
        {
          attributeBuilder.Derived();
        }
      });
    }

    foreach (ClassModelInvariant classModelInvariant in classModelClass.InvariantsEquatableArray)
    {
      classBuilder.Invariant(classModelInvariant.Name, classModelInvariant.Predicate);
    }

    foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
    {
      classBuilder.Operation(classModelOperation.Name, operationSignatureBuilder =>
      {
        foreach (ClassModelParameter classModelParameter in classModelOperation.ParametersEquatableArray)
        {
          operationSignatureBuilder.Parameter(classModelParameter.Name, classModelParameter.TypeName, classModelParameter.ClassModelMultiplicity.Text);
        }

        if (classModelOperation.ReturnType is string returnType)
        {
          operationSignatureBuilder.Returns(returnType, classModelOperation.ReturnClassModelMultiplicity.Text);
        }
      });
    }
  }
}
