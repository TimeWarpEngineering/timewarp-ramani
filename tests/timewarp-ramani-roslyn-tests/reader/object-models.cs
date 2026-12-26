#region Purpose
// Object models are read from syntax, because Instance<T> names a record the class-model generator emits.
#endregion
#region Design
// The ledger objects are read with the ledger class model in the same compilation, so Of(LedgerModel.Definition())
// is followed to that chain and each link is drawn between the association's ends. The instance names built from
// the `entry` parameter are not constants, so they are used as written (RMR006), and the links that name them
// still meet their instances.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class ObjectModels_Given_
{
  private static readonly string[] LedgerPaths =
  [
    "tests/timewarp-ramani-classes-tests/examples/ledger-model.cs",
    "tests/timewarp-ramani-classes-tests/examples/ledger-objects.cs",
  ];

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ObjectModels_Given_>();

  public static async Task LedgerObjects_Should_ReadInstancesSlotsAndLinks()
  {
    ObjectModelReading objectModelReading = SourceCompilation.Read(SourceCompilation.FromFiles(LedgerPaths)).OfType<ObjectModelReading>().ShouldHaveSingleItem();

    objectModelReading.ClassModelName.ShouldBe("ledger");
    objectModelReading.Name.ShouldBe("ledger");
    objectModelReading.HasErrors.ShouldBeFalse();
    objectModelReading.Instances.Count.ShouldBe(9);
    objectModelReading.Elements.ShouldContain(static ramaniModelElement => ramaniModelElement.Kind == "Slot" && ramaniModelElement.Name == "Description");
    ObjectDiagramInstance cashObjectDiagramInstance = objectModelReading.Instances.Single(static objectDiagramInstance => objectDiagramInstance.Name == "cash");
    cashObjectDiagramInstance.ClassName.ShouldBe("AssetAccount");
    cashObjectDiagramInstance.Slots.Single(static objectDiagramSlot => objectDiagramSlot.AttributeName == "NormalBalance").ValueText.ShouldBe("Debit");
    objectModelReading.Instances.ShouldContain(static objectDiagramInstance => objectDiagramInstance.Name == "entry + \"-debit\"");
    objectModelReading.Links.ShouldContain(static objectDiagramLink => objectDiagramLink.End1Instance == "ifrs" && objectDiagramLink.End2Instance == "cash");
    objectModelReading.Links.ShouldContain(static objectDiagramLink => objectDiagramLink.End2Instance == "entry + \"-debit\"");
    objectModelReading.Diagnostics.ShouldContain(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR006");
    objectModelReading.Diagnostics.ShouldNotContain(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR008");
    string svg = objectModelReading.Render().Svg;
    svg.ShouldContain("cash");
    svg.ShouldContain("AssetAccount");
    await Task.CompletedTask;
  }

  public static async Task BrokenClassModel_Should_ReportItsFirstErrorAtTheDeclarationForBothConsumers()
  {
    const string source = """
      using TimeWarp.Ramani.Classes;
      using TimeWarp.Ramani.Interactions;

      public static class Models
      {
        public static ClassModelDefinition Broken() =>
          ClassModel.Named("broken").Class("A").Done().Class("A").Done().Build();
        public static ObjectModelDefinition Objects() => ObjectModel.Of(Broken()).Build();
        public static InteractionDefinition Flow() => Interaction.Named("flow").BoundTo(Broken()).Build();
      }
      """;

    IReadOnlyList<RamaniModelReading> readings = SourceCompilation.Read(SourceCompilation.FromSource(source));
    RamaniReadDiagnostic firstRamaniReadDiagnostic = readings.OfType<ClassModelReading>().Single().Diagnostics.First(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
    RamaniModelReading[] consumers = [readings.OfType<ObjectModelReading>().Single(), readings.OfType<InteractionReading>().Single()];
    foreach (RamaniModelReading ramaniModelReading in consumers)
    {
      RamaniReadDiagnostic ramaniReadDiagnostic = ramaniModelReading.Diagnostics.ShouldHaveSingleItem();
      ramaniReadDiagnostic.Id.ShouldBe(firstRamaniReadDiagnostic.Id);
      ramaniReadDiagnostic.Message.ShouldContain(firstRamaniReadDiagnostic.Message);
      ramaniReadDiagnostic.RamaniSourceSpan.ShouldBe(firstRamaniReadDiagnostic.RamaniSourceSpan);
    }

    await Task.CompletedTask;
  }

  public static async Task MixedLambda_Should_ReportEachNonCallAndKeepSlots()
  {
    const string source = """
      using TimeWarp.Ramani.Classes;

      public static class Objects
      {
        public static ObjectModelDefinition Definition(ClassModelDefinition model) =>
          ObjectModel.Of(model).Instance<Order>("one", order =>
          {
            int count = 0;
            order.Slot("Total", 10);
            if (count > 0) order.Link("Lines", "two");
            order.Slot("Tax", 1);
          }).Build();
      }
      """;

    ObjectModelReading objectModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<ObjectModelReading>().Single();
    objectModelReading.Diagnostics.Where(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR005").Select(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniSourceSpan!.StartLine).ShouldBe([8, 10]);
    objectModelReading.Instances.Single().Slots.Count.ShouldBe(2);
    objectModelReading.CanRender.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task UnfollowableClassModel_Should_DrawLinksByRole()
  {
    const string source = """
      using TimeWarp.Ramani.Classes;

      public static class Objects
      {
        public static ObjectModelDefinition Definition(ClassModelDefinition model) =>
          ObjectModel.Of(model)
            .Instance<Order>("o1", static order => order.Slot("Total", 10).Link("Lines", "l1"))
            .Instance<Line>("l1", static line => line.Slot("Qty", 2))
            .Build();
      }
      """;

    ObjectModelReading objectModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<ObjectModelReading>().ShouldHaveSingleItem();

    objectModelReading.ClassModelName.ShouldBeNull();
    objectModelReading.Diagnostics.ShouldContain(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR007" && ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Warning);
    ObjectDiagramLink objectDiagramLink = objectModelReading.Links.ShouldHaveSingleItem();
    objectDiagramLink.ShouldBe(new ObjectDiagramLink("o1", "l1", "Lines"));
    objectModelReading.Instances.Single(static objectDiagramInstance => objectDiagramInstance.Name == "o1").ClassName.ShouldBe("Order");
    objectModelReading.CanRender.ShouldBeTrue();
    objectModelReading.Render().Svg.ShouldContain("o1");
    await Task.CompletedTask;
  }
}
