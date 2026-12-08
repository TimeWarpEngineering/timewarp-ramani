#region Purpose
// Equatable model of one ClassModel.Named(...).Build() chain.
#endregion

#region Design
// ClassModelMemberPath:
// One `param.A.B` chain read in a condition lambda. CM012 checks it against the model.
//
// ClassModelCondition:
// A Pre or Post call. `Lambda` is the lambda text the guard pastes.
//
// ClassModelOperation:
// An operation. A null `ReturnType` is void.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record ClassModelAttribute(string Name, string TypeName, string Multiplicity) : IEquatable<ClassModelAttribute>;

internal sealed record ClassModelInvariant(string Name, string Predicate) : IEquatable<ClassModelInvariant>;

internal sealed record ClassModelParameter(string Name, string TypeName, string Multiplicity) : IEquatable<ClassModelParameter>;

internal sealed record ClassModelMemberPath(string Parameter, EquatableArray<string> MembersEquatableArray, LocationInfo LocationInfo) : IEquatable<ClassModelMemberPath>;

internal sealed record ClassModelCondition
(
  string Kind,
  string Name,
  string Lambda,
  EquatableArray<ClassModelMemberPath> ReferencesEquatableArray
) : IEquatable<ClassModelCondition>;

internal sealed record ClassModelOperation
(
  string Name,
  EquatableArray<ClassModelParameter> ParametersEquatableArray,
  string? ReturnType,
  string ReturnMultiplicity,
  EquatableArray<ClassModelCondition> ConditionsEquatableArray,
  bool IsGuarded
) : IEquatable<ClassModelOperation>;

internal sealed record ClassModelClass
(
  string Name,
  bool IsAbstract,
  EquatableArray<ClassModelAttribute> AttributesEquatableArray,
  EquatableArray<ClassModelInvariant> InvariantsEquatableArray,
  EquatableArray<ClassModelOperation> OperationsEquatableArray
) : IEquatable<ClassModelClass>;

internal sealed record ClassModelEnum(string Name, EquatableArray<string> LiteralsEquatableArray) : IEquatable<ClassModelEnum>;

internal sealed record ClassModelAssociation
(
  string Kind,
  string Type1,
  string Role1,
  string Multiplicity1,
  string Type2,
  string Role2,
  string Multiplicity2
) : IEquatable<ClassModelAssociation>;

internal sealed record ClassModelGeneralization(string Specific, string General) : IEquatable<ClassModelGeneralization>;

internal sealed record ClassModelModel
(
  string Name,
  string Namespace,
  string HintName,
  EquatableArray<ClassModelClass> ClassesEquatableArray,
  EquatableArray<ClassModelEnum> EnumerationsEquatableArray,
  EquatableArray<ClassModelAssociation> AssociationsEquatableArray,
  EquatableArray<ClassModelGeneralization> GeneralizationsEquatableArray,
  LocationInfo LocationInfo
) : IEquatable<ClassModelModel>;

internal sealed record ClassModelExtraction
(
  string? TypeKey,
  string FilePath,
  int Position,
  ClassModelModel? ClassModelModel,
  EquatableArray<DiagnosticInfo> DiagnosticsEquatableArray
);
