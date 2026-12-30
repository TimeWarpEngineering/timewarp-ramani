#region Purpose
// Preserve the signatures and semantics of the constituent DSL relationships.
#endregion

namespace TimeWarp.Ramani.Models;

public sealed partial class ModelBuilder
{
  public ModelBuilder Association
  (
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2,
    Action<AssociationEndBuilder>? end1 = null,
    Action<AssociationEndBuilder>? end2 = null,
    Action<StereotypeBuilder>? configure = null
  )
  {
    ClassModelBuilder.Association(type1, role1, multiplicity1, type2, role2, multiplicity2, end1, end2, configure);
    return this;
  }

  public ModelBuilder Aggregation
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity,
    Action<AssociationEndBuilder>? wholeEnd = null,
    Action<AssociationEndBuilder>? partEnd = null,
    Action<StereotypeBuilder>? configure = null
  )
  {
    ClassModelBuilder.Aggregation(whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, wholeEnd, partEnd, configure);
    return this;
  }

  public ModelBuilder Composition
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity,
    Action<AssociationEndBuilder>? wholeEnd = null,
    Action<AssociationEndBuilder>? partEnd = null,
    Action<StereotypeBuilder>? configure = null
  )
  {
    ClassModelBuilder.Composition(whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, wholeEnd, partEnd, configure);
    return this;
  }

  public ModelBuilder Generalization(string specific, string general)
  {
    ClassModelBuilder.Generalization(specific, general);
    return this;
  }

  public ModelBuilder Generalization(string specific, string general, Action<StereotypeBuilder> configure)
  {
    ClassModelBuilder.Generalization(specific, general, configure);
    return this;
  }

  public ModelBuilder Actor(string name, string? label = null)
  {
    UseCaseModelBuilder.Actor(name, label);
    return this;
  }

  public ModelBuilder Subject(string name, string? label = null, string? classifier = null)
  {
    UseCaseModelBuilder.Subject(name, label, classifier);
    return this;
  }

  public ModelBuilder Associate(string actor, string useCase)
  {
    UseCaseModelBuilder.Associate(actor, useCase);
    return this;
  }

  public ModelBuilder Include(string includingCase, string addition)
  {
    UseCaseModelBuilder.Include(includingCase, addition);
    return this;
  }

  public ModelBuilder Extend(string extension, string extendedCase, string extensionPoint, string? condition = null)
  {
    UseCaseModelBuilder.Extend(extension, extendedCase, extensionPoint, condition);
    return this;
  }

  public ModelBuilder Extend
  (
    string extension,
    string extendedCase,
    IReadOnlyList<string> extensionPoints,
    string? condition = null
  )
  {
    UseCaseModelBuilder.Extend(extension, extendedCase, extensionPoints, condition);
    return this;
  }

  public ModelBuilder Generalize(string specific, string general)
  {
    UseCaseModelBuilder.Generalize(specific, general);
    return this;
  }

  public ModelBuilder Depends(string client, string supplier, bool allowCycle = false, string? because = null)
  {
    PackageModelBuilder.Depends(client, supplier, allowCycle, because);
    return this;
  }

  public ModelBuilder Import
  (
    string importing,
    string imported,
    PackageImportVisibility packageImportVisibility = PackageImportVisibility.Public
  )
  {
    PackageModelBuilder.Import(importing, imported, packageImportVisibility);
    return this;
  }

  public ModelBuilder Merge(string receiving, string merged)
  {
    PackageModelBuilder.Merge(receiving, merged);
    return this;
  }

  public ModelBuilder IsolateChildren(string parent)
  {
    PackageModelBuilder.IsolateChildren(parent);
    return this;
  }

  private ModelBuilder Unowned(string name)
  {
    Errors.Add($"UM003: '{name}' must be declared inside a package.");
    return this;
  }

  public ModelBuilder Class(string name, Action<ClassBuilder> configure) => Unowned(name);

  public ModelBuilder Abstract(string name, Action<ClassBuilder> configure) => Unowned(name);

  public ModelBuilder Interaction(string name, Action<InteractionBuilder> configure) => Unowned(name);

  public ModelBuilder StateMachine(string name, string className, string? enumeration = null) => Unowned(name);

  public ModelUseCaseBuilder<ModelBuilder> UseCase(string name, string? label = null)
  {
    Unowned(name);
    return new(this, this, name, null, label);
  }
}
