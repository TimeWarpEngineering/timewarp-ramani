#region Purpose
// Diagnostics the class-model generator reports. CM001 to CM009 match DefinitionValidator.
// CM006 is a class with more than one general. CM003 is only a cycle. CM008 and CM009 are the
// operation rules, and CM012 (a condition reads an undeclared member) is generator only.
// CM013, CM014 and CM016 match the profile rules of DefinitionValidator. CM015 (a tag the generator cannot
// read) is generator only, and CM017 (a failed stereotype constraint) is run time only. CM018 (an untyped
// operation on a records-on model) matches OperationRules. CM019 checks constraint methods in source.
#endregion

// RS2008 (analyzer release tracking): these descriptors are not a numbered analyzer release. The suppression
// lives in this file, not in a project NoWarn, because the Sources package ships this file into each consumer
// generator, and that generator's Microsoft.CodeAnalysis.Analyzers reports RS2008 once per CM descriptor.
#pragma warning disable RS2008

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ClassModelDiagnostics
{
  private const string Category = "TimeWarp.Ramani.Classes";

  public static readonly DiagnosticDescriptor MultiplicityDiagnosticDescriptor = new
  (
    id: "CM001",
    title: "Multiplicity is ill-formed",
    messageFormat: "Class model '{0}' rejects multiplicity '{1}' on {2} (expected n, n..m, n..* or *)",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor CompositeOwnerDiagnosticDescriptor = new
  (
    id: "CM002",
    title: "Composite part has more than one owner",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor GeneralizationCycleDiagnosticDescriptor = new
  (
    id: "CM003",
    title: "Generalization cycle",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor MultipleGeneralsDiagnosticDescriptor = new
  (
    id: "CM006",
    title: "Class has more than one general",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor AbstractLeafDiagnosticDescriptor = new
  (
    id: "CM004",
    title: "Abstract class has no subclass",
    messageFormat: "Class model '{0}': abstract class '{1}' has no subclass, so nothing can instantiate it",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UnknownClassifierDiagnosticDescriptor = new
  (
    id: "CM005",
    title: "Classifier is not declared",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DuplicateMemberDiagnosticDescriptor = new
  (
    id: "CM007",
    title: "Duplicate or reserved name",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor DuplicateOperationDiagnosticDescriptor = new
  (
    id: "CM008",
    title: "Operation name is not unique",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UnresolvedTypeDiagnosticDescriptor = new
  (
    id: "CM009",
    title: "Operation type does not resolve",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UndeclaredMemberDiagnosticDescriptor = new
  (
    id: "CM012",
    title: "Condition reads a member the model does not declare",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor MetaclassDiagnosticDescriptor = new
  (
    id: "CM013",
    title: "Stereotype does not extend the element's metaclass",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor RequiredExtensionDiagnosticDescriptor = new
  (
    id: "CM014",
    title: "Required stereotype is not applied",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor TagDiagnosticDescriptor = new
  (
    id: "CM015",
    title: "Stereotype tag cannot be read",
    messageFormat: "Class model: {0}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor ProfileApplicationDiagnosticDescriptor = new
  (
    id: "CM016",
    title: "Stereotype's profile is not applied",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UntypedOperationDiagnosticDescriptor = new
  (
    id: "CM018",
    title: "Untyped operation on a model that emits records",
    messageFormat: "Class model '{0}': {1}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor ConstraintMethodDiagnosticDescriptor = new
  (
    id: "CM019",
    title: "Invalid stereotype constraint method",
    messageFormat: "Stereotype constraint '{0}' must be public static",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor UnreadableChainDiagnosticDescriptor = new
  (
    id: "CM010",
    title: "Class model chain cannot be read",
    messageFormat: "Class model: {0}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true
  );

  public static readonly DiagnosticDescriptor NotGeneratedDiagnosticDescriptor = new
  (
    id: "CM011",
    title: "Class model was not generated",
    messageFormat: "Class model: {0}",
    category: Category,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public static Diagnostic Create(DiagnosticInfo diagnosticInfo, Compilation compilation)
  {
    DiagnosticDescriptor diagnosticDescriptor = Descriptor(diagnosticInfo.Id);
    return Diagnostic.Create(diagnosticDescriptor, diagnosticInfo.LocationInfo.ToLocation(compilation), diagnosticInfo.MessageArgumentsEquatableArray.AsArray().ToArray());
  }

  private static DiagnosticDescriptor Descriptor(string id) => id switch
  {
    "CM001" => MultiplicityDiagnosticDescriptor,
    "CM002" => CompositeOwnerDiagnosticDescriptor,
    "CM003" => GeneralizationCycleDiagnosticDescriptor,
    "CM004" => AbstractLeafDiagnosticDescriptor,
    "CM006" => MultipleGeneralsDiagnosticDescriptor,
    "CM005" => UnknownClassifierDiagnosticDescriptor,
    "CM007" => DuplicateMemberDiagnosticDescriptor,
    "CM008" => DuplicateOperationDiagnosticDescriptor,
    "CM009" => UnresolvedTypeDiagnosticDescriptor,
    "CM012" => UndeclaredMemberDiagnosticDescriptor,
    "CM011" => NotGeneratedDiagnosticDescriptor,
    "CM013" => MetaclassDiagnosticDescriptor,
    "CM014" => RequiredExtensionDiagnosticDescriptor,
    "CM015" => TagDiagnosticDescriptor,
    "CM016" => ProfileApplicationDiagnosticDescriptor,
    "CM018" => UntypedOperationDiagnosticDescriptor,
    "CM019" => ConstraintMethodDiagnosticDescriptor,
    _ => UnreadableChainDiagnosticDescriptor,
  };
}
