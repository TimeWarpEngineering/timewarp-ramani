#region Purpose
// Activation counts for one sequence drawing.
#endregion
#region Design
// Open always adds one bar. Close writes ActiveEnd only while that lifeline still has a bar, so Pele's
// own counter stays above zero. Alt, opt, break, and critical call Restore at each later operand.
// Restore closes bars the operand did not inherit and reopens bars the previous operand closed.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

internal sealed partial class SequenceDiagramWriter
{
  /// <summary>
  /// Per-lifeline activation counts.
  /// </summary>
  private sealed class Bars
  {
    private readonly SequenceDb Db;
    private readonly List<string> Active = [];

    public Bars(SequenceDb db)
    {
      Db = db;
    }

    public void Close(string lifeline)
    {
      if (!Active.Remove(lifeline))
      {
        return;
      }

      Db.AddSignal(lifeline, null, null, SequenceLineType.ActiveEnd);
    }

    public void Open(string lifeline)
    {
      Active.Add(lifeline);
      Db.AddSignal(lifeline, null, null, SequenceLineType.ActiveStart);
    }

    public List<string> Snapshot() => new(Active);

    public void Restore(List<string> entry)
    {
      Dictionary<string, int> want = new(StringComparer.Ordinal);
      foreach (string name in entry)
      {
        want.TryGetValue(name, out int count);
        want[name] = count + 1;
      }

      List<string> surplus = [];
      for (int index = Active.Count - 1; index >= 0; index--)
      {
        string name = Active[index];
        if (want.TryGetValue(name, out int left) && left > 0)
        {
          want[name] = left - 1;
        }
        else
        {
          surplus.Add(name);
        }
      }

      foreach (string name in surplus)
      {
        Close(name);
      }

      foreach (string name in entry)
      {
        if (!want.TryGetValue(name, out int left) || left == 0)
        {
          continue;
        }

        want[name] = left - 1;
        Open(name);
      }
    }
  }
}
