#region Purpose
// An argument the static reader cannot evaluate becomes a diagnostic with a span; the reader never throws.
#endregion
#region Design
// `.BoundTo(Ledger())` where Ledger() computes its model in a block is the case the task names: the reader cannot
// follow it without running it, so it skips that one call (RMR001) and reads the rest of the chain. A model name
// that is not a constant stops the chain (RMR002). A lambda that is not a chain on its parameter is RMR005.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class UnreadableArguments_Given_
{
  private const string BlockHelperSource = """
    using TimeWarp.Ramani.Classes;
    using TimeWarp.Ramani.Interactions;

    public static class Flow
    {
      public static ClassModelDefinition Ledger()
      {
        ClassModelBuilder classModelBuilder = ClassModel.Named("ledger");
        return classModelBuilder.Class("JournalEntry").Done().Build();
      }

      public static InteractionDefinition Definition() =>
        Interaction.Named("post")
          .BoundTo(Ledger())
          .Actor("client")
          .Participant("ledger")
          .Call("Post", "client", "ledger")
          .Build();
    }
    """;

  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnreadableArguments_Given_>();

  public static async Task BoundToABlockBodiedHelper_Should_SkipTheCallWithAWarning()
  {
    InteractionReading interactionReading = SourceCompilation.Read(SourceCompilation.FromSource(BlockHelperSource, "flow.cs")).OfType<InteractionReading>().ShouldHaveSingleItem();

    RamaniReadDiagnostic ramaniReadDiagnostic = interactionReading.Diagnostics.ShouldHaveSingleItem();
    ramaniReadDiagnostic.Id.ShouldBe("RMR001");
    ramaniReadDiagnostic.RamaniReadSeverity.ShouldBe(RamaniReadSeverity.Warning);
    ramaniReadDiagnostic.Message.ShouldContain("Ledger()");
    RamaniSourceSpan ramaniSourceSpan = ramaniReadDiagnostic.RamaniSourceSpan.ShouldNotBeNull();
    ramaniSourceSpan.FilePath.ShouldBe("flow.cs");
    ramaniSourceSpan.StartLine.ShouldBe(SourceCompilation.LineOfSource(BlockHelperSource, ".BoundTo(Ledger())"));
    interactionReading.InteractionDefinition.ShouldNotBeNull().ClassModelDefinition.ShouldBeNull();
    interactionReading.Render().Svg.ShouldContain("client");
    await Task.CompletedTask;
  }

  public static async Task BoundToAParameter_Should_SkipTheCallWithAWarning()
  {
    const string source = """
      using TimeWarp.Ramani.Classes;
      using TimeWarp.Ramani.Interactions;

      public static class Flow
      {
        public static InteractionDefinition Definition(ClassModelDefinition model) =>
          Interaction.Named("post").BoundTo(model).Actor("client").Participant("ledger").Call("Post", "client", "ledger").Build();
      }
      """;

    InteractionReading interactionReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<InteractionReading>().ShouldHaveSingleItem();

    interactionReading.Diagnostics.ShouldHaveSingleItem().Id.ShouldBe("RMR001");
    interactionReading.CanRender.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task PackageBoundToANonConstant_Should_SkipTheCallWithAWarning()
  {
    const string source = """
      using TimeWarp.Ramani.Packages;

      public static class Packages
      {
        public static PackageModelDefinition Definition(string prefix) =>
          PackageModel.Named("app")
            .Package("Domain").BoundTo(prefix + ".Domain").Done()
            .Package("Api").BoundTo("App.Api").Done()
            .Depends("Api", "Domain", because: "Domain contracts")
            .Build();
      }
      """;

    PackageModelReading packageModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<PackageModelReading>().ShouldHaveSingleItem();

    packageModelReading.Diagnostics.ShouldHaveSingleItem().Id.ShouldBe("RMR001");
    PackageModelDefinition packageModelDefinition = packageModelReading.PackageModelDefinition.ShouldNotBeNull();
    packageModelDefinition.Dependencies.ShouldHaveSingleItem().Because.ShouldBe("Domain contracts");
    packageModelDefinition.Packages.Single(static package => package.Name == "Api").BoundName.ShouldBe("App.Api");
    packageModelDefinition.Packages.Single(static package => package.Name == "Domain").BoundName.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task NonConstantModelName_Should_StopTheChainWithAnError()
  {
    const string source = """
      using TimeWarp.Ramani.UseCases;

      public static class Model
      {
        public static UseCaseModelDefinition Definition(string name) =>
          UseCaseModel.Named(name).Actor("Clerk").Build();
      }
      """;

    UseCaseModelReading useCaseModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<UseCaseModelReading>().ShouldHaveSingleItem();

    useCaseModelReading.Diagnostics.ShouldHaveSingleItem().Id.ShouldBe("RMR002");
    useCaseModelReading.Name.ShouldBe("name");
    useCaseModelReading.CanRender.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task ConfigureLambdaWithAStatement_Should_ReportRmr005()
  {
    const string source = """
      using TimeWarp.Ramani.Interactions;

      public static class Flow
      {
        public static InteractionDefinition Definition() =>
          Interaction.Named("post")
            .Actor("client")
            .Participant("ledger")
            .Loop("retry", 1, 3, "until done", static loop => { int count = 1; loop.Call("Post", "client", "ledger"); })
            .Build();
      }
      """;

    InteractionReading interactionReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<InteractionReading>().ShouldHaveSingleItem();

    interactionReading.Diagnostics.ShouldContain(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id == "RMR005" && ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
    interactionReading.CanRender.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Read_Should_IgnoreChainsThatAreNotRamaniModels()
  {
    const string source = """
      public sealed class Builder
      {
        public Builder Named(string name) => this;

        public string Build() => "x";
      }

      public static class Other
      {
        public static string Value() => new Builder().Named("x").Build();
      }
      """;

    SourceCompilation.Read(SourceCompilation.FromSource(source)).ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
