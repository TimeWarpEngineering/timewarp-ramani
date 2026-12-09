#region Purpose
// Whether Ramani's class-model generator emits records for a model: `.Records(RecordEmission.Off)`.
#endregion

#region Design
// Not a UML concept. It says which generator owns the model's code. The generator reads the constant
// from the chain syntax, so the member order is part of the contract: the generator's
// ClassModelRecordEmission maps by the underlying value. Add members only at the end.
//
// On:
// Ramani emits a record per class and an enum per enumeration. The default.
//
// Off:
// Ramani emits nothing for the model. Another generator owns its code and reads the model through
// TimeWarp.Ramani.Classes.Generators.Sources. Ramani still reports the model's diagnostics.
#endregion

namespace TimeWarp.Ramani.Classes;

public enum RecordEmission
{
  On,
  Off,
}
