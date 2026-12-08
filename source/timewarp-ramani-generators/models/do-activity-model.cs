#region Purpose
// Equatable model of a state's doActivity: `.Do(activity)` or `.Do<TResult>(activity, result)`.
#endregion
#region Design
// 060-008 (decisions in StateBuilder Design, TimeWarp.Ramani). Activity is the
// Func<TContext, CancellationToken, Task> or Task<TResult> behavior, read like an entry behavior
// except that a lambda may be async (ActivityModel.IsAsync); the emitter copies it into a static
// method returning Task or Task<TResult>. ResultTypeName is the fully qualified TResult, null for a
// Task-returning activity. Result is the Action<TContext, TResult> result behavior, run on the pump
// before the completion event; null exactly when ResultTypeName is. Location is the `.Do(...)` call.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record DoActivityModel(ActivityModel ActivityModel, string? ResultTypeName, ActivityModel? ResultActivityModel, LocationInfo LocationInfo);
