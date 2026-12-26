#region Purpose
// Generalization lookups over a built class model: ancestry, conformance, inherited features.
#endregion
#region Design
// A built ClassModelDefinition has no cycles (CM003) and one general per class (CM006), so the
// ancestry walk is a simple chain. The seen set only guards against a draft that broke those rules.
//
// Ancestry:
// The class and its generals, most specific first.
//
// IsA:
// Whether an instance of name is an instance of typeName.
//
// Attributes:
// The attributes of the class and its generals, by name.
//
// Members:
// Collects attributes, invariants, operations and association roles by owner, name and kind for CM007 and CM008.
//
// FindEnd:
// Finds the association end named role that the class or a general owns. The most specific owner
// wins. CM007 keeps a role name unique across the lineage of a built model, so the order only
// matters for a draft.
#endregion

namespace TimeWarp.Ramani.Classes;

internal sealed class ClassHierarchy
{
  private readonly Dictionary<string, ModelClass> Classes = new(StringComparer.Ordinal);
  private readonly Dictionary<string, ModelEnumeration> Enumerations = new(StringComparer.Ordinal);
  private readonly Dictionary<string, string> Parents = new(StringComparer.Ordinal);

  public ClassHierarchy(ClassModelDefinition classModelDefinition)
  {
    ClassModelDefinition = classModelDefinition;
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      Classes.TryAdd(modelClass.Name, modelClass);
    }

    foreach (ModelEnumeration modelEnumeration in classModelDefinition.Enumerations)
    {
      Enumerations.TryAdd(modelEnumeration.Name, modelEnumeration);
    }

    foreach (Generalization generalization in classModelDefinition.Generalizations)
    {
      Parents.TryAdd(generalization.Specific, generalization.General);
    }
  }

  public ClassModelDefinition ClassModelDefinition { get; }

  public ClassMembers Members()
  {
    ClassMembers classMembers = new();
    foreach (ModelClass modelClass in Classes.Values)
    {
      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        classMembers.Add(modelClass.Name, modelAttribute.Name, MemberKind.Attribute);
      }

      foreach (ClassInvariant classInvariant in modelClass.Invariants)
      {
        classMembers.Add(modelClass.Name, classInvariant.Name, MemberKind.Invariant);
      }

      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        classMembers.Add(modelClass.Name, modelOperation.Name, MemberKind.Operation);
      }
    }

    foreach (Association association in ClassModelDefinition.Associations)
    {
      classMembers.Add(association.End1AssociationEnd.TypeName, association.End1AssociationEnd.Role, MemberKind.Role);
      classMembers.Add(association.End2AssociationEnd.TypeName, association.End2AssociationEnd.Role, MemberKind.Role);
    }

    return classMembers;
  }

  public ModelClass? Class(string name) => Classes.GetValueOrDefault(name);

  public ModelEnumeration? Enumeration(string name) => Enumerations.GetValueOrDefault(name);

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

  public bool IsA(string name, string typeName) => Ancestry(name).Contains(typeName);

  public Dictionary<string, ModelAttribute> Attributes(string name)
  {
    Dictionary<string, ModelAttribute> attributes = new(StringComparer.Ordinal);
    foreach (string ancestor in Ancestry(name))
    {
      if (Classes.TryGetValue(ancestor, out ModelClass? modelClass))
      {
        foreach (ModelAttribute modelAttribute in modelClass.Attributes)
        {
          attributes.TryAdd(modelAttribute.Name, modelAttribute);
        }
      }
    }

    return attributes;
  }

  public Association? FindEnd(string className, string role, out bool isEnd1)
  {
    foreach (string owner in Ancestry(className))
    {
      foreach (Association association in ClassModelDefinition.Associations)
      {
        if (association.End1AssociationEnd.Role == role && association.End1AssociationEnd.TypeName == owner)
        {
          isEnd1 = true;
          return association;
        }

        if (association.End2AssociationEnd.Role == role && association.End2AssociationEnd.TypeName == owner)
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
