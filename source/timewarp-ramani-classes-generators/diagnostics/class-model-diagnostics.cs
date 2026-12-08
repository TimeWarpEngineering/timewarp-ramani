#region Purpose
// Diagnostics the class-model generator reports. CM001 to CM009 match DefinitionValidator.
// CM006 is a class with more than one general. CM003 is only a cycle. CM008 and CM009 are the
// operation rules, and CM012 (a condition reads an undeclared member) is generator only (task 004).
#endregion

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
    title: "Duplicate member or classifier",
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
    _ => UnreadableChainDiagnosticDescriptor,
  };
}
