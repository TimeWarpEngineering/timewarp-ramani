#region Purpose
// Collect ownership alongside the existing DSLs and resolve forward references at Build.
#endregion

namespace TimeWarp.Ramani.Models;

public sealed partial class ModelBuilder
{
  private readonly string Name;
  private readonly PackageModelBuilder PackageModelBuilder;
  internal readonly ClassModelBuilder ClassModelBuilder;
  internal readonly UseCaseModelBuilder UseCaseModelBuilder;
  private readonly HashSet<Func<ModelBuilder, ModelBuilder>> Contributions = [];
  private readonly List<ModelElement> Elements = [];
  private readonly List<MachineLink> Machines = [];
  private readonly List<InteractionBuilder> Interactions = [];
  private readonly List<ModelLink> Realizations = [];
  private readonly List<ViewBuilder> Views = [];
  private readonly List<string> Errors = [];

  internal ModelBuilder(string name)
  {
    Name = name;
    PackageModelBuilder = PackageModel.Named(name);
    ClassModelBuilder = ClassModel.Named(name).Records(RecordEmission.Off);
    UseCaseModelBuilder = UseCaseModel.Named(name);
  }

  public ModelBuilder Compose(Func<ModelBuilder, ModelBuilder> contribute)
  {
    ArgumentNullException.ThrowIfNull(contribute);
    if (!contribute.HasSingleTarget || !contribute.Method.IsStatic ||
        contribute.Method.GetParameters() is not [{ ParameterType: var parameterType }] ||
        parameterType != typeof(ModelBuilder) || !Contributions.Add(contribute))
    {
      throw new InvalidOperationException($"Model '{Name}' requires a unique static contribution '{contribute.Method.Name}'.");
    }

    if (contribute(this) != this)
    {
      throw new InvalidOperationException($"Contribution '{contribute.Method.Name}' must return model '{Name}'.");
    }

    return this;
  }

  public ModelBuilder Records(RecordEmission recordEmission)
  {
    if (recordEmission != RecordEmission.Off)
    {
      Errors.Add($"UM001: Model '{Name}' requires Records(Off).");
    }

    return this;
  }

  public ModelBuilder Package(string name, Action<ModelPackageBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    PackageBuilder packageBuilder = PackageModelBuilder.Package(name);
    configure(new ModelPackageBuilder(this, name, packageBuilder));
    packageBuilder.Done();
    return this;
  }

  public ModelBuilder Enumeration(string name, Action<EnumerationBuilder> configure)
  {
    AddEnumeration(name, null, configure);
    return this;
  }

  internal void AddEnumeration(string name, string? owner, Action<EnumerationBuilder> configure)
  {
    if (Declare(ElementKind.Enumeration, name, owner))
    {
      ClassModelBuilder.Enumeration(name, configure);
    }
  }

  internal bool Declare(ElementKind elementKind, string name, string? owner)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (Elements.Exists(modelElement => modelElement.ElementKind == elementKind && modelElement.Name == name))
    {
      Errors.Add($"UM002: Duplicate {elementKind} '{name}'.");
      return false;
    }

    Elements.Add(new ModelElement(elementKind, name, owner));
    return true;
  }

  internal void AddMachine(string name, string owner, string className, string? enumeration)
  {
    if (Declare(ElementKind.StateMachine, name, owner))
    {
      Machines.Add(new MachineLink(name, className, enumeration));
    }
  }

  internal void AddInteraction(string name, string owner, Action<InteractionBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    if (Declare(ElementKind.Interaction, name, owner))
    {
      InteractionBuilder interactionBuilder = global::TimeWarp.Ramani.Interactions.Interaction.Named(name);
      configure(interactionBuilder);
      Interactions.Add(interactionBuilder);
    }
  }

  internal void Realize(string name, ElementKind targetElementKind, string target) =>
    Realizations.Add(new ModelLink(ElementKind.UseCase, name, targetElementKind, target));

  public ModelBuilder View(string name, ViewKind viewKind, Action<ViewBuilder> configure)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentNullException.ThrowIfNull(configure);
    if (Views.Exists(viewBuilder => viewBuilder.Name == name))
    {
      throw new InvalidOperationException($"Duplicate view '{name}'.");
    }

    ViewBuilder viewBuilder = new(name, viewKind);
    configure(viewBuilder);
    Views.Add(viewBuilder);
    return this;
  }

  public ModelDefinition Build()
  {
    if (Errors.Count > 0)
    {
      throw new InvalidOperationException(string.Join(Environment.NewLine, Errors));
    }

    ClassModelDefinition classModelDefinition = ClassModelBuilder.Build();
    PackageModelDefinition packageModelDefinition = PackageModelBuilder.Build();
    UseCaseModelDefinition useCaseModelDefinition = UseCaseModelBuilder.Build();
    ModelElement[] elements = [.. Elements,
      .. packageModelDefinition.Packages.Select(package => new ModelElement(ElementKind.Package, package.Name, package.Parent)),
      .. useCaseModelDefinition.Actors.Select(actor => new ModelElement(ElementKind.Actor, actor.Name, null)),
      .. useCaseModelDefinition.Subjects.Select(subject => new ModelElement(ElementKind.Subject, subject.Name, null))];
    return new ModelDefinition(Name, elements, classModelDefinition, packageModelDefinition, useCaseModelDefinition,
      Interactions.Select(interactionBuilder => interactionBuilder.Build(classModelDefinition)).ToArray(),
      Machines.ToArray(), Realizations, Views);
  }
}
