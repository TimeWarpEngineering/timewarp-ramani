#region Purpose
// Exercise the catalog's one-file boundary for model views and their linked fragments.
#endregion

namespace TimeWarp.Ramani.DevTools.Tests;

[TestTag("DevTools")]
public class ModelViews_Given_
{
  private const string Books = """
    static class Books
    {
      static object Definition() => Model.Named("Books")
        .Package("Ledger", p => p
          .Class("Entry", c => c.Attribute("State", "Status"))
          .Class("Hidden", c => c.Attribute("Name", "string"))
          .Enumeration("Status", e => e.Literal("Open"))
          .StateMachine("Door", "Entry", "Status"))
        .View("Core", ViewKind.Class, v => v.Show("Entry"))
        .View("Lifecycle", ViewKind.StateMachine, v => v.Show("Door"))
        .Build();
    }
    """;

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ModelViews_Given_>();

  public static async Task BrokenMachine_Should_OnlyBlockItsStateMachineView()
  {
    SourceFile sourceFile = FixtureFiles.Inline(Books + """

      enum Status { Open }
      static class Door
      {
        static object Definition() => Machine.Named<Status, object>("Door")
          .Initial(Status.Open).State(Status.Open)
          .On<Go>().When(static (c, _) => c.).GoTo(Status.Open).Done().Done().Build();
      }
      """);
    ModelReading[] readings = [.. new RamaniModelViewReader().Read(sourceFile)];
    readings.Select(modelReading => modelReading.Name).ShouldBe(["Books — Core", "Books — Lifecycle"]);
    readings[0].Svg.ShouldNotBeNull();
    readings[0].Diagnostics.ShouldBeEmpty();
    readings[1].Svg.ShouldBeNull();
    DiagramDiagnostic diagramDiagnostic = readings[1].Diagnostics.ShouldHaveSingleItem();
    diagramDiagnostic.IsError.ShouldBeTrue();
    diagramDiagnostic.Message.ShouldStartWith("CS1001");
    await Task.CompletedTask;
  }

  public static async Task LocalMachine_Should_DrawBothViewsAndKeepTheFragment()
  {
    SourceFile sourceFile = FixtureFiles.Inline(Books + """

      enum Status { Open }
      static class Door
      {
        static object Definition() => Machine.Named<Status, object>("Door")
          .Initial(Status.Open).State(Status.Open).Done().Build();
      }
      """);
    ModelReading[] readings = [.. new RamaniModelViewReader().Read(sourceFile)];
    readings.Select(modelReading => modelReading.Name).ShouldBe(["Books — Core", "Books — Lifecycle"]);
    readings.ShouldAllBe(modelReading => modelReading.DiagramKind == RamaniDiagramKinds.ModelViewDiagramKind);
    readings[0].Svg.ShouldNotBeNull().ShouldContain("Entry");
    readings[0].Svg.ShouldNotBeNull().ShouldNotContain("Hidden");
    readings[0].Elements["Entry"].ShouldBe("inline.cs:5 — Entry");
    readings[1].Svg.ShouldNotBeNull().ShouldContain("Open");
    new RamaniStateMachineReader().Read(sourceFile).ShouldHaveSingleItem().Name.ShouldBe("Door");
    await Task.CompletedTask;
  }

  public static async Task MissingMachine_Should_LeaveTheClassViewDrawable()
  {
    ModelReading[] readings = [.. new RamaniModelViewReader().Read(FixtureFiles.Inline(Books))];
    readings.Length.ShouldBe(2);
    readings[0].Svg.ShouldNotBeNull().ShouldContain("Entry");
    readings[1].Svg.ShouldBeNull();
    DiagramDiagnostic diagramDiagnostic = readings[1].Diagnostics.ShouldHaveSingleItem();
    diagramDiagnostic.IsError.ShouldBeFalse();
    diagramDiagnostic.Message.ShouldContain("RMR012");
    await Task.CompletedTask;
  }

  public static async Task MissingContribution_Should_ReportAnErrorEvenWithoutVisibleViews()
  {
    foreach (string views in new[] { "", """.View("Core", ViewKind.Class, v => v.Show("Entry"))""" })
    {
      SourceFile sourceFile = FixtureFiles.Inline($$"""
        static class Root
        {
          static object Definition() => Model.Named("Books").Compose(Slice.Add){{views}}.Build();
        }
        """);
      ModelReading modelReading = new RamaniModelViewReader().Read(sourceFile).ShouldHaveSingleItem();
      modelReading.Name.ShouldBe(views.Length == 0 ? "Books" : "Books — Core");
      modelReading.Svg.ShouldBeNull();
      modelReading.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.Contains("RMR010", StringComparison.Ordinal));
    }

