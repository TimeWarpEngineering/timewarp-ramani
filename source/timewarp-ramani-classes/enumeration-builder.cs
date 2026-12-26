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
  private readonly StereotypeApplications StereotypeApplications;

  internal EnumerationBuilder(ClassModelBuilder parentClassModelBuilder, string name, bool configuredByLambda)
  {
    ParentClassModelBuilder = parentClassModelBuilder;
    Name = name;
    StereotypeApplications = new($"Enumeration '{name}'");
    ConfiguredByLambda = configuredByLambda;
  }

  public EnumerationBuilder Literal(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    StereotypeApplications.RequireOpen();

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
    StereotypeApplications.Apply(stereotype);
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
    return new ModelEnumeration(Name, Literals.ToArray(), StereotypeApplications.Complete());
  }
}
