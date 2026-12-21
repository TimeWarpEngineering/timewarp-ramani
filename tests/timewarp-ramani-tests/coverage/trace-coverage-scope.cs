#region Purpose
// Runs a trace class's tests with a TraceCoverage attached to every machine they create, so the
// coverage report covers exactly the existing trace files.
#endregion
#region Design
// The trace files call Track(machine) where they create a machine (before Start) or restore one (after
// Restore). Outside RunAsync, Track does nothing, so the traces run unchanged as ordinary tests. The
// collector is ambient (AsyncLocal), so coverage runs of different machines can run in parallel.
// RunAsync calls the trace class's public static Task methods with no parameters, the same set the
// Jaribu runner registers, in declaration order. Reflection is test-only; the library has none.
//
// Track:
// Attaches the coverage being collected to a machine of its definition. Call before Start or after Restore.
#endregion

using System.Reflection;

namespace RamaniMachineTests;

internal static class TraceCoverageScope
{
  private static readonly AsyncLocal<TraceCoverage?> CurrentAsyncLocal = new();

  public static void Track<TContext>(IRestorableMachine<TContext> restorableMachine)
  {
    if (CurrentAsyncLocal.Value is TraceCoverage traceCoverage && string.Equals(traceCoverage.StateMachineDefinition.Name, restorableMachine.Name, StringComparison.Ordinal))
    {
      traceCoverage.Observe(restorableMachine);
    }
  }

  public static async Task<TraceCoverageReport> RunAsync
  (
    StateMachineDefinition stateMachineDefinition,
    Type tracesType,
    IReadOnlyDictionary<Type, StateMachineDefinition>? submachines = null
  )
  {
    TraceCoverage traceCoverage = new(stateMachineDefinition, submachines);
    CurrentAsyncLocal.Value = traceCoverage;
    try
    {
      IEnumerable<MethodInfo> tests = tracesType
        .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Where(static methodInfo => methodInfo.ReturnType == typeof(Task) && methodInfo.GetParameters().Length == 0)
        .OrderBy(static methodInfo => methodInfo.MetadataToken);
      foreach (MethodInfo testMethodInfo in tests)
      {
        await ((Task)testMethodInfo.Invoke(null, null)!).ConfigureAwait(false);
      }
    }
    finally
    {
      CurrentAsyncLocal.Value = null;
    }

    return traceCoverage.Report();
  }
}
