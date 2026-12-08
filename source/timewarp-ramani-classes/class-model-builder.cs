#region Purpose
// Top-level fluent builder: `ClassModel.Named(name) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<ClassModelDefinition>. Nested builders return the parent from Done.
// A class or enumeration that never reaches Done, and was not opened with a lambda, is not in the model.
// Association, Aggregation and Composition take the two ends as (owning type, role, multiplicity). The role
// is the navigation on that type. For Aggregation and Composition the first type is the whole and the
// second is the part, so the call reads "JournalEntry is composed of Lines of JournalLine".
// Build copies the lists. Complete on a nested builder copies that builder's lists. The definition
// does not share the builder's storage, so a later Class, Attribute or Literal cannot change it.
// Build runs DefinitionValidator. An error throws. A warning is stored on the definition.
// The invariant predicate is a C# expression string. A lambda cannot name the generated record in the
// compilation that declares the chain, because the generator emits that record from the chain.
//
// Class:
// Starts a concrete class. Call ClassBuilder.Done to return here.
// Declares a concrete class configured by configure.
//
// Abstract:
// Starts an abstract class. Call ClassBuilder.Done to return here.
// Declares an abstract class configured by configure.
//
// Enumeration:
// Starts an enumeration. Call EnumerationBuilder.Done to return here.
// Declares an enumeration configured by configure.
//
// Association:
// Declares a plain association. Each triple is the owning type, the role on that type, and the
// multiplicity.
//
// Aggregation:
// Declares a shared aggregation. whole aggregates part.
//
// Composition:
// Declares a composition. whole is the composite and part is the part.
//
// Build:
// Builds the model. Throws when DefinitionValidator reports an error.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ClassModelBuilder : IBuilder<ClassModelDefinition>
{
  private readonly string Name;
  private readonly List<ModelClass> Classes = [];
  private readonly List<ModelEnumeration> Enumerations = [];
  private readonly List<Association> Associations = [];
  private readonly List<Generalization> Generalizations = [];

  internal ClassModelBuilder(string name)
  {
    Name = name;
  }

  public ClassBuilder Class(string name) => StartClass(name, isAbstract: false);

  public ClassModelBuilder Class(string name, Action<ClassBuilder> configure) =>
    ConfigureClass(name, isAbstract: false, configure);

  public ClassBuilder Abstract(string name) => StartClass(name, isAbstract: true);

  public ClassModelBuilder Abstract(string name, Action<ClassBuilder> configure) =>
    ConfigureClass(name, isAbstract: true, configure);

  public EnumerationBuilder Enumeration(string name)
  {
    RequireClassifier(name);
    return new EnumerationBuilder(this, name, configuredByLambda: false);
  }

  public ClassModelBuilder Enumeration(string name, Action<EnumerationBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    RequireClassifier(name);
    EnumerationBuilder enumerationBuilder = new(this, name, configuredByLambda: true);
    configure(enumerationBuilder);
    AddEnumeration(enumerationBuilder.Complete());
    return this;
  }

  public ClassModelBuilder Association
  (
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2
  ) => AddAssociation(AggregationKind.None, type1, role1, multiplicity1, type2, role2, multiplicity2);

  public ClassModelBuilder Aggregation
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity
  ) => AddAssociation(AggregationKind.Shared, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity);

  public ClassModelBuilder Composition
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity
  ) => AddAssociation(AggregationKind.Composite, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity);

  public ClassModelBuilder Generalization(string specific, string general)
  {
    ArgumentException.ThrowIfNullOrEmpty(specific);
    ArgumentException.ThrowIfNullOrEmpty(general);
    Generalizations.Add(new Generalization(specific, general));
    return this;
  }

  public ClassModelDefinition Build()
  {
    IReadOnlyList<ModelClass> classes = Classes.ToArray();
    IReadOnlyList<ModelEnumeration> enumerations = Enumerations.ToArray();
    IReadOnlyList<Association> associations = Associations.ToArray();
    IReadOnlyList<Generalization> generalizations = Generalizations.ToArray();
    ClassModelDefinition draftClassModelDefinition = new(Name, classes, enumerations, associations, generalizations, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draftClassModelDefinition);
    ConformanceDiagnostic? errorConformanceDiagnostic = null;
    foreach (ConformanceDiagnostic conformanceDiagnostic in diagnostics)
    {
      if (conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error)
      {
        errorConformanceDiagnostic = conformanceDiagnostic;
        break;
      }
    }

    if (errorConformanceDiagnostic is not null)
    {
      throw new InvalidOperationException(errorConformanceDiagnostic.Message);
    }

    return new ClassModelDefinition(Name, classes, enumerations, associations, generalizations, diagnostics.ToArray());
  }

  internal void AddClass(ModelClass modelClass) => Classes.Add(modelClass);

  internal void AddEnumeration(ModelEnumeration modelEnumeration) => Enumerations.Add(modelEnumeration);

  private ClassBuilder StartClass(string name, bool isAbstract)
  {
    RequireClassifier(name);
    return new ClassBuilder(this, name, isAbstract, configuredByLambda: false);
  }

  private ClassModelBuilder ConfigureClass(string name, bool isAbstract, Action<ClassBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    RequireClassifier(name);
    ClassBuilder modelClassBuilder = new(this, name, isAbstract, configuredByLambda: true);
    configure(modelClassBuilder);
    AddClass(modelClassBuilder.Complete());
    return this;
  }

  private ClassModelBuilder AddAssociation
  (
    AggregationKind aggregationKind,
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2
  )
  {
    ArgumentException.ThrowIfNullOrEmpty(type1);
    ArgumentException.ThrowIfNullOrEmpty(role1);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity1);
    ArgumentException.ThrowIfNullOrEmpty(type2);
    ArgumentException.ThrowIfNullOrEmpty(role2);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity2);
    if (!CSharpNames.IsIdentifier(role1) || !CSharpNames.IsIdentifier(role2))
    {
      throw new InvalidOperationException($"Association roles '{role1}' and '{role2}' must be C# identifiers.");
    }

    Associations.Add
    (
      new Association
      (
        aggregationKind,
        new AssociationEnd(type1, role1, multiplicity1),
        new AssociationEnd(type2, role2, multiplicity2)
      )
    );
    return this;
  }

  private void RequireClassifier(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (!CSharpNames.IsIdentifier(name))
    {
      throw new InvalidOperationException($"Model '{Name}': '{name}' is not a C# identifier.");
    }

    foreach (ModelClass modelClass in Classes)
    {
      if (modelClass.Name == name)
      {
        throw new InvalidOperationException($"Model '{Name}': classifier '{name}' is already declared.");
      }
    }

    foreach (ModelEnumeration modelEnumeration in Enumerations)
    {
      if (modelEnumeration.Name == name)
      {
        throw new InvalidOperationException($"Model '{Name}': classifier '{name}' is already declared.");
      }
    }
  }
}
