#region Purpose
// The use case, interaction and package readers replay a chain from source into the run-time builder, so the
// model they read is the model the chain builds.
#endregion
#region Design
// Each example is read from its file in the repository and compared with the same example built at run time
// (linked into this project): the rendered SVG is the whole model, laid out, so equal SVG means equal models.
// Spans are checked against the line the element's call is written on.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class ReplayedModels_Given_
{
  private const string UseCasesPath = "tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs";
  private const string InteractionPath = "tests/timewarp-ramani-interactions-tests/examples/posting-flow.cs";
  private const string PackagesPath = "tests/timewarp-ramani-packages-tests/examples/layered-application.cs";

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReplayedModels_Given_>();

  public static async Task UseCaseExample_Should_ReadTheModelTheRunTimeBuilds()
  {
    IReadOnlyList<RamaniModelReading> readings = SourceCompilation.Read(SourceCompilation.FromFiles(UseCasesPath));

    UseCaseModelReading useCaseModelReading = readings.ShouldHaveSingleItem().ShouldBeOfType<UseCaseModelReading>();
    useCaseModelReading.Name.ShouldBe("ledger");
    useCaseModelReading.RamaniModelKind.ShouldBe(RamaniModelKind.UseCaseModel);
    useCaseModelReading.Diagnostics.ShouldBeEmpty();
    useCaseModelReading.CanRender.ShouldBeTrue();
    useCaseModelReading.Render().Svg.ShouldBe(RamaniUseCaseDiagram.Render(LedgerUseCases.Definition()).Svg);
    await Task.CompletedTask;
  }

  public static async Task InteractionExample_Should_FollowBoundToAndReadTheModelTheRunTimeBuilds()
  {
    IReadOnlyList<RamaniModelReading> readings = SourceCompilation.Read(SourceCompilation.FromFiles(InteractionPath));

    InteractionReading interactionReading = readings.OfType<InteractionReading>().ShouldHaveSingleItem();
    interactionReading.Name.ShouldBe("PostJournalEntry");
    interactionReading.Diagnostics.ShouldBeEmpty();
    interactionReading.InteractionDefinition.ShouldNotBeNull().ClassModelDefinition.ShouldNotBeNull().Name.ShouldBe("ledger");
    interactionReading.Render().Svg.ShouldBe(RamaniSequenceDiagram.Render(PostingFlow.Definition()).Svg);
    readings.OfType<ClassModelReading>().ShouldHaveSingleItem().Name.ShouldBe("ledger");
    await Task.CompletedTask;
  }

  public static async Task PackageExample_Should_ReadTheModelTheRunTimeBuilds()
  {
    IReadOnlyList<RamaniModelReading> readings = SourceCompilation.Read(SourceCompilation.FromFiles(PackagesPath));

    PackageModelReading packageModelReading = readings.ShouldHaveSingleItem().ShouldBeOfType<PackageModelReading>();
    packageModelReading.Name.ShouldBe("layered-application");
    packageModelReading.Diagnostics.ShouldBeEmpty();
    packageModelReading.Render().Svg.ShouldBe(RamaniPackageDiagram.Render(LayeredApplication.Definition()).Svg);
    packageModelReading.ToPackageDiagram().Packages.Select(static packageNode => packageNode.Id)
      .ShouldBe(RamaniPackageDiagram.ToPackageDiagram(LayeredApplication.Definition()).Packages.Select(static packageNode => packageNode.Id));
    await Task.CompletedTask;
  }

  public static async Task PackageExample_Should_CheckObservedDependencies()
  {
    PackageModelReading packageModelReading = SourceCompilation.Read(SourceCompilation.FromFiles(PackagesPath)).OfType<PackageModelReading>().Single();

    PackageConformanceResult staticPackageConformanceResult = packageModelReading.Check(LayeredApplication.Violating());
    PackageConformanceResult runTimePackageConformanceResult = PackageConformance.Check(LayeredApplication.Definition(), LayeredApplication.Violating());

    staticPackageConformanceResult.Violations.Select(static packageViolation => packageViolation.RuleId).ShouldBe(runTimePackageConformanceResult.Violations.Select(static packageViolation => packageViolation.RuleId));
    staticPackageConformanceResult.Violations.ShouldNotBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Elements_Should_CarryTheLineTheirCallIsWrittenOn()
  {
    string filePath = SourceCompilation.PathOf(PackagesPath);
    PackageModelReading packageModelReading = SourceCompilation.Read(SourceCompilation.FromFiles(PackagesPath)).OfType<PackageModelReading>().Single();

    RamaniModelElement domainRamaniModelElement = packageModelReading.Elements.First(static ramaniModelElement => ramaniModelElement.Kind == "Package" && ramaniModelElement.Name == "Domain");
    domainRamaniModelElement.RamaniSourceSpan.FilePath.ShouldBe(filePath);
    domainRamaniModelElement.RamaniSourceSpan.StartLine.ShouldBe(SourceCompilation.LineOf(filePath, ".Package(\"Domain\")"));
    packageModelReading.Elements.Where(static ramaniModelElement => ramaniModelElement.Kind == "Package").Select(static ramaniModelElement => ramaniModelElement.Name)
      .ShouldBe(["Domain", "Application", "Infrastructure", "Features", "Orders", "Billing", "Shipping"]);
    packageModelReading.RamaniSourceSpan.StartLine.ShouldBe(SourceCompilation.LineOf(filePath, "PackageModel.Named(\"layered-application\")"));
    await Task.CompletedTask;
  }

  public static async Task UseCaseChainWithAnError_Should_ReportTheRuleAndNotRender()
  {
    const string source = """
      using TimeWarp.Ramani.UseCases;

      public static class Broken
      {
        public static UseCaseModelDefinition Definition() =>
          UseCaseModel.Named("broken")
            .Actor("Clerk")
            .Associate("Clerk", "Missing")
            .Build();
      }
      """;

    UseCaseModelReading useCaseModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<UseCaseModelReading>().ShouldHaveSingleItem();

    useCaseModelReading.HasErrors.ShouldBeTrue();
    useCaseModelReading.CanRender.ShouldBeFalse();
    useCaseModelReading.UseCaseModelDefinition.ShouldBeNull();
    RamaniReadDiagnostic ramaniReadDiagnostic = useCaseModelReading.Diagnostics.ShouldHaveSingleItem();
    ramaniReadDiagnostic.Id.ShouldBe("UC001");
    ramaniReadDiagnostic.RamaniReadSeverity.ShouldBe(RamaniReadSeverity.Error);
    Should.Throw<InvalidOperationException>(() => useCaseModelReading.Render()).Message.ShouldContain("UC001");
    await Task.CompletedTask;
  }

  public static async Task UseCaseChainWithTwoErrors_Should_ReportEachRuleInOrder()
  {
    const string source = """
      using TimeWarp.Ramani.UseCases;

      public static class Broken
      {
        public static UseCaseModelDefinition Definition() =>
          UseCaseModel.Named("broken")
            .UseCase("a").Done()
            .Associate("ghost", "a")
            .Include("a", "a")
            .Build();
      }
      """;

    UseCaseModelReading useCaseModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<UseCaseModelReading>().ShouldHaveSingleItem();

    IReadOnlyList<RamaniReadDiagnostic> diagnostics = useCaseModelReading.Diagnostics;
    diagnostics.Count.ShouldBe(2);
    diagnostics[0].Id.ShouldBe("UC001");
    diagnostics[0].Message.ShouldBe("Association 'ghost' to 'a' names 'ghost', which is not a declared actor.");
    diagnostics[1].Id.ShouldBe("UC002");
    diagnostics[1].Message.ShouldBe("Use case 'a' reaches itself through include and extend: a -> a.");
    diagnostics[1].RamaniSourceSpan.ShouldBe(diagnostics[0].RamaniSourceSpan.ShouldNotBeNull());
    await Task.CompletedTask;
  }

  public static async Task BuilderRefusalWithoutARule_Should_KeepTheWholeMessage()
  {
    const string message = "Builder refused the call.\r\nAdditional detail.";
    RamaniReadDiagnostic ramaniReadDiagnostic = ReaderDiagnostics.FromBuilder(new InvalidOperationException(message), null).ShouldHaveSingleItem();

    ramaniReadDiagnostic.Id.ShouldBe("RMR009");
    ramaniReadDiagnostic.Message.ShouldBe(message);
    await Task.CompletedTask;
  }

  public static async Task PackageChainWithAnError_Should_ReportTheRule()
  {
    const string source = """
      using TimeWarp.Ramani.Packages;

      public static class Broken
      {
        public static PackageModelDefinition Definition() =>
          PackageModel.Named("broken")
            .Package("A").Done()
            .Depends("A", "Missing")
            .Build();
      }
      """;

    PackageModelReading packageModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<PackageModelReading>().ShouldHaveSingleItem();

    packageModelReading.Diagnostics.Select(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id).ShouldContain("PK001");
    packageModelReading.CanRender.ShouldBeFalse();
    await Task.CompletedTask;
  }
}
