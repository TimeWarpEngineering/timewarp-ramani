#region Purpose
// Failing input for the abstract-leaf warning (CM004). The model still builds.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class AbstractLeaf_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AbstractLeaf_Given_>();

  public static async Task NoSubclass_Should_WarnCm004()
  {
    ClassModelDefinition definition = ClassModel.Named("warn")
      .Abstract("Orphan", static orphan => orphan.Attribute("Name", "string"))
      .Build();

    definition.Diagnostics.ShouldContain
    (
      static diagnostic => diagnostic.Id == "CM004" && diagnostic.Severity == ConformanceSeverity.Warning
    );
    await Task.CompletedTask;
  }
}
