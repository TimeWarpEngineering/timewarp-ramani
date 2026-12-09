#region Purpose
// The generator's copy of the profile rules: CM013, CM014 and CM016.
#endregion
#region Design
// Same rules and wording as ProfileRules in TimeWarp.Ramani.Classes, over the equatable model. CM013 and
// CM016 are reported at the Apply call; CM014 at the chain. Properties are attributes, which carry no
// stereotypes until attributes take a configure lambda, so a required Property extension flags each one.
// Operations carry none either, so a required Operation extension flags each operation the same way.
// Constraints (CM017) need the compiled predicate, so only ClassModelBuilder.Build runs them.
//
// Validate:
// Reports the profile rules for one model.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class GeneratorProfileValidator
{
  public static void Validate(ClassModelModel classModelModel, List<DiagnosticInfo> diagnostics)
  {
    List<(string Element, string Metaclass, EquatableArray<ClassModelStereotype> StereotypesEquatableArray)> elements = Elements(classModelModel);
    HashSet<string> applied = new(StringComparer.Ordinal);
    foreach (ClassModelProfile classModelProfile in classModelModel.ProfilesEquatableArray)
    {
      applied.Add(classModelProfile.TypeName);
    }

    foreach ((string element, string metaclass, EquatableArray<ClassModelStereotype> stereotypesEquatableArray) in elements)
    {
      foreach (ClassModelStereotype classModelStereotype in stereotypesEquatableArray)
      {
        if (!classModelStereotype.MetaclassesEquatableArray.Contains(metaclass))
        {
          string extended = classModelStereotype.MetaclassesEquatableArray.Length == 0 ? "no metaclass" : string.Join(", ", classModelStereotype.MetaclassesEquatableArray);
          diagnostics.Add(At(ClassModelDiagnostics.MetaclassDiagnosticDescriptor, classModelModel, classModelStereotype, "«" + classModelStereotype.Name + "» extends " + extended + ", so it cannot be applied to " + element + " (UML 2.5.1 12.3.3.5)"));
        }

        if (classModelStereotype.ProfileTypeName is null)
        {
          diagnostics.Add(At(ClassModelDiagnostics.ProfileApplicationDiagnosticDescriptor, classModelModel, classModelStereotype, "«" + classModelStereotype.Name + "» on " + element + " is not owned by a profile. Declare the record inside a class that derives Profile"));
        }
        else if (!applied.Contains(classModelStereotype.ProfileTypeName))
        {
          string profile = Simple(classModelStereotype.ProfileTypeName);
          diagnostics.Add(At(ClassModelDiagnostics.ProfileApplicationDiagnosticDescriptor, classModelModel, classModelStereotype, "«" + classModelStereotype.Name + "» on " + element + " belongs to profile '" + profile + "', which model '" + classModelModel.Name + "' does not apply. Call ApplyProfile<" + profile + ">()"));
        }
      }
    }

    foreach (ClassModelProfile classModelProfile in classModelModel.ProfilesEquatableArray)
    {
      foreach (ClassModelExtension classModelExtension in classModelProfile.ExtensionsEquatableArray)
      {
        if (!classModelExtension.IsRequired)
        {
          continue;
        }

        foreach ((string element, string metaclass, EquatableArray<ClassModelStereotype> stereotypesEquatableArray) in elements)
        {
          if (metaclass == classModelExtension.Metaclass && !Carries(stereotypesEquatableArray, classModelExtension.StereotypeTypeName))
          {
            diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                ClassModelDiagnostics.RequiredExtensionDiagnosticDescriptor,
                classModelModel.LocationInfo,
                classModelModel.Name,
                element + " has no «" + classModelExtension.StereotypeName + "». Profile '" + classModelProfile.Name + "' requires it on every " + classModelExtension.Metaclass + " (isRequired)"
              )
            );
          }
        }
      }
    }
  }

  private static List<(string, string, EquatableArray<ClassModelStereotype>)> Elements(ClassModelModel classModelModel)
  {
    EquatableArray<ClassModelStereotype> noneEquatableArray = new(ImmutableArray<ClassModelStereotype>.Empty);
    List<(string, string, EquatableArray<ClassModelStereotype>)> elements = [];
    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      elements.Add(("class '" + classModelClass.Name + "'", "Class", classModelClass.StereotypesEquatableArray));
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        elements.Add(("attribute '" + classModelClass.Name + "." + classModelAttribute.Name + "'", "Property", noneEquatableArray));
      }

      foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
      {
        elements.Add(("operation '" + classModelClass.Name + "." + classModelOperation.Name + "'", "Operation", noneEquatableArray));
      }
    }

    foreach (ClassModelEnum classModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      elements.Add(("enumeration '" + classModelEnum.Name + "'", "Enumeration", classModelEnum.StereotypesEquatableArray));
    }

    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      string name = "association '" + classModelAssociation.Type1 + "." + classModelAssociation.Role1 + "' — '" + classModelAssociation.Type2 + "." + classModelAssociation.Role2 + "'";
      elements.Add((name, "Association", classModelAssociation.StereotypesEquatableArray));
    }

    foreach (ClassModelGeneralization classModelGeneralization in classModelModel.GeneralizationsEquatableArray)
    {
      elements.Add(("generalization '" + classModelGeneralization.Specific + "' → '" + classModelGeneralization.General + "'", "Generalization", classModelGeneralization.StereotypesEquatableArray));
    }

    return elements;
  }

  private static bool Carries(EquatableArray<ClassModelStereotype> stereotypesEquatableArray, string stereotypeTypeName)
  {
    foreach (ClassModelStereotype classModelStereotype in stereotypesEquatableArray)
    {
      if (classModelStereotype.GeneralsEquatableArray.Contains(stereotypeTypeName))
      {
        return true;
      }
    }

    return false;
  }

  private static string Simple(string typeName)
  {
    int dot = typeName.LastIndexOf('.');
    return dot < 0 ? typeName : typeName.Substring(dot + 1);
  }

  private static DiagnosticInfo At(DiagnosticDescriptor diagnosticDescriptor, ClassModelModel classModelModel, ClassModelStereotype classModelStereotype, string detail) =>
    DiagnosticInfo.Create(diagnosticDescriptor, classModelStereotype.LocationInfo, classModelModel.Name, detail);
}
