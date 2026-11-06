#region Purpose
// The built class model: classes, enumerations, associations, generalizations and conformance findings.
#endregion
#region Design
// Names are stored as strings rather than object cycles so an ill-formed model (an unknown type, a
// generalization cycle) can still be handed to DefinitionValidator. Build throws on errors and returns
// the definition, warnings included, when the model is usable.
// Build copies every list. The definition does not share the builder's storage.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// A built class model (UML 2.5.1 classes, associations and generalizations).
/// </summary>
public sealed class ClassModelDefinition
{
  internal ClassModelDefinition
  (
    string name,
    IReadOnlyList<ModelClass> classes,
    IReadOnlyList<ModelEnumeration> enumerations,
    IReadOnlyList<Association> associations,
    IReadOnlyList<Generalization> generalizations,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    Name = name;
    Classes = classes;
    Enumerations = enumerations;
    Associations = associations;
    Generalizations = generalizations;
    Diagnostics = diagnostics;
  }

  /// <summary>Gets the model name given to <see cref="ClassModel.Named"/>.</summary>
  public string Name { get; }

  /// <summary>Gets the classes, in declaration order.</summary>
  public IReadOnlyList<ModelClass> Classes { get; }

  /// <summary>Gets the enumerations, in declaration order.</summary>
  public IReadOnlyList<ModelEnumeration> Enumerations { get; }

  /// <summary>Gets the associations, aggregations and compositions, in declaration order.</summary>
  public IReadOnlyList<Association> Associations { get; }

  /// <summary>Gets the generalizations, in declaration order.</summary>
  public IReadOnlyList<Generalization> Generalizations { get; }

  /// <summary>Gets the conformance findings. Errors never appear here: <see cref="ClassModelBuilder.Build"/> throws first.</summary>
  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }
}
