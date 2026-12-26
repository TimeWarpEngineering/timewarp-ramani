#region Purpose
// Failing inputs for the operation rules: CM008 unique names, CM009 resolvable types, CM001 multiplicity.
#endregion
#region Design
// Each ill-formed chain is in its own type so the generator diagnoses it rather than reporting CM011.
// The generator reports the same ids and emits nothing, so the records the chains name are hand-written
// IModelRecord implementations here (Widget, Gadget, Base, Child), the way classifier-conformance.cs
// writes Stray. CM008 and CM009 are silenced on this file in the test .editorconfig so Build's throw
// is the test. The builder misuse checks (a record of another class, a name that is not an identifier,
// a second return type, Done inside a lambda, a call after Done) throw before Build, so those chains
// have no Build call and the generator never reads them.
//
// KnownTypes:
// Valid, so the generator would emit Widget and Gadget and clash with the records below. The Build
// call is in a lambda the locator does not read as a chain: the chain is not one expression from
// Named to Build.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class Operations_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Operations_Given_>();

  public static async Task TwoOperationsWithOneName_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => TwoOperations.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("'Widget' declares operation 'Spin' more than once");
    await Task.CompletedTask;
  }

  public static async Task OperationNamedLikeAnAttribute_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => AttributeClash.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("operation 'Widget.Size' reuses the name of a member of 'Widget'");
    await Task.CompletedTask;
  }

  public static async Task OperationNamedLikeARole_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => RoleClash.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("operation 'Widget.Parts' reuses the name of a member of 'Widget'");
    await Task.CompletedTask;
  }

  public static async Task CoreNameTaken_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => CoreClash.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("is implemented by 'SpinCore', which is a member of 'Widget'");
    await Task.CompletedTask;
  }

  public static async Task CoreNameTakenByASiblingOperation_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => CoreOperationClash.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("operation 'Widget.Spin' is implemented by 'SpinCore', which is a member of 'Widget'");
    await Task.CompletedTask;
  }

  public static async Task CoreNameTakenByAGeneralOperation_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => InheritedCoreClash.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("operation 'Child.Spin' is implemented by 'SpinCore', which is a member of 'Base'");
    await Task.CompletedTask;
  }

  public static async Task InheritedOperationRedeclared_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => Redeclared.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("operation 'Child.Spin' redeclares an operation of 'Base'");
    await Task.CompletedTask;
  }

  public static async Task DuplicateParameter_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => DuplicateParameter.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("has more than one parameter named 'by'");
    await Task.CompletedTask;
  }

  public static async Task DuplicateCondition_Should_FailCm008()
  {
    string message = Should.Throw<InvalidOperationException>(static () => DuplicateCondition.Define()).Message;

    message.ShouldStartWith("CM008");
    message.ShouldContain("has more than one condition named 'Ready'");
    await Task.CompletedTask;
  }

  public static async Task UnknownParameterType_Should_FailCm009()
  {
    string message = Should.Throw<InvalidOperationException>(static () => UnknownParameterType.Define()).Message;

    message.ShouldStartWith("CM009");
    message.ShouldContain("parameter 'part' of 'Widget.Attach' has type 'Sprocket'");
    await Task.CompletedTask;
  }

  public static async Task UnknownReturnType_Should_FailCm009()
  {
    string message = Should.Throw<InvalidOperationException>(static () => UnknownReturnType.Define()).Message;

    message.ShouldStartWith("CM009");
    message.ShouldContain("the return of 'Widget.Weigh' has type 'Kilograms'");
    await Task.CompletedTask;
  }

  public static async Task ParameterMultiplicity_Should_FailCm001()
  {
    string message = Should.Throw<InvalidOperationException>(static () => BadMultiplicity.Define()).Message;

    message.ShouldStartWith("CM001");
    message.ShouldContain("parameter 'by' of 'Widget.Spin'");
    await Task.CompletedTask;
  }

  public static async Task KnownTypes_Should_Build()
  {
    ClassModelDefinition classModelDefinition = KnownTypes.Define();

    ModelOperation attachModelOperation = classModelDefinition.Classes.Single(static modelClass => modelClass.Name == "Widget").Operations.ShouldHaveSingleItem();
    attachModelOperation.Parameters.Select(static operationParameter => operationParameter.TypeName).ShouldBe(["Gadget", "Finish", "decimal?", "DateOnly", "System.Guid"]);
    attachModelOperation.Parameters[0].Multiplicity.ShouldBe("0..*");
    attachModelOperation.ReturnTypeName.ShouldBeNull();
    attachModelOperation.Preconditions.ShouldBeEmpty();
    attachModelOperation.Postconditions.ShouldBeEmpty();
    attachModelOperation.IsGuarded.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task RecordOfAnotherClass_Should_Throw()
  {
    string message = Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad").Class("Gadget", static gadgetClassBuilder => gadgetClassBuilder.Operation<Widget>("Spin"))
    ).Message;

    message.ShouldContain("operation 'Spin' names the record of 'Widget'. Use Operation<Gadget>.");
    await Task.CompletedTask;
  }

  public static async Task BuilderMisuse_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad").Class("Widget", static widgetClassBuilder => widgetClassBuilder.Operation<Widget>("spin it"))
    ).Message.ShouldContain("operation 'spin it' is not a C# identifier");
    Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad").Class("Widget", static widgetClassBuilder => widgetClassBuilder.Operation<Widget>("Weigh", static weighOperationBuilder => weighOperationBuilder.Returns("int").Returns("long")))
    ).Message.ShouldContain("already returns 'int'");
    Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad").Class("Widget", static widgetClassBuilder => widgetClassBuilder.Operation<Widget>("Spin", static spinOperationBuilder => spinOperationBuilder.Done()))
    ).Message.ShouldContain("Do not call Done inside the lambda");
    Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad").Class("Widget", static widgetClassBuilder => widgetClassBuilder.Operation<Widget>("Spin", static spinOperationBuilder => spinOperationBuilder.Pre("not ready", static _ => true)))
    ).Message.ShouldContain("precondition 'not ready' is not a C# identifier");
    await Task.CompletedTask;
  }

  public static async Task CallAfterDone_Should_Throw()
  {
    ClassBuilder widgetClassBuilder = ClassModel.Named("late").Class("Widget");
    OperationBuilder<Widget> spinOperationBuilder = widgetClassBuilder.Operation<Widget>("Spin");
    spinOperationBuilder.Done();

    Should.Throw<InvalidOperationException>(() => spinOperationBuilder.Pre("Ready", static _ => true)).Message.ShouldContain("already complete");
    Should.Throw<InvalidOperationException>(() => spinOperationBuilder.Done()).Message.ShouldContain("already complete");
    await Task.CompletedTask;
  }

  private static class TwoOperations
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Spin", static _ => { })
          .Operation<Widget>("Spin", static spinOperationBuilder => spinOperationBuilder.Parameter("by", "int")))
        .Build();
  }

  private static class AttributeClash
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Attribute("Size", "int")
          .Operation<Widget>("Size", static sizeOperationBuilder => sizeOperationBuilder.Returns("int")))
        .Build();
  }

  private static class RoleClash
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder.Operation<Widget>("Parts", static _ => { }))
        .Class("Gadget").Done()
        .Composition("Widget", "Parts", "0..*", "Gadget", "Owner", "1")
        .Build();
  }

  private static class CoreClash
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Attribute("SpinCore", "int")
          .Operation<Widget>("Spin", static _ => { }))
        .Build();
  }

  private static class CoreOperationClash
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Spin", static _ => { })
          .Operation<Widget>("SpinCore", static _ => { }))
        .Build();
  }

  private static class InheritedCoreClash
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Abstract("Base", static generalClassBuilder => generalClassBuilder.Operation<Base>("SpinCore", static _ => { }))
        .Class("Child", static specificClassBuilder => specificClassBuilder.Operation<Child>("Spin", static _ => { }))
        .Generalization("Child", "Base")
        .Build();
  }

  private static class Redeclared
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Abstract("Base", static generalClassBuilder => generalClassBuilder.Operation<Base>("Spin", static _ => { }))
        .Class("Child", static specificClassBuilder => specificClassBuilder.Operation<Child>("Spin", static _ => { }))
        .Generalization("Child", "Base")
        .Build();
  }

  private static class DuplicateParameter
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Spin", static spinOperationBuilder => spinOperationBuilder
            .Parameter("by", "int")
            .Parameter("by", "long")))
        .Build();
  }

  private static class DuplicateCondition
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Attribute("Size", "int")
          .Operation<Widget>("Spin", static spinOperationBuilder => spinOperationBuilder
            .Pre("Ready", static beforeWidget => beforeWidget.Size > 0)
            .Post("Ready", static (beforeWidget, afterWidget) => afterWidget.Size == beforeWidget.Size)))
        .Build();
  }

  private static class UnknownParameterType
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Attach", static attachOperationBuilder => attachOperationBuilder.Parameter("part", "Sprocket")))
        .Build();
  }

  private static class UnknownReturnType
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Weigh", static weighOperationBuilder => weighOperationBuilder.Returns("Kilograms")))
        .Build();
  }

  private static class BadMultiplicity
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Spin", static spinOperationBuilder => spinOperationBuilder.Parameter("by", "int", "*..1")))
        .Build();
  }

  private static class KnownTypes
  {
    public static ClassModelDefinition Define()
    {
      ClassModelBuilder classModelBuilder = ClassModel.Named("ok")
        .Enumeration("Finish", static finishEnumerationBuilder => finishEnumerationBuilder.Literal("Matte"))
        .Class("Gadget").Done()
        .Class("Widget", static widgetClassBuilder => widgetClassBuilder
          .Operation<Widget>("Attach").Parameter("parts", "Gadget", "0..*")
          .Parameter("finish", "Finish")
          .Parameter("price", "decimal?")
          .Parameter("on", "DateOnly")
          .Parameter("id", "System.Guid")
          .Done());
      return classModelBuilder.Build();
    }
  }

  private sealed record Widget : IModelRecord<Widget>
  {
    public int Size { get; init; }

    static string IModelRecord<Widget>.ClassName => "Widget";

    static Widget IModelRecord<Widget>.Materialize(InstanceReader instanceReader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Widget>.Violations(Widget record) => [];
  }

  private sealed record Base : IModelRecord<Base>
  {
    static string IModelRecord<Base>.ClassName => "Base";

    static Base IModelRecord<Base>.Materialize(InstanceReader instanceReader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Base>.Violations(Base record) => [];
  }

  private sealed record Child : IModelRecord<Child>
  {
    static string IModelRecord<Child>.ClassName => "Child";

    static Child IModelRecord<Child>.Materialize(InstanceReader instanceReader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Child>.Violations(Child record) => [];
  }
}
