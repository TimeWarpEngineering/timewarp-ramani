#region Purpose
// Keep the use-case subject separate from its package and realization links.
#endregion

namespace TimeWarp.Ramani.Models;

public sealed class ModelUseCaseBuilder<TParent>
{
  private readonly TParent Parent;
  private readonly ModelBuilder ModelBuilder;
  private readonly UseCaseBuilder UseCaseBuilder;
  private readonly List<ModelLink> Realizations = [];
  private readonly string Name;
  private readonly string? Owner;

  internal ModelUseCaseBuilder(TParent parent, ModelBuilder modelBuilder, string name, string? owner, string? label)
  {
    Parent = parent;
    ModelBuilder = modelBuilder;
    Name = name;
    Owner = owner;
    UseCaseBuilder = modelBuilder.BeginUseCase(name, label);
  }

  public ModelUseCaseBuilder<TParent> In(string subject)
  {
    UseCaseBuilder.In(subject);
    return this;
  }

  public ModelUseCaseBuilder<TParent> ExtensionPoint(string name, string? label = null)
  {
    UseCaseBuilder.ExtensionPoint(name, label);
    return this;
  }

  public ModelUseCaseBuilder<TParent> RealizedBy(string interaction)
  {
    Realizations.Add(new ModelLink(ElementKind.UseCase, Name, ElementKind.Interaction, interaction));
    return this;
  }

  public ModelUseCaseBuilder<TParent> RealizedByPackage(string package)
  {
    Realizations.Add(new ModelLink(ElementKind.UseCase, Name, ElementKind.Package, package));
    return this;
  }

  public TParent Done()
  {
    UseCaseBuilder.Done();
    ModelBuilder.CompleteUseCase(Name, Owner, Realizations);
    return Parent;
  }
}
