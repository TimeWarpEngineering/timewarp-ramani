#region Purpose
// Check that a profile in another file draws the same labels and tags from source and at run time.
#endregion
#region Design
// Read this file as source so both paths use the same chain. Two relationships between Role and Grant
// distinguish the end labels, including an end that has no corresponding role line.
#endregion

using static TimeWarp.Ramani.Roslyn.Tests.StorageProfile;

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class ProfileNotation_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ProfileNotation_Given_>();

  private static ClassModelDefinition Definition() =>
    ClassModel.Named("roles")
      .Records(RecordEmission.Off)
      .ApplyProfile<StorageProfile>()
      .Enumeration("Scope", static enumerationBuilder => enumerationBuilder.Literal("Tenant").Apply(new Lookup(1)))
      .Abstract("Principal", static classBuilder => classBuilder.Attribute("Name", "string"))
      .Class("Role", static classBuilder => classBuilder.Apply(new Entity("roles")).Apply(new Storage(Persistence.View)))
      .Class("Grant", static classBuilder => classBuilder.Attribute("Code", "string"))
      .Composition("Role", "Grants", "0..*", "Grant", "Owner", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new Owned()),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable().Apply(new Owned()),
        configure: static stereotypeBuilder => stereotypeBuilder.Apply(new Contains()))
      .Association("Role", "Reviews", "0..*", "Grant", "Reviewers", "0..*")
      .Generalization("Role", "Principal", static stereotypeBuilder => stereotypeBuilder.Apply(new Specializes()))
      .Build();

  public static async Task CrossFileProfile_Should_MatchRuntimeNotation()
  {
    ClassModelReading classModelReading = SourceCompilation.Read(SourceCompilation.FromFiles(
      "tests/timewarp-ramani-roslyn-tests/global-usings.cs",
      "tests/timewarp-ramani-roslyn-tests/reader/profile-notation.cs",
      "tests/timewarp-ramani-roslyn-tests/reader/storage-profile.cs")).OfType<ClassModelReading>().ShouldHaveSingleItem();
    ClassDb sourceClassDb = classModelReading.ToClassDb();
    ClassDb runtimeClassDb = RamaniClassDiagram.ToClassDb(Definition());

    sourceClassDb.Relations.Select(static classRelation => (classRelation.Title, classRelation.RelationTitle1, classRelation.RelationTitle2))
      .ShouldBe(runtimeClassDb.Relations.Select(static classRelation => (classRelation.Title, classRelation.RelationTitle1, classRelation.RelationTitle2)));
    foreach (string name in new[] { "Role", "Grant", "Scope" })
    {
      ClassNode sourceClassNode = sourceClassDb.ClassesOrderedDictionary[name];
      ClassNode runtimeClassNode = runtimeClassDb.ClassesOrderedDictionary[name];
      sourceClassNode.TaggedValues.ShouldBe(runtimeClassNode.TaggedValues);
      sourceClassNode.Members.Select(static classMember => classMember.Id).ShouldBe(runtimeClassNode.Members.Select(static classMember => classMember.Id));
      foreach ((ClassMember sourceClassMember, ClassMember runtimeClassMember) in sourceClassNode.Members.Zip(runtimeClassNode.Members))
      {
        sourceClassMember.Stereotypes.ShouldBe(runtimeClassMember.Stereotypes);
      }
    }

    sourceClassDb.ClassesOrderedDictionary["Role"].TaggedValues.ShouldBe(["«Entity» {Table = \"roles\"}", "«Storage» {Persistence = View}"]);
    sourceClassDb.ClassesOrderedDictionary["Scope"].TaggedValues.ShouldBe(["{Size = 1}"]);
    await Task.CompletedTask;
  }
}
