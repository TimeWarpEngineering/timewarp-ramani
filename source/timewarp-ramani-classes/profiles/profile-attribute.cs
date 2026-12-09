#region Purpose
// Marks a class as a profile and gives it its UML name.
#endregion
#region Design
// Name:
// Gets the profile name shown on the model, or null to use the class name.
#endregion

namespace TimeWarp.Ramani.Classes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ProfileAttribute : Attribute
{
  public ProfileAttribute()
  {
  }

  public ProfileAttribute(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    Name = name;
  }

  public string? Name { get; }
}
