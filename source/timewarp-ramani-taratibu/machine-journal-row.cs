#region Purpose
// Reads and validates the machine step rows of one machine from a Taratibu journal.
#endregion
#region Design
// Rows: NodeId = machine:<name>:step:<n>, Kind = Compute, on one NestPath. Read keeps the rows of
// that machine and nest path, orders them by n (not by EventId: the journal may interleave other
// rows), and refuses a journal it cannot trust:
//   - a step number that is not a canonical non-negative integer, a duplicate step, or a gap
//     (steps must be exactly 0..k);
//   - a row whose Kind is not Compute or whose Result is not a MachineStepResult (the object an
//     in-memory journal keeps, or the JsonElement a durable journal loads back).
// Every refusal is an InvalidOperationException naming the machine and the row. Definition-hash
// checks are the caller's (MachineJournal checks every row, example.md case 3).
//
// NodeId:
// Formats the node id of one step of a machine: machine:<machineName>:step:<step>.
//
// Read:
// Reads the step rows of the named machine at a nest path, ordered by step number.
#endregion

namespace TimeWarp.Ramani.Taratibu;

public sealed record MachineJournalRow(int Step, JournalEntry JournalEntry, MachineStepResult MachineStepResult)
{
  public static string NodeId(string machineName, int step) =>
    Prefix(machineName) + step.ToString(CultureInfo.InvariantCulture);

  public static IReadOnlyList<MachineJournalRow> Read(IJournal journal, string machineName, string nestPath = "")
  {
    ArgumentNullException.ThrowIfNull(journal);
    ArgumentException.ThrowIfNullOrEmpty(machineName);
    ArgumentNullException.ThrowIfNull(nestPath);

    string prefix = Prefix(machineName);
    List<MachineJournalRow> rows = [];
    foreach (JournalEntry journalEntry in journal.Entries)
    {
      if (!string.Equals(journalEntry.NestPath, nestPath, StringComparison.Ordinal) || !journalEntry.NodeId.StartsWith(prefix, StringComparison.Ordinal))
      {
        continue;
      }

      string number = journalEntry.NodeId.Substring(prefix.Length);
      if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int step)
        || !string.Equals(number, step.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal))
      {
        throw Corrupt(machineName, journalEntry, "the step number is not a canonical non-negative integer");
      }

      if (journalEntry.Kind != NodeKind.Compute)
      {
        throw Corrupt(machineName, journalEntry, $"kind is {journalEntry.Kind}, not Compute");
      }

      rows.Add(new MachineJournalRow(step, journalEntry, ResultOf(machineName, journalEntry)));
    }

    rows.Sort(static (leftMachineJournalRow, rightMachineJournalRow) => leftMachineJournalRow.Step.CompareTo(rightMachineJournalRow.Step));
    for (int i = 0; i < rows.Count; i++)
    {
      if (rows[i].Step != i)
      {
        string problem = rows[i].Step < i ? "a duplicate step" : $"a gap: step {i.ToString(CultureInfo.InvariantCulture)} is missing";
        throw Corrupt(machineName, rows[i].JournalEntry, problem);
      }
    }

    return rows;
  }

  private static string Prefix(string machineName) => "machine:" + machineName + ":step:";

  private static MachineStepResult ResultOf(string machineName, JournalEntry journalEntry)
  {
    MachineStepResult? machineStepResult;
    try
    {
      machineStepResult = journalEntry.Result switch
      {
        MachineStepResult typedMachineStepResult => typedMachineStepResult,
        JsonElement element => element.Deserialize(MachineJournalJsonContext.Default.MachineStepResult),
        _ => null,
      };
    }
    catch (JsonException jsonException)
    {
      throw Corrupt(machineName, journalEntry, "the result is not a machine step result (" + jsonException.Message + ")");
    }

    return machineStepResult is { DefinitionHash: not null, ActiveMachineConfiguration: not null }
      ? machineStepResult
      : throw Corrupt(machineName, journalEntry, "the result is not a machine step result");
  }

  private static InvalidOperationException Corrupt(string machineName, JournalEntry journalEntry, string problem) =>
    new($"Journal for machine '{machineName}' is not valid at row '{journalEntry.NodeId}' (event {journalEntry.EventId.ToString(CultureInfo.InvariantCulture)}): {problem}. Restore refuses.");
}
