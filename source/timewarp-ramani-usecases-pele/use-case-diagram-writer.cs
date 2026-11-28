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
  private readonly UseCaseModelDefinition Definition;
  private int EdgeCount;
  private int NoteCount;

  public UseCaseDiagramWriter(UseCaseModelDefinition definition)
  {
    Definition = definition;
  }

  public TimeWarp.Pele.Diagrams.UseCase.UseCaseModel Write(UseCaseDiagramOptions options)
  {
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel model = new();
    if (options.Direction.Length > 0)
    {
      model.Direction = options.Direction;
    }

    if (options.ShowTitle)
    {
      model.Title = Definition.Name;
    }

    foreach (Actor actor in Definition.Actors)
    {
      model.Actors[actor.Name] = new UseCaseActor
      {
        Id = actor.Name,
        Label = actor.Label,
        LabelType = UseCaseLabelType.Text,
        Type = UseCaseActorType.Normal,
      };
    }

    foreach (Subject subject in Definition.Subjects)
    {
      model.SystemBoundaries[subject.Name] = new UseCaseBoundary
      {
        Id = subject.Name,
        Label = subject.Label,
        LabelType = UseCaseLabelType.Text,
        Type = UseCaseBoundaryType.Rect,
      };
      if (subject.Classifier is { } classifier && classifier != subject.Label)
      {
        AddNote(model, subject.Name, "classifier: " + classifier);
      }
    }

    foreach (UseCase useCase in Definition.UseCases)
    {
      string? parent = null;
      if (useCase.Subjects.Count > 0 && model.SystemBoundaries.ContainsKey(useCase.Subjects[0]))
      {
        parent = useCase.Subjects[0];
        model.SystemBoundaries[parent].Members.Add(useCase.Name);
      }

      model.UseCases[useCase.Name] = new UseCaseNode
      {
        Id = useCase.Name,
        Label = useCase.Label,
        LabelType = UseCaseLabelType.Text,
        Shape = UseCaseShape.Ellipse,
        ParentId = parent,
      };

      if (useCase.ExtensionPoints.Count > 0)
      {
        List<string> labels = [];
        foreach (ExtensionPoint point in useCase.ExtensionPoints)
        {
          labels.Add(point.Label);
        }

        AddNote(model, useCase.Name, "extension points: " + string.Join(", ", labels));
      }
    }

    foreach (Association association in Definition.Associations)
    {
      AddEdge(model, association.Actor, association.UseCase, UseCaseRelationshipType.Association, UseCaseArrow.SolidArrow);
    }

    foreach (Include include in Definition.Includes)
    {
      AddEdge(model, include.IncludingCase, include.Addition, UseCaseRelationshipType.Include, UseCaseArrow.SolidArrow);
    }

    foreach (Extend extend in Definition.Extends)
    {
      AddEdge(model, extend.Extension, extend.ExtendedCase, UseCaseRelationshipType.Extend, UseCaseArrow.SolidArrow);
      if (extend.Condition is null)
      {
        continue;
      }

      UseCase? extended = Definition.FindUseCase(extend.ExtendedCase);
      List<string> labels = [];
      foreach (string name in extend.ExtensionPoints)
      {
        string label = name;
        if (extended is not null)
        {
          foreach (ExtensionPoint point in extended.ExtensionPoints)
          {
            if (point.Name == name)
            {
              label = point.Label;
              break;
            }
          }
        }

        labels.Add(label);
      }

      AddNote(model, extend.Extension, "condition: {" + extend.Condition + "} extension point: " + string.Join(", ", labels));
    }

    foreach (Generalization generalization in Definition.Generalizations)
    {
      AddEdge(model, generalization.Specific, generalization.General, UseCaseRelationshipType.Generalization, UseCaseArrow.SolidArrow);
    }

    return model;
  }

  private void AddEdge
  (
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel model,
    string source,
    string target,
    UseCaseRelationshipType type,
    UseCaseArrow arrow
  )
  {
    string id = "edge-" + EdgeCount.ToString(CultureInfo.InvariantCulture);
    EdgeCount++;
    model.Relationships.Add
    (
      new UseCaseRelationship
      {
        Id = id,
        Source = source,
        Target = target,
        Type = type,
        ArrowType = arrow,
      }
    );
  }

  private void AddNote(TimeWarp.Pele.Diagrams.UseCase.UseCaseModel model, string target, string label)
  {
    string id = "note-" + NoteCount.ToString(CultureInfo.InvariantCulture);
    NoteCount++;
    model.Notes[id] = new UseCaseNote
    {
      Id = id,
      Target = target,
      Label = label,
      LabelType = UseCaseLabelType.Text,
    };
  }
}
