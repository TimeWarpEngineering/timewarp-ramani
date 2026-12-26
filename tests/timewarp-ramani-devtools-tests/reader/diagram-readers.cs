#region Purpose
// The Ramani provider's readers find and draw the fixture state machine and class model, and each other Ramani kind,
// from one DevTools SourceFile, and report what they cannot read as diagnostics, never as an exception.
#endregion
#region Design
// Ported from timewarp-dev-tools tests/timewarp-dev-tools-tests/diagram-readers.read.cs (deleted in its task 017):
// the state-machine interpreter cases, the class-model replay, `Ramani: ` validation diagnostics and element
// references. The fixture machine names a state enum and signals declared in another file, so it also covers the
// stubs RamaniSourceCompilation writes for names a one-file compilation cannot bind. The inline sources declare
// nothing at all, as the deleted tests did. The use case, interaction, package and object examples are the
// repository's own example files, read one file at a time the way the Diagrams catalog reads them.
#endregion

namespace TimeWarp.Ramani.DevTools.Tests;

[TestTag("DevTools")]
public class DiagramReaders_Given_
{
  private const string MachinePath = "source/door-model/door-machine.cs";
  private const string ClassModelPath = "source/door-model/door-class-model.cs";

  [ModuleInitializer]
  internal static void Register() => RegisterTests<DiagramReaders_Given_>();

