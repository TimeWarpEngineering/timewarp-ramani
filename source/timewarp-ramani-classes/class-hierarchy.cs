#region Purpose
// Generalization lookups over a built class model: ancestry, conformance, inherited features.
#endregion
#region Design
// A built ClassModelDefinition has no cycles (CM003) and one general per class (CM006), so the
// ancestry walk is a simple chain. The seen set only guards against a draft that broke those rules.
#endregion

namespace TimeWarp.Ramani.Classes;

internal sealed class ClassHierarchy
{
  private readonly Dictionary<string, ModelClass> Classes = new(StringComparer.Ordinal);
  private readonly Dictionary<string, ModelEnumeration> Enumerations = new(StringComparer.Ordinal);
  private readonly Dictionary<string, string> Parents = new(StringComparer.Ordinal);

  public ClassHierarchy(ClassModelDefinition definition)
  {
    Definition = definition;
    foreach (ModelClass modelClass in definition.Classes)
    {
      Classes.TryAdd(modelClass.Name, modelClass);
    }

    foreach (ModelEnumeration enumeration in definition.Enumerations)
    {
      Enumerations.TryAdd(enumeration.Name, enumeration);
    }

    foreach (Generalization generalization in definition.Generalizations)
    {
      Parents.TryAdd(generalization.Specific, generalization.General);
    }
  }

  public ClassModelDefinition Definition { get; }

  public ModelClass? Class(string name) => Classes.GetValueOrDefault(name);

  public ModelEnumeration? Enumeration(string name) => Enumerations.GetValueOrDefault(name);

  /// <summary>The class and its generals, most specific first.</summary>
  public List<string> Ancestry(string name)
  {
    List<string> chain = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    string? current = name;
    while (current is not null && seen.Add(current))
    {
      chain.Add(current);
      current = Parents.GetValueOrDefault(current);
    }

    return chain;
  }

  /// <summary>Whether an instance of <paramref name="name"/> is an instance of <paramref name="typeName"/>.</summary>
  public bool IsA(string name, string typeName) => Ancestry(name).Contains(typeName);

  /// <summary>The attributes of the class and its generals, by name.</summary>
  public Dictionary<string, ModelAttribute> Attributes(string name)
  {
    Dictionary<string, ModelAttribute> attributes = new(StringComparer.Ordinal);
    foreach (string ancestor in Ancestry(name))
    {
      if (Classes.TryGetValue(ancestor, out ModelClass? modelClass))
      {
        foreach (ModelAttribute attribute in modelClass.Attributes)
        {
          attributes.TryAdd(attribute.Name, attribute);
        }
      }
    }

    return attributes;
  }

  /// <summary>
  /// Finds the association end named <paramref name="role"/> that the class or a general owns. The most
  /// specific owner wins. CM007 keeps a role name unique across the lineage of a built model, so the
  /// order only matters for a draft.
  /// </summary>
  public Association? FindEnd(string className, string role, out bool isEnd1)
  {
    foreach (string owner in Ancestry(className))
    {
      foreach (Association association in Definition.Associations)
      {
        if (association.End1.Role == role && association.End1.TypeName == owner)
        {
          isEnd1 = true;
          return association;
        }

        if (association.End2.Role == role && association.End2.TypeName == owner)
        {
          isEnd1 = false;
          return association;
        }
      }
    }

    isEnd1 = false;
    return null;
  }
}
