#region Purpose
// Turns a statically read ClassModelModel into a run-time ClassModelDefinition and a Pele ClassDb.
#endregion
#region Design
// ToDefinition replays the model into ClassModelBuilder with records off, because a statically read model has
// no generated records: every operation becomes an untyped operation (name, parameters, return), which records
// off allows (CM018 applies only with records on). Classes, abstract classes, enumerations, attributes
// (derived or not), invariants, associations, aggregations and compositions with their navigability, and
// generalizations carry over. What needs the target's types does not: applied stereotypesEquatableArray and profiles (a
// stereotype is a record in the target assembly) and operation conditions (lambdas over generated records).
// ToClassDb draws the definition with RamaniClassDiagram, then puts back what the diagram shows of the rest:
// each applied stereotype of a class, an enumeration or an attribute as its annotation or member stereotype,
// and each operation's `pre Op.Name` and `post Op.Name` lines, in the order ClassDiagramWriter writes them.
// Stereotypes on associations and generalizations, and tagged values, are not drawn from source.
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
      switch (classModelAssociation.Kind)
      {
        case "Composite":
          classModelBuilder.Composition(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.Multiplicity1, classModelAssociation.Type2, classModelAssociation.Role2, classModelAssociation.Multiplicity2, end1, end2);
          break;
        case "Shared":
          classModelBuilder.Aggregation(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.Multiplicity1, classModelAssociation.Type2, classModelAssociation.Role2, classModelAssociation.Multiplicity2, end1, end2);
          break;
        default:
          classModelBuilder.Association(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.Multiplicity1, classModelAssociation.Type2, classModelAssociation.Role2, classModelAssociation.Multiplicity2, end1, end2);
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
    ClassDb classDb = RamaniClassDiagram.ToClassDb(classModelDefinition, classDiagramOptions);
    foreach (ClassModelEnum classModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      if (classDb.ClassesOrderedDictionary.TryGetValue(classModelEnum.Name, out ClassNode? enumClassNode))
      {
        AddAnnotations(enumClassNode, classModelEnum.StereotypesEquatableArray);
      }
    }

    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      if (!classDb.ClassesOrderedDictionary.TryGetValue(classModelClass.Name, out ClassNode? classNode))
      {
        continue;
      }

      AddAnnotations(classNode, classModelClass.StereotypesEquatableArray);
      for (int index = 0; index < classModelClass.AttributesEquatableArray.Length && index < classNode.Members.Count; index++)
      {
        foreach (ClassModelStereotype classModelStereotype in classModelClass.AttributesEquatableArray[index].StereotypesEquatableArray)
        {
          classNode.Members[index].Stereotypes.Add(classModelStereotype.Name);
        }
      }

      foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
      {
        AddConditions(classNode, classModelOperation, "Pre", "pre ");
        AddConditions(classNode, classModelOperation, "Post", "post ");
      }
    }

    return classDb;
  }

  private static void Configure(ClassBuilder classBuilder, ClassModelClass classModelClass)
  {
    foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
    {
      bool isDerived = classModelAttribute.IsDerived;
      classBuilder.Attribute(classModelAttribute.Name, classModelAttribute.TypeName, classModelAttribute.Multiplicity, attributeBuilder =>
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
          operationSignatureBuilder.Parameter(classModelParameter.Name, classModelParameter.TypeName, classModelParameter.Multiplicity);
        }

        if (classModelOperation.ReturnType is string returnType)
        {
          operationSignatureBuilder.Returns(returnType, classModelOperation.ReturnMultiplicity);
        }
      });
    }
  }

  private static void AddAnnotations(ClassNode classNode, EquatableArray<ClassModelStereotype> stereotypesEquatableArray)
  {
    foreach (ClassModelStereotype classModelStereotype in stereotypesEquatableArray)
    {
      classNode.Annotations.Add(classModelStereotype.Name);
    }
  }

  private static void AddConditions(ClassNode classNode, ClassModelOperation classModelOperation, string kind, string prefix)
  {
    foreach (ClassModelCondition classModelCondition in classModelOperation.ConditionsEquatableArray)
    {
      if (classModelCondition.Kind == kind)
      {
        classNode.Methods.Add(new ClassMember("", "attribute") { Id = prefix + classModelOperation.Name + "." + classModelCondition.Name });
      }
    }
  }
}
