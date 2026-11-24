#region Purpose
// Top-level fluent builder: `UseCaseModel.Named(name) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<UseCaseModelDefinition>. Actors, subjects, and use cases
// share one name space because Mermaid gives them one id space, so a second declaration of any
// name throws here. A name is an identifier so Mermaid can use it as an id. Labels are free text
// and are escaped at export. An element name is also not a usecase-beta keyword: Pele's usecase
// lexer reads a whole-token keyword as that keyword, so `actor end` or a use case named `note`
// does not parse. The list follows Pele 1.13.0 `diagrams/usecase/lexer.ts`; it matches by case
// except `include` and `extend`, which that lexer matches without regard to case. Extension-point
// names stay inside note text, so they are not ids and are not checked against the list.
// Relationship ends are not resolved here. DefinitionValidator reports an unresolved end (UC001),
// so a test can build any ill-formed shape and read the rule that refuses it.
// Build copies the lists. The definition does not share the builder's storage. Build runs
// DefinitionValidator and throws on the first error. Warnings stay on the definition.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Builds a <see cref="UseCaseModelDefinition"/> from a fluent chain.
/// </summary>
public sealed class UseCaseModelBuilder : IBuilder<UseCaseModelDefinition>
{
  private readonly string Name;
  private readonly List<Actor> Actors = [];
  private readonly List<Subject> Subjects = [];
  private readonly List<UseCase> UseCases = [];
  private readonly List<Association> Associations = [];
  private readonly List<Include> Includes = [];
  private readonly List<Extend> Extends = [];
  private readonly List<Generalization> Generalizations = [];
  private readonly HashSet<string> ElementNames = new(StringComparer.Ordinal);

  private static readonly HashSet<string> DiagramKeywords = new(StringComparer.Ordinal)
  {
    "accDescr", "accTitle", "actor", "BT", "class", "classDef", "direction", "end", "false", "for", "json", "LR",
    "note", "RL", "style", "systemBoundary", "TB", "TD", "true",
  };

