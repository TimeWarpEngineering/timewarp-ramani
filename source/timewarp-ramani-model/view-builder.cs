#region Purpose
// Resolve selections after composition. Each view exposes just its drawing input.
#endregion

namespace TimeWarp.Ramani.Models;

public enum ViewKind { Class, StateMachine, Interaction, UseCase, Package }

public sealed record ModelView(string Name, ViewKind ViewKind)
{
  public ClassModelDefinition? ClassModelDefinition { get; internal init; }
  public PackageModelDefinition? PackageModelDefinition { get; internal init; }
  public UseCaseModelDefinition? UseCaseModelDefinition { get; internal init; }
  public IReadOnlyList<InteractionDefinition> Interactions { get; internal init; } = [];
  public IReadOnlyList<MachineLink> Machines { get; internal init; } = [];

  public IReadOnlyList<StateMachineDefinition> LinkedMachines(params StateMachineDefinition[] definitions)
  {
    ArgumentNullException.ThrowIfNull(definitions);
    return definitions.Where(stateMachineDefinition => Machines.Any(machineLink => machineLink.Name == stateMachineDefinition.Name)).ToArray();
  }
}

public sealed class ViewBuilder
{
  private readonly ViewKind ViewKind;
  private readonly HashSet<string> Names = new(StringComparer.Ordinal);
  private readonly HashSet<string> Packages = new(StringComparer.Ordinal);
  private bool Hidden;

  internal ViewBuilder(string name, ViewKind viewKind)
  {
    Name = name;
    ViewKind = viewKind;
  }

  internal string Name { get; }

  public ViewBuilder Show(params string[] names)
  {
    Names.UnionWith(names);
    return this;
  }

  public ViewBuilder ShowPackage(string packageName)
  {
    Packages.Add(packageName);
    return this;
  }

  public ViewBuilder HideEnumerations()
  {
    Hidden = true;
    return this;
  }

  internal ModelView Project(ModelDefinition modelDefinition)
  {
    HashSet<string> shown = modelDefinition.Elements.Where(modelElement => Matches(modelElement) &&
      (Names.Contains(modelElement.Name) || modelElement.Owner is string owner && Packages.Contains(owner)))
      .Select(modelElement => modelElement.Name).ToHashSet(StringComparer.Ordinal);
    ModelView modelView = new(Name, ViewKind);
    return ViewKind switch
    {
      ViewKind.Class => modelView with { ClassModelDefinition = modelDefinition.ClassModelDefinition.Project(shown, Hidden) },
      ViewKind.Package => modelView with { PackageModelDefinition = modelDefinition.PackageModelDefinition.Project(shown) },
      ViewKind.UseCase => modelView with { UseCaseModelDefinition = modelDefinition.UseCaseModelDefinition.Project(shown) },
      ViewKind.Interaction => modelView with { Interactions = modelDefinition.Interactions.Where(interactionDefinition => shown.Contains(interactionDefinition.Name)).ToArray() },
      ViewKind.StateMachine => modelView with { Machines = modelDefinition.Machines.Where(machineLink => shown.Contains(machineLink.Name)).ToArray() },
      _ => throw new InvalidOperationException($"Unknown kind for view '{Name}'.")
    };
  }

  private bool Matches(ModelElement modelElement) => ViewKind switch
  {
    ViewKind.Class => modelElement.ElementKind == ElementKind.Class || modelElement.ElementKind == ElementKind.Enumeration && modelElement.Owner is not null,
    ViewKind.Package => modelElement.ElementKind == ElementKind.Package,
    ViewKind.UseCase => modelElement.ElementKind is ElementKind.UseCase or ElementKind.Actor or ElementKind.Subject,
    ViewKind.Interaction => modelElement.ElementKind == ElementKind.Interaction,
    ViewKind.StateMachine => modelElement.ElementKind == ElementKind.StateMachine,
    _ => false
  };
}
