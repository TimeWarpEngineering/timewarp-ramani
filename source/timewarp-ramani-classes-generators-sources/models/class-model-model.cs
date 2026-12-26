#region Purpose
// Equatable model of one ClassModel.Named(...).Build() chain.
#endregion

#region Design
// ClassModelAttribute:
// An attribute. IsDerived is set by Derived() in its configure lambda; StereotypesEquatableArray holds the
// Apply calls of that lambda.
//
// ClassModelAssociation:
// An association. StereotypesEquatableArray is the association's own Apply calls. IsNavigable1 and
// Stereotypes1EquatableArray come from the end1 (wholeEnd) lambda, the 2 forms from the end2 (partEnd)
// lambda. A non-navigable end emits no property.
//
// ClassModelMemberPath:
// One `param.A.B` chain read in a condition lambda. CM012 checks it against the model.
//
// ClassModelCondition:
// A Pre or Post call. `Lambda` is the lambda text the guard pastes.
//
// ClassModelOperation:
// An operation. A null `ReturnType` is void. IsUntyped is an `Operation("Name", lambda)` call with no
// record type argument: it has no conditions, and on a records-on model it is CM018. A parameter or return
// TypeName is kept as written.
//
// ClassModelTag:
// One tag of an applied stereotype: the primary-constructor parameter and its constant. An enum tag holds
// the member name (IsEnum), mapped back from the underlying integer. IsDefault is true when the argument
// was omitted or equals the declared default.
//
// ClassModelStereotype:
// One `.Apply(new X(...))`: the record's full name and simple name, the profile class that owns it (null
// when it is not nested in a Profile), the metaclasses it extends with its generals', the record and its
// general stereotypes (so a required extension is met by a specialization), and its tags in parameter order.
//
// ClassModelExtension:
// One [Extends] a profile's stereotype declares itself.
//
// ClassModelProfile:
// One `ApplyProfile<T>()`: the profile class, its name, and the extensions its nested stereotypes declare.
//
// ClassModelModel:
// One chain. ClassModelRecordEmission is read from `.Records(RecordEmission.X)` (On when the chain has no such
// call). Off means another generator owns the model's code, so Ramani's emitter skips it.
//
// ClassModelRecordEmission:
// The generator's copy of TimeWarp.Ramani.Classes.RecordEmission, in the same member order, so the
// constant the interpreter reads maps by its underlying value.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record ClassModelAttribute
(
  string Name,
  string TypeName,
  ClassModelMultiplicity ClassModelMultiplicity,
  bool IsDerived,
  EquatableArray<ClassModelStereotype> StereotypesEquatableArray
) : IEquatable<ClassModelAttribute>;

internal sealed record ClassModelInvariant(string Name, string Predicate) : IEquatable<ClassModelInvariant>;

internal sealed record ClassModelParameter(string Name, string TypeName, ClassModelMultiplicity ClassModelMultiplicity) : IEquatable<ClassModelParameter>;

internal sealed record ClassModelMemberPath(string Parameter, EquatableArray<string> MembersEquatableArray, LocationInfo LocationInfo) : IEquatable<ClassModelMemberPath>;

internal sealed record ClassModelCondition
(
  ClassModelConditionKind ClassModelConditionKind,
  string Name,
  string Lambda,
  DiagnosticInfo? GuardDiagnosticInfo,
  EquatableArray<ClassModelMemberPath> ReferencesEquatableArray
) : IEquatable<ClassModelCondition>;

internal sealed record ClassModelOperation
(
  string Name,
  EquatableArray<ClassModelParameter> ParametersEquatableArray,
  string? ReturnType,
  ClassModelMultiplicity ReturnClassModelMultiplicity,
  EquatableArray<ClassModelCondition> ConditionsEquatableArray,
  bool IsGuarded,
  bool IsUntyped
) : IEquatable<ClassModelOperation>;

internal sealed record ClassModelTag(string Name, string TypeName, bool IsEnum, object? Value, bool IsDefault) : IEquatable<ClassModelTag>;

internal sealed record ClassModelStereotype
(
  string TypeName,
  string Name,
  string? ProfileTypeName,
  EquatableArray<string> MetaclassesEquatableArray,
  EquatableArray<string> GeneralsEquatableArray,
  EquatableArray<ClassModelTag> TagsEquatableArray,
  LocationInfo LocationInfo
) : IEquatable<ClassModelStereotype>;

internal sealed record ClassModelExtension(string StereotypeTypeName, string StereotypeName, string Metaclass, bool IsRequired) : IEquatable<ClassModelExtension>;

internal sealed record ClassModelProfile
(
  string TypeName,
  string Name,
  EquatableArray<ClassModelExtension> ExtensionsEquatableArray
) : IEquatable<ClassModelProfile>;

internal sealed record ClassModelClass
(
  string Name,
  bool IsAbstract,
  EquatableArray<ClassModelAttribute> AttributesEquatableArray,
  EquatableArray<ClassModelInvariant> InvariantsEquatableArray,
  EquatableArray<ClassModelOperation> OperationsEquatableArray,
  EquatableArray<ClassModelStereotype> StereotypesEquatableArray
) : IEquatable<ClassModelClass>;

internal sealed record ClassModelEnum
(
  string Name,
  EquatableArray<string> LiteralsEquatableArray,
  EquatableArray<ClassModelStereotype> StereotypesEquatableArray
) : IEquatable<ClassModelEnum>;

internal sealed record ClassModelAssociation
(
  ClassModelAssociationKind ClassModelAssociationKind,
  string Type1,
  string Role1,
  ClassModelMultiplicity FirstClassModelMultiplicity,
  string Type2,
  string Role2,
  ClassModelMultiplicity SecondClassModelMultiplicity,
  EquatableArray<ClassModelStereotype> StereotypesEquatableArray,
  bool IsNavigable1,
  EquatableArray<ClassModelStereotype> Stereotypes1EquatableArray,
  bool IsNavigable2,
  EquatableArray<ClassModelStereotype> Stereotypes2EquatableArray
) : IEquatable<ClassModelAssociation>;

internal sealed record ClassModelGeneralization
(
  string Specific,
  string General,
  EquatableArray<ClassModelStereotype> StereotypesEquatableArray
) : IEquatable<ClassModelGeneralization>;

internal sealed record ClassModelModel
(
  string Name,
  string Namespace,
  string HintName,
  EquatableArray<ClassModelClass> ClassesEquatableArray,
  EquatableArray<ClassModelEnum> EnumerationsEquatableArray,
  EquatableArray<ClassModelAssociation> AssociationsEquatableArray,
  EquatableArray<ClassModelGeneralization> GeneralizationsEquatableArray,
  EquatableArray<ClassModelProfile> ProfilesEquatableArray,
  ClassModelRecordEmission ClassModelRecordEmission,
  LocationInfo LocationInfo
) : IEquatable<ClassModelModel>;

internal enum ClassModelConditionKind
{
  Pre,
  Post,
}

internal enum ClassModelAssociationKind
{
  None,
  Shared,
  Composite,
}

internal enum ClassModelRecordEmission
{
  On,
  Off,
}

internal sealed record ClassModelExtraction
(
  string? TypeKey,
  string FilePath,
  int Position,
  ClassModelModel? ClassModelModel,
  EquatableArray<DiagnosticInfo> DiagnosticsEquatableArray
);
