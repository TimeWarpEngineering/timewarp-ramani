#region Purpose
// An operation that is still open while the interpreter reads its parameters and conditions.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed class OpenOperation
{
  public OpenOperation(string name, bool isUntyped, LocationInfo locationInfo)
  {
    LocationInfo = locationInfo;
    Name = name;
    IsUntyped = isUntyped;
  }

  public LocationInfo LocationInfo { get; }

  public string Name { get; }

  public bool IsUntyped { get; }

  public List<ClassModelParameter> Parameters { get; } = [];

  public string? ReturnType { get; set; }

  public ClassModelMultiplicity ReturnClassModelMultiplicity { get; set; } = ClassModelMultiplicity.OneClassModelMultiplicity;

  public List<ClassModelCondition> Conditions { get; } = [];

  public bool IsGuarded { get; set; }

  public ClassModelOperation ToModel() =>
    new
    (
      Name,
      new EquatableArray<ClassModelParameter>(Parameters.ToImmutableArray()),
      ReturnType,
      ReturnClassModelMultiplicity,
      new EquatableArray<ClassModelCondition>(Conditions.ToImmutableArray()),
      IsGuarded,
      IsUntyped
    );
}
