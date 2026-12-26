#region Purpose
// Top-level fluent builder: `UseCaseModel.Named(name) ... .Build()`.
#endregion
#region Design
// Actors, subjects, and use cases
// share one name space because Mermaid gives them one id space, so a second declaration of any
// name throws here. A name is an identifier so Mermaid can use it as an id. Labels are free text
// and are escaped at export. An element name is also not a usecase-beta keyword: Pele's usecase
// lexer reads a whole-token keyword as that keyword, so `actor end` or a use case named `note`
// does not parse. The list follows Pele 1.13.0 `diagrams/usecase/lexer.ts`; it matches by case
// except `include` and `extend`, which that lexer matches without regard to case. Extension-point
// names stay inside note text, so they are not ids and are not checked against the list.
// The builder leaves relationship ends unresolved so tests can check UC001 in DefinitionValidator.
// Declaring a repeated relationship throws immediately. An extend repeats when both ends,
// the extension points in order, and the condition match.
// Build copies the lists. The definition does not share the builder's storage. Build runs
// DefinitionValidator and throws on the first error. Warnings stay on the definition.
//
// Subject:
// Declares a subject, drawn as a system boundary.
//
// UseCase:
// Starts a use case. Call UseCaseBuilder.Done to add it to the model.
//
// Associate:
// Associates an actor with a use case.
//
// Extend:
// Declares that extension extends extendedCase at one extension point.
// Declares that extension extends extendedCase at the given extension points.
//
// Build:
// Builds the definition and checks it with DefinitionValidator.
#endregion

namespace TimeWarp.Ramani.UseCases;

public sealed class UseCaseModelBuilder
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

  public UseCaseModelBuilder Actor(string name, string? label = null)
  {
    ClaimName(name, "actor");
    Actors.Add(new Actor(name, label ?? name));
    return this;
  }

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

  public UseCaseBuilder UseCase(string name, string? label = null)
  {
    ClaimName(name, "use case");
    return new UseCaseBuilder(this, name, label ?? name);
  }

  public UseCaseModelBuilder Associate(string actor, string useCase)
  {
    ArgumentException.ThrowIfNullOrEmpty(actor);
    ArgumentException.ThrowIfNullOrEmpty(useCase);
    if (Associations.Exists(association => association.Actor == actor && association.UseCase == useCase))
    {
      throw new InvalidOperationException($"Association '{actor}' to '{useCase}' is already declared.");
    }

    Associations.Add(new Association(actor, useCase));
    return this;
  }

  public UseCaseModelBuilder Include(string includingCase, string addition)
  {
    ArgumentException.ThrowIfNullOrEmpty(includingCase);
    ArgumentException.ThrowIfNullOrEmpty(addition);
    if (Includes.Exists(include => include.IncludingCase == includingCase && include.Addition == addition))
    {
      throw new InvalidOperationException($"Include '{includingCase}' to '{addition}' is already declared.");
    }

    Includes.Add(new Include(includingCase, addition));
    return this;
  }

  public UseCaseModelBuilder Extend(string extension, string extendedCase, string extensionPoint, string? condition = null)
  {
    ArgumentException.ThrowIfNullOrEmpty(extensionPoint);
    return Extend(extension, extendedCase, [extensionPoint], condition);
  }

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

    if (Extends.Exists(extend => extend.Extension == extension && extend.ExtendedCase == extendedCase && extend.Condition == condition && extend.ExtensionPoints.SequenceEqual(points)))
    {
      throw new InvalidOperationException($"Extend '{extension}' to '{extendedCase}' is already declared.");
    }

    Extends.Add(new Extend(extension, extendedCase, points, condition));
    return this;
  }

  public UseCaseModelBuilder Generalize(string specific, string general)
  {
    ArgumentException.ThrowIfNullOrEmpty(specific);
    ArgumentException.ThrowIfNullOrEmpty(general);
    if (Generalizations.Exists(generalization => generalization.Specific == specific && generalization.General == general))
    {
      throw new InvalidOperationException($"Generalization '{specific}' to '{general}' is already declared.");
    }

    Generalizations.Add(new Generalization(specific, general));
    return this;
  }

  public UseCaseModelDefinition Build()
  {
    Actor[] actors = Actors.ToArray();
    Subject[] subjects = Subjects.ToArray();
    UseCase[] useCases = UseCases.ToArray();
    Association[] associations = Associations.ToArray();
    Include[] includes = Includes.ToArray();
    Extend[] extends = Extends.ToArray();
    Generalization[] generalizations = Generalizations.ToArray();
    UseCaseModelDefinition draftUseCaseModelDefinition = new(Name, actors, subjects, useCases, associations, includes, extends, generalizations, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draftUseCaseModelDefinition);
    foreach (ConformanceDiagnostic conformanceDiagnostic in diagnostics)
    {
      if (conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error)
      {
        throw new InvalidOperationException(conformanceDiagnostic.Message);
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
