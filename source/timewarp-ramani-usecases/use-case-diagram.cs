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

public static class UseCaseDiagram
{
  private const string Indent = "  ";

  public static string Emit(UseCaseModelDefinition useCaseModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(useCaseModelDefinition);
    StringBuilder stringBuilder = new();
    stringBuilder.Append("usecase-beta\n");
    stringBuilder.Append("%% ").Append(OneLine(useCaseModelDefinition.Name)).Append('\n');
    foreach (Actor actor in useCaseModelDefinition.Actors)
    {
      stringBuilder.Append("actor ").Append(actor.Name);
      if (actor.Label != actor.Name)
      {
        stringBuilder.Append("(\"").Append(Escape(actor.Label)).Append("\")");
      }

      stringBuilder.Append('\n');
    }

    foreach (Subject subject in useCaseModelDefinition.Subjects)
    {
      stringBuilder.Append("systemBoundary ").Append(subject.Name);
      if (subject.Label != subject.Name)
      {
        stringBuilder.Append("[\"").Append(Escape(subject.Label)).Append("\"]");
      }

      stringBuilder.Append('\n');
      foreach (UseCase useCase in useCaseModelDefinition.UseCases)
      {
        if (useCase.Subjects.Count > 0 && useCase.Subjects[0] == subject.Name)
        {
          WriteUseCase(stringBuilder, useCase, Indent);
        }
      }

      stringBuilder.Append("end\n");
    }

    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      if (useCase.Subjects.Count == 0)
      {
        WriteUseCase(stringBuilder, useCase, string.Empty);
      }
    }

    WriteRelationships(stringBuilder, useCaseModelDefinition);
    WriteNotes(stringBuilder, useCaseModelDefinition);
    return stringBuilder.ToString();
  }

  private static void WriteUseCase(StringBuilder stringBuilder, UseCase useCase, string indent) =>
    stringBuilder.Append(indent).Append(useCase.Name).Append("(\"").Append(Escape(useCase.Label)).Append("\")\n");

  private static void WriteRelationships(StringBuilder stringBuilder, UseCaseModelDefinition useCaseModelDefinition)
  {
    foreach (Association association in useCaseModelDefinition.Associations)
    {
      stringBuilder.Append(association.Actor).Append(" --> ").Append(association.UseCase).Append('\n');
    }

    foreach (Include include in useCaseModelDefinition.Includes)
    {
      stringBuilder.Append(include.IncludingCase).Append(" ..> : include ").Append(include.Addition).Append('\n');
    }

    foreach (Extend extend in useCaseModelDefinition.Extends)
    {
      stringBuilder.Append(extend.Extension).Append(" ..> : extend ").Append(extend.ExtendedCase).Append('\n');
    }

    foreach (Generalization generalization in useCaseModelDefinition.Generalizations)
    {
      stringBuilder.Append(generalization.Specific).Append(" --|> ").Append(generalization.General).Append('\n');
    }
  }

  private static void WriteNotes(StringBuilder stringBuilder, UseCaseModelDefinition useCaseModelDefinition)
  {
    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      if (useCase.ExtensionPoints.Count == 0)
      {
        continue;
      }

      List<string> labels = [];
      foreach (ExtensionPoint extensionPoint in useCase.ExtensionPoints)
      {
        labels.Add(extensionPoint.Label);
      }

      Note(stringBuilder, useCase.Name, "extension points: " + string.Join(", ", labels));
    }

    foreach (Extend extend in useCaseModelDefinition.Extends)
    {
      if (extend.Condition is null)
      {
        continue;
      }

      UseCase? extendedUseCase = useCaseModelDefinition.FindUseCase(extend.ExtendedCase);
      List<string> labels = [];
      foreach (string name in extend.ExtensionPoints)
      {
        ExtensionPoint? extensionPoint = extendedUseCase?.ExtensionPoints.FirstOrDefault(candidateExtensionPoint => candidateExtensionPoint.Name == name);
        labels.Add(extensionPoint?.Label ?? name);
      }

      Note(stringBuilder, extend.Extension, $"condition: {{{extend.Condition}}} extension point: {string.Join(", ", labels)}");
    }
  }

  private static void Note(StringBuilder stringBuilder, string target, string body) =>
    stringBuilder.Append("note for ").Append(target).Append(" \"").Append(Escape(body)).Append("\"\n");

  private static string OneLine(string value) =>
    value.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\r', ' ').Replace('\n', ' ');

  private static string Escape(string value)
  {
    StringBuilder stringBuilder = new(value.Length);
    foreach (char character in OneLine(value))
    {
      switch (character)
      {
        case '#':
          stringBuilder.Append("#35;");
          break;
        case '"':
          stringBuilder.Append("#quot;");
          break;
        case '`':
          stringBuilder.Append("#96;");
          break;
        default:
          stringBuilder.Append(character);
          break;
      }
    }

    return stringBuilder.ToString();
  }
}
