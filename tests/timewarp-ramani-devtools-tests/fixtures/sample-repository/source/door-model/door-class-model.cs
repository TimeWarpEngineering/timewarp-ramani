#region Purpose
// A Ramani class model the Ramani DevTools provider finds and draws next to the door machine.
#endregion

#region Design
// An enumeration, three classes, an association, a composition and a generalization.
#endregion

namespace Door;

public static class DoorClassModel
{
  public static object Definition() =>
    ClassModel.Named("door-parts")
      .Enumeration("Finish", static finish => finish
        .Literal("Oak")
        .Literal("Steel"))
      .Class("Door", static door => door
        .Attribute("Name", "string")
        .Attribute("Finish", "Finish"))
      .Class("Lock", static lockPart => lockPart
        .Attribute("Code", "string", "0..1"))
      .Class("SmartLock", static smartLock => smartLock
        .Attribute("Firmware", "string"))
      .Composition("Door", "Door", "1", "Lock", "Lock", "0..1")
      .Generalization("SmartLock", "Lock")
      .Build();
}
