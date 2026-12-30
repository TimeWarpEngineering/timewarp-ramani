#region Purpose
// Exercise the financial model contract across contributions and all five drawing inputs.
#endregion

namespace TimeWarp.Ramani.Models.Tests;

[TestTag("Model")]
public class UnifiedModel_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnifiedModel_Given_>();

  public static async Task WorkedExample_Should_ResolveNavigationAndAttributeClosure()
  {
    ModelDefinition modelDefinition = FinancialModel.Definition();
    modelDefinition.ClassModelDefinition.RecordEmission.ShouldBe(Classes.RecordEmission.Off);
    modelDefinition.Elements.Single(modelElement => modelElement.Name == "Currency").Owner.ShouldBeNull();
    modelDefinition.PackageModelDefinition.Dependencies.Single().Client.ShouldBe("Ledger");
    modelDefinition.UseCaseModelDefinition.Associations.Single().Actor.ShouldBe("Bookkeeper");
    modelDefinition.Links.Single(modelLink => modelLink.Member == "Ledger").TargetElementKind.ShouldBe(ElementKind.Package);
    modelDefinition.Links.Single(modelLink => modelLink.Source == "PostJournalEntry").Target.ShouldBe("RecordAndPostEvent");
    modelDefinition.Diagnostics.Single(modelDiagnostic => modelDiagnostic.Id == "UM010").Message.ShouldContain("ReaEvents");
    Classes.ClassModelDefinition classModelDefinition = modelDefinition.Views[0].ClassModelDefinition!;
    classModelDefinition.Enumerations.Select(modelEnumeration => modelEnumeration.Name).ShouldBe(["EntryState", "Currency", "Side"]);
    classModelDefinition.Associations.Count.ShouldBe(1);
    classModelDefinition.Classes.Count.ShouldBe(3);
    modelDefinition.Views[1].LinkedMachines().ShouldBeEmpty();
    Should.Throw<InvalidOperationException>(() => modelDefinition.CheckLinkedMachines()).Message.ShouldContain("UM012");
    StateMachineBuilder<EntryState, object> stateMachineBuilder = Machine.Named<EntryState, object>("JournalEntryMachine")
      .Initial(EntryState.Draft).State(EntryState.Draft).Done();
    Should.Throw<InvalidOperationException>(() => modelDefinition.CheckLinkedMachines(stateMachineBuilder.Build())).Message.ShouldContain("UM012");
    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.State(EntryState.Reversed).Done().State(EntryState.Posted).Done().Build();
    modelDefinition.CheckLinkedMachines(stateMachineDefinition);
    modelDefinition.Views[1].LinkedMachines(stateMachineDefinition).Single().ShouldBeSameAs(stateMachineDefinition);
    await Task.CompletedTask;
  }

  public static async Task UnfinishedUseCase_Should_RequireDoneBeforePublishingLinks()
  {
    ModelBuilder modelBuilder = Model.Named("Books").Package("Reports", static modelPackageBuilder =>
      modelPackageBuilder.UseCase("Print").RealizedBy("Generate").RealizedByPackage("Reports"));
    Reject("Use case 'Print' requires Done()", modelBuilder);
    await Task.CompletedTask;
  }

  public abstract class LedgerProfile : Classes.Profile
  {
    [Classes.Extends(Classes.Metaclass.Class)]
    public sealed record Audited : Classes.Stereotype;
  }

  public static async Task AppliedProfile_Should_AllowClassStereotype()
  {
    ModelDefinition modelDefinition = Model.Named("Books").ApplyProfile<LedgerProfile>()
      .Package("Ledger", static modelPackageBuilder => modelPackageBuilder.Class("Entry",
        static classBuilder => classBuilder.Apply(new LedgerProfile.Audited())))
      .Build();
    modelDefinition.ClassModelDefinition.Classes.Single().Stereotypes.Count.ShouldBe(1);
    await Task.CompletedTask;
  }

  private enum EntryState { Draft, Posted, Reversed }

  public static async Task Views_Should_OmitHiddenEnds()
  {
    ModelDefinition modelDefinition = Model.Named("Books").Compose(LedgerModels.Contribute)
      .Enumeration("Currency", static enumerationBuilder => enumerationBuilder.Literal("USD"))
      .Package("Reports", static modelPackageBuilder => modelPackageBuilder.UseCase("Print").In("Books").RealizedByPackage("Ledger").Done())
      .Actor("Bookkeeper").Actor("Reader").Subject("Books").Associate("Reader", "Print")
      .View("Ledger", ViewKind.Class, static viewBuilder => viewBuilder.ShowPackage("Ledger"))
      .View("Small", ViewKind.Class, static viewBuilder => viewBuilder.Show("JournalEntry").HideEnumerations())
      .View("Packages", ViewKind.Package, static viewBuilder => viewBuilder.Show("Ledger"))
      .View("Cases", ViewKind.UseCase, static viewBuilder => viewBuilder.ShowPackage("Reports"))
      .View("Sequence", ViewKind.Interaction, static viewBuilder => viewBuilder.ShowPackage("Ledger"))
      .Build();
    modelDefinition.Views[0].ClassModelDefinition!.Associations.ShouldBeEmpty();
    modelDefinition.Views[0].ClassModelDefinition!.Enumerations.Count.ShouldBe(2);
    modelDefinition.Views[1].ClassModelDefinition!.Enumerations.ShouldBeEmpty();
    modelDefinition.Views[2].PackageModelDefinition!.Dependencies.ShouldBeEmpty();
    modelDefinition.Views[3].UseCaseModelDefinition!.Associations.ShouldBeEmpty();
    modelDefinition.Views[3].UseCaseModelDefinition!.UseCases.Single().Subjects.ShouldBeEmpty();
    modelDefinition.Views[4].Interactions.Single().Name.ShouldBe("RecordAndPostEvent");
    await Task.CompletedTask;
  }

  public static async Task Collision_Should_RequirePin()
  {
    Reject("UM008", Model.Named("Books").Compose(LedgerModels.Contribute)
      .Package("Other", static modelPackageBuilder => modelPackageBuilder.Interaction("Read", static interactionBuilder => interactionBuilder.Participant("ChartOfAccounts"))));
    ModelDefinition modelDefinition = Model.Named("Books").Compose(LedgerModels.Contribute)
      .Package("Other", static modelPackageBuilder => modelPackageBuilder
        .Interaction("Read", static interactionBuilder => interactionBuilder.Participant("ChartOfAccounts").AsPackage())
        .Interaction("Write", static interactionBuilder => interactionBuilder.Participant("ChartOfAccounts").AsClass()))
      .Build();
    modelDefinition.Links.Single(modelLink => modelLink.Source == "Read").TargetElementKind.ShouldBe(ElementKind.Package);
    modelDefinition.Links.Single(modelLink => modelLink.Source == "Write").TargetElementKind.ShouldBe(ElementKind.Class);
    await Task.CompletedTask;
  }

  public static async Task StructuralEdges_Should_RequirePermissionInNavigationDirection()
  {
    ModelBuilder modelBuilder = Model.Named("Books")
      .Package("Ledger", static modelPackageBuilder => modelPackageBuilder.Class("Line", static _ => { }))
      .Package("Chart", static modelPackageBuilder => modelPackageBuilder.Class("Account", static _ => { }))
      .Association("Line", "Account", "1", "Account", "Lines", "*", end2: static associationEndBuilder => associationEndBuilder.NonNavigable());
    Reject("UM004", modelBuilder);
    modelBuilder.Import("Ledger", "Chart").Build().Links.Single().Source.ShouldBe("Line");
    Reject("UM004", Model.Named("Types")
      .Package("Client", static modelPackageBuilder => modelPackageBuilder.Class("Order", static classBuilder => classBuilder.Attribute("Status", "StatusCode?")))
      .Package("Service", static modelPackageBuilder => modelPackageBuilder.Enumeration("StatusCode", static enumerationBuilder => enumerationBuilder.Literal("New"))));
    await Task.CompletedTask;
  }

  public static async Task BadDeclarations_Should_IdentifyRule()
  {
    Reject("UM001", Model.Named("Books").Records(Classes.RecordEmission.On));
    Reject("UM002", Model.Named("Books").Package("A", static modelPackageBuilder => modelPackageBuilder.Class("C", static _ => { }))
      .Package("B", static modelPackageBuilder => modelPackageBuilder.Class("C", static _ => { })));
    Reject("UM003", Model.Named("Books").Class("C", static _ => { }));
    Reject("UM005", Model.Named("Books").Package("A", static modelPackageBuilder => modelPackageBuilder.StateMachine("M", "Missing")));
    Reject("UM006", Model.Named("Books").Package("A", static modelPackageBuilder => modelPackageBuilder.Class("C", static _ => { }).StateMachine("M", "C", "Unknown")));
    Reject("UM007", Model.Named("Books").Package("A", static modelPackageBuilder => modelPackageBuilder.UseCase("Read").RealizedBy("Unknown").Done()));
    Reject("UM009", Model.Named("Books").Actor("User").Package("A", static modelPackageBuilder => modelPackageBuilder.Interaction("Read", static interactionBuilder => interactionBuilder.Actor("Other"))));
    Should.Throw<InvalidOperationException>(() => Model.Named("Books").Compose(LedgerModels.Contribute).Compose(LedgerModels.Contribute));
    await Task.CompletedTask;
  }

  public static async Task TypedReceiver_Should_WarnOnlyForMissingOperation()
  {
    ModelDefinition modelDefinition = Model.Named("Books")
      .Package("A", static modelPackageBuilder => modelPackageBuilder.Interaction("Read", static interactionBuilder => interactionBuilder
        .Actor("Reader").Participant("api", "Catalog").Call("Find", "Reader", "api").Signal("Save", "Reader", "api")))
      .Package("B", static modelPackageBuilder => modelPackageBuilder.Class("Catalog", static classBuilder => classBuilder.Operation("Find", static operationSignatureBuilder => operationSignatureBuilder.Returns("string"))))
      .Build();
    modelDefinition.Diagnostics.Single(modelDiagnostic => modelDiagnostic.Id == "UM011").Message.ShouldContain("Save");
    await Task.CompletedTask;
  }

  public static async Task ForeignTypes_Should_CheckOperationsGeneralizationAndMachineLinks()
  {
    ModelBuilder modelBuilder = Model.Named("Inventory")
      .Package("Api", static modelPackageBuilder => modelPackageBuilder
        .Class("Item", static classBuilder => classBuilder.Operation("Save", static operationSignatureBuilder =>
          operationSignatureBuilder.Parameter("value", "Entity").Returns("Status")))
        .StateMachine("Lifecycle", "Entity", "Status"))
      .Package("Domain", static modelPackageBuilder => modelPackageBuilder
        .Class("Entity", static _ => { })
        .Enumeration("Status", static enumerationBuilder => enumerationBuilder.Literal("New")))
      .Generalization("Item", "Entity")
      .View("Api", ViewKind.Class, static viewBuilder => viewBuilder.ShowPackage("Api"));
    Reject("UM004", modelBuilder);
    ModelDefinition modelDefinition = modelBuilder.Depends("Api", "Domain").Build();
    modelDefinition.Links.Count.ShouldBe(5);
    modelDefinition.Views.Single().ClassModelDefinition!.Generalizations.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task PinnedActor_Should_ResolveDespitePackageAndKeepUseCaseRelationships()
  {
    ModelDefinition modelDefinition = Model.Named("Inventory").Actor("Customer").Actor("Buyer").Generalize("Buyer", "Customer")
      .Package("Customer", static modelPackageBuilder => modelPackageBuilder
        .Interaction("Purchase", static interactionBuilder => interactionBuilder.Participant("Customer").AsActor())
        .UseCase("Buy").ExtensionPoint("Discount").Done()
        .UseCase("Pay").Done()
        .UseCase("ApplyCode").Done())
      .Associate("Buyer", "Buy").Include("Buy", "Pay").Extend("ApplyCode", "Buy", "Discount")
      .View("Payment", ViewKind.UseCase, static viewBuilder => viewBuilder.Show("Buy", "Buyer", "Pay"))
      .Build();
    modelDefinition.Links.Single().TargetElementKind.ShouldBe(ElementKind.Actor);
    modelDefinition.Views[0].UseCaseModelDefinition!.Includes.Count.ShouldBe(1);
    modelDefinition.Views[0].UseCaseModelDefinition!.Extends.ShouldBeEmpty();
    modelDefinition.Views[0].UseCaseModelDefinition!.Generalizations.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  private static void Reject(string id, ModelBuilder modelBuilder) =>
    Should.Throw<InvalidOperationException>(() => modelBuilder.Build()).Message.ShouldContain(id);
}

internal static class FinancialModel
{
  internal static ModelDefinition Definition() =>
    Model.Named("TimeWarp.Financial")
      .Compose(LedgerModels.Contribute)
      .Enumeration("Currency", static enumerationBuilder => enumerationBuilder.Literal("USD").Literal("EUR"))
      .Enumeration("Side", static enumerationBuilder => enumerationBuilder.Literal("Debit").Literal("Credit"))
      .Actor("Bookkeeper")
      .Subject("Books")
      .Package("Reporting", static modelPackageBuilder => modelPackageBuilder
        .UseCase("PostJournalEntry").In("Books").RealizedBy("RecordAndPostEvent").Done())
      .Associate("Bookkeeper", "PostJournalEntry")
      .View("Ledger core", ViewKind.Class, static viewBuilder => viewBuilder
        .Show("JournalEntry", "JournalLine", "Account"))
      .View("Journal entry states", ViewKind.StateMachine, static viewBuilder => viewBuilder
        .Show("JournalEntryMachine"))
      .Build();
}

internal static class LedgerModels
{
  internal static ModelBuilder Contribute(ModelBuilder modelBuilder) => modelBuilder
    .Package("Ledger", static modelPackageBuilder => modelPackageBuilder
      .Enumeration("EntryState", static enumerationBuilder => enumerationBuilder
        .Literal("Draft").Literal("Posted").Literal("Reversed"))
      .Class("JournalEntry", static journalEntryClassBuilder => journalEntryClassBuilder
        .Attribute("Date", "DateOnly").Attribute("State", "EntryState"))
      .Class("JournalLine", static journalLineClassBuilder => journalLineClassBuilder
        .Attribute("Currency", "Currency").Attribute("Side", "Side"))
      .StateMachine("JournalEntryMachine", className: "JournalEntry", enumeration: "EntryState")
      .Interaction("RecordAndPostEvent", static interactionBuilder => interactionBuilder
        .Actor("Bookkeeper").Participant("ReaEvents").Participant("Ledger")
        .Call("ApplyPostingRule", "ReaEvents", "Ledger")))
    .Package("ChartOfAccounts", static modelPackageBuilder => modelPackageBuilder
      .Class("ChartOfAccounts", static chartOfAccountsClassBuilder => chartOfAccountsClassBuilder
        .Attribute("Name", "string"))
      .Class("Account", static accountClassBuilder => accountClassBuilder.Attribute("Side", "Side")))
    .Depends("Ledger", "ChartOfAccounts")
    .Association(
      "JournalLine", "Account", "1",
      "Account", "Postings", "0..*",
      end2: static associationEndBuilder => associationEndBuilder.NonNavigable());
}
