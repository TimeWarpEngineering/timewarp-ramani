#region Purpose
// Maps a built class model to Pele state-diagram statements that read as a UML class diagram.
#endregion
#region Design
// Pele 1.0.0-beta.1 draws state diagrams, and RenderResult can only be built by PeleRenderer.RenderState.
// A class is a state whose compartment lists the stereotype, attributes, roles and invariant names.
// An edge label carries the UML kind (association, aggregation, composition, generalization), both roles
// and both multiplicities. The role text is the navigation on the owning type; the drawing puts that
// text on the edge because Pele has no separate end labels. Generalization points from the specific
// to the general.
// A Pele id that is a keyword, or that ends with _start or _end, is not stored as itself. The fallback
// starts at a _c suffix, so the unsafe name is not the id.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

internal sealed class ClassDiagramWriter
{
  private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "accDescr", "accTitle", "as", "call", "callback", "choice", "class", "classDef", "click", "concurrent",
    "default", "direction", "end", "fork", "hide", "hide_empty", "href", "join", "left", "link", "note",
    "of", "over", "right", "root", "scale", "state", "style",
  };

  private readonly ClassModelDefinition Definition;
  private readonly Dictionary<string, string> Ids = new(StringComparer.Ordinal);
  private readonly HashSet<string> Used = new(StringComparer.Ordinal);

  public ClassDiagramWriter(ClassModelDefinition definition)
  {
    Definition = definition;
    foreach (ModelEnumeration enumeration in definition.Enumerations)
    {
      Assign(enumeration.Name);
    }

    foreach (ModelClass modelClass in definition.Classes)
    {
      Assign(modelClass.Name);
    }
  }

  public List<Stmt> Write(ClassDiagramOptions options)
  {
    List<Stmt> doc = [];
    if (options.Direction.Length > 0)
    {
      doc.Add(new DirectionStmt(options.Direction));
    }

    foreach (ModelEnumeration enumeration in Definition.Enumerations)
    {
      string id = Ids[enumeration.Name];
      doc.Add(Declared(id, enumeration.Name));
      doc.Add(Line(id, Text("«enumeration»")));
      foreach (string literal in enumeration.Literals)
      {
        doc.Add(Line(id, Text(literal)));
      }
    }

    foreach (ModelClass modelClass in Definition.Classes)
    {
      string id = Ids[modelClass.Name];
      doc.Add(Declared(id, modelClass.Name));
      if (modelClass.IsAbstract)
      {
        doc.Add(Line(id, Text("«abstract»")));
      }

      foreach (ModelAttribute attribute in modelClass.Attributes)
      {
        doc.Add(Line(id, Text(attribute.Name + " : " + attribute.TypeName + " [" + attribute.Multiplicity + "]")));
      }

      foreach (Association association in Definition.Associations)
      {
        if (association.End1.TypeName == modelClass.Name)
        {
          doc.Add(Line(id, Text(association.End1.Role + " : " + association.End2.TypeName + " [" + association.End1.Multiplicity + "]")));
        }

        if (association.End2.TypeName == modelClass.Name)
        {
          doc.Add(Line(id, Text(association.End2.Role + " : " + association.End1.TypeName + " [" + association.End2.Multiplicity + "]")));
        }
      }

      foreach (ClassInvariant invariant in modelClass.Invariants)
      {
        doc.Add(Line(id, Text("inv " + invariant.Name)));
      }
    }

    foreach (Generalization generalization in Definition.Generalizations)
    {
      if (Ids.ContainsKey(generalization.Specific) && Ids.ContainsKey(generalization.General))
      {
        doc.Add(Relation(Ids[generalization.Specific], Ids[generalization.General], Text("«generalization»")));
      }
    }

    foreach (Association association in Definition.Associations)
    {
      if (!Ids.ContainsKey(association.End1.TypeName) || !Ids.ContainsKey(association.End2.TypeName))
      {
        continue;
      }

      string kind = association.Kind switch
      {
        AggregationKind.Composite => "composition",
        AggregationKind.Shared => "aggregation",
        _ => "association",
      };
      string label = "«" + kind + "» " + association.End1.Role + " " + association.End1.Multiplicity
        + " — " + association.End2.Role + " " + association.End2.Multiplicity;
      doc.Add(Relation(Ids[association.End1.TypeName], Ids[association.End2.TypeName], Text(label)));
    }

    return doc;
  }

  private void Assign(string name)
  {
    if (IsSafe(name) && Used.Add(name))
    {
      Ids[name] = name;
      return;
    }

    int suffix = 2;
    string candidate = Suffixed(name, suffix: null);
    while (!IsSafe(candidate) || !Used.Add(candidate))
    {
      candidate = Suffixed(name, suffix);
      suffix++;
    }

    Ids[name] = candidate;
  }

  private static string Suffixed(string name, int? suffix)
  {
    StringBuilder stem = new();
    foreach (char character in name)
    {
      stem.Append(IsPart(character) ? character : '_');
    }

    if (stem.Length == 0 || !IsStart(stem[0]))
    {
      stem.Insert(0, '_');
    }

    stem.Append("_c");
    if (suffix is int number)
    {
      stem.Append(number.ToString(CultureInfo.InvariantCulture));
    }

    return stem.ToString();
  }

  private static bool IsSafe(string name)
  {
    if (name.Length == 0 || Keywords.Contains(name) || name.EndsWith("_start", StringComparison.Ordinal) || name.EndsWith("_end", StringComparison.Ordinal))
    {
      return false;
    }

    if (!IsStart(name[0]))
    {
      return false;
    }

    for (int index = 1; index < name.Length; index++)
    {
      if (!IsPart(name[index]))
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsStart(char character) =>
    character is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '_';

  private static bool IsPart(char character) => IsStart(character) || character is >= '0' and <= '9';

  private static StateStmt Declared(string id, string name) => new(id) { Type = "default", Description = Text(name) };

  private static StateStmt Line(string id, string line) => new(id) { Type = "default", Description = line };

  private static RelationStmt Relation(string from, string to, string label) =>
    new(new StateStmt(from) { Type = "default", Description = "" }, new StateStmt(to) { Type = "default", Description = "" }, label);

  /// <summary>
  /// <paramref name="text"/> as Pele label text. Characters Pele reads as markup are numeric entities.
  /// </summary>
  public static string Text(string text)
  {
    StringBuilder escaped = new(text.Length);
    foreach (char character in text.Trim())
    {
      escaped.Append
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

    return escaped.ToString().Trim();
  }
}
