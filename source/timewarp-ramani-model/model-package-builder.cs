#region Purpose
// Declarations made in this scope have one owning package.
#endregion

namespace TimeWarp.Ramani.Models;

public sealed class ModelPackageBuilder
{
  private readonly ModelBuilder ModelBuilder;
  private readonly string Name;
  private readonly PackageBuilder PackageBuilder;

  internal ModelPackageBuilder(ModelBuilder modelBuilder, string name, PackageBuilder packageBuilder)
  {
    ModelBuilder = modelBuilder;
    Name = name;
    PackageBuilder = packageBuilder;
  }

  public ModelPackageBuilder In(string parent)
  {
    PackageBuilder.In(parent);
    return this;
  }

  public ModelPackageBuilder BoundTo(string boundName)
  {
    PackageBuilder.BoundTo(boundName);
    return this;
  }

  public ModelPackageBuilder Enumeration(string name, Action<EnumerationBuilder> configure)
  {
    ModelBuilder.AddEnumeration(name, Name, configure);
    return this;
  }

  public ModelPackageBuilder Class(string name, Action<ClassBuilder> configure)
  {
    if (ModelBuilder.Declare(ElementKind.Class, name, Name))
    {
      ModelBuilder.ClassModelBuilder.Class(name, configure);
    }

    return this;
  }

  public ModelPackageBuilder Abstract(string name, Action<ClassBuilder> configure)
  {
    if (ModelBuilder.Declare(ElementKind.Class, name, Name))
    {
      ModelBuilder.ClassModelBuilder.Abstract(name, configure);
    }

    return this;
  }

  public ModelPackageBuilder StateMachine(string name, string className, string? enumeration = null)
  {
    ModelBuilder.AddMachine(name, Name, className, enumeration);
    return this;
  }

  public ModelPackageBuilder Interaction(string name, Action<InteractionBuilder> configure)
  {
    ModelBuilder.AddInteraction(name, Name, configure);
    return this;
  }

  public ModelUseCaseBuilder<ModelPackageBuilder> UseCase(string name, string? label = null) =>
    new(this, ModelBuilder, name, Name, label);
}
