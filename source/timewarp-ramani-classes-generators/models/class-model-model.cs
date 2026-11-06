#region Purpose
// Equatable model of one ClassModel.Named(...).Build() chain.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record ClassModelAttribute(string Name, string TypeName, string Multiplicity) : IEquatable<ClassModelAttribute>;

internal sealed record ClassModelInvariant(string Name, string Predicate) : IEquatable<ClassModelInvariant>;

internal sealed record ClassModelClass
(
  string Name,
  bool IsAbstract,
  EquatableArray<ClassModelAttribute> Attributes,
  EquatableArray<ClassModelInvariant> Invariants
) : IEquatable<ClassModelClass>;

internal sealed record ClassModelEnum(string Name, EquatableArray<string> Literals) : IEquatable<ClassModelEnum>;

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
  EquatableArray<ClassModelClass> Classes,
  EquatableArray<ClassModelEnum> Enumerations,
  EquatableArray<ClassModelAssociation> Associations,
  EquatableArray<ClassModelGeneralization> Generalizations,
  LocationInfo Location
) : IEquatable<ClassModelModel>;

internal sealed record ClassModelExtraction
(
  string? TypeKey,
  string FilePath,
  int Position,
  ClassModelModel? Model,
  EquatableArray<DiagnosticInfo> Diagnostics
);
