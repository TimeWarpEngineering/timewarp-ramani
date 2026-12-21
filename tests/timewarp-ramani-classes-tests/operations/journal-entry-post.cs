#region Purpose
// JournalEntry.Post() on the task 003 object-model fixtures: the guard passes, or names the condition.
#endregion
#region Design
// The fixtures are LedgerObjects, materialized into the generated records, so the contract runs on the
// same object graphs the conformance tests use. Balanced posts in an open period and both
// postconditions hold. Unbalanced fails Balanced, ClosedPeriod fails PeriodOpen, and a posted entry
// fails Draft. The definition's conditions are evaluated directly too, so the compiled delegates and
// the pasted lambdas are shown to agree.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;
using TimeWarp.Ramani.Classes.Examples;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Operations")]
public class JournalEntryPost_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<JournalEntryPost_Given_>();

  public static async Task BalancedEntryInAnOpenPeriod_Should_PostAndMoveTheBalances()
  {
    JournalEntry draftJournalEntry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");

    JournalEntry postedJournalEntry = draftJournalEntry.Post();

    postedJournalEntry.Status.ShouldBe(EntryStatus.Posted);
    draftJournalEntry.Status.ShouldBe(EntryStatus.Draft);
    postedJournalEntry.Lines[0].Account.ShouldBeOfType<AssetAccount>().Balance.ShouldBe(100m);
    postedJournalEntry.Lines[1].Account.ShouldBeOfType<LiabilityAccount>().Balance.ShouldBe(-100m);
    postedJournalEntry.Violations().ShouldBeEmpty();
    foreach (OperationCondition operationCondition in PostOperation().Postconditions)
    {
      operationCondition.Holds(draftJournalEntry, postedJournalEntry).ShouldBeTrue(operationCondition.Name);
    }

    await Task.CompletedTask;
  }

  public static async Task UnbalancedEntry_Should_FailBalanced()
  {
    JournalEntry journalEntry = LedgerObjects.Unbalanced().Materialize<JournalEntry>("je-2");

    ContractViolationException violationContractViolationException = Should.Throw<ContractViolationException>(() => journalEntry.Post());

    violationContractViolationException.ConditionName.ShouldBe("Balanced");
    violationContractViolationException.ConditionKind.ShouldBe(ConditionKind.Precondition);
    violationContractViolationException.ClassName.ShouldBe("JournalEntry");
    violationContractViolationException.OperationName.ShouldBe("Post");
    violationContractViolationException.Message.ShouldBe("JournalEntry.Post: precondition 'Balanced' does not hold.");
    await Task.CompletedTask;
  }

  public static async Task ClosedPeriod_Should_FailPeriodOpen()
  {
    ObjectModelDefinition closedObjectModelDefinition = LedgerObjects.ClosedPeriod();
    JournalEntry journalEntry = closedObjectModelDefinition.Materialize<JournalEntry>("je-3");

    closedObjectModelDefinition.Diagnostics.ShouldBeEmpty();
    ContractViolationException violationContractViolationException = Should.Throw<ContractViolationException>(() => journalEntry.Post());

    violationContractViolationException.ConditionName.ShouldBe("PeriodOpen");
    violationContractViolationException.ConditionKind.ShouldBe(ConditionKind.Precondition);
    await Task.CompletedTask;
  }

  public static async Task PostedEntry_Should_FailDraft()
  {
    JournalEntry postedJournalEntry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1").Post();

    Should.Throw<ContractViolationException>(() => postedJournalEntry.Post()).ConditionName.ShouldBe("Draft");
    await Task.CompletedTask;
  }

  public static async Task DefinitionConditions_Should_AgreeWithTheGuard()
  {
    ModelOperation postModelOperation = PostOperation();
    JournalEntry balancedJournalEntry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");
    JournalEntry unbalancedJournalEntry = LedgerObjects.Unbalanced().Materialize<JournalEntry>("je-2");
    JournalEntry closedJournalEntry = LedgerObjects.ClosedPeriod().Materialize<JournalEntry>("je-3");

    postModelOperation.IsGuarded.ShouldBeTrue();
    postModelOperation.IsConstrained.ShouldBeTrue();
    postModelOperation.ReturnTypeName.ShouldBe("JournalEntry");
    postModelOperation.Parameters.ShouldBeEmpty();
    postModelOperation.Preconditions.Select(static operationCondition => operationCondition.Name).ShouldBe(["Balanced", "PeriodOpen", "Draft"]);
    postModelOperation.Postconditions.Select(static operationCondition => operationCondition.Name).ShouldBe(["BalancesMoved", "Immutable"]);
    postModelOperation.Preconditions.ShouldAllBe(operationCondition => operationCondition.Holds(balancedJournalEntry));
    Unmet(postModelOperation, unbalancedJournalEntry).ShouldBe(["Balanced"]);
    Unmet(postModelOperation, closedJournalEntry).ShouldBe(["PeriodOpen"]);
    postModelOperation.Postconditions.Single(static operationCondition => operationCondition.Name == "Immutable").Holds(balancedJournalEntry, balancedJournalEntry).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task ConditionOnAnotherRecord_Should_Throw()
  {
    OperationCondition balancedOperationCondition = PostOperation().Preconditions[0];
    Money money = new() { Amount = 1m, Currency = "EUR" };

    Should.Throw<ArgumentException>(() => balancedOperationCondition.Holds(money)).Message.ShouldContain("not a 'JournalEntry' record");
    await Task.CompletedTask;
  }

  private static ModelOperation PostOperation() =>
    LedgerModel.Definition().Classes.Single(static modelClass => modelClass.Name == "JournalEntry").Operations.ShouldHaveSingleItem();

  private static string[] Unmet(ModelOperation modelOperation, JournalEntry journalEntry) =>
    [.. modelOperation.Preconditions.Where(operationCondition => !operationCondition.Holds(journalEntry)).Select(static operationCondition => operationCondition.Name)];
}
