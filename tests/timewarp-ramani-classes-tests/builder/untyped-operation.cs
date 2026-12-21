#region Purpose
// ClassBuilder.Operation(name, configure) declares an untyped operation on a model whose records are off.
#endregion
#region Design
// UntypedRolesModel is a one-expression chain, so the real generator in this test build reads it too. With
// records off it emits nothing and reports nothing, and Definition() still returns the operations. The
// records-on case (CM018) is conformance/untyped-operations.cs, and the generator's reading of the same
// calls is generator/class-model-generator.untyped-operations.cs.
// OperationSignatureBuilder has no Pre, Post or Guarded, so a condition on an untyped operation does not
// compile. The test checks the public surface by reflection because a call that does not compile cannot be
// a test.
//
// UntypedRolesModel:
// Role with two untyped operations, as architecture declares Role's signatures.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Builder")]
public class UntypedOperation_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UntypedOperation_Given_>();

  public static async Task RecordsOff_Should_ReturnTheOperationFromDefinition()
  {
    ModelClass roleModelClass = UntypedRolesModel.Definition().Classes.Single();

    roleModelClass.Operations.Select(static modelOperation => modelOperation.Name).ShouldBe(["Rename", "Grants"]);
    ModelOperation renameModelOperation = roleModelClass.Operations[0];
    renameModelOperation.IsUntyped.ShouldBeTrue();
    renameModelOperation.Parameters.Select(static operationParameter => (operationParameter.Name, operationParameter.TypeName, operationParameter.Multiplicity))
      .ShouldBe([("name", "string", "1"), ("reason", "string?", "0..1")]);
    renameModelOperation.ReturnTypeName.ShouldBeNull();
    renameModelOperation.Preconditions.ShouldBeEmpty();
    renameModelOperation.Postconditions.ShouldBeEmpty();
    renameModelOperation.IsGuarded.ShouldBeFalse();
    ModelOperation grantsModelOperation = roleModelClass.Operations[1];
    grantsModelOperation.Parameters.ShouldBeEmpty();
    grantsModelOperation.ReturnTypeName.ShouldBe("RoleKind");
    grantsModelOperation.ReturnMultiplicity.ShouldBe("0..*");
    await Task.CompletedTask;
  }

  public static async Task TypedOperation_Should_NotBeUntyped()
  {
    ModelOperation modelOperation = Examples.LedgerModel.Definition().Classes
      .Single(static modelClass => modelClass.Name == "JournalEntry").Operations.Single(static operationModelOperation => operationModelOperation.Name == "Post");

    modelOperation.IsUntyped.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task SignatureBuilder_Should_HaveNoConditions()
  {
    string[] methodNames = [.. typeof(OperationSignatureBuilder).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
      .Select(static methodInfo => methodInfo.Name).Distinct().Order(StringComparer.Ordinal)];

    methodNames.ShouldBe(["Parameter", "Returns"]);
    await Task.CompletedTask;
  }

  public static async Task ParameterNotAnIdentifier_Should_Throw()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("bad parameter").Records(RecordEmission.Off);

    string message = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder.Class("Role", static roleClassBuilder => roleClassBuilder.Operation("Rename", static renameOperationSignatureBuilder => renameOperationSignatureBuilder.Parameter("new name", "string")))
    ).Message;

    message.ShouldBe("Operation 'Role.Rename': parameter 'new name' is not a C# identifier.");
    await Task.CompletedTask;
  }

  public static async Task SecondReturns_Should_Throw()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("two returns").Records(RecordEmission.Off);

    string message = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder.Class("Role", static roleClassBuilder => roleClassBuilder.Operation("Code", static codeOperationSignatureBuilder => codeOperationSignatureBuilder.Returns("string").Returns("int")))
    ).Message;

    message.ShouldBe("Operation 'Role.Code' already returns 'string'.");
    await Task.CompletedTask;
  }

  public static async Task OperationNameNotAnIdentifier_Should_Throw()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("bad name").Records(RecordEmission.Off);

    string message = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder.Class("Role", static roleClassBuilder => roleClassBuilder.Operation("re name", static _ => { }))
    ).Message;

    message.ShouldBe("Class 'Role': operation 're name' is not a C# identifier.");
    await Task.CompletedTask;
  }

  public static async Task UnknownParameterType_Should_FailCm009()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("unknown type").Records(RecordEmission.Off);
    classModelBuilder.Class("Role", static roleClassBuilder => roleClassBuilder.Operation("Assign", static assignOperationSignatureBuilder => assignOperationSignatureBuilder.Parameter("to", "Nowhere")));

    string message = Should.Throw<InvalidOperationException>(() => classModelBuilder.Build()).Message;

    message.ShouldStartWith("CM009");
    await Task.CompletedTask;
  }
}

internal static class UntypedRolesModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("untyped roles")
      .Records(RecordEmission.Off)
      .Enumeration("RoleKind", static kindEnumerationBuilder => kindEnumerationBuilder.Literal("Product").Literal("Custom"))
      .Class("Role", static roleClassBuilder => roleClassBuilder
        .Attribute("Name", "string")
        .Operation("Rename", static renameOperationSignatureBuilder => renameOperationSignatureBuilder
          .Parameter("name", "string")
          .Parameter("reason", "string?", "0..1"))
        .Operation("Grants", static grantsOperationSignatureBuilder => grantsOperationSignatureBuilder.Returns("RoleKind", "0..*")))
      .Build();
}