    await Task.CompletedTask;
  }

  public static async Task UnboundRoot_Should_KeepCompilerErrorsAndSkipContributionRoots()
  {
    SourceFile sourceFile = FixtureFiles.Inline("""
      static class Root
      {
        static object Broken() => Ramani.Modls.Model.Named("Books").Build();
        static ModelBuilder Add(ModelBuilder model)
        {
          _ = Model.Named("Nested").Build();
          return model;
        }
      }
      """ + Environment.NewLine + Books);
    ModelReading[] readings = [.. new RamaniModelViewReader().Read(sourceFile)];
    readings.Select(modelReading => modelReading.Name).ShouldBe(["Books", "Books — Core", "Books — Lifecycle"]);
    readings[0].Svg.ShouldBeNull();
    readings[0].Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("CS", StringComparison.Ordinal));
    readings[0].Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.Message.Contains("Model.Named chain does not read", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task SyntaxError_Should_BlockViewsAcrossTheRootAndContribution()
  {
    const string view = """.View("Core", ViewKind.Class, v => v.Show("Entry"))""";
    const string broken = """.Package("Ledger", p => p.Class("Entry", c => c.Attribute("State" "string")))""";
    foreach ((string root, string contribution) in new[]
    {
      (view + broken, ""),
      (broken + view, ""),
      (".Compose(Add)" + broken, view),
      (".Compose(Add)", view + broken),
      (".Compose(Add)" + view, broken),
      (".Compose(Add).Compose(Other)", view)
    })
    {
      SourceFile sourceFile = FixtureFiles.Inline($$"""
        static class Root
        {
          static object Definition() => Model.Named("Books"){{root}}.Build();
          static ModelBuilder Add(ModelBuilder model) => model{{contribution}};
          static ModelBuilder Other(ModelBuilder model) => model{{broken}};
        }
        """);
      ModelReading modelReading = new RamaniModelViewReader().Read(sourceFile).ShouldHaveSingleItem();
      modelReading.Name.ShouldBe("Books — Core");
      modelReading.Svg.ShouldBeNull();
      modelReading.Diagnostics.Where(diagramDiagnostic => diagramDiagnostic.Message.StartsWith("CS1003", StringComparison.Ordinal)).ShouldHaveSingleItem().IsError.ShouldBeTrue();
    }

    await Task.CompletedTask;
  }

  public static async Task BrokenContribution_Should_OnlyAffectModelsThatComposeIt()
  {
    SourceFile sourceFile = FixtureFiles.Inline("""
      static class Root
      {
        static object Broken() => Model.Named("Broken").Compose(Add).Build();
        static ModelBuilder Add(ModelBuilder model) => model.Compose(Other);
        static ModelBuilder Other(ModelBuilder model) => model.Package("Ledger", p => p.Class("Entry", c => c.Attribute("State" "string")));
        static object Clean() => Model.Named("Clean").Package("Ledger", p => p.Class("Entry", c => c.Attribute("State", "string")))
          .View("Core", ViewKind.Class, v => v.Show("Entry")).Build();
      }
      """);
    ModelReading[] readings = [.. new RamaniModelViewReader().Read(sourceFile)];
    readings.Select(modelReading => modelReading.Name).ShouldBe(["Broken", "Clean — Core"]);
    readings[0].Svg.ShouldBeNull();
    readings[0].Diagnostics.Where(diagramDiagnostic => diagramDiagnostic.Message.StartsWith("CS1003", StringComparison.Ordinal)).ShouldHaveSingleItem().IsError.ShouldBeTrue();
    readings[1].Svg.ShouldNotBeNull();
    await Task.CompletedTask;
  }

  public static async Task SkippedView_Should_ExplainTheMissingDrawing()
  {
    SourceFile sourceFile = FixtureFiles.Inline("""
      static class Root
      {
        static object Definition() => Model.Named("Books")
          .Package("Ledger", p => p.Class("Entry", c => c.Attribute("State", "string")))
          .View(System.Environment.NewLine, ViewKind.Class, v => v.Show("Entry")).Build();
        static object Empty() => Model.Named("Empty").Build();
      }
      """);
    ModelReading modelReading = new RamaniModelViewReader().Read(sourceFile).ShouldHaveSingleItem();
    modelReading.Name.ShouldBe("Books");
    modelReading.Svg.ShouldBeNull();
    modelReading.Diagnostics.ShouldContain(diagramDiagnostic => !diagramDiagnostic.IsError && diagramDiagnostic.Message.Contains("RMR001", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task FragmentOnly_Should_NotPublishModelViews()
  {
    SourceFile sourceFile = FixtureFiles.Fixture("source/door-model/door-class-model.cs");
    new RamaniModelViewReader().Read(sourceFile).ShouldBeEmpty();
    new RamaniClassModelReader().Read(sourceFile).ShouldHaveSingleItem().Svg.ShouldNotBeNull();
    await Task.CompletedTask;
  }
}
