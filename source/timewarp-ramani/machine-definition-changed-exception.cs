#region Purpose
// Refusal to restore a configuration taken under a different machine definition.
#endregion
#region Design
// 060-005, example.md "Changed definition": restore refuses, it does not migrate and does not fall
// back to the initial state. The message names the machine and both hashes so an operator can see
// which build wrote the journal. StepNumber is set when a journal adapter found the mismatch on a
// particular row (mixed hashes); null when the snapshot itself was refused.
//
// StoredHash:
// Gets the definition hash the configuration was stored under.
//
// CurrentHash:
// Gets the definition hash of the running build.
//
// StepNumber:
// Gets the journal step whose hash differs, or null when the snapshot itself was refused.
#endregion

namespace TimeWarp.Ramani;

public sealed class MachineDefinitionChangedException : InvalidOperationException
{
  public MachineDefinitionChangedException(string machineName, string storedHash, string currentHash, int? stepNumber = null)
    : base(FormatMessage(machineName, storedHash, currentHash, stepNumber))
  {
    MachineName = machineName;
    StoredHash = storedHash;
    CurrentHash = currentHash;
    StepNumber = stepNumber;
  }

  public string MachineName { get; }

  public string StoredHash { get; }

  public string CurrentHash { get; }

  public int? StepNumber { get; }

  private static string FormatMessage(string machineName, string storedHash, string currentHash, int? stepNumber)
  {
    string where = stepNumber is int step ? $" at step {step.ToString(System.Globalization.CultureInfo.InvariantCulture)}" : string.Empty;
    return $"Machine '{machineName}' definition changed: the stored configuration{where} was taken under definition {storedHash}, "
      + $"but this build's definition is {currentHash}. Restore refuses; it does not migrate.";
  }
}
