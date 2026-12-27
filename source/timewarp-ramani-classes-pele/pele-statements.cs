#region Purpose
// Builds the Pele state statements the object diagram is drawn from, and escapes label text for both diagrams.
#endregion
#region Design
// Moved out of ClassDiagramWriter by task 003 so both writers declare boxes, compartment lines and
// edges the same way. Since task 023 the class diagram fills a ClassDb and uses only Text, for class labels.
//
// Text:
// Text as Pele label text. Characters Pele reads as markup are numeric entities.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

internal static class PeleStatements
{
  public static StateStmt Declared(string id, string name) => new(id) { StateType = StateType.Default, StateDescription = Text(name) };

  public static StateStmt Line(string id, string line) => new(id) { StateType = StateType.Default, StateDescription = line };

  public static RelationStmt Relation(string from, string to, string label) =>
    new(new StateStmt(from) { StateType = StateType.Default, StateDescription = "" }, new StateStmt(to) { StateType = StateType.Default, StateDescription = "" }, label);

  public static string Text(string text)
  {
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char character in text.Trim())
    {
      escapedStringBuilder.Append
      (
        character switch
        {
          '&' => "&amp;",
          '<' => "&lt;",
          '>' => "&gt;",
          '\\' => "&#92;",
          '*' => "&#42;",
          '_' => "&#95;",
          '$' => "&#36;",
          ':' => "&#58;",
          _ when char.IsControl(character) => " ",
          _ => character.ToString(),
        }
      );
    }

    return escapedStringBuilder.ToString().Trim();
  }
}
