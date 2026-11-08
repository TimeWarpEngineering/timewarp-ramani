#region Purpose
// Checks that emitted activate and deactivate lines stay non-negative in source order.
#endregion
#region Design
// Mermaid evaluates a sequence diagram as one timeline, including every alt and par operand.
// A text fixture can match and still deactivate an inactive participant. This walk rejects that.
// A bar that is still open at the end is allowed: a call with no reply leaves one.
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

internal static class ActivationBalance
{
  internal static void Require(string mermaid)
  {
    Dictionary<string, int> depth = new(StringComparer.Ordinal);
    int lineNumber = 0;
    foreach (string raw in mermaid.Split('\n'))
    {
      lineNumber++;
      string line = raw.Trim();
      if (line.StartsWith("deactivate ", StringComparison.Ordinal))
      {
        string name = line["deactivate ".Length..];
        depth.TryGetValue(name, out int count);
        if (count <= 0)
        {
          throw new InvalidOperationException($"Line {lineNumber} deactivates inactive participant '{name}'.");
        }

        depth[name] = count - 1;
      }
      else if (line.StartsWith("activate ", StringComparison.Ordinal))
      {
        string name = line["activate ".Length..];
        depth.TryGetValue(name, out int count);
        depth[name] = count + 1;
      }
    }
  }
}
