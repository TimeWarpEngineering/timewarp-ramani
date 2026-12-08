#region Purpose
// The generated records an object model materialized, looked up by instance name.
#endregion

#region Design
// Get:
// Gets the record built for instanceName.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ObjectGraph
{
  private readonly ObjectMaterializer ObjectMaterializer;

  internal ObjectGraph(ObjectMaterializer objectMaterializer)
  {
    ObjectMaterializer = objectMaterializer;
  }

  public T Get<T>(string instanceName) where T : class
  {
    ArgumentException.ThrowIfNullOrEmpty(instanceName);
    object record = ObjectMaterializer.Resolve(instanceName, asShell: false);
    return record as T
      ?? throw new InvalidOperationException($"Instance '{instanceName}' is a '{record.GetType().Name}', not a '{typeof(T).Name}'.");
  }
}
