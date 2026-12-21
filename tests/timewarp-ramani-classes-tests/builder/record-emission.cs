#region Purpose
// ClassModelBuilder.Records sets ClassModelDefinition.RecordEmission; the default is On.
#endregion
#region Design
// RecordsOff_Should_BeOnTheDefinition is a one-expression chain, so the real generator in this test
// build reads it, and the test checks the run-time setting. The build is not the proof that no second
// type is emitted: this chain is in TimeWarp.Ramani.Classes.Tests and examples/roles-model.cs emits Role
// in TimeWarp.Ramani.Classes.Examples.Profiles, so an ignored Off would add a Tests.Role and still compile.
// That proof is RecordsOff_Should_EmitNoSecondType in generator/class-model-generator.record-emission.cs.
// The other tests keep the builder in a variable, so the generator does not read them (one chain per
// containing type).
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Builder")]
public class RecordEmission_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RecordEmission_Given_>();

  public static async Task NoRecordsCall_Should_DefaultToOn()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("defaults");
    classModelBuilder.Class("Plain", static plainClassBuilder => plainClassBuilder.Attribute("Name", "string"));

    ClassModelDefinition classModelDefinition = classModelBuilder.Build();

    classModelDefinition.RecordEmission.ShouldBe(RecordEmission.On);
    await Task.CompletedTask;
  }

  public static async Task RecordsOff_Should_BeOnTheDefinition()
  {
    ClassModelDefinition classModelDefinition = ClassModel.Named("owned roles")
      .Records(RecordEmission.Off)
      .Class("Role", static roleClassBuilder => roleClassBuilder.Attribute("Name", "string"))
      .Build();

    classModelDefinition.RecordEmission.ShouldBe(RecordEmission.Off);
    classModelDefinition.Classes.Single().Name.ShouldBe("Role");
    await Task.CompletedTask;
  }

  public static async Task LastRecordsCall_Should_Win()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("toggled");
    classModelBuilder.Records(RecordEmission.Off);
    classModelBuilder.Records(RecordEmission.On);

    classModelBuilder.Build().RecordEmission.ShouldBe(RecordEmission.On);
    await Task.CompletedTask;
  }

  public static async Task UndefinedValue_Should_Throw()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("undefined");

    ArgumentOutOfRangeException argumentOutOfRangeException = Should.Throw<ArgumentOutOfRangeException>
    (
      () => classModelBuilder.Records((RecordEmission)7)
    );

    argumentOutOfRangeException.ParamName.ShouldBe("recordEmission");
    await Task.CompletedTask;
  }
}
