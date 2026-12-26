#region Purpose
// Failing inputs for the instance classifier rules: OM001 (a class in the model) and OM002 (concrete).
#endregion
#region Design
// Stray is hand-written so it can claim a class name the generator never emitted for the ledger:
// the enumeration EntrySide. A record from another model (Team) covers a class the ledger lacks.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples;
using TimeWarp.Ramani.Classes.Examples.Roster;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class ClassifierConformance_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassifierConformance_Given_>();

  public static async Task TwoUnknownClassifiers_Should_ReportBothErrorsOnSeparateLines()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(LedgerModel.Definition())
        .Instance<Team>("blues").Done()
        .Instance<Stray>("side").Done()
        .Build()
    );

    string[] lines = invalidOperationException.Message.Split(Environment.NewLine);
    lines.Length.ShouldBe(2);
    lines[0].ShouldContain("'blues'");
    lines[1].ShouldContain("'side'");
    await Task.CompletedTask;
  }

  public static async Task RecordOfAnotherModel_Should_FailOm001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(LedgerModel.Definition())
        .Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder.Slot("Name", "Blues"))
        .Build()
    );

    invalidOperationException.Message.ShouldStartWith("OM001");
    invalidOperationException.Message.ShouldContain("'Team', which is not a class in model 'ledger'");
    await Task.CompletedTask;
  }

  public static async Task EnumerationName_Should_FailOm001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(LedgerModel.Definition()).Instance<Stray>("side").Done().Build()
    );

    invalidOperationException.Message.ShouldStartWith("OM001");
    invalidOperationException.Message.ShouldContain("an enumeration in");
    await Task.CompletedTask;
  }

  public static async Task AbstractClass_Should_FailOm002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(LedgerModel.Definition())
        .Instance<Account>("account", static accountInstanceBuilder => accountInstanceBuilder.Slot("Code", "1000"))
        .Build()
    );

    invalidOperationException.Message.ShouldStartWith("OM002");
    invalidOperationException.Message.ShouldContain("abstract class 'Account'");
    await Task.CompletedTask;
  }

  public static async Task AbstractRecord_Should_RefuseToMaterialize()
  {
    Func<InstanceReader, Account> materialize = Materializer<Account>();

    Should.Throw<InvalidOperationException>(() => materialize(null!)).Message.ShouldContain("abstract");
    await Task.CompletedTask;
  }

  private static Func<InstanceReader, T> Materializer<T>() where T : class, IModelRecord<T> =>
    static instanceReader => T.Materialize(instanceReader);

  private sealed record Stray : IModelRecord<Stray>
  {
    static string IModelRecord<Stray>.ClassName => "EntrySide";

    static Stray IModelRecord<Stray>.Materialize(InstanceReader instanceReader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Stray>.Violations(Stray record) => [];
  }
}
