#region Purpose
// One validated snapshot and the optional second stage for machine chains.
#endregion

namespace TimeWarp.Ramani.Models;

public enum ElementKind { Package, Class, Enumeration, StateMachine, Interaction, UseCase, Actor, Subject }

public sealed record ModelElement(ElementKind ElementKind, string Name, string? Owner);

public sealed record MachineLink(string Name, string ClassName, string? Enumeration);

public sealed record ModelLink(ElementKind SourceElementKind, string Source, ElementKind TargetElementKind, string Target, string? Member = null);

public sealed record ModelDiagnostic(string Id, string Message);

public sealed class ModelDefinition
{
  internal ModelDefinition
  (
    string name,
    ModelElement[] elements,
    ClassModelDefinition classModelDefinition,
    PackageModelDefinition packageModelDefinition,
    UseCaseModelDefinition useCaseModelDefinition,
    InteractionDefinition[] interactions,
    MachineLink[] machines,
    List<ModelLink> realizations,
    List<ViewBuilder> views
  )
  {
    Name = name;
    Elements = elements;
    ClassModelDefinition = classModelDefinition;
    PackageModelDefinition = packageModelDefinition;
    UseCaseModelDefinition = useCaseModelDefinition;
    Interactions = interactions;
    Machines = machines;
    ModelValidator modelValidator = new(this);
    modelValidator.Validate(realizations);
    Links = modelValidator.Links.ToArray();
    Diagnostics = [.. classModelDefinition.Diagnostics.Select(conformanceDiagnostic => new ModelDiagnostic(conformanceDiagnostic.Id, conformanceDiagnostic.Message)),
      .. useCaseModelDefinition.Diagnostics.Select(conformanceDiagnostic => new ModelDiagnostic(conformanceDiagnostic.Id, conformanceDiagnostic.Message)),
      .. modelValidator.Warnings];
    Views = views.Select(viewBuilder => viewBuilder.Project(this)).ToArray();
  }

  public string Name { get; }
  public IReadOnlyList<ModelElement> Elements { get; }
  public ClassModelDefinition ClassModelDefinition { get; }
  public PackageModelDefinition PackageModelDefinition { get; }
  public IReadOnlyList<Package> Packages => PackageModelDefinition.Packages;
  public UseCaseModelDefinition UseCaseModelDefinition { get; }
  public IReadOnlyList<InteractionDefinition> Interactions { get; }
  public IReadOnlyList<MachineLink> Machines { get; }
  public IReadOnlyList<ModelLink> Links { get; }
  public IReadOnlyList<ModelDiagnostic> Diagnostics { get; }
  public IReadOnlyList<ModelView> Views { get; }

  public void CheckLinkedMachines(params StateMachineDefinition[] definitions)
  {
    ArgumentNullException.ThrowIfNull(definitions);
    foreach (MachineLink machineLink in Machines)
    {
      StateMachineDefinition stateMachineDefinition = definitions.FirstOrDefault(candidateStateMachineDefinition => candidateStateMachineDefinition.Name == machineLink.Name)
        ?? throw new InvalidOperationException($"UM012: Missing machine '{machineLink.Name}'.");
      if (machineLink.Enumeration is null)
      {
        continue;
      }

      ModelEnumeration modelEnumeration = ClassModelDefinition.Enumerations.Single(candidateModelEnumeration => candidateModelEnumeration.Name == machineLink.Enumeration);
      if (!modelEnumeration.Literals.ToHashSet(StringComparer.Ordinal).SetEquals(StateIds(stateMachineDefinition.Regions)))
      {
        throw new InvalidOperationException($"UM012: Machine '{machineLink.Name}' state ids differ from '{modelEnumeration.Name}'.");
      }
    }
  }

  private static IEnumerable<string> StateIds(IReadOnlyList<Region> regions)
  {
    foreach (State state in regions.SelectMany(region => region.Subvertices).OfType<State>())
    {
      yield return state.IdEnum.ToString();
      foreach (string id in StateIds(state.Regions))
      {
        yield return id;
      }
    }
  }
}
