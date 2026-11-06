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
    JournalEntry draft = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");

    JournalEntry posted = draft.Post();

    posted.Status.ShouldBe(EntryStatus.Posted);
    draft.Status.ShouldBe(EntryStatus.Draft);
    posted.Lines[0].Account.ShouldBeOfType<AssetAccount>().Balance.ShouldBe(100m);
    posted.Lines[1].Account.ShouldBeOfType<LiabilityAccount>().Balance.ShouldBe(-100m);
    posted.Violations().ShouldBeEmpty();
    foreach (OperationCondition condition in PostOperation().Postconditions)
    {
      condition.Holds(draft, posted).ShouldBeTrue(condition.Name);
    }

    await Task.CompletedTask;
  }

  public static async Task UnbalancedEntry_Should_FailBalanced()
  {
    JournalEntry entry = LedgerObjects.Unbalanced().Materialize<JournalEntry>("je-2");

    ContractViolationException violation = Should.Throw<ContractViolationException>(() => entry.Post());

    violation.ConditionName.ShouldBe("Balanced");
    violation.Kind.ShouldBe(ConditionKind.Precondition);
    violation.ClassName.ShouldBe("JournalEntry");
    violation.OperationName.ShouldBe("Post");
    violation.Message.ShouldBe("JournalEntry.Post: precondition 'Balanced' does not hold.");
    await Task.CompletedTask;
  }

  public static async Task ClosedPeriod_Should_FailPeriodOpen()
  {
    ObjectModelDefinition closed = LedgerObjects.ClosedPeriod();
    JournalEntry entry = closed.Materialize<JournalEntry>("je-3");

    closed.Diagnostics.ShouldBeEmpty();
    ContractViolationException violation = Should.Throw<ContractViolationException>(() => entry.Post());

    violation.ConditionName.ShouldBe("PeriodOpen");
    violation.Kind.ShouldBe(ConditionKind.Precondition);
    await Task.CompletedTask;
  }

  public static async Task PostedEntry_Should_FailDraft()
  {
    JournalEntry posted = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1").Post();

    Should.Throw<ContractViolationException>(() => posted.Post()).ConditionName.ShouldBe("Draft");
    await Task.CompletedTask;
  }

  public static async Task DefinitionConditions_Should_AgreeWithTheGuard()
  {
    ModelOperation post = PostOperation();
    JournalEntry balanced = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");
    JournalEntry unbalanced = LedgerObjects.Unbalanced().Materialize<JournalEntry>("je-2");
    JournalEntry closed = LedgerObjects.ClosedPeriod().Materialize<JournalEntry>("je-3");

    post.IsGuarded.ShouldBeTrue();
    post.IsConstrained.ShouldBeTrue();
    post.ReturnTypeName.ShouldBe("JournalEntry");
    post.Parameters.ShouldBeEmpty();
    post.Preconditions.Select(static condition => condition.Name).ShouldBe(["Balanced", "PeriodOpen", "Draft"]);
    post.Postconditions.Select(static condition => condition.Name).ShouldBe(["BalancesMoved", "Immutable"]);
    post.Preconditions.ShouldAllBe(condition => condition.Holds(balanced));
    Unmet(post, unbalanced).ShouldBe(["Balanced"]);
    Unmet(post, closed).ShouldBe(["PeriodOpen"]);
    post.Postconditions.Single(static condition => condition.Name == "Immutable").Holds(balanced, balanced).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task ConditionOnAnotherRecord_Should_Throw()
  {
    OperationCondition balanced = PostOperation().Preconditions[0];
    Money money = new() { Amount = 1m, Currency = "EUR" };

    Should.Throw<ArgumentException>(() => balanced.Holds(money)).Message.ShouldContain("not a 'JournalEntry' record");
    await Task.CompletedTask;
  }

  private static ModelOperation PostOperation() =>
    LedgerModel.Definition().Classes.Single(static modelClass => modelClass.Name == "JournalEntry").Operations.ShouldHaveSingleItem();

  private static string[] Unmet(ModelOperation operation, JournalEntry entry) =>
    [.. operation.Preconditions.Where(condition => !condition.Holds(entry)).Select(static condition => condition.Name)];
}
