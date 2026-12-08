#region Purpose
// Refusal to restore a configuration that the machine definition cannot have.
#endregion
#region Design
// 060-005, example.md "Changed definition" case 2: the hash matches but a state in the stored
// configuration is not a state of the definition (for example a hand-edited row), or the number of
// active states does not fit the definition (a flat machine has exactly one).
#endregion

namespace TimeWarp.Ramani;

public sealed class MachineConfigurationNotValidException : InvalidOperationException
{
  public MachineConfigurationNotValidException(string machineName, MachineConfiguration machineConfiguration, string reason)
    : base($"Configuration {machineConfiguration} not valid for machine '{machineName}' definition: {reason}.")
  {
    MachineName = machineName;
    MachineConfiguration = machineConfiguration;
  }

  public string MachineName { get; }

  public MachineConfiguration MachineConfiguration { get; }
}
