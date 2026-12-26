#region Purpose
// Nested builder for one enumeration.
#endregion

#region Design
// Done:
// Finishes the enumeration and returns to the model builder.
//
// Apply:
// Applies a stereotype to the enumeration. Pass `new X(...)`: the generator reads the tags from that expression.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class EnumerationBuilder
{
  private readonly ClassModelBuilder ParentClassModelBuilder;
  private readonly string Name;
  private readonly bool ConfiguredByLambda;
  private readonly List<string> Literals = [];
  private readonly List<AppliedStereotype> Stereotypes = [];
  private bool Completed;

  internal EnumerationBuilder(ClassModelBuilder parentClassModelBuilder, string name, bool configuredByLambda)
  {
    ParentClassModelBuilder = parentClassModelBuilder;
    Name = name;
    ConfiguredByLambda = configuredByLambda;
  }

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
      throw new InvalidOperationException($"CM007: Enumeration '{Name}' already has a literal '{name}'.");
    }

    Literals.Add(name);
    return this;
  }

  public EnumerationBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Enumeration '{Name}' is already complete.");
    }

    Stereotypes.Add(StereotypeReader.Apply(stereotype, $"Enumeration '{Name}'"));
    return this;
  }

  public ClassModelBuilder Done()
  {
    if (ConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"Enumeration '{Name}' is configured by a lambda. Do not call Done inside the lambda."
      );
    }

    ParentClassModelBuilder.AddEnumeration(Complete());
    return ParentClassModelBuilder;
  }

  internal ModelEnumeration Complete()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Enumeration '{Name}' is already complete.");
    }

    Completed = true;
    return new ModelEnumeration(Name, Literals.ToArray(), Stereotypes.ToArray());
  }
}
