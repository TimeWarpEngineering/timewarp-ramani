#region Purpose
// Shared member rules for a class and its generals, most specific first.
#endregion

namespace TimeWarp.Ramani.Classes;

internal enum MemberKind { Attribute, Invariant, Role, Operation }

internal sealed class ClassMembers
{
  private sealed record ClassMember(string Owner, string Name, MemberKind MemberKind);

  private readonly Dictionary<string, List<ClassMember>> Declared = new(StringComparer.Ordinal);

  public void Add(string owner, string name, MemberKind memberKind)
  {
    if (!Declared.TryGetValue(owner, out List<ClassMember>? members))
    {
      members = [];
      Declared.Add(owner, members);
    }

    members.Add(new ClassMember(owner, name, memberKind));
  }

  public IEnumerable<(string Id, string Message)> Conflicts(List<string> ancestry)
  {
    string owner = ancestry[0];
    if (!Declared.TryGetValue(owner, out List<ClassMember>? members))
    {
      yield break;
    }

    bool hasInvariants = members.Exists(static classMember => classMember.MemberKind == MemberKind.Invariant);
    Dictionary<string, ClassMember> inherited = new(StringComparer.Ordinal);
    foreach (string general in ancestry.Skip(1))
    {
      if (Declared.TryGetValue(general, out List<ClassMember>? ancestors))
      {
        foreach (ClassMember inheritedClassMember in ancestors)
        {
          inherited.TryAdd(inheritedClassMember.Name, inheritedClassMember);
        }
      }
    }

    HashSet<string> names = new(StringComparer.Ordinal);
    HashSet<string> operations = new(StringComparer.Ordinal);
    foreach (ClassMember classMember in members)
    {
      string name = classMember.Name;
      if (CSharpNames.MemberConflict(owner, name, hasInvariants) is string conflict)
      {
        yield return ("CM007", conflict);
      }

      if (classMember.MemberKind == MemberKind.Operation)
      {
        if (!operations.Add(name))
        {
          yield return ("CM008", $"'{owner}' declares operation '{name}' more than once. Ramani operations are not overloaded.");
        }
      }
      else if (!names.Add(name))
      {
        yield return ("CM007", $"'{owner}' already has a member named '{name}'.");
      }
      else if (inherited.TryGetValue(name, out ClassMember? inheritedClassMember))
      {
        yield return ("CM007", $"'{owner}' redeclares '{name}', which it inherits from '{inheritedClassMember.Owner}'. Inherited members must stay distinguishable (UML 2.5.1 7.8.10), and Ramani has no {{redefines}}.");
      }
    }

    foreach (string name in operations)
    {
      string where = $"{owner}.{name}";
      string core = name + "Core";
      if (names.Contains(name))
      {
        yield return ("CM008", $"operation '{where}' reuses the name of a member of '{owner}'.");
      }
      else if (inherited.TryGetValue(name, out ClassMember? inheritedClassMember))
      {
        yield return ("CM008", inheritedClassMember.MemberKind == MemberKind.Operation
          ? $"operation '{where}' redeclares an operation of '{inheritedClassMember.Owner}'. Ramani operations are not overridden."
          : $"operation '{where}' reuses the name of a member of '{inheritedClassMember.Owner}'.");
      }
      else if (names.Contains(core) || operations.Contains(core) || inherited.ContainsKey(core))
      {
        string declaringClass = names.Contains(core) || operations.Contains(core) ? owner : inherited[core].Owner;
        yield return ("CM008", $"operation '{where}' is implemented by '{core}', which is a member of '{declaringClass}'.");
      }
    }
  }
}
