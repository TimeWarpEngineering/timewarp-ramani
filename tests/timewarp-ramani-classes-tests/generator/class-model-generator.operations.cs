#region Purpose
// Driver coverage for operations: the emitted signature and guard, and the operation diagnostics.
#endregion
#region Design
// The counter model has a guarded operation with a parameter, an unguarded one written in the nested
// form, and a void one with a collection parameter. Tally is a class in the outer nested form whose
// unguarded Bump() has a precondition, so it only forwards. Its hand-written NameCore bodies are a second
// source, as an author would write them. The checks are compiled with the model and invoked, so the
// guard is shown to name the failing precondition and the failing postcondition end to end.
// Step returns Counter with multiplicity 1..1, so its postcondition sees the returned record, not this.
// CM012 is generator only. Each failing input reads a member the model does not declare, one of them
// past the 1..1 role Maker.
//
// Model:
// A Widget with an attribute, an invariant and a role to a Gadget, and one operation Spin whose body
// is completed by the calls in operationCalls.
#endregion

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGeneratorOperations_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGeneratorOperations_Given_>();

  private const string CounterModel = """
    using TimeWarp.Ramani.Classes.Uml;

    namespace Probe;

    public static class CounterModel
    {
      public static ClassModelDefinition Define() =>
        ClassModel.Named("counter")
          .Enumeration("Mode", static mode => mode.Literal("Up").Literal("Down"))
          .Class("Counter", static counter => counter
            .Attribute("Value", "int")
            .Attribute("Limit", "int")
            .Operation<Counter>("Grow", static grow => grow
              .Parameter("by", "int")
              .Returns("Counter")
              .Pre("BelowLimit", static c => c.Value < c.Limit)
              .Post("Grew", static (before, after) => after.Value > before.Value)
              .Guarded())
            .Operation<Counter>("Step", static step => step
              .Returns("Counter", "1..1")
              .Post("Stepped", static (before, after) => after.Value == before.Value + 1)
              .Guarded())
            .Operation<Counter>("Describe").Returns("string").Done()
            .Operation<Counter>("Reset", static reset => reset.Parameter("modes", "Mode", "0..*")))
          .Class("Tally")
            .Attribute("Count", "int")
            .Operation<Tally>("Bump").Returns("int").Pre("Small", static t => t.Count < 10).Done()
            .Done()
          .Build();
    }

    public static class Checks
    {
      public static int Grow() => new Counter { Value = 1, Limit = 5 }.Grow(2).Value;

      public static int Step() => new Counter { Value = 1, Limit = 5 }.Step().Value;

      public static int BelowLimit()
      {
        try
        {
          new Counter { Value = 5, Limit = 5 }.Grow(1);
          return 0;
        }
        catch (ContractViolationException violation) when (violation.ConditionName == "BelowLimit" && violation.ConditionKind == ConditionKind.Precondition)
        {
          return 1;
        }
      }

      public static int Grew()
      {
        try
        {
          new Counter { Value = 1, Limit = 5 }.Grow(-1);
          return 0;
        }
        catch (ContractViolationException violation) when (violation.ConditionName == "Grew" && violation.ConditionKind == ConditionKind.Postcondition)
        {
          return 1;
        }
      }

      public static int Definition() => CounterModel.Define().Classes[0].Operations.Count;
    }
    """;

  private const string CounterBodies = """
    using System.Collections.Generic;

    namespace Probe;

    public partial record Counter
    {
      private partial Counter GrowCore(int by) => this with { Value = Value + by };

      private partial Counter StepCore() => this with { Value = Value + 1 };

      private partial string DescribeCore() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

      private partial void ResetCore(IReadOnlyList<Mode> modes)
      {
      }
    }

    public partial record Tally
    {
      private partial int BumpCore() => Count + 1;
    }
    """;

  public static async Task CounterModel_Should_EmitTheSignaturesAndTheGuard()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(CounterModel, "", CounterBodies);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("public Counter Grow(int by)\n  {");
    source.ShouldContain("global::TimeWarp.Ramani.Classes.ContractGuard.Require(((global::System.Func<Counter, bool>)(static c => c.Value < c.Limit))(this), \"Counter\", \"Grow\", \"BelowLimit\");");
    source.ShouldContain("Counter ramaniResult = GrowCore(by);");
    source.ShouldContain("(this, ramaniResult), \"Counter\", \"Grow\", \"Grew\");");
    source.ShouldContain("private partial Counter GrowCore(int by);");
    source.ShouldContain("Counter ramaniResult = StepCore();");
    source.ShouldContain("(this, ramaniResult), \"Counter\", \"Step\", \"Stepped\");");
    source.ShouldContain("public string Describe() => DescribeCore();");
    source.ShouldContain("public void Reset(global::System.Collections.Generic.IReadOnlyList<Mode> modes) => ResetCore(modes);");
    source.ShouldContain("private partial void ResetCore(global::System.Collections.Generic.IReadOnlyList<Mode> modes);");
    source.ShouldContain("public int Bump() => BumpCore();");
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task GuardedOperation_Should_ResolveImportsAndModelConstants()
  {
    const string Source = """
      using System.Globalization;
      using static System.Math;
      namespace Probe;

      public static class Model
      {
        public const int Minimum = 1;

        public static void Define() =>
          ClassModel.Named("limits")
            .Class("Meter", static meter => meter
              .Attribute("Count", "int")
              .Operation<Meter>("Check", static check => check
                .Pre("Enough", static m => m.Count >= Abs(Minimum))
                .Post("Culture", static (before, after) => CultureInfo.CurrentCulture != null)
                .Guarded()))
            .Build();
      }

      public partial record Meter
      {
        private partial void CheckCore() { }
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("global::System.Math.Abs(global::Probe.Model.Minimum)");
    source.ShouldContain("global::System.Globalization.CultureInfo.CurrentCulture");
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).ShouldBeEmpty();

    ClassModelGeneratorRun inaccessibleClassModelGeneratorRun = ClassModelGeneratorDriver.Run(Source.Replace("public const", "private const", StringComparison.Ordinal));
    inaccessibleClassModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    inaccessibleClassModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task GuardedOperation_Should_ReportAnExtensionOutsideTheGeneratedImports()
  {
    const string Source = """
      using Helpers;

      namespace Helpers
      {
        public static class Rules
        {
          public static bool Allowed(this int value) => value > 0;
        }
      }

      public static class Model
      {
        public static void Define() =>
          ClassModel.Named("checks")
            .Class("Meter", static meter => meter.Operation<Meter>("Check", static check => check
              .Pre("Allowed", static m => 1.Allowed())
              .Guarded()))
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task GuardedOperation_Should_NameTheFailingCondition()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(CounterModel, "", CounterBodies);

    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe.Checks", "Grow").ShouldBe(3);
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe.Checks", "BelowLimit").ShouldBe(1);
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe.Checks", "Grew").ShouldBe(1);
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe.Checks", "Step").ShouldBe(2);
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe.Checks", "Definition").ShouldBe(4);
    await Task.CompletedTask;
  }

  public static async Task UndeclaredMember_Should_ReportCm012AndEmitNothing()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run
    (
      Model(".Pre(\"Ready\", static w => w.IsReady)")
    );

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM012"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("precondition 'Ready' of 'Widget.Spin' reads 'w.IsReady', and 'Widget' declares no attribute, role or operation 'IsReady'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UndeclaredMemberThroughARole_Should_ReportCm012()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run
    (
      Model(".Post(\"Kept\", static (before, after) => after.Owner.Label == before.Owner.Name)")
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM012"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("postcondition 'Kept' of 'Widget.Spin' reads 'after.Owner.Label', and 'Gadget' declares no attribute, role or operation 'Label'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UndeclaredMemberThroughAOneToOneRole_Should_ReportCm012()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Pre(\"Made\", static w => w.Maker.Label.Length > 0)"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM012"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("precondition 'Made' of 'Widget.Spin' reads 'w.Maker.Label', and 'Gadget' declares no attribute, role or operation 'Label'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task InvariantName_Should_ReportCm012()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Pre(\"Ready\", static w => w.Positive)"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM012"]);
    await Task.CompletedTask;
  }

  public static async Task DeclaredMembers_Should_Emit()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run
    (
      Model(".Pre(\"Ready\", static w => w.Size > 0 && w.Owner.Name.Length > 0 && w.Parts.Count == 0 && w.Spin is not null)"),
      "",
      "namespace Probe; public partial record Widget { private partial void SpinCore() { } }"
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    await Task.CompletedTask;
  }

  public static async Task NestedLambdaShadowingTheParameter_Should_NotBeChecked()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run
    (
      Model(".Pre(\"Ready\", static w => w.Parts.All(static w => w.Name.Length > 0))"),
      "",
      "namespace Probe; public partial record Widget { private partial void SpinCore() { } }"
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DuplicateOperation_Should_ReportCm008()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Guarded()).Operation<Widget>(\"Spin\", static spin => spin.Guarded()"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM008"]);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task OperationNamedLikeAnAttribute_Should_ReportCm008()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Guarded()).Operation<Widget>(\"Size\", static size => size.Guarded()"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM008"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("operation 'Widget.Size' reuses the name of a member of 'Widget'");
    await Task.CompletedTask;
  }

  public static async Task OperationNamedLikeACoreMethod_Should_ReportCm008()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Guarded()).Operation<Widget>(\"SpinCore\", static core => core.Guarded()"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM008"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("operation 'Widget.Spin' is implemented by 'SpinCore', which is a member of 'Widget'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UnknownParameterType_Should_ReportCm009()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Parameter(\"part\", \"Sprocket\").Returns(\"Kilograms\")"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM009", "CM009"]);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CapturingLambda_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Pre(\"Ready\", w => w.Size > 0)"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("must be static");
    await Task.CompletedTask;
  }

  public static async Task MethodGroupPredicate_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Model(".Pre(\"Ready\", Rules.Ready)"));

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("must be an inline lambda");
    await Task.CompletedTask;
  }

  public static async Task RecordOfAnotherClass_Should_ReportCm010()
  {
    const string Source = """
      public static class WrongRecord
      {
        public static void Define() =>
          ClassModel.Named("wrong")
            .Class("Gadget").Done()
            .Class("Widget", static widget => widget.Operation<Gadget>("Twist", static _ => { }))
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("Operation<Gadget> on class 'Widget' must name that class's record, Operation<Widget>");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  private static string Model(string operationCalls) =>
    """
    namespace Probe;

    public static class Rules
    {
      public static bool Ready(Widget widget) => widget.Size > 0;
    }

    public static class WidgetModel
    {
      public static ClassModelDefinition Define() =>
        ClassModel.Named("widgets")
          .Class("Gadget", static gadget => gadget.Attribute("Name", "string"))
          .Class("Widget", static widget => widget
            .Attribute("Size", "int")
            .Invariant("Positive", "Size > 0")
            .Operation<Widget>("Spin", static spin => spin
    """ + operationCalls + """
    ))
          .Association("Widget", "Owner", "1", "Gadget", "Widgets", "0..*")
          .Association("Widget", "Parts", "0..*", "Gadget", "Assembly", "0..1")
          .Association("Widget", "Maker", "1..1", "Gadget", "Made", "0..*")
          .Build();
    }
    """;
}
