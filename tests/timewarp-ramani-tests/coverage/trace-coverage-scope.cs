#region Purpose
// Runs a trace class's tests with a TraceCoverage attached to every machine they create, so the
// coverage report covers exactly the existing trace files (task 027).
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
  private static readonly AsyncLocal<TraceCoverage?> Current = new();

  public static void Track<TContext>(IRestorableMachine<TContext> machine)
  {
    if (Current.Value is TraceCoverage coverage && string.Equals(coverage.Definition.Name, machine.Name, StringComparison.Ordinal))
    {
      coverage.Observe(machine);
    }
  }

  public static async Task<TraceCoverageReport> RunAsync
  (
    StateMachineDefinition definition,
    Type traces,
    IReadOnlyDictionary<Type, StateMachineDefinition>? submachines = null
  )
  {
    TraceCoverage coverage = new(definition, submachines);
    Current.Value = coverage;
    try
    {
      IEnumerable<MethodInfo> tests = traces
        .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Where(static method => method.ReturnType == typeof(Task) && method.GetParameters().Length == 0)
        .OrderBy(static method => method.MetadataToken);
      foreach (MethodInfo test in tests)
      {
        await ((Task)test.Invoke(null, null)!).ConfigureAwait(false);
      }
    }
    finally
    {
      Current.Value = null;
    }

    return coverage.Report();
  }
}
