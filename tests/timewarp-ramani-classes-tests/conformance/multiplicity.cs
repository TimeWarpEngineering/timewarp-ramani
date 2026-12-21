#region Purpose
// Failing inputs for multiplicity well-formedness (CM001).
#endregion

#region Design
// StarDotOne:
// One chain per type, so the generator diagnoses each input instead of reporting CM011.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class Multiplicity_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Multiplicity_Given_>();

  public static async Task StarDotOne_Should_FailCm001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => StarDotOne.Define());

    invalidOperationException.Message.ShouldContain("CM001");
    await Task.CompletedTask;
  }

  public static async Task LowerAboveUpper_Should_FailCm001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => LowerAboveUpper.Define());

    invalidOperationException.Message.ShouldContain("CM001");
    await Task.CompletedTask;
  }

  public static async Task Word_Should_FailCm001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => Word.Define());

    invalidOperationException.Message.ShouldContain("CM001");
    await Task.CompletedTask;
  }

  private static class StarDotOne
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Holder", static holderClassBuilder => holderClassBuilder.Attribute("Value", "int", "*..1"))
        .Build();
  }

  private static class LowerAboveUpper
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Holder", static holderClassBuilder => holderClassBuilder.Attribute("Value", "int", "2..1"))
        .Build();
  }

  private static class Word
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Association("Holder", "Value", "many", "Holder", "Other", "1")
        .Class("Holder").Done()
        .Build();
  }
}
