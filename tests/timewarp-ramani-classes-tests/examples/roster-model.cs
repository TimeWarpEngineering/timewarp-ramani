#region Purpose
// A small second class model whose shapes the ledger lacks, for the object-model conformance fixtures.
#endregion
#region Design
// Team has a multi-valued attribute (Tags), an optional one (Motto), a value-class collection
// (Colours) and two compositions: Members with an optional owner (0..1) and Kit with a required one (1).
// Captain and Badge are a one-to-one pair of required ends, the loop no immutable graph can close.
// Folder composes itself, so an ownership cycle can be written. Position is an enumeration attribute.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Examples.Roster;

/// <summary>
/// The roster class model.
/// </summary>
public static class RosterModel
{
  /// <summary>
  /// The roster class model.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("roster")
      .Enumeration("Position", static position => position
        .Literal("Keeper")
        .Literal("Striker"))
      .Class("Colour", static colour => colour
        .Attribute("Hex", "string"))
      .Class("Team", static team => team
        .Attribute("Name", "string")
        .Attribute("Tags", "string", "0..*")
        .Attribute("Motto", "string", "0..1")
        .Attribute("Colours", "Colour", "0..*"))
      .Class("Member", static member => member
        .Attribute("Name", "string")
        .Attribute("Position", "Position", "0..1"))
      .Class("Kit", static kit => kit
        .Attribute("Number", "int"))
      .Class("Captain", static captain => captain
        .Attribute("Name", "string"))
      .Class("Badge", static badge => badge
        .Attribute("Code", "string"))
      .Class("Folder", static folder => folder
        .Attribute("Title", "string"))
      .Composition("Team", "Members", "0..*", "Member", "Team", "0..1")
      .Composition("Team", "Kit", "0..1", "Kit", "Team", "1")
      .Composition("Folder", "Children", "0..*", "Folder", "Parent", "0..1")
      .Association("Team", "Captain", "0..1", "Captain", "Team", "0..1")
      .Association("Captain", "Badge", "1", "Badge", "Holder", "1")
      .Build();
}
