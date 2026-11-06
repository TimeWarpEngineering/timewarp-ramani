#region Purpose
// The generated records an object model materialized, looked up by instance name.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// The records built by <see cref="ObjectModelDefinition.Materialize()"/>. One record per instance.
/// </summary>
public sealed class ObjectGraph
{
  private readonly ObjectMaterializer Materializer;

  internal ObjectGraph(ObjectMaterializer materializer)
  {
    Materializer = materializer;
  }

  /// <summary>
  /// Gets the record built for <paramref name="instanceName"/>.
  /// </summary>
  /// <typeparam name="T">The generated record, or a general of it.</typeparam>
  /// <param name="instanceName">The instance name.</param>
  /// <returns>The record.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the instance is not declared or its record is not a <typeparamref name="T"/>.</exception>
  public T Get<T>(string instanceName) where T : class
  {
    ArgumentException.ThrowIfNullOrEmpty(instanceName);
    object record = Materializer.Resolve(instanceName, asShell: false);
    return record as T
      ?? throw new InvalidOperationException($"Instance '{instanceName}' is a '{record.GetType().Name}', not a '{typeof(T).Name}'.");
  }
}
