#region Purpose
// Verify that a long-lived host token releases finished mailboxes.
#endregion
#region Design
// Capture the original registration before shutdown. With the host token still live,
// Unregister returns false only if the callback has already been removed.
#endregion

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class MachineMailbox_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MachineMailbox_Given_>();

  public static Task Complete_Should_ReleaseTheHostRegistration()
  {
    using CancellationTokenSource hostCancellationTokenSource = new();
    MachineMailbox machineMailbox = new("Completed", static (_, _) => null);
    machineMailbox.ObserveHostCancellation(hostCancellationTokenSource.Token);
    CancellationTokenRegistration cancellationTokenRegistration = machineMailbox.HostCancellationTokenRegistration;
    cancellationTokenRegistration.Token.ShouldBe(hostCancellationTokenSource.Token);

    machineMailbox.Complete();

    cancellationTokenRegistration.Unregister().ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static async Task FailedPump_Should_ReleaseTheHostRegistration()
  {
    using CancellationTokenSource hostCancellationTokenSource = new();
    MachineMailbox machineMailbox = new("Failed", static (_, _) => throw new InvalidOperationException("boom"));
    machineMailbox.ObserveHostCancellation(hostCancellationTokenSource.Token);
    CancellationTokenRegistration cancellationTokenRegistration = machineMailbox.HostCancellationTokenRegistration;
    cancellationTokenRegistration.Token.ShouldBe(hostCancellationTokenSource.Token);

    machineMailbox.Post(new DoActivityCompleted("Working", 1, null));
    await Should.ThrowAsync<InvalidOperationException>(machineMailbox.Completion.WaitAsync(TimeSpan.FromSeconds(10)));

    cancellationTokenRegistration.Unregister().ShouldBeFalse();
  }
}
