#region Purpose
// Run the very same fluent expression through the generator and the compiled builder.
#endregion

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelParity_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelParity_Given_>();

  public static async Task InvalidModels_Should_AgreeOnRuleId()
  {
    const string Family = """.Class("Middle").Done().Generalization("Child", "Middle").Generalization("Middle", "Parent")""";
    (string Id, string Chain)[] cases =
    [
      ("CM001", """.Class("Child", c => c.Attribute("Size", "int", "bad"))"""),
      ("CM002", Family + """
        .Class("Parent").Done().Class("Child").Done().Class("Whole").Done()
        .Composition("Whole", "Parents", "*", "Parent", "Owner", "1")
        .Composition("Whole", "Children", "*", "Child", "Container", "1")
        """),
      ("CM003", """.Class("Child").Done().Generalization("Child", "Child")"""),
      ("CM005", """.Class("Child").Done().Generalization("Child", "Unknown")"""),
      ("CM006", Family + """.Class("Child").Done().Class("Parent").Done().Generalization("Child", "Parent")"""),
      ("CM007", Family + """.Class("Parent", p => p.Invariant("Valid", "true")).Class("Child", c => c.Attribute("Valid", "bool"))"""),
      ("CM007", Family + """.Class("Parent", p => p.Operation("Read", o => o.Returns("int"))).Class("Child", c => c.Attribute("Read", "int")).Records(RecordEmission.Off)"""),
      ("CM007", Family + """.Class("Parent", p => p.Invariant("Owner", "true")).Class("Child").Done().Class("Whole").Done().Composition("Whole", "Parts", "*", "Child", "Owner", "1")"""),
      ("CM008", Family + """.Class("Parent", p => p.Attribute("Read", "int")).Class("Child", c => c.Operation<Child>("Read").Done())"""),
      ("CM009", """.Class("Child", c => c.Operation<Child>("Read").Returns("Unknown").Done())"""),
      ("CM010", """.Class("Child", c => c.Operation<Child>("Read").Returns("int"))"""),
      ("CM013", """.ApplyProfile<Domain>().Class("Child", c => c.Apply(new Domain.Entity()).Apply(new Domain.Lookup()))"""),
      ("CM014", """.ApplyProfile<Domain>().Class("Child").Done()"""),
      ("CM016", """.Class("Child", c => c.Apply(new Domain.Entity()))"""),
      ("CM018", """.Class("Child", c => c.Operation("Read", o => o.Returns("int")))"""),
    ];

    foreach ((string id, string chain) in cases)
    {
      string source = $$"""
        public sealed class Child : IModelRecord<Child>
        {
          public static string ClassName => "Child";
          public static Child Materialize(InstanceReader reader) => throw new NotSupportedException();
          public static System.Collections.Generic.IReadOnlyList<InvariantViolation> Violations(Child record) => [];
        }

        public abstract class Domain : Profile
        {
          [Extends(Metaclass.Class, IsRequired = true)]
          public sealed record Entity : Stereotype;

          [Extends(Metaclass.Enumeration)]
          public sealed record Lookup : Stereotype;
        }

        public static class Probe
        {
          public static int Define()
          {
            ClassModel.Named("bad"){{chain}}.Build();
            return 0;
          }
        }
        """;
      ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(source);
      classModelGeneratorRun.Exception.ShouldBeNull();
      classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
      System.Reflection.TargetInvocationException targetInvocationException = Should.Throw<System.Reflection.TargetInvocationException>(() => ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe", "Define"));
      string message = targetInvocationException.InnerException.ShouldBeOfType<InvalidOperationException>().Message;
      message.ShouldStartWith(id + ":");
      classModelGeneratorRun.GeneratorDiagnosticIds.Distinct().ShouldBe(new[] { message[..5] });
    }

    await Task.CompletedTask;
  }

  public static async Task InvalidConstraintMethods_Should_BeReportedByGeneratorOnly()
  {
    const string Source = """
      public abstract class Domain : Profile
      {
        [Extends(Metaclass.Class)]
        public sealed record Entity : Stereotype
        {
          [StereotypeConstraint("Hidden")]
          private static bool Hidden(TimeWarp.Ramani.Classes.Uml.ModelClass element) => true;

          [StereotypeConstraint("Instance")]
          public bool Instance(TimeWarp.Ramani.Classes.Uml.ModelClass element) => true;
        }
      }

      public static class Probe
      {
        public static int Define()
        {
          ClassModel.Named("bad").ApplyProfile<Domain>().Class("Child", c => c.Apply(new Domain.Entity())).Build();
          return 1;
        }
      }
      """;
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);
    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(new[] { "CM019", "CM019" });
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "Probe", "Define").ShouldBe(1);
    await Task.CompletedTask;
  }
}
