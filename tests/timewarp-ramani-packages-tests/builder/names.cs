#region Purpose
// The builder refuses a package name that is not an identifier, and a name declared twice.
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Builder")]
public class Names_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Names_Given_>();

  public static async Task NameWithSpace_Should_Throw()
  {
    ArgumentException argumentException = Should.Throw<ArgumentException>(static () => PackageModel.Named("m").Package("App Domain"));

    argumentException.Message.ShouldContain("not an identifier");
    Should.Throw<ArgumentException>(static () => PackageModel.Named("m").Package("1st"));
    Should.Throw<ArgumentException>(static () => PackageModel.Named("m").Package("a-b"));
    Should.Throw<ArgumentException>(static () => PackageModel.Named(string.Empty));
    Should.Throw<ArgumentException>(static () => PackageModel.Named("m").Package("A").BoundTo("App. Domain"));
    await Task.CompletedTask;
  }

  public static async Task NameDeclaredTwice_Should_Throw()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => PackageModel.Named("m").Package("Domain").Done().Package("Domain")
    );

    invalidOperationException.Message.ShouldContain("'Domain' is already declared");
    Should.Throw<InvalidOperationException>(static () => PackageModel.Named("m").Package("A").In("P").In("Q"));
    Should.Throw<InvalidOperationException>(static () => PackageModel.Named("m").Package("A").BoundTo("A").BoundTo("B"));
    Should.Throw<InvalidOperationException>(static () => PackageModel.Named("m").IsolateChildren("Features").IsolateChildren("Features"));
    await Task.CompletedTask;
  }
}
