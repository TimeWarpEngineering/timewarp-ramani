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
    ClassModelDefinition classModelDefinition = ClassModel.Named("warn")
      .Abstract("Orphan", static orphanClassBuilder => orphanClassBuilder.Attribute("Name", "string"))
      .Build();

    classModelDefinition.Diagnostics.ShouldContain
    (
      static conformanceDiagnostic => conformanceDiagnostic.Id == "CM004" && conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Warning
    );
    await Task.CompletedTask;
  }
}
