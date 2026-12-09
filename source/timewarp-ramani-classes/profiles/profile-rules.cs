#region Purpose
// The profile rules DefinitionValidator runs: CM013, CM014, CM016 and the CM017 constraint warnings.
#endregion
#region Design
// CM013: a stereotype is applied to an element whose metaclass it does not extend (12.3.3.5).
// CM014: an applied profile has an isRequired extension, and an element of that metaclass carries neither
// the stereotype nor a specialization of it.
// CM016: a stereotype is applied in a model that does not apply its profile, or the record is not nested
// in a Profile at all.
// CM017: a [StereotypeConstraint] predicate returns false. It is a warning stored on the definition, as
// CM004 is, because only the run time can execute it. Constraints run only when the model has no error,
// so a predicate never reads an element the structural rules rejected.
// Properties are attributes and association ends, navigable or not: a non-navigable end is still a
// Property, owned by the association. Operations carry no stereotypes yet, so a required Operation
// extension flags each one.
// CM015 (a tag argument that is missing, not constant or mistyped) is the generator's; at run time the
// C# compiler has already checked the call.
//
// Check:
// Reports CM013, CM014 and CM016.
//
// CheckConstraints:
// Runs every applied stereotype's constraints and reports each false result as CM017.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class ProfileRules
{
  public static void Check(ClassModelDefinition classModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    List<(string Element, IStereotypedElement StereotypedElement)> elements = Elements(classModelDefinition);
    foreach ((string element, IStereotypedElement stereotypedElement) in elements)
    {
      foreach (AppliedStereotype appliedStereotype in stereotypedElement.Stereotypes)
      {
        if (!appliedStereotype.Metaclasses.Contains(stereotypedElement.Metaclass))
        {
          string extended = appliedStereotype.Metaclasses.Count == 0 ? "no metaclass" : string.Join(", ", appliedStereotype.Metaclasses);
          diagnostics.Add
          (
            Error
            (
              "CM013",
              $"CM013: «{appliedStereotype.Name}» extends {extended}, so it cannot be applied to {element} (UML 2.5.1 12.3.3.5)."
            )
          );
        }

        if (appliedStereotype.ProfileType is null)
        {
          diagnostics.Add
          (
            Error
            (
              "CM016",
              $"CM016: «{appliedStereotype.Name}» on {element} is not owned by a profile. Declare the record inside a class that derives Profile."
            )
          );
        }
        else if (!IsApplied(classModelDefinition, appliedStereotype.ProfileType))
        {
          diagnostics.Add
          (
            Error
            (
              "CM016",
              $"CM016: «{appliedStereotype.Name}» on {element} belongs to profile '{appliedStereotype.ProfileType.Name}', which model '{classModelDefinition.Name}' does not apply. Call ApplyProfile<{appliedStereotype.ProfileType.Name}>()."
            )
          );
        }
      }
    }

    foreach (ProfileApplication profileApplication in classModelDefinition.ProfileApplications)
    {
      foreach (Extension extension in profileApplication.Extensions)
      {
        if (!extension.IsRequired)
        {
          continue;
        }

        foreach ((string element, IStereotypedElement stereotypedElement) in elements)
        {
          if (stereotypedElement.Metaclass == extension.Metaclass && !Carries(stereotypedElement, extension.StereotypeType))
          {
            diagnostics.Add
            (
              Error
              (
                "CM014",
                $"CM014: {element} has no «{extension.StereotypeName}». Profile '{profileApplication.ProfileName}' requires it on every {extension.Metaclass} (isRequired)."
              )
            );
          }
        }
      }
    }
  }

  public static void CheckConstraints(ClassModelDefinition classModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach ((string element, IStereotypedElement stereotypedElement) in Elements(classModelDefinition))
    {
      foreach (AppliedStereotype appliedStereotype in stereotypedElement.Stereotypes)
      {
        foreach (StereotypeConstraint stereotypeConstraint in appliedStereotype.Constraints)
        {
          if (stereotypeConstraint.AppliesTo(stereotypedElement) && !stereotypeConstraint.Holds(stereotypedElement))
          {
            diagnostics.Add
            (
              new ConformanceDiagnostic
              (
                "CM017",
                ConformanceSeverity.Warning,
                $"CM017: {element} fails constraint '{stereotypeConstraint.Name}' of «{appliedStereotype.Name}»."
              )
            );
          }
        }
      }
    }
  }

  private static List<(string Element, IStereotypedElement StereotypedElement)> Elements(ClassModelDefinition classModelDefinition)
  {
    List<(string, IStereotypedElement)> elements = [];
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      elements.Add(($"class '{modelClass.Name}'", modelClass));
      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        elements.Add(($"attribute '{modelClass.Name}.{modelAttribute.Name}'", modelAttribute));
      }

      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        elements.Add(($"operation '{modelClass.Name}.{modelOperation.Name}'", modelOperation));
      }
    }

    foreach (ModelEnumeration modelEnumeration in classModelDefinition.Enumerations)
    {
      elements.Add(($"enumeration '{modelEnumeration.Name}'", modelEnumeration));
    }

    foreach (Association association in classModelDefinition.Associations)
    {
      elements.Add
      (
        (
          $"association '{association.End1AssociationEnd.TypeName}.{association.End1AssociationEnd.Role}' — '{association.End2AssociationEnd.TypeName}.{association.End2AssociationEnd.Role}'",
          association
        )
      );
      elements.Add(($"association end '{association.End1AssociationEnd.TypeName}.{association.End1AssociationEnd.Role}'", association.End1AssociationEnd));
      elements.Add(($"association end '{association.End2AssociationEnd.TypeName}.{association.End2AssociationEnd.Role}'", association.End2AssociationEnd));
    }

    foreach (Generalization generalization in classModelDefinition.Generalizations)
    {
      elements.Add(($"generalization '{generalization.Specific}' → '{generalization.General}'", generalization));
    }

    return elements;
  }

  private static bool IsApplied(ClassModelDefinition classModelDefinition, Type profileType)
  {
    foreach (ProfileApplication profileApplication in classModelDefinition.ProfileApplications)
    {
      if (profileApplication.ProfileType == profileType)
      {
        return true;
      }
    }

    return false;
  }

  private static bool Carries(IStereotypedElement stereotypedElement, Type stereotypeType)
  {
    foreach (AppliedStereotype appliedStereotype in stereotypedElement.Stereotypes)
    {
      if (appliedStereotype.Is(stereotypeType))
      {
        return true;
      }
    }

    return false;
  }

  private static ConformanceDiagnostic Error(string id, string message) => new(id, ConformanceSeverity.Error, message);
}
