#region Purpose
// Nested builder for one package: its parent and bound name, then Done returns to the model.
#endregion
#region Design
// Same shape as UseCaseBuilder. A package that never reaches Done is not in the model, but its
// name stays claimed. In and BoundTo throw once the package is complete. Neither call resolves
// the parent. DefinitionValidator reports an unknown parent (PK001).
//
// In:
// Nests this package in a parent package.
//
// BoundTo:
// Binds this package to a C# namespace or an assembly name.
//
// Done:
// Completes this package and returns to the model builder.
#endregion

namespace TimeWarp.Ramani.Packages;

public sealed class PackageBuilder
{
  private readonly PackageModelBuilder ParentPackageModelBuilder;
  private readonly string Name;
  private string? ParentName;
  private string? BoundName;
  private bool Completed;

  internal PackageBuilder(PackageModelBuilder parentPackageModelBuilder, string name)
  {
    ParentPackageModelBuilder = parentPackageModelBuilder;
    Name = name;
  }

  public PackageBuilder In(string parent)
  {
    ArgumentException.ThrowIfNullOrEmpty(parent);
    RequireOpen();
    if (ParentName is not null)
    {
      throw new InvalidOperationException($"Package '{Name}' is already in package '{ParentName}'.");
    }

    ParentName = parent;
    return this;
  }

  public PackageBuilder BoundTo(string boundName)
  {
    RequireBoundName(boundName);
    RequireOpen();
    if (BoundName is not null)
    {
      throw new InvalidOperationException($"Package '{Name}' is already bound to '{BoundName}'.");
    }

    BoundName = boundName;
    return this;
  }

  public PackageModelBuilder Done()
  {
    RequireOpen();
    Completed = true;
    ParentPackageModelBuilder.AddPackage(new Package(Name, ParentName, BoundName));
    return ParentPackageModelBuilder;
  }

  private static void RequireBoundName(string boundName)
  {
    ArgumentException.ThrowIfNullOrEmpty(boundName);
    foreach (char character in boundName)
    {
      if (char.IsWhiteSpace(character))
      {
        throw new ArgumentException($"The bound name '{boundName}' contains whitespace.", nameof(boundName));
      }
    }
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Package '{Name}' is already complete.");
    }
  }
}
