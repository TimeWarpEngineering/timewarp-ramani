#region Purpose
// Refusal to restore a configuration taken under a different machine definition.
#endregion
#region Design
// 060-005, example.md "Changed definition": restore refuses, it does not migrate and does not fall
// back to the initial state. The message names the machine and both hashes so an operator can see
// which build wrote the journal. StepNumber is set when a journal adapter found the mismatch on a
// particular row (mixed hashes); null when the snapshot itself was refused.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Thrown when a stored configuration was taken under a different machine definition.
/// </summary>
public sealed class MachineDefinitionChangedException : InvalidOperationException
{
  /// <summary>
  /// Creates the refusal.
  /// </summary>
  /// <param name="machineName">The machine name.</param>
  /// <param name="storedHash">The definition hash the configuration was stored under.</param>
  /// <param name="currentHash">The definition hash of the running build.</param>
  /// <param name="stepNumber">The journal step whose hash differs, when known.</param>
  public MachineDefinitionChangedException(string machineName, string storedHash, string currentHash, int? stepNumber = null)
    : base(FormatMessage(machineName, storedHash, currentHash, stepNumber))
  {
    MachineName = machineName;
    StoredHash = storedHash;
    CurrentHash = currentHash;
    StepNumber = stepNumber;
  }

  /// <summary>
  /// Gets the machine name.
  /// </summary>
  public string MachineName { get; }

  /// <summary>
  /// Gets the definition hash the configuration was stored under.
  /// </summary>
  public string StoredHash { get; }

  /// <summary>
  /// Gets the definition hash of the running build.
  /// </summary>
  public string CurrentHash { get; }

  /// <summary>
  /// Gets the journal step whose hash differs, or null when the snapshot itself was refused.
  /// </summary>
  public int? StepNumber { get; }

  private static string FormatMessage(string machineName, string storedHash, string currentHash, int? stepNumber)
  {
    string where = stepNumber is int step ? $" at step {step.ToString(System.Globalization.CultureInfo.InvariantCulture)}" : string.Empty;
    return $"Machine '{machineName}' definition changed: the stored configuration{where} was taken under definition {storedHash}, "
      + $"but this build's definition is {currentHash}. Restore refuses; it does not migrate.";
  }
}
