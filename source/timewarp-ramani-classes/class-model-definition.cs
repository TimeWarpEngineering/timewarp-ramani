#region Purpose
// The built class model: classes, enumerations, associations, generalizations and conformance findings.
#endregion
#region Design
// Names are stored as strings rather than object cycles so an ill-formed model (an unknown type, a
// generalization cycle) can still be handed to DefinitionValidator. Build throws on errors and returns
// the definition, warnings included, when the model is usable.
// Build copies every list. The definition does not share the builder's storage.
//
// Project:
// Keeps visible classes and relations, including attribute enumerations unless hidden.
// The view filters a validated model without running DefinitionValidator again.
//
// Name:
// Gets the model name given to ClassModel.Named.
//
// Classes:
// Gets the classes, in declaration order.
//
// Enumerations:
// Gets the enumerations, in declaration order.
//
// Associations:
// Gets the associations, aggregations and compositions, in declaration order.
//
// Generalizations:
// Gets the generalizations, in declaration order.
//
// ProfileApplications:
// Gets the applied profiles, in the order ApplyProfile was called.
//
// Diagnostics:
// Gets the conformance findings. Errors never appear here: ClassModelBuilder.Build throws first.
//
// RecordEmission:
// Gets whether Ramani's generator emits records for this model, as set by ClassModelBuilder.Records.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ClassModelDefinition
{
  internal ClassModelDefinition
  (
    string name,
    IReadOnlyList<ModelClass> classes,
    IReadOnlyList<ModelEnumeration> enumerations,
    IReadOnlyList<Association> associations,
    IReadOnlyList<Generalization> generalizations,
    IReadOnlyList<ProfileApplication> profileApplications,
    IReadOnlyList<ConformanceDiagnostic> diagnostics,
    RecordEmission recordEmission
  )
  {
    Name = name;
    Classes = classes;
    Enumerations = enumerations;
    Associations = associations;
    Generalizations = generalizations;
    ProfileApplications = profileApplications;
    Diagnostics = diagnostics;
    RecordEmission = recordEmission;
  }

  public string Name { get; }

  public IReadOnlyList<ModelClass> Classes { get; }

  public IReadOnlyList<ModelEnumeration> Enumerations { get; }

  public IReadOnlyList<Association> Associations { get; }

  public IReadOnlyList<Generalization> Generalizations { get; }

  public IReadOnlyList<ProfileApplication> ProfileApplications { get; }

  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  public RecordEmission RecordEmission { get; }

  public ClassModelDefinition Project(IReadOnlySet<string> names, bool hideEnumerations = false)
  {
    ArgumentNullException.ThrowIfNull(names);
    ModelClass[] shown = Classes.Where(modelClass => names.Contains(modelClass.Name)).ToArray();
    HashSet<string> types = shown.SelectMany(modelClass => modelClass.Attributes)
      .Select(modelAttribute => ModelTypes.Bare(modelAttribute.TypeName)).ToHashSet(StringComparer.Ordinal);
    return new ClassModelDefinition
    (
      Name, shown,
      hideEnumerations ? [] : Enumerations.Where(modelEnumeration => names.Contains(modelEnumeration.Name) || types.Contains(modelEnumeration.Name)).ToArray(),
      Associations.Where(association => names.Contains(association.End1AssociationEnd.TypeName) && names.Contains(association.End2AssociationEnd.TypeName)).ToArray(),
      Generalizations.Where(generalization => names.Contains(generalization.Specific) && names.Contains(generalization.General)).ToArray(),
      ProfileApplications, Diagnostics, RecordEmission
    );
  }
}