  public static async Task FixtureMachine_Should_DrawItsStatesAndTransitions()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Fixture(MachinePath)).ShouldHaveSingleItem();

    modelReading.DiagramKind.ShouldBe(RamaniDiagramKinds.StateMachineDiagramKind);
    modelReading.Name.ShouldBe("door");
    modelReading.Line.ShouldBe(14);
    modelReading.Diagnostics.Where(static diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
    string svg = modelReading.Svg.ShouldNotBeNull();
    svg.ShouldStartWith("<svg");
    svg.ShouldContain("data-id=\"Closed\"");
    svg.ShouldContain("data-id=\"Opened\"");
    svg.ShouldContain("data-id=\"Locked\"");
    modelReading.Elements["Closed"].ShouldBe("source/door-model/door-machine.cs:16 — Closed");
    modelReading.Elements["Opened"].ShouldBe("source/door-model/door-machine.cs:21 — Opened");
    modelReading.Elements["Locked"].ShouldBe("source/door-model/door-machine.cs:25 — Locked");
    await Task.CompletedTask;
  }

  public static async Task Submachine_Should_LinkToDeclarationAfterInitialReference()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      enum S { Walking }
      class Child { }
      class C { }
      static class M
      {
        static object D() =>
          Machine.Named<S, C>("parent")
            .Initial(S.Walking)
            .Submachine<Child>(S.Walking, static state => { })
            .Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Elements["Walking"].ShouldBe("inline.cs:9 — Walking");
    await Task.CompletedTask;
  }

  public static async Task FixtureMachine_Should_HaveMermaidText()
  {
    string mermaid = new RamaniStateMachineReader().Read(FixtureFiles.Fixture(MachinePath)).ShouldHaveSingleItem().Mermaid.ShouldNotBeNull();

    mermaid.ShouldContain("stateDiagram-v2");
    mermaid.ShouldContain("[*] --> Closed");
    mermaid.ShouldContain("Closed --> Opened : OpenDoor");
    mermaid.ShouldContain("Closed --> Locked : LockDoor [log.CanLock]");
    mermaid.ShouldContain("Locked --> Closed : UnlockDoor");
    await Task.CompletedTask;
  }

  public static async Task MachineWithUndeclaredTarget_Should_BeAnErrorWithoutADrawing()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() =>
          Machine.Named<S, C>("broken")
            .Initial(S.A)
            .State(S.A)
              .On<Go>().GoTo(S.Nowhere).Done()
              .Done()
            .Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Name.ShouldBe("broken");
    modelReading.Svg.ShouldBeNull();
    modelReading.Mermaid.ShouldBeNull();
    DiagramDiagnostic diagramDiagnostic = modelReading.Diagnostics.First(static diagnosticDiagramDiagnostic => diagnosticDiagramDiagnostic.IsError);
    diagramDiagnostic.Message.ShouldStartWith("Ramani: SM");
    diagramDiagnostic.Message.ShouldContain("Nowhere");
    diagramDiagnostic.Line.ShouldBe(7);
    diagramDiagnostic.Reference.ShouldBe($"inline.cs:7 — {diagramDiagnostic.Message}");
    await Task.CompletedTask;
  }

  public static async Task MachineWithoutInitial_Should_BeAnError()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() => Machine.Named<S, C>("no-start").State(S.A).Done().Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Svg.ShouldBeNull();
    modelReading.Diagnostics.ShouldContain(static diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("Ramani: SM", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task MachineWithComputedName_Should_SayItCannotBeRead()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static string NameOf() => "computed";
        static object D() => Machine.Named<S, C>(NameOf()).Initial(S.A).State(S.A).Done().Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Svg.ShouldBeNull();
    modelReading.Diagnostics.ShouldContain(static diagramDiagnostic => diagramDiagnostic.IsError
      && diagramDiagnostic.Message.StartsWith("Ramani: SM", StringComparison.Ordinal)
      && diagramDiagnostic.Message.Contains("compile-time constant", StringComparison.Ordinal)
      && diagramDiagnostic.Line == 4);
    await Task.CompletedTask;
  }

  public static async Task ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() => Machine.Named<S, C>(Missing()).Initial(S.A).State(S.A).Done().Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.DiagramKind.ShouldBe(RamaniDiagramKinds.StateMachineDiagramKind);
    modelReading.Name.ShouldBe("Missing()");
    modelReading.Line.ShouldBe(3);
    modelReading.Svg.ShouldBeNull();
    modelReading.Diagnostics.ShouldContain(static diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("CS0103: ", StringComparison.Ordinal) && diagramDiagnostic.Line == 3);
    modelReading.Diagnostics.ShouldContain(static diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("Ramani: ", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task MachineWithLambdaStatesAndChoice_Should_Draw()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() =>
          Machine.Named<S, C>("nested")
            .Initial(S.Idle)
            .State(S.Idle, static idle => idle.On<Start>().GoToChoice("pick").Done())
            .State(S.Busy, static busy => busy
              .Initial(S.Working)
              .State(S.Working, static working => working.OnCompletion().GoTo(S.Finished).Done())
              .Final(S.Finished))
            .Choice("pick")
              .When(static (c, _) => c.Ready, S.Busy)
              .Else(S.Idle)
              .Done()
            .Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Diagnostics.Where(static diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
    modelReading.Svg.ShouldNotBeNull().ShouldContain("data-id=\"Working\"");
    string mermaid = modelReading.Mermaid.ShouldNotBeNull();
    mermaid.ShouldContain("state \"Busy\" as Busy {");
    mermaid.ShouldContain("Idle --> Pick : Start");
    mermaid.ShouldContain("Pick --> Busy : [c.Ready]");
    mermaid.ShouldContain("Pick --> Idle : [else]");
    await Task.CompletedTask;
  }

  public static async Task ChainWithSyntaxErrorInside_Should_ReportTheCompilerError()
  {
    ModelReading modelReading = new RamaniStateMachineReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() => Machine.Named<S, C>("typo").Initial(S.A).State(S.A).On<Go>().When(static (c, _) => c.).GoTo(S.A).Done().Done().Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Svg.ShouldBeNull();
    modelReading.Diagnostics.ShouldContain(static diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("CS", StringComparison.Ordinal) && diagramDiagnostic.Line == 3);
    await Task.CompletedTask;
  }

  public static async Task FixtureClassModel_Should_DrawThroughRamani()
  {
    ModelReading modelReading = new RamaniClassModelReader().Read(FixtureFiles.Fixture(ClassModelPath)).ShouldHaveSingleItem();

    modelReading.DiagramKind.ShouldBe(RamaniDiagramKinds.ClassModelDiagramKind);
    modelReading.Name.ShouldBe("door-parts");
    modelReading.Line.ShouldBe(14);
    modelReading.Diagnostics.Where(static diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
    string svg = modelReading.Svg.ShouldNotBeNull();
    svg.ShouldContain("SmartLock");
    svg.ShouldContain("Finish");
    svg.ShouldContain("Firmware");
    modelReading.Mermaid.ShouldBeNull();
    modelReading.Elements["Door"].ShouldBe("source/door-model/door-class-model.cs:18 — Door");
    modelReading.Elements["Lock"].ShouldBe("source/door-model/door-class-model.cs:21 — Lock");
    modelReading.Elements.Keys.ShouldBe(["Door", "Finish", "Lock", "SmartLock"], ignoreOrder: true);
    await Task.CompletedTask;
  }

  public static async Task MissingRecord_Should_KeepReferencesAfterOperation()
  {
    ModelReading modelReading = new RamaniClassModelReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() =>
          ClassModel.Named("example")
            .Class("C", c => c.Operation<C>("Run", op => op.Pre("Ready", static item => true)))
            .Class("E").Done()
            .Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Svg.ShouldNotBeNull();
    modelReading.Diagnostics.Where(static diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
    modelReading.Elements["E"].ShouldBe("inline.cs:6 — E");
    await Task.CompletedTask;
  }

  public static async Task ClassModelRamaniRejects_Should_BeAnErrorAtTheChain()
  {
    ModelReading modelReading = new RamaniClassModelReader().Read(FixtureFiles.Inline("""
      static class M
      {
        static object D() =>
          ClassModel.Named("bad")
            .Class("A", static a => a.Attribute("Name", "string"))
            .Generalization("A", "Ghost")
            .Build();
      }
      """)).ShouldHaveSingleItem();

    modelReading.Svg.ShouldBeNull();
    DiagramDiagnostic diagramDiagnostic = modelReading.Diagnostics.Single(static diagnosticDiagramDiagnostic => diagnosticDiagramDiagnostic.IsError);
    diagramDiagnostic.Message.ShouldStartWith("Ramani: CM");
    diagramDiagnostic.Message.ShouldContain("Ghost");
    diagramDiagnostic.Line.ShouldBe(4);
    await Task.CompletedTask;
  }

  public static async Task UseCaseExample_Should_DrawItsActorsAndUseCases()
  {
    ModelReading modelReading = new RamaniUseCaseModelReader().Read(FixtureFiles.Example("tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs")).ShouldHaveSingleItem();

    modelReading.DiagramKind.ShouldBe(RamaniDiagramKinds.UseCaseDiagramKind);
    modelReading.Name.ShouldBe("ledger");
    modelReading.Diagnostics.ShouldBeEmpty();
    modelReading.Svg.ShouldNotBeNull().ShouldStartWith("<svg");
    modelReading.Elements.ShouldNotBeEmpty();
    modelReading.Elements.Values.ShouldAllBe(static reference => reference.StartsWith("tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs:", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task InteractionExample_Should_DrawItsLifelines()
  {
    ModelReading modelReading = new RamaniInteractionReader().Read(FixtureFiles.Example("tests/timewarp-ramani-interactions-tests/examples/posting-flow.cs")).ShouldHaveSingleItem();

    modelReading.DiagramKind.ShouldBe(RamaniDiagramKinds.InteractionDiagramKind);
    modelReading.Name.ShouldBe("PostJournalEntry");
    modelReading.Diagnostics.Where(static diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
    modelReading.Svg.ShouldNotBeNull().ShouldStartWith("<svg");
    await Task.CompletedTask;
  }

  public static async Task PackageExample_Should_DrawItsPackages()
  {
    ModelReading modelReading = new RamaniPackageModelReader().Read(FixtureFiles.Example("tests/timewarp-ramani-packages-tests/examples/layered-application.cs")).ShouldHaveSingleItem();

    modelReading.DiagramKind.ShouldBe(RamaniDiagramKinds.DeclaredPackageDiagramKind);
    modelReading.Name.ShouldBe("layered-application");
    modelReading.Diagnostics.ShouldBeEmpty();
    modelReading.Svg.ShouldNotBeNull().ShouldStartWith("<svg");
    modelReading.Elements.ShouldNotBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ObjectModelExample_Should_DrawWithoutItsClassModelFile()
  {
    ModelReading[] modelReadings = [.. new RamaniObjectModelReader().Read(FixtureFiles.Example("tests/timewarp-ramani-classes-tests/examples/ledger-objects.cs"))];

    ModelReading ledgerModelReading = modelReadings.ShouldHaveSingleItem();
    ledgerModelReading.Elements["capital"].ShouldBe("tests/timewarp-ramani-classes-tests/examples/ledger-objects.cs:49 — capital");
    modelReadings.ShouldAllBe(static modelReading => modelReading.DiagramKind == RamaniDiagramKinds.ObjectModelDiagramKind);
    modelReadings.ShouldAllBe(static modelReading => modelReading.Svg != null);
    await Task.CompletedTask;
  }

  public static async Task ReaderOfAnotherKind_Should_ReturnNothing()
  {
    new RamaniClassModelReader().Read(FixtureFiles.Fixture(MachinePath)).ShouldBeEmpty();
    new RamaniStateMachineReader().Read(FixtureFiles.Fixture(ClassModelPath)).ShouldBeEmpty();
    new RamaniStateMachineReader().Read(FixtureFiles.Inline("static class M { static int D() => 1; }")).ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
