#region Purpose
// Emits Pele `usecase-beta` text for one UseCaseModelDefinition.
#endregion
#region Design
// The text is built from the definition only, so a second copy of the model cannot drift from it.
// Order: header, a %% comment with the model name, actors, each subject as a systemBoundary with
// its use cases, the use cases outside every subject, associations (-->), includes and extends
// (..> : include, ..> : extend), generalizations (--|>), then notes.
// Pele has no extension point compartment and no note on an edge, so a use case with extension
// points gets a note that lists them, and an extend with a condition gets a note on the extension.
// A use case is always written with its label, Id("Label"), so Pele reads it as a use case.
// An actor or boundary label is written only when it differs from the name. Label text escapes
// the double quote, #, and the backtick (which would start a Markdown string) as Mermaid entity
// codes, and a line break becomes a space.
// The definition came from Build, so every name resolves and a use case has at most one subject.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Writes a <see cref="UseCaseModelDefinition"/> as a Pele use case diagram.
/// </summary>
public static class UseCaseDiagram
{
  private const string Indent = "  ";

  /// <summary>
  /// Writes <paramref name="definition"/> as <c>usecase-beta</c> text.
  /// </summary>
  /// <param name="definition">The built model.</param>
  /// <returns>The diagram text, ending in a newline.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static string Emit(UseCaseModelDefinition definition)
  {
    ArgumentNullException.ThrowIfNull(definition);
    StringBuilder text = new();
    text.Append("usecase-beta\n");
    text.Append("%% ").Append(OneLine(definition.Name)).Append('\n');
    foreach (Actor actor in definition.Actors)
    {
      text.Append("actor ").Append(actor.Name);
      if (actor.Label != actor.Name)
      {
        text.Append("(\"").Append(Escape(actor.Label)).Append("\")");
      }

      text.Append('\n');
    }

    foreach (Subject subject in definition.Subjects)
    {
      text.Append("systemBoundary ").Append(subject.Name);
      if (subject.Label != subject.Name)
      {
        text.Append("[\"").Append(Escape(subject.Label)).Append("\"]");
      }

      text.Append('\n');
      foreach (UseCase useCase in definition.UseCases)
      {
        if (useCase.Subjects.Count > 0 && useCase.Subjects[0] == subject.Name)
        {
          WriteUseCase(text, useCase, Indent);
        }
      }

      text.Append("end\n");
    }

    foreach (UseCase useCase in definition.UseCases)
    {
      if (useCase.Subjects.Count == 0)
      {
        WriteUseCase(text, useCase, string.Empty);
      }
    }

    WriteRelationships(text, definition);
    WriteNotes(text, definition);
    return text.ToString();
  }

  private static void WriteUseCase(StringBuilder text, UseCase useCase, string indent) =>
    text.Append(indent).Append(useCase.Name).Append("(\"").Append(Escape(useCase.Label)).Append("\")\n");

  private static void WriteRelationships(StringBuilder text, UseCaseModelDefinition definition)
  {
    foreach (Association association in definition.Associations)
    {
      text.Append(association.Actor).Append(" --> ").Append(association.UseCase).Append('\n');
    }

    foreach (Include include in definition.Includes)
    {
      text.Append(include.IncludingCase).Append(" ..> : include ").Append(include.Addition).Append('\n');
    }

    foreach (Extend extend in definition.Extends)
    {
      text.Append(extend.Extension).Append(" ..> : extend ").Append(extend.ExtendedCase).Append('\n');
    }

    foreach (Generalization generalization in definition.Generalizations)
    {
      text.Append(generalization.Specific).Append(" --|> ").Append(generalization.General).Append('\n');
    }
  }

  private static void WriteNotes(StringBuilder text, UseCaseModelDefinition definition)
  {
    foreach (UseCase useCase in definition.UseCases)
    {
      if (useCase.ExtensionPoints.Count == 0)
      {
        continue;
      }

      List<string> labels = [];
      foreach (ExtensionPoint point in useCase.ExtensionPoints)
      {
        labels.Add(point.Label);
      }

      Note(text, useCase.Name, "extension points: " + string.Join(", ", labels));
    }

    foreach (Extend extend in definition.Extends)
    {
      if (extend.Condition is null)
      {
        continue;
      }

      UseCase? extended = definition.FindUseCase(extend.ExtendedCase);
      List<string> labels = [];
      foreach (string name in extend.ExtensionPoints)
      {
        ExtensionPoint? point = extended?.ExtensionPoints.FirstOrDefault(candidate => candidate.Name == name);
        labels.Add(point?.Label ?? name);
      }

      Note(text, extend.Extension, $"condition: {{{extend.Condition}}} extension point: {string.Join(", ", labels)}");
    }
  }

  private static void Note(StringBuilder text, string target, string body) =>
    text.Append("note for ").Append(target).Append(" \"").Append(Escape(body)).Append("\"\n");

  private static string OneLine(string value) =>
    value.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\r', ' ').Replace('\n', ' ');

  private static string Escape(string value)
  {
    StringBuilder text = new(value.Length);
    foreach (char character in OneLine(value))
    {
      switch (character)
      {
        case '#':
          text.Append("#35;");
          break;
        case '"':
          text.Append("#quot;");
          break;
        case '`':
          text.Append("#96;");
          break;
        default:
          text.Append(character);
          break;
      }
    }

    return text.ToString();
  }
}
