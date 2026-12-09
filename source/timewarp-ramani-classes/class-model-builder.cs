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
// ApplyProfile:
// Applies a profile (UML ProfileApplication), so the model may use its stereotypes. A stereotype whose
// profile is not applied is CM016.
//
// The Association, Aggregation, Composition and Generalization overloads that take a configure lambda
// let the lambda apply stereotypes to that association or generalization.
// The Association overload with end1 and end2, and the Aggregation and Composition overloads with wholeEnd
// and partEnd, take one configure lambda per end (AssociationEndBuilder): stereotypes on the end and
// NonNavigable. Each end lambda is optional, so `partEnd: static end => end.NonNavigable()` configures
// only the part. The association lambda comes last there. A positional seventh lambda binds the older
// overload's configure when it only calls Apply, because that overload omits no optional parameter.
//
// Records:
// Sets whether Ramani's generator emits records for this model. RecordEmission.Off hands the model's
// code to another generator. The generator reads the argument from the chain, so it must be
// a constant. The last call wins.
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
  private readonly List<ProfileApplication> ProfileApplications = [];
  private RecordEmission RecordEmission = RecordEmission.On;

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

  public ClassModelBuilder ApplyProfile<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicNestedTypes)] TProfile>()
    where TProfile : Profile
  {
    if (ProfileApplications.Exists(static profileApplication => profileApplication.ProfileType == typeof(TProfile)))
    {
      throw new InvalidOperationException($"Model '{Name}' already applies profile '{typeof(TProfile).Name}'.");
    }

    ProfileApplications.Add(StereotypeReader.Profile<TProfile>());
    return this;
  }

  public ClassModelBuilder Records(RecordEmission recordEmission)
  {
    if (!Enum.IsDefined(recordEmission))
    {
      throw new ArgumentOutOfRangeException(nameof(recordEmission), recordEmission, $"Model '{Name}': unknown RecordEmission value.");
    }

    RecordEmission = recordEmission;
    return this;
  }

  public ClassModelBuilder Association
  (
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2,
    Action<AssociationBuilder> configure
  ) => AddAssociation(AggregationKind.None, type1, role1, multiplicity1, type2, role2, multiplicity2, configure, end1Configure: null, end2Configure: null);

  public ClassModelBuilder Aggregation
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity,
    Action<AssociationBuilder> configure
  ) => AddAssociation(AggregationKind.Shared, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, configure, end1Configure: null, end2Configure: null);

  public ClassModelBuilder Composition
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity,
    Action<AssociationBuilder> configure
  ) => AddAssociation(AggregationKind.Composite, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, configure, end1Configure: null, end2Configure: null);

  public ClassModelBuilder Association
  (
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2
  ) => AddAssociation(AggregationKind.None, type1, role1, multiplicity1, type2, role2, multiplicity2, configure: null, end1Configure: null, end2Configure: null);

  public ClassModelBuilder Aggregation
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity
  ) => AddAssociation(AggregationKind.Shared, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, configure: null, end1Configure: null, end2Configure: null);

  public ClassModelBuilder Composition
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity
  ) => AddAssociation(AggregationKind.Composite, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, configure: null, end1Configure: null, end2Configure: null);

  public ClassModelBuilder Association
  (
    string type1,
    string role1,
    string multiplicity1,
    string type2,
    string role2,
    string multiplicity2,
    Action<AssociationEndBuilder>? end1 = null,
    Action<AssociationEndBuilder>? end2 = null,
    Action<AssociationBuilder>? configure = null
  ) => AddAssociation(AggregationKind.None, type1, role1, multiplicity1, type2, role2, multiplicity2, configure, end1, end2);

  public ClassModelBuilder Aggregation
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity,
    Action<AssociationEndBuilder>? wholeEnd = null,
    Action<AssociationEndBuilder>? partEnd = null,
    Action<AssociationBuilder>? configure = null
  ) => AddAssociation(AggregationKind.Shared, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, configure, wholeEnd, partEnd);

  public ClassModelBuilder Composition
  (
    string whole,
    string wholeRole,
    string wholeMultiplicity,
    string part,
    string partRole,
    string partMultiplicity,
    Action<AssociationEndBuilder>? wholeEnd = null,
    Action<AssociationEndBuilder>? partEnd = null,
    Action<AssociationBuilder>? configure = null
  ) => AddAssociation(AggregationKind.Composite, whole, wholeRole, wholeMultiplicity, part, partRole, partMultiplicity, configure, wholeEnd, partEnd);

  public ClassModelBuilder Generalization(string specific, string general)
  {
    ArgumentException.ThrowIfNullOrEmpty(specific);
    ArgumentException.ThrowIfNullOrEmpty(general);
    Generalizations.Add(new Generalization(specific, general, []));
    return this;
  }

  public ClassModelBuilder Generalization(string specific, string general, Action<GeneralizationBuilder> configure)
  {
    ArgumentException.ThrowIfNullOrEmpty(specific);
    ArgumentException.ThrowIfNullOrEmpty(general);
    ArgumentNullException.ThrowIfNull(configure);
    GeneralizationBuilder generalizationBuilder = new($"Generalization '{specific}' → '{general}'");
    configure(generalizationBuilder);
    Generalizations.Add(new Generalization(specific, general, generalizationBuilder.Complete()));
    return this;
  }

  public ClassModelDefinition Build()
  {
    IReadOnlyList<ModelClass> classes = Classes.ToArray();
    IReadOnlyList<ModelEnumeration> enumerations = Enumerations.ToArray();
    IReadOnlyList<Association> associations = Associations.ToArray();
    IReadOnlyList<Generalization> generalizations = Generalizations.ToArray();
    IReadOnlyList<ProfileApplication> profileApplications = ProfileApplications.ToArray();
    ClassModelDefinition draftClassModelDefinition = new(Name, classes, enumerations, associations, generalizations, profileApplications, [], RecordEmission);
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

    return new ClassModelDefinition(Name, classes, enumerations, associations, generalizations, profileApplications, diagnostics.ToArray(), RecordEmission);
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
    string multiplicity2,
    Action<AssociationBuilder>? configure,
    Action<AssociationEndBuilder>? end1Configure,
    Action<AssociationEndBuilder>? end2Configure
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

    IReadOnlyList<AppliedStereotype> stereotypes = [];
    if (configure is not null)
    {
      AssociationBuilder associationBuilder = new($"Association '{type1}.{role1}' — '{type2}.{role2}'");
      configure(associationBuilder);
      stereotypes = associationBuilder.Complete();
    }

    Associations.Add
    (
      new Association
      (
        aggregationKind,
        End(type1, role1, multiplicity1, end1Configure),
        End(type2, role2, multiplicity2, end2Configure),
        stereotypes
      )
    );
    return this;
  }

  private static AssociationEnd End(string typeName, string role, string multiplicity, Action<AssociationEndBuilder>? configure)
  {
    if (configure is null)
    {
      return new AssociationEnd(typeName, role, multiplicity, isNavigable: true, []);
    }

    AssociationEndBuilder associationEndBuilder = new($"Association end '{typeName}.{role}'");
    configure(associationEndBuilder);
    (bool isNavigable, IReadOnlyList<AppliedStereotype> stereotypes) = associationEndBuilder.Complete();
    return new AssociationEnd(typeName, role, multiplicity, isNavigable, stereotypes);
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
