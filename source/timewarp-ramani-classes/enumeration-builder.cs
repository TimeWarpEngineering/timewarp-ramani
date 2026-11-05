#region Purpose
// Nested builder for one enumeration.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Builds one enumeration inside a <see cref="ClassModelBuilder"/>.
/// </summary>
public sealed class EnumerationBuilder
{
  private readonly ClassModelBuilder Parent;
  private readonly string Name;
  private readonly bool ConfiguredByLambda;
  private readonly List<string> Literals = [];
  private bool Completed;

  internal EnumerationBuilder(ClassModelBuilder parent, string name, bool configuredByLambda)
  {
    Parent = parent;
    Name = name;
    ConfiguredByLambda = configuredByLambda;
  }

  /// <summary>
  /// Adds a literal.
  /// </summary>
  /// <param name="name">The literal name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the enumeration is already complete, or when <paramref name="name"/> is not a C# identifier or is already a literal.</exception>
  public EnumerationBuilder Literal(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (Completed)
    {
      throw new InvalidOperationException($"Enumeration '{Name}' is already complete.");
    }

    if (!CSharpNames.IsIdentifier(name))
    {
      throw new InvalidOperationException($"Enumeration '{Name}': literal '{name}' is not a C# identifier.");
    }

    if (Literals.Contains(name))
    {
      throw new InvalidOperationException($"Enumeration '{Name}' already has a literal '{name}'.");
    }

    Literals.Add(name);
    return this;
  }

  /// <summary>
  /// Finishes the enumeration and returns to the model builder.
  /// </summary>
  /// <returns>The model builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the enumeration was opened with a lambda, or Done was already called.</exception>
  public ClassModelBuilder Done()
  {
    if (ConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"Enumeration '{Name}' is configured by a lambda. Do not call Done inside the lambda."
      );
    }

    Parent.AddEnumeration(Complete());
    return Parent;
  }

  internal ModelEnumeration Complete()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Enumeration '{Name}' is already complete.");
    }

    Completed = true;
    return new ModelEnumeration(Name, Literals.ToArray());
  }
}
