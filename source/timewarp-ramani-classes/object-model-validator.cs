#region Purpose
// UML conformance rules for an object model against its class model (UML 2.5.1 9.8).
#endregion
#region Design
// OM001: an instance's classifier is a class in the model, not an enumeration or a stranger.
// OM002: the class is concrete. An abstract class has no direct instances.
// OM003: a slot names an attribute of the class or a general. A role is a link, and the message says so.
// A derived attribute takes no slot: its value is computed, and Materialize does not set it.
// OM004: each slot value fits the attribute type. A model class takes an InstanceValue of a conforming
// instance or a record of that type. An enumeration takes one of its literals. A C# type is compared by
// runtime type name, walking base types, so `decimal` needs 100m and not 100. A type name Ramani cannot
// read as one type (a generic or an array) is not checked.
// OM005: the number of values fits the attribute multiplicity. A required attribute with no slot fails,
// unless it is derived.
// OM006: a link names a role on the source's class, a declared target that conforms to the other end,
// and is declared once. The opposite end is implied, so writing both directions is a duplicate.
// OM007: per instance and end, the number of links fits the end multiplicity.
// OM008: a part instance has exactly one composite owner, or at most one when the part end is 0..1,
// and no instance owns itself through a chain of compositions. OM007 skips the part-to-whole end so
// the owner count is reported once.
// OM009: each class invariant, inherited ones included, holds for the instance. Invariants run on the
// materialized records, so they run only when OM001 to OM008 found nothing.
// An invariant that follows a back-reference can reach a shell. Its collections are empty even when
// the full record has links, so invariants cannot reliably check collections through back-references.
//
// Validate:
// Structural errors reject the model. OM009 is a warning.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class ObjectModelValidator
{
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

  public static IReadOnlyList<ConformanceDiagnostic> Validate(ObjectModelDefinition objectModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(objectModelDefinition);
    List<ConformanceDiagnostic> diagnostics = [];
    ClassHierarchy classHierarchy = new(objectModelDefinition.ClassModelDefinition);
    Dictionary<string, InstanceSpecification> instances = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      instances.TryAdd(instanceSpecification.Name, instanceSpecification);
    }

    HashSet<string> typed = CheckClasses(objectModelDefinition, classHierarchy, diagnostics);
    CheckSlots(objectModelDefinition, classHierarchy, instances, typed, diagnostics);
    List<InstanceLink> links = CheckLinks(objectModelDefinition, classHierarchy, instances, typed, diagnostics);
    CheckLinkMultiplicities(objectModelDefinition, classHierarchy, links, typed, diagnostics);
    CheckComposites(objectModelDefinition, classHierarchy, links, typed, diagnostics);
    if (diagnostics.Count == 0)
    {
      CheckInvariants(objectModelDefinition, diagnostics);
    }

    return diagnostics;
  }

  private static HashSet<string> CheckClasses
  (
    ObjectModelDefinition objectModelDefinition,
    ClassHierarchy classHierarchy,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    HashSet<string> typed = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      ModelClass? modelClass = classHierarchy.Class(instanceSpecification.ClassName);
      if (modelClass is null)
      {
        string kind = classHierarchy.Enumeration(instanceSpecification.ClassName) is null ? "not a class in" : "an enumeration in";
        diagnostics.Add(Error("OM001", $"instance '{instanceSpecification.Name}' names '{instanceSpecification.ClassName}', which is {kind} model '{objectModelDefinition.ClassModelDefinition.Name}'."));
        continue;
      }

      if (modelClass.IsAbstract)
      {
        diagnostics.Add(Error("OM002", $"instance '{instanceSpecification.Name}' names abstract class '{instanceSpecification.ClassName}'. Instantiate a concrete specific class."));
        continue;
      }

      typed.Add(instanceSpecification.Name);
    }

    return typed;
  }

  private static void CheckSlots
  (
    ObjectModelDefinition objectModelDefinition,
    ClassHierarchy classHierarchy,
    Dictionary<string, InstanceSpecification> instances,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      if (!typed.Contains(instanceSpecification.Name))
      {
        continue;
      }

      Dictionary<string, ModelAttribute> attributes = classHierarchy.Attributes(instanceSpecification.ClassName);
      HashSet<string> filled = new(StringComparer.Ordinal);
      foreach (Slot slot in instanceSpecification.Slots)
      {
        if (!attributes.TryGetValue(slot.AttributeName, out ModelAttribute? modelAttribute))
        {
          string hint = classHierarchy.FindEnd(instanceSpecification.ClassName, slot.AttributeName, out _) is null
            ? ""
            : " It is an association end. Write it as a Link.";
          diagnostics.Add(Error("OM003", $"instance '{instanceSpecification.Name}': class '{instanceSpecification.ClassName}' has no attribute '{slot.AttributeName}'.{hint}"));
          continue;
        }

        if (modelAttribute.IsDerived)
        {
          diagnostics.Add(Error("OM003", $"instance '{instanceSpecification.Name}': '{instanceSpecification.ClassName}.{slot.AttributeName}' is derived. Its value is computed, so remove the slot."));
          continue;
        }

        filled.Add(slot.AttributeName);
        CheckSlot(classHierarchy, instances, instanceSpecification, modelAttribute, slot, diagnostics);
      }

      foreach (ModelAttribute modelAttribute in attributes.Values)
      {
        Multiplicity? multiplicity = Multiplicity.TryParse(modelAttribute.Multiplicity);
        if (!modelAttribute.IsDerived && !filled.Contains(modelAttribute.Name) && multiplicity is not null && multiplicity.Lower > 0)
        {
          diagnostics.Add(Error("OM005", $"instance '{instanceSpecification.Name}' has no slot for '{instanceSpecification.ClassName}.{modelAttribute.Name}' [{modelAttribute.Multiplicity}]."));
        }
      }
    }
  }

  private static void CheckSlot
  (
    ClassHierarchy classHierarchy,
    Dictionary<string, InstanceSpecification> instances,
    InstanceSpecification instanceSpecification,
    ModelAttribute modelAttribute,
    Slot slot,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    string owner = $"instance '{instanceSpecification.Name}' slot '{modelAttribute.Name}'";
    bool empty = slot.Values.Count == 1 && slot.Values[0] is null;
    int count = 0;
    if (!empty)
    {
      foreach (object? value in slot.Values)
      {
        if (value is null)
        {
          diagnostics.Add(Error("OM004", $"{owner}: null is not a value of '{modelAttribute.TypeName}'. Leave the slot out, or pass a lone null, to give no value."));
          continue;
        }

        count++;
        if (TypeProblem(classHierarchy, instances, value, modelAttribute.TypeName) is string problem)
        {
          diagnostics.Add(Error("OM004", $"{owner}: {problem}"));
        }
      }
    }

    Multiplicity? multiplicity = Multiplicity.TryParse(modelAttribute.Multiplicity);
    if (multiplicity is not null && !Fits(multiplicity, count))
    {
      diagnostics.Add(Error("OM005", $"{owner} has {Count(count)} value(s); '{instanceSpecification.ClassName}.{modelAttribute.Name}' is [{modelAttribute.Multiplicity}]."));
    }
  }

  private static string? TypeProblem
  (
    ClassHierarchy classHierarchy,
    Dictionary<string, InstanceSpecification> instances,
    object value,
    string typeName
  )
  {
    string type = typeName.Trim().TrimEnd('?');
    if (value is InstanceValue referenceInstanceValue)
    {
      if (classHierarchy.Class(type) is null)
      {
        return $"instance reference '{referenceInstanceValue.InstanceName}' cannot be a value of '{type}', which is not a model class.";
      }

      if (!instances.TryGetValue(referenceInstanceValue.InstanceName, out InstanceSpecification? targetInstanceSpecification))
      {
        return $"instance reference '{referenceInstanceValue.InstanceName}' names no declared instance.";
      }

      return classHierarchy.IsA(targetInstanceSpecification.ClassName, type)
        ? null
        : $"instance '{referenceInstanceValue.InstanceName}' is a '{targetInstanceSpecification.ClassName}', not a '{type}'.";
    }

    Type runtimeType = value.GetType();
    if (classHierarchy.Enumeration(type) is ModelEnumeration modelEnumeration)
    {
      string literal = value.ToString() ?? "";
      return value is Enum && runtimeType.Name == type && Contains(modelEnumeration.Literals, literal)
        ? null
        : $"{Describe(value)} is not a literal of enumeration '{type}'.";
    }

    if (type == "object" || type.IndexOfAny(['<', '[', ',', '(']) >= 0)
    {
      return null;
    }

    string bare = ModelTypes.Bare(type);
    string expected = Aliases.GetValueOrDefault(bare, bare);
    for (Type? currentType = runtimeType; currentType is not null; currentType = currentType.BaseType)
    {
      if (currentType.Name == expected || currentType.FullName == expected)
      {
        return null;
      }
    }

    return $"{Describe(value)} is a '{runtimeType.Name}', not a '{type}'.";
  }

  private static List<InstanceLink> CheckLinks
  (
    ObjectModelDefinition objectModelDefinition,
    ClassHierarchy classHierarchy,
    Dictionary<string, InstanceSpecification> instances,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    List<InstanceLink> valid = [];
    HashSet<(Association Association, string End1, string End2)> seen = [];
    foreach (InstanceLink instanceLink in objectModelDefinition.Links)
    {
      if (!typed.Contains(instanceLink.Source))
      {
        continue;
      }

      string sourceClass = instances[instanceLink.Source].ClassName;
      string owner = $"link '{instanceLink.Source}'.{instanceLink.Role} → '{instanceLink.Target}'";
      if (instanceLink.Association is not Association association)
      {
        string hint = classHierarchy.Attributes(sourceClass).ContainsKey(instanceLink.Role) ? " It is an attribute. Write it as a Slot." : "";
        diagnostics.Add(Error("OM006", $"{owner}: class '{sourceClass}' has no association end '{instanceLink.Role}'.{hint}"));
        continue;
      }

      if (!instances.TryGetValue(instanceLink.Target, out InstanceSpecification? targetInstanceSpecification))
      {
        diagnostics.Add(Error("OM006", $"{owner}: no instance named '{instanceLink.Target}' is declared."));
        continue;
      }

      string endType = instanceLink.SourceIsEnd1 ? association.End2AssociationEnd.TypeName : association.End1AssociationEnd.TypeName;
      if (!classHierarchy.IsA(targetInstanceSpecification.ClassName, endType))
      {
        diagnostics.Add(Error("OM006", $"{owner}: '{instanceLink.Target}' is a '{targetInstanceSpecification.ClassName}', not a '{endType}'."));
        continue;
      }

      if (!typed.Contains(instanceLink.Target))
      {
        continue;
      }

      if (!seen.Add((association, instanceLink.End1Instance, instanceLink.End2Instance)))
      {
        diagnostics.Add(Error("OM006", $"{owner}: '{instanceLink.End1Instance}' and '{instanceLink.End2Instance}' are already linked by this association. Declare a link once; the opposite end is implied."));
        continue;
      }

      valid.Add(instanceLink);
    }

    return valid;
  }

  private static void CheckLinkMultiplicities
  (
    ObjectModelDefinition objectModelDefinition,
    ClassHierarchy classHierarchy,
    List<InstanceLink> links,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      if (!typed.Contains(instanceSpecification.Name))
      {
        continue;
      }

      foreach (Association association in objectModelDefinition.ClassModelDefinition.Associations)
      {
        if (classHierarchy.IsA(instanceSpecification.ClassName, association.End1AssociationEnd.TypeName))
        {
          int count = links.Count(instanceLink => instanceLink.Association == association && instanceLink.End1Instance == instanceSpecification.Name);
          CheckEnd(diagnostics, instanceSpecification, association.End1AssociationEnd, count);
        }

        if (association.AggregationKind != AggregationKind.Composite && classHierarchy.IsA(instanceSpecification.ClassName, association.End2AssociationEnd.TypeName))
        {
          int count = links.Count(instanceLink => instanceLink.Association == association && instanceLink.End2Instance == instanceSpecification.Name);
          CheckEnd(diagnostics, instanceSpecification, association.End2AssociationEnd, count);
        }
      }
    }
  }

  private static void CheckEnd(List<ConformanceDiagnostic> diagnostics, InstanceSpecification instanceSpecification, AssociationEnd associationEnd, int count)
  {
    Multiplicity? multiplicity = Multiplicity.TryParse(associationEnd.Multiplicity);
    if (multiplicity is not null && !Fits(multiplicity, count))
    {
      diagnostics.Add(Error("OM007", $"instance '{instanceSpecification.Name}' has {Count(count)} '{associationEnd.Role}' link(s); '{associationEnd.TypeName}.{associationEnd.Role}' is [{associationEnd.Multiplicity}]."));
    }
  }

  private static void CheckComposites
  (
    ObjectModelDefinition objectModelDefinition,
    ClassHierarchy classHierarchy,
    List<InstanceLink> links,
    HashSet<string> typed,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, string> ownerOf = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      if (!typed.Contains(instanceSpecification.Name))
      {
        continue;
      }

      List<string> owners = [];
      AssociationEnd? requiredAssociationEnd = null;
      AssociationEnd? partAssociationEnd = null;
      foreach (Association association in objectModelDefinition.ClassModelDefinition.Associations)
      {
        if (association.AggregationKind != AggregationKind.Composite || !classHierarchy.IsA(instanceSpecification.ClassName, association.End2AssociationEnd.TypeName))
        {
          continue;
        }

        partAssociationEnd ??= association.End2AssociationEnd;
        if (Multiplicity.TryParse(association.End2AssociationEnd.Multiplicity) is { Lower: > 0 })
        {
          requiredAssociationEnd ??= association.End2AssociationEnd;
        }

        foreach (InstanceLink instanceLink in links)
        {
          if (instanceLink.Association == association && instanceLink.End2Instance == instanceSpecification.Name)
          {
            owners.Add(instanceLink.End1Instance);
          }
        }
      }

      if (partAssociationEnd is null)
      {
        continue;
      }

      if (owners.Count > 1)
      {
        diagnostics.Add(Error("OM008", $"part '{instanceSpecification.Name}' has {Count(owners.Count)} composite owners ({string.Join(", ", owners)}). A part has exactly one owner."));
      }
      else if (owners.Count == 0 && requiredAssociationEnd is not null)
      {
        diagnostics.Add(Error("OM008", $"part '{instanceSpecification.Name}' has no composite owner; '{requiredAssociationEnd.TypeName}.{requiredAssociationEnd.Role}' is [{requiredAssociationEnd.Multiplicity}]."));
      }
      else if (owners.Count == 1)
      {
        ownerOf[instanceSpecification.Name] = owners[0];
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

  private static void CheckInvariants(ObjectModelDefinition objectModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    ObjectGraph objectGraph = objectModelDefinition.Materialize();
    foreach (InstanceSpecification instanceSpecification in objectModelDefinition.Instances)
    {
      object record = objectGraph.Get<object>(instanceSpecification.Name);
      foreach (InvariantViolation invariantViolation in instanceSpecification.EvaluateViolations(record))
      {
        diagnostics.Add(new ConformanceDiagnostic("OM009", ConformanceSeverity.Warning, $"OM009: instance '{instanceSpecification.Name}' of '{instanceSpecification.ClassName}' violates invariant '{invariantViolation.Name}'."));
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
