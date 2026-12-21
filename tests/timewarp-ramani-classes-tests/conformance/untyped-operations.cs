#region Purpose
// Failing input for CM018: an untyped operation on a model that emits records.
#endregion
#region Design
// The definition is split into statements, so it is a run-time definition and the generator ignores it.
// Build's throw is the test, with no diagnostic to silence. The generator's own CM018 report on a
// one-expression chain is in generator/class-model-generator.untyped-operations.cs.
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
    classModelBuilder.Class("Gizmo", static gizmoClassBuilder => gizmoClassBuilder.Operation("Rename", static renameOperationSignatureBuilder => renameOperationSignatureBuilder.Parameter("name", "string")));
    classModelBuilder.Records(RecordEmission.Off);

    classModelBuilder.Build().Classes.Single().Operations.Single().IsUntyped.ShouldBeTrue();
    await Task.CompletedTask;
  }

  private static class UntypedOnRecordsOn
  {
    public static ClassModelDefinition Define()
    {
      ClassModelBuilder classModelBuilder = ClassModel.Named("untyped on");
      classModelBuilder.Class("Gizmo", static gizmoClassBuilder => gizmoClassBuilder
        .Attribute("Name", "string")
        .Operation("Rename", static renameOperationSignatureBuilder => renameOperationSignatureBuilder.Parameter("name", "string")));
      return classModelBuilder.Build();
    }
  }
}
