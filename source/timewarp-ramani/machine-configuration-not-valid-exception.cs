#region Purpose
// Refusal to restore a configuration that the machine definition cannot have.
#endregion
#region Design
// 060-005, example.md "Changed definition" case 2: the hash matches but a state in the stored
// configuration is not a state of the definition (for example a hand-edited row), or the number of
// active states does not fit the definition (a flat machine has exactly one).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Thrown when a stored configuration is not valid for the machine definition.
/// </summary>
public sealed class MachineConfigurationNotValidException : InvalidOperationException
{
  /// <summary>
  /// Creates the refusal.
  /// </summary>
  /// <param name="machineName">The machine name.</param>
  /// <param name="configuration">The refused configuration.</param>
  /// <param name="reason">Why it is not valid.</param>
  public MachineConfigurationNotValidException(string machineName, MachineConfiguration configuration, string reason)
    : base($"Configuration {configuration} not valid for machine '{machineName}' definition: {reason}.")
  {
    MachineName = machineName;
    Configuration = configuration;
  }

  /// <summary>
  /// Gets the machine name.
  /// </summary>
  public string MachineName { get; }

  /// <summary>
  /// Gets the refused configuration.
  /// </summary>
  public MachineConfiguration Configuration { get; }
}
