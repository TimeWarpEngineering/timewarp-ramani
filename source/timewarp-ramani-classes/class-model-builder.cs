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
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Builds a <see cref="ClassModelDefinition"/> from a fluent chain.
/// </summary>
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

  /// <summary>
  /// Starts a concrete class. Call <see cref="ClassBuilder.Done"/> to return here.
  /// </summary>
  /// <param name="name">The class name, unique among the model's classifiers.</param>
  /// <returns>The nested class builder.</returns>
  public ClassBuilder Class(string name) => StartClass(name, isAbstract: false);

  /// <summary>
  /// Declares a concrete class configured by <paramref name="configure"/>.
  /// </summary>
  /// <param name="name">The class name.</param>
  /// <param name="configure">Adds attributes and invariants. Do not call <see cref="ClassBuilder.Done"/> inside it.</param>
  /// <returns>This builder.</returns>
  public ClassModelBuilder Class(string name, Action<ClassBuilder> configure) =>
    ConfigureClass(name, isAbstract: false, configure);

  /// <summary>
  /// Starts an abstract class. Call <see cref="ClassBuilder.Done"/> to return here.
  /// </summary>
  /// <param name="name">The class name.</param>
  /// <returns>The nested class builder.</returns>
  public ClassBuilder Abstract(string name) => StartClass(name, isAbstract: true);

  /// <summary>
  /// Declares an abstract class configured by <paramref name="configure"/>.
  /// </summary>
  /// <param name="name">The class name.</param>
  /// <param name="configure">Adds attributes and invariants.</param>
  /// <returns>This builder.</returns>
  public ClassModelBuilder Abstract(string name, Action<ClassBuilder> configure) =>
    ConfigureClass(name, isAbstract: true, configure);

  /// <summary>
  /// Starts an enumeration. Call <see cref="EnumerationBuilder.Done"/> to return here.
  /// </summary>
  /// <param name="name">The enumeration name.</param>
  /// <returns>The nested enumeration builder.</returns>
  public EnumerationBuilder Enumeration(string name)
  {
    RequireClassifier(name);
    return new EnumerationBuilder(this, name, configuredByLambda: false);
  }

  /// <summary>
  /// Declares an enumeration configured by <paramref name="configure"/>.
  /// </summary>
  /// <param name="name">The enumeration name.</param>
  /// <param name="configure">Adds literals. Do not call <see cref="EnumerationBuilder.Done"/> inside it.</param>
  /// <returns>This builder.</returns>
  public ClassModelBuilder Enumeration(string name, Action<EnumerationBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    RequireClassifier(name);
    EnumerationBuilder enumeration = new(this, name, configuredByLambda: true);
    configure(enumeration);
    AddEnumeration(enumeration.Complete());
    return this;
  }

  /// <summary>
  /// Declares a plain association. Each triple is the owning type, the role on that type, and the multiplicity.
  /// </summary>
  /// <param name="type1">The type that owns <paramref name="role1"/>.</param>
  /// <param name="role1">The navigation on <paramref name="type1"/>.</param>
  /// <param name="multiplicity1">The multiplicity of <paramref name="role1"/>.</param>
  /// <param name="type2">The type that owns <paramref name="role2"/>.</param>
  /// <param name="role2">The navigation on <paramref name="type2"/>.</param>
  /// <param name="multiplicity2">The multiplicity of <paramref name="role2"/>.</param>
  /// <returns>This builder.</returns>
  public ClassModelBuilder Association
  (
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2
  ) => AddAssociation(AggregationKind.None, type1, role1, multiplicity1, type2, role2, multiplicity2);

  /// <summary>
  /// Declares a shared aggregation. <paramref name="whole"/> aggregates <paramref name="part"/>.
  /// </summary>
  /// <param name="whole">The whole. It owns <paramref name="wholeRole"/>.</param>
  /// <param name="wholeRole">The navigation on the whole.</param>
  /// <param name="wholeMultiplicity">The multiplicity of <paramref name="wholeRole"/>.</param>
  /// <param name="part">The part. It owns <paramref name="partRole"/>.</param>
  /// <param name="partRole">The navigation on the part.</param>
  /// <param name="partMultiplicity">The multiplicity of <paramref name="partRole"/>.</param>
  /// <returns>This builder.</returns>
  public ClassModelBuilder Aggregation
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity
  ) => AddAssociation(AggregationKind.Shared, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity);

  /// <summary>
  /// Declares a composition. <paramref name="whole"/> is the composite and <paramref name="part"/> is the part.
  /// </summary>
  /// <param name="whole">The composite. It owns <paramref name="wholeRole"/>.</param>
  /// <param name="wholeRole">The navigation on the composite.</param>
  /// <param name="wholeMultiplicity">The multiplicity of <paramref name="wholeRole"/>.</param>
  /// <param name="part">The part. A part type has at most one composition.</param>
  /// <param name="partRole">The navigation on the part.</param>
  /// <param name="partMultiplicity">The multiplicity of <paramref name="partRole"/>.</param>
  /// <returns>This builder.</returns>
  public ClassModelBuilder Composition
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity
  ) => AddAssociation(AggregationKind.Composite, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity);

  /// <summary>
  /// Declares that <paramref name="specific"/> specializes <paramref name="general"/>.
  /// </summary>
  /// <param name="specific">The subclass.</param>
  /// <param name="general">The superclass.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when either name is empty.</exception>
  public ClassModelBuilder Generalization(string specific, string general)
  {
    ArgumentException.ThrowIfNullOrEmpty(specific);
    ArgumentException.ThrowIfNullOrEmpty(general);
    Generalizations.Add(new Generalization(specific, general));
    return this;
  }

  /// <summary>
  /// Builds the model. Throws when <see cref="DefinitionValidator"/> reports an error.
  /// </summary>
  /// <returns>The immutable definition. Warnings are on <see cref="ClassModelDefinition.Diagnostics"/>.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the model breaks a conformance rule.</exception>
  public ClassModelDefinition Build()
  {
    IReadOnlyList<ModelClass> classes = Classes.ToArray();
    IReadOnlyList<ModelEnumeration> enumerations = Enumerations.ToArray();
    IReadOnlyList<Association> associations = Associations.ToArray();
    IReadOnlyList<Generalization> generalizations = Generalizations.ToArray();
    ClassModelDefinition draft = new(Name, classes, enumerations, associations, generalizations, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draft);
    ConformanceDiagnostic? error = null;
    foreach (ConformanceDiagnostic diagnostic in diagnostics)
    {
      if (diagnostic.Severity == ConformanceSeverity.Error)
      {
        error = diagnostic;
        break;
      }
    }

    if (error is not null)
    {
      throw new InvalidOperationException(error.Message);
    }

    return new ClassModelDefinition(Name, classes, enumerations, associations, generalizations, diagnostics.ToArray());
  }

  internal void AddClass(ModelClass modelClass) => Classes.Add(modelClass);

  internal void AddEnumeration(ModelEnumeration enumeration) => Enumerations.Add(enumeration);

  private ClassBuilder StartClass(string name, bool isAbstract)
  {
    RequireClassifier(name);
    return new ClassBuilder(this, name, isAbstract, configuredByLambda: false);
  }

  private ClassModelBuilder ConfigureClass(string name, bool isAbstract, Action<ClassBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    RequireClassifier(name);
    ClassBuilder modelClass = new(this, name, isAbstract, configuredByLambda: true);
    configure(modelClass);
    AddClass(modelClass.Complete());
    return this;
  }

  private ClassModelBuilder AddAssociation
  (
    AggregationKind kind,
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
        kind,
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

    foreach (ModelEnumeration enumeration in Enumerations)
    {
      if (enumeration.Name == name)
      {
        throw new InvalidOperationException($"Model '{Name}': classifier '{name}' is already declared.");
      }
    }
  }
}
