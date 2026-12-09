#region Purpose
// A slot value that refers to another instance in the same object model (UML 2.5.1 InstanceValue).
#endregion
#region Design
// An attribute whose type is a model class (JournalLine.Amount : Money) can hold an InstanceValue
// naming a Money instance, or a Money record written inline. ObjectModel.Ref builds one.
// A navigation is a link, not a slot. ObjectModelValidator says so when a slot names a role.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed record InstanceValue(string InstanceName)
{
  public override string ToString() => InstanceName;
}
