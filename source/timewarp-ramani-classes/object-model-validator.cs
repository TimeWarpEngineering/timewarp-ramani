#region Purpose
// UML conformance rules for an object model against its class model (UML 2.5.1 9.8).
#endregion
#region Design
// OM001: an instance's classifier is a class in the model, not an enumeration or a stranger.
// OM002: the class is concrete. An abstract class has no direct instances.
// OM003: a slot names an attribute of the class or a general. A role is a link, and the message says so.
// OM004: each slot value fits the attribute type. A model class takes an InstanceValue of a conforming
// instance or a record of that type. An enumeration takes one of its literals. A C# type is compared by
// runtime type name, walking base types, so `decimal` needs 100m and not 100. A type name Ramani cannot
// read as one type (a generic or an array) is not checked.
// OM005: the number of values fits the attribute multiplicity. A required attribute with no slot fails.
// OM006: a link names a role on the source's class, a declared target that conforms to the other end,
// and is declared once. The opposite end is implied, so writing both directions is a duplicate.
// OM007: per instance and end, the number of links fits the end multiplicity.
// OM008: a part instance has exactly one composite owner, or at most one when the part end is 0..1,
// and no instance owns itself through a chain of compositions. OM007 skips the part-to-whole end so
// the owner count is reported once.
// OM009: each class invariant, inherited ones included, holds for the instance. Invariants run on the
// materialized records, so they run only when OM001 to OM008 found nothing.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Checks an <see cref="ObjectModelDefinition"/> against its class model.
/// </summary>
public static class ObjectModelValidator
{
  internal const string InvariantId = "OM009";

  private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
  {
    ["bool"] = "Boolean",
    ["byte"] = "Byte",
    ["sbyte"] = "SByte",
    ["char"] = "Char",
    ["decimal"] = "Decimal",
    ["double"] = "Double",
    ["float"] = "Single",
    ["int"] = "Int32",
    ["uint"] = "UInt32",
    ["long"] = "Int64",
    ["ulong"] = "UInt64",
    ["short"] = "Int16",
    ["ushort"] = "UInt16",
    ["nint"] = "IntPtr",
    ["nuint"] = "UIntPtr",
    ["string"] = "String",
  };

  /// <summary>
  /// Checks <paramref name="definition"/>. Every finding is an error.
  /// </summary>
  /// <param name="definition">The object model.</param>
  /// <returns>The findings, in rule order. <c>OM009</c> appears only when the structural rules pass.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static IReadOnlyList<ConformanceDiagnostic> Validate(ObjectModelDefinition definition)
  {
    ArgumentNullException.ThrowIfNull(definition);
    List<ConformanceDiagnostic> diagnostics = [];
    ClassHierarchy hierarchy = new(definition.ClassModel);
    Dictionary<string, InstanceSpecification> instances = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instance in definition.Instances)
    {
      instances.TryAdd(instance.Name, instance);
    }

    HashSet<string> typed = CheckClasses(definition, hierarchy, diagnostics);
    CheckSlots(definition, hierarchy, instances, typed, diagnostics);
    List<InstanceLink> links = CheckLinks(definition, hierarchy, instances, typed, diagnostics);
    CheckLinkMultiplicities(definition, hierarchy, links, typed, diagnostics);
    CheckComposites(definition, hierarchy, links, typed, diagnostics);
    if (diagnostics.Count == 0)
    {
      CheckInvariants(definition, diagnostics);
    }

