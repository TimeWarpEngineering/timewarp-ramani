#region Purpose
// Failing input for CM018: an untyped operation on a model that emits records.
#endregion
#region Design
// The chain is one expression, so the generator reads it, reports CM018 and emits nothing. CM018 is
// silenced on this file in the test .editorconfig so Build's throw is the test. The generator's own report
// is in generator/class-model-generator.untyped-operations.cs.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class UntypedOperations_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UntypedOperations_Given_>();

  public static async Task RecordsOn_Should_FailCm018()
  {
    string message = Should.Throw<InvalidOperationException>(static () => UntypedOnRecordsOn.Define()).Message;

    message.ShouldBe("CM018: operation 'Gizmo.Rename' is untyped, and model 'untyped on' emits records. Use Operation<Gizmo> or call .Records(RecordEmission.Off).");
    await Task.CompletedTask;
  }

  public static async Task RecordsOffAfterTheClass_Should_Build()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("off later");
    classModelBuilder.Class("Gizmo", static gizmo => gizmo.Operation("Rename", static rename => rename.Parameter("name", "string")));
    classModelBuilder.Records(RecordEmission.Off);

    classModelBuilder.Build().Classes.Single().Operations.Single().IsUntyped.ShouldBeTrue();
    await Task.CompletedTask;
  }

  private static class UntypedOnRecordsOn
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("untyped on")
        .Class("Gizmo", static gizmo => gizmo
          .Attribute("Name", "string")
          .Operation("Rename", static rename => rename.Parameter("name", "string")))
        .Build();
  }
}
