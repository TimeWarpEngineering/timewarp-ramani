#region Purpose
// An object diagram as plain parts: instances with their slot text, and links with their label. A host that has
// no built ObjectModelDefinition (TimeWarp.Ramani.Roslyn reads object models from source) draws through these.
#endregion
#region Design
// RamaniObjectDiagram maps a built definition to these parts and draws them, so both paths share one writer and
// one notation: an instance headed `name : Class`, a slot line `Attribute = value`, a link from the End1
// instance to the End2 instance labeled with both roles, prefixed «composition» or «aggregation».
//
// ObjectDiagramSlot.Format:
// The slot text for values as the diagram writes it: a string quoted, a date ISO 8601, a number in invariant
// culture, an InstanceValue as the instance name, several values in brackets. Any other object is its ToString.
//
// ObjectDiagramLink.For:
// The link between two instances over one association, labeled the way the diagram labels it.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

public sealed record ObjectDiagramInstance(string Name, string ClassName, IReadOnlyList<ObjectDiagramSlot> Slots);

public sealed record ObjectDiagramSlot(string AttributeName, string ValueText)
{
  public static string Format(IReadOnlyList<object?> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    if (values.Count == 1)
    {
      return Format(values[0]);
    }

    StringBuilder stringBuilder = new("[");
    for (int index = 0; index < values.Count; index++)
    {
      if (index > 0)
      {
        stringBuilder.Append(", ");
      }

      stringBuilder.Append(Format(values[index]));
    }

    return stringBuilder.Append(']').ToString();
  }

  private static string Format(object? value) => value switch
  {
    null => "null",
    string text => "\"" + text + "\"",
    bool flag => flag ? "true" : "false",
    DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
    DateTime moment => moment.ToString("O", CultureInfo.InvariantCulture),
    DateTimeOffset moment => moment.ToString("O", CultureInfo.InvariantCulture),
    IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
    _ => value.ToString() ?? "",
  };
}

public sealed record ObjectDiagramLink(string End1Instance, string End2Instance, string Label)
{
  public static ObjectDiagramLink For(string end1Instance, string end2Instance, string end1Role, string end2Role, AggregationKind aggregationKind)
  {
    string kind = aggregationKind switch
    {
      AggregationKind.Composite => "«composition» ",
      AggregationKind.Shared => "«aggregation» ",
      _ => "",
    };
    return new ObjectDiagramLink(end1Instance, end2Instance, kind + end1Role + " — " + end2Role);
  }
}
