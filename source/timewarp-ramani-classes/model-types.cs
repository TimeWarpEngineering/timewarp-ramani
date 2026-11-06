#region Purpose
// The C# types an operation parameter or return value may name besides the model's own classifiers.
#endregion
#region Design
// Shared by DefinitionValidator and the generator (linked like csharp-names.cs), so CM009 means the
// same thing in both. Attribute types are not checked this way (task 001 accepts any C# type there).
// The list is the C# keyword types and the System value types a model commonly needs. A trailing ?
// is ignored, and so is a System. or global::System. prefix.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class ModelTypes
{
  private static readonly HashSet<string> BuiltIn = new(StringComparer.Ordinal)
  {
    "bool", "byte", "sbyte", "char", "decimal", "double", "float", "int", "uint", "long", "ulong",
    "short", "ushort", "nint", "nuint", "string", "object",
    "DateOnly", "DateTime", "DateTimeOffset", "TimeOnly", "TimeSpan", "Guid", "Uri",
  };

  public static bool IsBuiltIn(string typeName) => BuiltIn.Contains(Bare(typeName));

  /// <summary><paramref name="typeName"/> without a trailing ? and a System namespace prefix.</summary>
  public static string Bare(string typeName)
  {
    string bare = typeName.Trim();
    if (bare.EndsWith("?", StringComparison.Ordinal))
    {
      bare = bare.Substring(0, bare.Length - 1);
    }

    foreach (string prefix in new[] { "global::System.", "System." })
    {
      if (bare.StartsWith(prefix, StringComparison.Ordinal))
      {
        return bare.Substring(prefix.Length);
      }
    }

    return bare;
  }
}
