#region Purpose
// Exercise real source trees, including compilations missing a slice or a linked machine.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class UnifiedModels_Given_
{
  private const string Root = """
    using TimeWarp.Ramani.Models;
    static class Root
    {
      static ModelDefinition Definition() => Model.Named("Books")
        .Compose(Slice.Add)
        .View("Core", ViewKind.Class, v => v.Show("Entry"))
        .View("Lifecycle", ViewKind.StateMachine, v => v.Show("Door"))
        .Build();
    }
    """;

  private const string Slice = """
    using TimeWarp.Ramani.Models;
    static class Slice
    {
      internal static ModelBuilder Add(ModelBuilder model)
      {
        return model.Package("Ledger", p => p
          .Class("Entry", c => c.Attribute("State", "Status"))
          .Class("Hidden", c => c.Attribute("Name", "string"))
          .Enumeration("Status", e => e.Literal("Open"))
          .StateMachine("Door", "Entry", "Status"));
      }
    }
    """;

  private const string MachineSource = """
    using TimeWarp.Ramani;
    enum Status { Open }
    static class Door
    {
      static StateMachineDefinition Definition() => Machine.Named<Status, object>("Door")
        .Initial(Status.Open).State(Status.Open).Done().Build();
    }
    """;

  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnifiedModels_Given_>();

  private static CSharpCompilation Compile(string root, params string[] sources) =>
    SourceCompilation.FromSource(root, "root.cs").AddSyntaxTrees(sources.Select((text, index) =>
      CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview), $"slice{index}.cs")));

  public static async Task MixedCompilation_Should_KeepFragmentsSeparateAndDrawProjectedViews()
  {
    CSharpCompilation cSharpCompilation = Compile(Root, Slice, MachineSource);
    RamaniModelReader.Read(cSharpCompilation.GetSemanticModel(cSharpCompilation.SyntaxTrees.Single(syntaxTree => syntaxTree.FilePath == "root.cs"))).ShouldBeEmpty();
    StateMachineReading stateMachineReading = RamaniModelReader.Read(cSharpCompilation).ShouldHaveSingleItem().ShouldBeOfType<StateMachineReading>();
    UnifiedCompilationReading unifiedCompilationReading = RamaniModelReader.ReadUnified(cSharpCompilation, MachineLinkResolution.Required);
    unifiedCompilationReading.Fragments.ShouldHaveSingleItem().RamaniSourceSpan.ShouldBe(stateMachineReading.RamaniSourceSpan);
    UnifiedModelReading unifiedModelReading = unifiedCompilationReading.Models.ShouldHaveSingleItem();
    unifiedModelReading.Diagnostics.Where(ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error).ShouldBeEmpty();
    unifiedModelReading.Name.ShouldBe("Books");
    unifiedModelReading.Packages.Single().Name.ShouldBe("Ledger");
    unifiedModelReading.Elements.Single(unifiedModelElement => unifiedModelElement.Name == "Entry").Owner.ShouldBe("Ledger");
    unifiedModelReading.Elements.ShouldAllBe(unifiedModelElement => unifiedModelElement.RamaniSourceSpan.FilePath == "slice0.cs");
    unifiedModelReading.Links.ShouldContain(modelLink => modelLink.Source == "Door" && modelLink.Target == "Entry");
    unifiedModelReading.Views.ShouldAllBe(modelViewReading => modelViewReading.RamaniModelKind == RamaniModelKind.Model && modelViewReading.CanRender);
    string svg = unifiedModelReading.Views[0].Render().Svg;
    svg.ShouldContain("Entry");
    svg.ShouldNotContain("Hidden");
    unifiedModelReading.Views[1].Render().Svg.ShouldContain("Open");
    await Task.CompletedTask;
  }

  public static async Task MissingContribution_Should_KeepDisabledViews()
  {
    UnifiedModelReading unifiedModelReading = RamaniModelReader.ReadUnified(Compile(Root)).Models.Single();
    unifiedModelReading.Diagnostics.ShouldContain(ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR010");
    unifiedModelReading.Views.Count.ShouldBe(2);
    unifiedModelReading.Views.ShouldAllBe(modelViewReading => !modelViewReading.CanRender);
    Should.Throw<InvalidOperationException>(() => unifiedModelReading.Views[0].Render());
    await Task.CompletedTask;
  }

  public static async Task MissingMachine_Should_DisableOnlyItsView()
  {
    CSharpCompilation cSharpCompilation = Compile(Root, Slice);
    foreach (MachineLinkResolution machineLinkResolution in Enum.GetValues<MachineLinkResolution>())
    {
      UnifiedModelReading unifiedModelReading = (machineLinkResolution == MachineLinkResolution.Partial
        ? RamaniModelReader.ReadUnified(cSharpCompilation) : RamaniModelReader.ReadUnified(cSharpCompilation, machineLinkResolution)).Models.Single();
      unifiedModelReading.Diagnostics.ShouldHaveSingleItem().Id.ShouldBe(machineLinkResolution == MachineLinkResolution.Partial ? "RMR012" : "RMR013");
      unifiedModelReading.HasErrors.ShouldBe(machineLinkResolution == MachineLinkResolution.Required);
      unifiedModelReading.Views[0].Render().Svg.ShouldContain("Entry");
      unifiedModelReading.Views[1].CanRender.ShouldBeFalse();
    }

    await Task.CompletedTask;
  }

  public static async Task StateMismatch_Should_FailInBothModes()
  {
    CSharpCompilation cSharpCompilation = Compile(Root, Slice.Replace("Open", "Closed", StringComparison.Ordinal), MachineSource);
    foreach (MachineLinkResolution machineLinkResolution in Enum.GetValues<MachineLinkResolution>())
    {
      UnifiedModelReading unifiedModelReading = RamaniModelReader.ReadUnified(cSharpCompilation, machineLinkResolution).Models.Single();
      unifiedModelReading.Diagnostics.ShouldContain(ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR014" && ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
      unifiedModelReading.Views[1].CanRender.ShouldBeFalse();
    }

    await Task.CompletedTask;
  }

  public static async Task InvalidContributions_Should_FailWithoutPublishingNestedModels()
  {
    foreach (CSharpCompilation cSharpCompilation in new[]
    {
      Compile(Root.Replace(".Compose(Slice.Add)", ".Compose(Slice.Add).Compose(Slice.Add)", StringComparison.Ordinal), Slice),
      Compile(Root, Slice.Replace("return model", "return model.Compose(Add)", StringComparison.Ordinal)),
      Compile(Root, Slice.Replace("return model", "Model.Named(\"Nested\").Build(); return model", StringComparison.Ordinal)),
      Compile(Root.Replace("Slice.Add", "m => m", StringComparison.Ordinal))
    })
    {
      UnifiedModelReading unifiedModelReading = RamaniModelReader.ReadUnified(cSharpCompilation).Models.ShouldHaveSingleItem();
      unifiedModelReading.Diagnostics.ShouldContain(ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR011");
      unifiedModelReading.Views.ShouldAllBe(modelViewReading => !modelViewReading.CanRender);
    }

    await Task.CompletedTask;
  }

  public static async Task OrdinaryMethodGroup_Should_StillRequireALambda()
  {
    string source = Root.Replace(".Compose(Slice.Add)", ".Package(\"Ledger\", Configure)", StringComparison.Ordinal)
      .Replace("static ModelDefinition", "static void Configure(ModelPackageBuilder p) {} static ModelDefinition", StringComparison.Ordinal);
    RamaniModelReader.ReadUnified(Compile(source)).Models.Single().Diagnostics.ShouldContain(ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR002");
    await Task.CompletedTask;
  }

  public static async Task ExpressionContribution_Should_DrawPackageUseCaseAndInteraction()
  {
    const string source = """
      using TimeWarp.Ramani.Models;
      static class Store
      {
        static ModelBuilder Add(ModelBuilder m) => m.Package("Sales", p => p
          .Interaction("OrderFlow", i => i.Actor("Buyer").Participant("Sales").Call("Order", "Buyer", "Sales"))
          .UseCase("Purchase").RealizedBy("OrderFlow").Done());
        static ModelDefinition BuildStore() => Model.Named("Store")
          .Actor("Buyer").Compose(Add).Associate("Buyer", "Purchase")
          .View("Packages", ViewKind.Package, v => v.Show("Sales"))
          .View("Cases", ViewKind.UseCase, v => v.Show("Buyer", "Purchase"))
          .View("Flow", ViewKind.Interaction, v => v.ShowPackage("Sales")).Build();
      }
      """;
    UnifiedModelReading unifiedModelReading = RamaniModelReader.ReadUnified(Compile(source)).Models.Single();
    unifiedModelReading.Diagnostics.ShouldBeEmpty();
    unifiedModelReading.Views[0].Render().Svg.ShouldContain("Sales");
    unifiedModelReading.Views[1].Render().Svg.ShouldContain("Purchase");
    unifiedModelReading.Views[2].Render().Svg.ShouldContain("Buyer");
    await Task.CompletedTask;
  }

  public static async Task DuplicateClass_Should_DisableEveryView()
  {
    string source = Slice.Replace("Hidden", "Entry", StringComparison.Ordinal);
    UnifiedModelReading unifiedModelReading = RamaniModelReader.ReadUnified(Compile(Root, source)).Models.Single();
    unifiedModelReading.Diagnostics.ShouldContain(ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "UM002");
    unifiedModelReading.Views.Count.ShouldBe(2);
    unifiedModelReading.Views.ShouldAllBe(modelViewReading => !modelViewReading.CanRender);
    await Task.CompletedTask;
  }
}
