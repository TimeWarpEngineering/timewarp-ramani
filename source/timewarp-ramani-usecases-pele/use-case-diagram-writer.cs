#region Purpose
// Fills a Pele UseCaseModel from a built use case model, so PeleRenderer.RenderUseCase draws it.
#endregion
#region Design
// The definition is mapped onto Pele's model. Mermaid text is not written or parsed.
// - Ids are the model names. The builder only takes C# identifiers, so an id needs no escaping.
// - Labels are plain text. Pele then escapes them for SVG and does not read them as markdown.
// - An association is a solid arrow from the actor to the use case. An include runs from the including
//   case to the addition, an extend from the extension to the extended case, and a generalization from
//   the specific actor or use case to the general one. Pele labels include and extend with their kind.
// - A use case belongs to at most one subject after Build (UC004). That subject is the system boundary
//   and the use case's parent. Actors stay outside the boundary.
// - Pele has no extension-point compartment and no label on an extend's condition, so those texts are
//   notes on the use case and on the extension. A classifier that differs from the subject label is a
//   note on the boundary, so that name is not dropped.
#endregion

namespace TimeWarp.Ramani.UseCases.Pele;

internal sealed class UseCaseDiagramWriter
{
  private readonly UseCaseModelDefinition UseCaseModelDefinition;
  private int EdgeCount;
  private int NoteCount;

  public UseCaseDiagramWriter(UseCaseModelDefinition useCaseModelDefinition)
  {
    UseCaseModelDefinition = useCaseModelDefinition;
  }

  public TimeWarp.Pele.Diagrams.UseCase.UseCaseModel Write(UseCaseDiagramOptions useCaseDiagramOptions)
  {
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel useCaseModel = new();
    if (useCaseDiagramOptions.Direction.Length > 0)
    {
      useCaseModel.Direction = Enum.Parse<TimeWarp.Pele.Direction>(useCaseDiagramOptions.Direction, ignoreCase: true);
    }

    if (useCaseDiagramOptions.ShowTitle)
    {
      useCaseModel.Title = UseCaseModelDefinition.Name;
    }

    foreach (Actor actor in UseCaseModelDefinition.Actors)
    {
      useCaseModel.ActorsKeyedCollection.Add
      (
        new UseCaseActor
        {
          Id = actor.Name,
          Label = actor.Label,
          UseCaseLabelType = UseCaseLabelType.Text,
          UseCaseActorType = UseCaseActorType.Normal,
        }
      );
    }

    foreach (Subject subject in UseCaseModelDefinition.Subjects)
    {
      useCaseModel.SystemBoundariesKeyedCollection.Add
      (
        new UseCaseBoundary
        {
          Id = subject.Name,
          Label = subject.Label,
          UseCaseLabelType = UseCaseLabelType.Text,
          UseCaseBoundaryType = UseCaseBoundaryType.Rect,
        }
      );
      if (subject.Classifier is { } classifier && classifier != subject.Label)
      {
        AddNote(useCaseModel, subject.Name, "classifier: " + classifier);
      }
    }

    foreach (UseCase useCase in UseCaseModelDefinition.UseCases)
    {
      string? parent = null;
      if (useCase.Subjects.Count > 0 && useCaseModel.SystemBoundariesKeyedCollection.Contains(useCase.Subjects[0]))
      {
        parent = useCase.Subjects[0];
      }

      useCaseModel.UseCasesKeyedCollection.Add
      (
        new UseCaseNode
        {
          Id = useCase.Name,
          Label = useCase.Label,
          UseCaseLabelType = UseCaseLabelType.Text,
          UseCaseShape = UseCaseShape.Ellipse,
          ParentId = parent,
        }
      );

      if (useCase.ExtensionPoints.Count > 0)
      {
        List<string> labels = [];
        foreach (ExtensionPoint extensionPoint in useCase.ExtensionPoints)
        {
          labels.Add(extensionPoint.Label);
        }

        AddNote(useCaseModel, useCase.Name, "extension points: " + string.Join(", ", labels));
      }
    }

    foreach (Association association in UseCaseModelDefinition.Associations)
    {
      AddEdge(useCaseModel, association.Actor, association.UseCase, UseCaseRelationshipType.Association, UseCaseArrow.SolidArrow);
    }

    foreach (Include include in UseCaseModelDefinition.Includes)
    {
      AddEdge(useCaseModel, include.IncludingCase, include.Addition, UseCaseRelationshipType.Include, UseCaseArrow.SolidArrow);
    }

    foreach (Extend extend in UseCaseModelDefinition.Extends)
    {
      AddEdge(useCaseModel, extend.Extension, extend.ExtendedCase, UseCaseRelationshipType.Extend, UseCaseArrow.SolidArrow);
      if (extend.Condition is null)
      {
        continue;
      }

      UseCase? extendedUseCase = UseCaseModelDefinition.FindUseCase(extend.ExtendedCase);
      List<string> labels = [];
      foreach (string name in extend.ExtensionPoints)
      {
        string label = name;
        if (extendedUseCase is not null)
        {
          foreach (ExtensionPoint extensionPoint in extendedUseCase.ExtensionPoints)
          {
            if (extensionPoint.Name == name)
            {
              label = extensionPoint.Label;
              break;
            }
          }
        }

        labels.Add(label);
      }

      AddNote(useCaseModel, extend.Extension, "condition: {" + extend.Condition + "} extension point: " + string.Join(", ", labels));
    }

    foreach (Generalization generalization in UseCaseModelDefinition.Generalizations)
    {
      AddEdge(useCaseModel, generalization.Specific, generalization.General, UseCaseRelationshipType.Generalization, UseCaseArrow.SolidArrow);
    }

    return useCaseModel;
  }

  private void AddEdge
  (
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel useCaseModel,
    string source,
    string target,
    UseCaseRelationshipType useCaseRelationshipType,
    UseCaseArrow useCaseArrow
  )
  {
    string id = "edge-" + EdgeCount.ToString(CultureInfo.InvariantCulture);
    EdgeCount++;
    useCaseModel.Relationships.Add
    (
      new UseCaseRelationship
      {
        Id = id,
        Source = source,
        Target = target,
        UseCaseRelationshipType = useCaseRelationshipType,
        UseCaseArrow = useCaseArrow,
      }
    );
  }

  private void AddNote(TimeWarp.Pele.Diagrams.UseCase.UseCaseModel useCaseModel, string target, string label)
  {
    string id = "note-" + NoteCount.ToString(CultureInfo.InvariantCulture);
    NoteCount++;
    useCaseModel.NotesKeyedCollection.Add
    (
      new UseCaseNote
      {
        Id = id,
        Target = target,
        Label = label,
        UseCaseLabelType = UseCaseLabelType.Text,
      }
    );
  }
}