    return diagnostics;
  }

  private static HashSet<string> CheckClasses
  (
    ObjectModelDefinition definition,
    ClassHierarchy hierarchy,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    HashSet<string> typed = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instance in definition.Instances)
    {
      ModelClass? modelClass = hierarchy.Class(instance.ClassName);
      if (modelClass is null)
      {
        string kind = hierarchy.Enumeration(instance.ClassName) is null ? "not a class in" : "an enumeration in";
        diagnostics.Add(Error("OM001", $"instance '{instance.Name}' names '{instance.ClassName}', which is {kind} model '{definition.ClassModel.Name}'."));
        continue;
      }

      if (modelClass.IsAbstract)
      {
        diagnostics.Add(Error("OM002", $"instance '{instance.Name}' names abstract class '{instance.ClassName}'. Instantiate a concrete specific class."));
        continue;
      }

      typed.Add(instance.Name);
    }

    return typed;
  }

  private static void CheckSlots
  (
    ObjectModelDefinition definition,
    ClassHierarchy hierarchy,
    Dictionary<string, InstanceSpecification> instances,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    foreach (InstanceSpecification instance in definition.Instances)
    {
      if (!typed.Contains(instance.Name))
      {
        continue;
      }

      Dictionary<string, ModelAttribute> attributes = hierarchy.Attributes(instance.ClassName);
      HashSet<string> filled = new(StringComparer.Ordinal);
      foreach (Slot slot in instance.Slots)
      {
        if (!attributes.TryGetValue(slot.AttributeName, out ModelAttribute? attribute))
        {
          string hint = hierarchy.FindEnd(instance.ClassName, slot.AttributeName, out _) is null
            ? ""
            : " It is an association end. Write it as a Link.";
          diagnostics.Add(Error("OM003", $"instance '{instance.Name}': class '{instance.ClassName}' has no attribute '{slot.AttributeName}'.{hint}"));
          continue;
        }

        filled.Add(slot.AttributeName);
        CheckSlot(hierarchy, instances, instance, attribute, slot, diagnostics);
      }

      foreach (ModelAttribute attribute in attributes.Values)
      {
        Multiplicity? multiplicity = Multiplicity.TryParse(attribute.Multiplicity);
        if (!filled.Contains(attribute.Name) && multiplicity is not null && multiplicity.Lower > 0)
        {
          diagnostics.Add(Error("OM005", $"instance '{instance.Name}' has no slot for '{instance.ClassName}.{attribute.Name}' [{attribute.Multiplicity}]."));
        }
      }
    }
  }

  private static void CheckSlot
  (
    ClassHierarchy hierarchy,
    Dictionary<string, InstanceSpecification> instances,
    InstanceSpecification instance,
    ModelAttribute attribute,
    Slot slot,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    string owner = $"instance '{instance.Name}' slot '{attribute.Name}'";
    bool empty = slot.Values.Count == 1 && slot.Values[0] is null;
    int count = 0;
    if (!empty)
    {
      foreach (object? value in slot.Values)
      {
        if (value is null)
        {
          diagnostics.Add(Error("OM004", $"{owner}: null is not a value of '{attribute.TypeName}'. Leave the slot out, or pass a lone null, to give no value."));
          continue;
        }

        count++;
        if (TypeProblem(hierarchy, instances, value, attribute.TypeName) is string problem)
        {
          diagnostics.Add(Error("OM004", $"{owner}: {problem}"));
        }
      }
    }

    Multiplicity? multiplicity = Multiplicity.TryParse(attribute.Multiplicity);
    if (multiplicity is not null && !Fits(multiplicity, count))
    {
      diagnostics.Add(Error("OM005", $"{owner} has {Count(count)} value(s); '{instance.ClassName}.{attribute.Name}' is [{attribute.Multiplicity}]."));
    }
  }

  private static string? TypeProblem
  (
    ClassHierarchy hierarchy,
    Dictionary<string, InstanceSpecification> instances,
    object value,
    string typeName
  )
  {
    string type = typeName.Trim().TrimEnd('?');
    if (value is InstanceValue reference)
    {
      if (hierarchy.Class(type) is null)
      {
        return $"instance reference '{reference.InstanceName}' cannot be a value of '{type}', which is not a model class.";
      }

      if (!instances.TryGetValue(reference.InstanceName, out InstanceSpecification? target))
      {
        return $"instance reference '{reference.InstanceName}' names no declared instance.";
      }

      return hierarchy.IsA(target.ClassName, type)
        ? null
        : $"instance '{reference.InstanceName}' is a '{target.ClassName}', not a '{type}'.";
    }

    Type runtimeType = value.GetType();
    if (hierarchy.Enumeration(type) is ModelEnumeration enumeration)
    {
      string literal = value.ToString() ?? "";
      return value is Enum && runtimeType.Name == type && Contains(enumeration.Literals, literal)
        ? null
        : $"{Describe(value)} is not a literal of enumeration '{type}'.";
    }

    if (type == "object" || type.IndexOfAny(['<', '[', ',', '(']) >= 0)
    {
      return null;
    }

    string expected = Aliases.GetValueOrDefault(type, type);
    for (Type? current = runtimeType; current is not null; current = current.BaseType)
    {
      if (current.Name == expected || current.FullName == expected)
      {
        return null;
      }
    }

    return $"{Describe(value)} is a '{runtimeType.Name}', not a '{type}'.";
  }

  private static List<InstanceLink> CheckLinks
  (
    ObjectModelDefinition definition,
    ClassHierarchy hierarchy,
    Dictionary<string, InstanceSpecification> instances,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    List<InstanceLink> valid = [];
    HashSet<(Association Association, string End1, string End2)> seen = [];
    foreach (InstanceLink link in definition.Links)
    {
      if (!typed.Contains(link.Source))
      {
        continue;
      }

      string sourceClass = instances[link.Source].ClassName;
      string owner = $"link '{link.Source}'.{link.Role} → '{link.Target}'";
      if (link.Association is not Association association)
      {
        string hint = hierarchy.Attributes(sourceClass).ContainsKey(link.Role) ? " It is an attribute. Write it as a Slot." : "";
        diagnostics.Add(Error("OM006", $"{owner}: class '{sourceClass}' has no association end '{link.Role}'.{hint}"));
        continue;
      }

      if (!instances.TryGetValue(link.Target, out InstanceSpecification? target))
      {
        diagnostics.Add(Error("OM006", $"{owner}: no instance named '{link.Target}' is declared."));
        continue;
      }

      string endType = link.SourceIsEnd1 ? association.End2.TypeName : association.End1.TypeName;
      if (!hierarchy.IsA(target.ClassName, endType))
      {
        diagnostics.Add(Error("OM006", $"{owner}: '{link.Target}' is a '{target.ClassName}', not a '{endType}'."));
        continue;
      }

      if (!typed.Contains(link.Target))
      {
        continue;
      }

      if (!seen.Add((association, link.End1Instance, link.End2Instance)))
      {
        diagnostics.Add(Error("OM006", $"{owner}: '{link.End1Instance}' and '{link.End2Instance}' are already linked by this association. Declare a link once; the opposite end is implied."));
        continue;
      }

      valid.Add(link);
    }

    return valid;
  }

  private static void CheckLinkMultiplicities
  (
    ObjectModelDefinition definition,
    ClassHierarchy hierarchy,
    List<InstanceLink> links,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    foreach (InstanceSpecification instance in definition.Instances)
    {
      if (!typed.Contains(instance.Name))
      {
        continue;
      }

      foreach (Association association in definition.ClassModel.Associations)
      {
        if (hierarchy.IsA(instance.ClassName, association.End1.TypeName))
        {
          int count = links.Count(link => link.Association == association && link.End1Instance == instance.Name);
          CheckEnd(diagnostics, instance, association.End1, count);
        }

        if (association.Kind != AggregationKind.Composite && hierarchy.IsA(instance.ClassName, association.End2.TypeName))
        {
          int count = links.Count(link => link.Association == association && link.End2Instance == instance.Name);
          CheckEnd(diagnostics, instance, association.End2, count);
        }
      }
    }
  }

  private static void CheckEnd(List<ConformanceDiagnostic> diagnostics, InstanceSpecification instance, AssociationEnd end, int count)
  {
    Multiplicity? multiplicity = Multiplicity.TryParse(end.Multiplicity);
    if (multiplicity is not null && !Fits(multiplicity, count))
    {
      diagnostics.Add(Error("OM007", $"instance '{instance.Name}' has {Count(count)} '{end.Role}' link(s); '{end.TypeName}.{end.Role}' is [{end.Multiplicity}]."));
    }
  }

  private static void CheckComposites
  (
    ObjectModelDefinition definition,
    ClassHierarchy hierarchy,
    List<InstanceLink> links,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, string> ownerOf = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instance in definition.Instances)
    {
      if (!typed.Contains(instance.Name))
      {
        continue;
      }

      List<string> owners = [];
      AssociationEnd? required = null;
      AssociationEnd? partEnd = null;
      foreach (Association association in definition.ClassModel.Associations)
      {
        if (association.Kind != AggregationKind.Composite || !hierarchy.IsA(instance.ClassName, association.End2.TypeName))
        {
          continue;
        }

        partEnd ??= association.End2;
        if (Multiplicity.TryParse(association.End2.Multiplicity) is { Lower: > 0 })
        {
          required ??= association.End2;
        }

        foreach (InstanceLink link in links)
        {
          if (link.Association == association && link.End2Instance == instance.Name)
          {
            owners.Add(link.End1Instance);
          }
        }
      }

      if (partEnd is null)
      {
        continue;
      }

      if (owners.Count > 1)
      {
        diagnostics.Add(Error("OM008", $"part '{instance.Name}' has {Count(owners.Count)} composite owners ({string.Join(", ", owners)}). A part has exactly one owner."));
      }
      else if (owners.Count == 0 && required is not null)
      {
        diagnostics.Add(Error("OM008", $"part '{instance.Name}' has no composite owner; '{required.TypeName}.{required.Role}' is [{required.Multiplicity}]."));
      }
      else if (owners.Count == 1)
      {
        ownerOf[instance.Name] = owners[0];
      }
    }

    ReportOwnershipCycles(ownerOf, diagnostics);
  }

  private static void ReportOwnershipCycles(Dictionary<string, string> ownerOf, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (string start in ownerOf.Keys)
    {
      HashSet<string> path = new(StringComparer.Ordinal);
      string current = start;
      while (ownerOf.TryGetValue(current, out string? owner))
      {
        if (!path.Add(current))
        {
          if (reported.Add(current))
          {
            diagnostics.Add(Error("OM008", $"instance '{current}' owns itself through a chain of compositions. Composite ownership is acyclic."));
            reported.UnionWith(path);
          }

          break;
        }

        current = owner;
      }
    }
  }

  private static void CheckInvariants(ObjectModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    ObjectGraph graph = definition.Materialize();
    foreach (InstanceSpecification instance in definition.Instances)
    {
      object record = graph.Get<object>(instance.Name);
      foreach (InvariantViolation violation in instance.EvaluateViolations(record))
      {
        diagnostics.Add(Error(InvariantId, $"instance '{instance.Name}' of '{instance.ClassName}' violates invariant '{violation.Name}'."));
      }
    }
  }

  private static bool Fits(Multiplicity multiplicity, int count) =>
    count >= multiplicity.Lower && (multiplicity.Upper is not int upper || count <= upper);

  private static bool Contains(IReadOnlyList<string> literals, string literal)
  {
    foreach (string candidate in literals)
    {
      if (candidate == literal)
      {
        return true;
      }
    }

    return false;
  }

  private static string Count(int count) => count.ToString(System.Globalization.CultureInfo.InvariantCulture);

  private static string Describe(object value) => value switch
  {
    string text => $"\"{text}\"",
    IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
    _ => value.ToString() ?? value.GetType().Name,
  };

  private static ConformanceDiagnostic Error(string id, string message) =>
    new(id, ConformanceSeverity.Error, $"{id}: {message}");
}
