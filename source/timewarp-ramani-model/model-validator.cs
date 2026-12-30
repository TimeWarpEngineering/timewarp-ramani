#region Purpose
// Only structural links consult the package allow-set. Navigation never changes it.
#endregion

namespace TimeWarp.Ramani.Models;

internal sealed class ModelValidator
{
  private readonly ModelDefinition ModelDefinition;
  private readonly Dictionary<(ElementKind ElementKind, string Name), ModelElement> Elements;
  private readonly List<string> Errors = [];
  internal readonly List<ModelLink> Links = [];
  internal readonly List<ModelDiagnostic> Warnings = [];

  internal ModelValidator(ModelDefinition modelDefinition)
  {
    ModelDefinition = modelDefinition;
    Elements = modelDefinition.Elements.ToDictionary(modelElement => (modelElement.ElementKind, modelElement.Name));
  }

  internal void Validate(List<ModelLink> realizations)
  {
    ClassModelDefinition classModelDefinition = ModelDefinition.ClassModelDefinition;
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        ReferenceType(modelClass.Name, modelAttribute.Name, modelAttribute.TypeName);
      }

      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        foreach (OperationParameter operationParameter in modelOperation.Parameters)
        {
          ReferenceType(modelClass.Name, modelOperation.Name, operationParameter.TypeName);
        }

