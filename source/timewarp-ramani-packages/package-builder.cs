#region Purpose
// Nested builder for one package: its parent and bound name, then Done returns to the model.
#endregion
#region Design
// Same shape as UseCaseBuilder. A package that never reaches Done is not in the model, but its
// name stays claimed. In and BoundTo throw once the package is complete. Neither call resolves
// the parent. DefinitionValidator reports an unknown parent (PK001).
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// Builds one package inside a <see cref="PackageModelBuilder"/>.
/// </summary>
public sealed class PackageBuilder
{
  private readonly PackageModelBuilder Parent;
  private readonly string Name;
  private string? ParentName;
  private string? BoundName;
  private bool Completed;

  internal PackageBuilder(PackageModelBuilder parent, string name)
  {
    Parent = parent;
    Name = name;
  }

  /// <summary>
  /// Nests this package in a parent package.
  /// </summary>
  /// <param name="parent">The parent package name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="parent"/> is null or empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the package is already complete, or already has a parent.</exception>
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

  /// <summary>
  /// Binds this package to a C# namespace or an assembly name.
  /// </summary>
  /// <param name="boundName">The namespace or assembly name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="boundName"/> is empty or contains whitespace.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the package is already complete, or already has a bound name.</exception>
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

  /// <summary>
  /// Completes this package and returns to the model builder.
  /// </summary>
  /// <returns>The model builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the package is already complete.</exception>
  public PackageModelBuilder Done()
  {
    RequireOpen();
    Completed = true;
    Parent.AddPackage(new Package(Name, ParentName, BoundName));
    return Parent;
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