  private static readonly HashSet<string> CaseInsensitiveDiagramKeywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "extend", "include",
  };

  internal UseCaseModelBuilder(string name)
  {
    Name = name;
  }

  /// <summary>
  /// Declares an actor.
  /// </summary>
  /// <param name="name">The actor name, an identifier unique among the elements of the model.</param>
  /// <param name="label">The display text, or null to show the name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the name is already declared.</exception>
  public UseCaseModelBuilder Actor(string name, string? label = null)
  {
    ClaimName(name, "actor");
    Actors.Add(new Actor(name, label ?? name));
    return this;
  }

  /// <summary>
  /// Declares a subject, drawn as a system boundary.
  /// </summary>
  /// <param name="name">The subject name, an identifier unique among the elements of the model.</param>
  /// <param name="label">The display text, or null to show the name.</param>
  /// <param name="classifier">The class or component that is the subject, or null.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the name is already declared.</exception>
  public UseCaseModelBuilder Subject(string name, string? label = null, string? classifier = null)
  {
    if (classifier is not null)
    {
      RequireIdentifier(classifier, "classifier");
    }

    ClaimName(name, "subject");
    Subjects.Add(new Subject(name, label ?? name, classifier));
    return this;
  }

  /// <summary>
  /// Starts a use case. Call <see cref="UseCaseBuilder.Done"/> to add it to the model.
  /// </summary>
  /// <param name="name">The use case name, an identifier unique among the elements of the model.</param>
  /// <param name="label">The display text, or null to show the name.</param>
  /// <returns>The nested use case builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the name is already declared.</exception>
  public UseCaseBuilder UseCase(string name, string? label = null)
  {
    ClaimName(name, "use case");
    return new UseCaseBuilder(this, name, label ?? name);
  }

  /// <summary>
  /// Associates an actor with a use case.
  /// </summary>
  /// <param name="actor">The actor name.</param>
  /// <param name="useCase">The use case name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public UseCaseModelBuilder Associate(string actor, string useCase)
  {
    ArgumentException.ThrowIfNullOrEmpty(actor);
    ArgumentException.ThrowIfNullOrEmpty(useCase);
    Associations.Add(new Association(actor, useCase));
    return this;
  }

  /// <summary>
  /// Declares that <paramref name="includingCase"/> includes <paramref name="addition"/>.
  /// </summary>
  /// <param name="includingCase">The use case that runs the addition.</param>
  /// <param name="addition">The included use case.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public UseCaseModelBuilder Include(string includingCase, string addition)
  {
    ArgumentException.ThrowIfNullOrEmpty(includingCase);
    ArgumentException.ThrowIfNullOrEmpty(addition);
    Includes.Add(new Include(includingCase, addition));
    return this;
  }

  /// <summary>
  /// Declares that <paramref name="extension"/> extends <paramref name="extendedCase"/> at one extension point.
  /// </summary>
  /// <param name="extension">The use case that adds behavior.</param>
  /// <param name="extendedCase">The extended use case.</param>
  /// <param name="extensionPoint">The extension point on the extended use case.</param>
  /// <param name="condition">The condition text, or null when the extension always applies.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public UseCaseModelBuilder Extend(string extension, string extendedCase, string extensionPoint, string? condition = null)
  {
    ArgumentException.ThrowIfNullOrEmpty(extensionPoint);
    return Extend(extension, extendedCase, [extensionPoint], condition);
  }

  /// <summary>
  /// Declares that <paramref name="extension"/> extends <paramref name="extendedCase"/> at the given extension points.
  /// </summary>
  /// <param name="extension">The use case that adds behavior.</param>
  /// <param name="extendedCase">The extended use case.</param>
  /// <param name="extensionPoints">The extension points on the extended use case.</param>
  /// <param name="condition">The condition text, or null when the extension always applies.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="extensionPoints"/> is null.</exception>
  public UseCaseModelBuilder Extend
  (
    string extension,
    string extendedCase,
    IReadOnlyList<string> extensionPoints,
    string? condition = null
  )
  {
    ArgumentException.ThrowIfNullOrEmpty(extension);
    ArgumentException.ThrowIfNullOrEmpty(extendedCase);
    ArgumentNullException.ThrowIfNull(extensionPoints);
    string[] points = new string[extensionPoints.Count];
    for (int index = 0; index < points.Length; index++)
    {
      ArgumentException.ThrowIfNullOrEmpty(extensionPoints[index], nameof(extensionPoints));
      points[index] = extensionPoints[index];
    }

    Extends.Add(new Extend(extension, extendedCase, points, condition));
    return this;
  }

  /// <summary>
  /// Declares that <paramref name="specific"/> specializes <paramref name="general"/>.
  /// </summary>
  /// <param name="specific">The more specific actor or use case.</param>
  /// <param name="general">The more general actor or use case.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public UseCaseModelBuilder Generalize(string specific, string general)
  {
    ArgumentException.ThrowIfNullOrEmpty(specific);
    ArgumentException.ThrowIfNullOrEmpty(general);
    Generalizations.Add(new Generalization(specific, general));
    return this;
  }

  /// <summary>
  /// Builds the definition and checks it with <see cref="DefinitionValidator"/>.
  /// </summary>
  /// <returns>The built definition. Its diagnostics hold warnings only.</returns>
  /// <exception cref="InvalidOperationException">Thrown with the first error when the model breaks a rule.</exception>
  public UseCaseModelDefinition Build()
  {
    Actor[] actors = Actors.ToArray();
    Subject[] subjects = Subjects.ToArray();
    UseCase[] useCases = UseCases.ToArray();
    Association[] associations = Associations.ToArray();
    Include[] includes = Includes.ToArray();
    Extend[] extends = Extends.ToArray();
    Generalization[] generalizations = Generalizations.ToArray();
    UseCaseModelDefinition draft = new(Name, actors, subjects, useCases, associations, includes, extends, generalizations, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draft);
    foreach (ConformanceDiagnostic diagnostic in diagnostics)
    {
      if (diagnostic.Severity == ConformanceSeverity.Error)
      {
        throw new InvalidOperationException(diagnostic.Message);
      }
    }

    return new UseCaseModelDefinition
    (
      Name,
      actors,
      subjects,
      useCases,
      associations,
      includes,
      extends,
      generalizations,
      [.. diagnostics]
    );
  }

  internal void AddUseCase(UseCase useCase) => UseCases.Add(useCase);

  internal static void RequireIdentifier(string name, string kind)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (!IsIdentifier(name))
    {
      throw new ArgumentException($"The {kind} name '{name}' is not an identifier (a letter or _, then letters, digits, or _).", nameof(name));
    }
  }

  private void ClaimName(string name, string kind)
  {
    RequireIdentifier(name, kind);
    if (DiagramKeywords.Contains(name) || CaseInsensitiveDiagramKeywords.Contains(name))
    {
      throw new ArgumentException($"The {kind} name '{name}' is a Mermaid usecase-beta keyword and cannot be a diagram id.", nameof(name));
    }

    if (!ElementNames.Add(name))
    {
      throw new InvalidOperationException($"The name '{name}' is already declared in use case model '{Name}'.");
    }
  }

  private static bool IsIdentifier(string name)
  {
    if (!char.IsAsciiLetter(name[0]) && name[0] != '_')
    {
      return false;
    }

    for (int index = 1; index < name.Length; index++)
    {
      char character = name[index];
      if (!char.IsAsciiLetterOrDigit(character) && character != '_')
      {
        return false;
      }
    }

    return true;
  }
}