        if (modelOperation.ReturnTypeName is string typeName)
        {
          ReferenceType(modelClass.Name, modelOperation.Name, typeName);
        }
      }
    }

    foreach (Association association in classModelDefinition.Associations)
    {
      Navigate(association.End1AssociationEnd, association.End2AssociationEnd);
      Navigate(association.End2AssociationEnd, association.End1AssociationEnd);
    }

    foreach (Generalization generalization in classModelDefinition.Generalizations)
    {
      Reference(new ModelLink(ElementKind.Class, generalization.Specific, ElementKind.Class, generalization.General));
    }

    foreach (MachineLink machineLink in ModelDefinition.Machines)
    {
      MachineTarget(machineLink.Name, ElementKind.Class, machineLink.ClassName, "UM005");
      if (machineLink.Enumeration is string enumeration)
      {
        MachineTarget(machineLink.Name, ElementKind.Enumeration, enumeration, "UM006");
      }
    }

    foreach (ModelLink modelLink in realizations)
    {
      if (!Elements.ContainsKey((modelLink.TargetElementKind, modelLink.Target)))
      {
        Errors.Add($"UM007: Use case '{modelLink.Source}' names unknown {modelLink.TargetElementKind} '{modelLink.Target}'.");
      }

      Links.Add(modelLink);
    }

    foreach (InteractionDefinition interactionDefinition in ModelDefinition.Interactions)
    {
      CheckInteraction(interactionDefinition);
      foreach (InteractionDefinition collaboratorInteractionDefinition in interactionDefinition.Collaborators)
      {
        CheckInteraction(collaboratorInteractionDefinition);
      }
    }

    if (Errors.Count > 0)
    {
      throw new InvalidOperationException(string.Join(Environment.NewLine, Errors));
    }
  }

  private void MachineTarget(string machine, ElementKind elementKind, string name, string id)
  {
    if (Elements.ContainsKey((elementKind, name)))
    {
      Reference(new ModelLink(ElementKind.StateMachine, machine, elementKind, name));
    }
    else
    {
      Errors.Add($"{id}: Machine '{machine}' names unknown {elementKind} '{name}'.");
    }
  }

  private void Navigate(AssociationEnd sourceAssociationEnd, AssociationEnd targetAssociationEnd)
  {
    if (sourceAssociationEnd.IsNavigable)
    {
      Reference(new ModelLink(ElementKind.Class, sourceAssociationEnd.TypeName, ElementKind.Class, targetAssociationEnd.TypeName, sourceAssociationEnd.Role));
    }
  }

  private void ReferenceType(string source, string member, string typeName)
  {
    string name = ModelTypes.Bare(typeName);
    ElementKind elementKind = Elements.ContainsKey((ElementKind.Class, name)) ? ElementKind.Class : ElementKind.Enumeration;
    if (Elements.ContainsKey((elementKind, name)))
    {
      Reference(new ModelLink(ElementKind.Class, source, elementKind, name, member));
    }
  }

  private void Reference(ModelLink modelLink)
  {
    Links.Add(modelLink);
    string from = Elements[(modelLink.SourceElementKind, modelLink.Source)].Owner!;
    string? to = Elements[(modelLink.TargetElementKind, modelLink.Target)].Owner;
    if (to is not null && !PackageConformance.AllowsReference(ModelDefinition.PackageModelDefinition, from, to))
    {
      Errors.Add($"UM004: '{modelLink.Source}' in '{from}' references '{modelLink.Target}' in '{to}'. Add Depends, Import or Merge from '{from}' to '{to}'.");
    }
  }

  private void CheckInteraction(InteractionDefinition interactionDefinition)
  {
    foreach (Lifeline lifeline in interactionDefinition.Lifelines)
    {
      if (lifeline.IsActor && ModelDefinition.UseCaseModelDefinition.Actors.Count > 0 && !Elements.ContainsKey((ElementKind.Actor, lifeline.Name)))
      {
        Errors.Add($"UM009: Interaction '{interactionDefinition.Name}' names undeclared actor '{lifeline.Name}'.");
        continue;
      }

      if (lifeline.IsActor && lifeline.ClassName is null && ModelDefinition.UseCaseModelDefinition.Actors.Count == 0)
      {
        continue;
      }

      string name = lifeline.ClassName ?? lifeline.Name;
      ElementKind? pinnedElementKind = lifeline.ClassName is not null ? ElementKind.Class : lifeline.IsActor ? ElementKind.Actor : lifeline.LifelineTarget switch
      {
        LifelineTarget.Class => ElementKind.Class,
        LifelineTarget.Actor => ElementKind.Actor,
        LifelineTarget.Package => ElementKind.Package,
        _ => null
      };
      ModelElement[] matches = ModelDefinition.Elements.Where(modelElement => modelElement.Name == name &&
        (pinnedElementKind.HasValue ? modelElement.ElementKind == pinnedElementKind : modelElement.ElementKind is ElementKind.Class or ElementKind.Package or ElementKind.Actor)).ToArray();
      if (matches.Length == 0)
      {
        Warnings.Add(new ModelDiagnostic("UM010", $"Interaction '{interactionDefinition.Name}' cannot resolve lifeline '{name}'."));
      }
      else if (matches.Length > 1)
      {
        Errors.Add($"UM008: Ambiguous lifeline '{name}' in '{interactionDefinition.Name}'. Pin it with AsPackage, AsClass or AsActor.");
      }
      else
      {
        Links.Add(new ModelLink(ElementKind.Interaction, interactionDefinition.Name, matches[0].ElementKind, name, lifeline.Name));
        if (matches[0].ElementKind == ElementKind.Class)
        {
          CheckMessages(interactionDefinition, lifeline, name);
        }
      }
    }
  }

  private void CheckMessages(InteractionDefinition interactionDefinition, Lifeline lifeline, string name)
  {
    ModelClass modelClass = ModelDefinition.ClassModelDefinition.Classes.Single(candidateModelClass => candidateModelClass.Name == name);
    if (modelClass.Operations.Count == 0)
    {
      return;
    }

    foreach (Message message in interactionDefinition.Messages)
    {
      if (message.Receiver == lifeline.Name && message.MessageKind == MessageKind.Complete &&
          message.MessageSort is MessageSort.SynchronousCall or MessageSort.AsynchronousSignal or MessageSort.Reply &&
          !modelClass.Operations.Any(modelOperation => modelOperation.Name == message.Name))
      {
        Warnings.Add(new ModelDiagnostic("UM011", $"Message '{interactionDefinition.Name}.{message.Name}' names no operation on '{name}'."));
      }
    }
  }
}
