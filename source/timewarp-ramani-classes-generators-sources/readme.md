# TimeWarp.Ramani.Classes.Generators.Sources

The `TimeWarp.Ramani.Classes` class-model reader as C# source, for a source generator other than
Ramani's own. The package has no assembly. It ships the chain locator, the interpreter, the
equatable model (applied stereotypes and tags included), the resolver and the validators under
`contentFiles/cs/any`, so they compile into your generator as `internal` types. Ramani's
`ClassModelGenerator` compiles the same files, so a model reads the same in both generators.

Use it when your generator emits code from a `ClassModel.Named(...).Build()` chain, for example
a domain aggregate or an EF Core mapping, and you want Ramani's reading of that chain rather than
a second parser.

## Reference it

The package is a development dependency, so the reference does not flow to projects that
reference your generator.

```xml
<PackageReference Include="TimeWarp.Ramani.Classes.Generators.Sources" PrivateAssets="all" />
<PackageReference Include="Microsoft.CodeAnalysis.CSharp" PrivateAssets="all" />
```

Your generator needs the .NET 11 SDK compiler, the same as Ramani's generators. The files are in
the `TimeWarp.Ramani.Classes.Generators` and `TimeWarp.Ramani.Classes` namespaces. The package
ships generated `.g.cs` copies with `#nullable enable`, including `global-usings.g.cs` with the usings the files need (`System`, `System.Linq`,
`System.Collections.Immutable`, `Microsoft.CodeAnalysis` and its `CSharp`, `CSharp.Syntax`,
`Text` and `Operations` namespaces, and the rest). A global using that your project already
declares is not a conflict.

Pin the same version as the `TimeWarp.Ramani.Classes` package your models compile against. The
reader understands the chain calls of its own version.

## Read the models

```csharp
[Generator(LanguageNames.CSharp)]
public sealed class DomainGenerator : IIncrementalGenerator
{
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValueProvider<ImmutableArray<ClassModelResult>> results = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (node, cancellationToken) => ClassModelChainLocator.IsPotentialMatch(node, cancellationToken),
        transform: static (syntaxContext, cancellationToken) => ClassModelChainLocator.Extract(syntaxContext, cancellationToken)
      )
      .Where(static extraction => extraction is not null)
      .Select(static (extraction, _) => extraction!)
      .Collect()
      .Select(static (extractions, _) => ClassModelResolver.Resolve(extractions));

    context.RegisterSourceOutput(results, static (productionContext, modelResults) =>
    {
      foreach (ClassModelResult classModelResult in modelResults)
      {
        if (classModelResult.ClassModelModel is { ClassModelRecordEmission: ClassModelRecordEmission.Off } classModelModel)
        {
          productionContext.AddSource(classModelModel.HintName, Emit(classModelModel));
        }
      }
    });
  }
}
```

- `ClassModelChainLocator` finds each `ClassModel.Named(...).Build()` chain that is one
  expression inside a type, and `Extract` interprets it into a `ClassModelExtraction`.
- `ClassModelResolver.Resolve` orders the extractions, keeps one chain per containing type, and
  validates each model. `ClassModelResult.ClassModelModel` is null when the model has an error.
  Use only a non-null model.
- `ClassModelModel` holds the classes, enumerations, associations (navigability per end),
  generalizations and applied profiles. Extraction equality includes source locations on the
  model, stereotypes and member paths. Moving a chain can invalidate its extraction even when
  the model means the same thing. Ramani collects all extractions before resolution, so one
  changed extraction can cause every model with records enabled to be emitted again.
- A stereotype applied with `.Apply(new X(...))` is a `ClassModelStereotype` on that element: the
  stereotype's full type name, its name, its profile, and its tags as `ClassModelTag` values in
  constructor-parameter order. A tag is a constant. An enum tag holds the member name. Map the
  stereotypes your profile declares to your own records in your generator. The stereotype type
  itself is not loaded into the compiler.

## Diagnostics

Ramani's generator reports the CM diagnostics for every model, including a model whose records
are off. Do not report `ClassModelResult.DiagnosticsEquatableArray` from your generator, or each
diagnostic appears twice. Your own rules need their own ids.

## Own a model's code: `.Records(RecordEmission.Off)`

By default Ramani emits a record per class and an enum per enumeration. When your generator
emits the code for a model, turn Ramani's emission off in the chain:

```csharp
internal static class RolesModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("roles")
      .Records(RecordEmission.Off)
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role
        .Attribute("Name", "string", static name => name.Apply(new DomainProfile.Column(MaxLength: 64))))
      .Build();
}
```

The setting is read from the chain syntax, and Ramani checks it before it emits anything for that
model, so no second type with the same name is emitted. The argument must be the constant
`RecordEmission.On` or `RecordEmission.Off` (a computed value is CM010). The model is still
validated, the definition still builds at run time, and `ClassModelDefinition.RecordEmission`
reports the setting.

In your generator, emit only for models whose `ClassModelRecordEmission` is `Off`, as the
example above does, so the two generators never emit the same model.

## Operations on a model with records off

A model with records off has no generated record for `Operation<T>`, `Pre` or `Post` to name.
Declare its operations untyped instead: `Operation(name, configure)` with no type argument.
The lambda can call only `Parameter(name, typeName, multiplicity)` and `Returns(typeName,
multiplicity)`. There is no `Pre`, `Post` or `Guarded`, so a condition does not compile.

```csharp
.Records(RecordEmission.Off)
.Class("Role", static role => role
  .Attribute("Name", "string")
  .Operation("Rename", static rename => rename
    .Parameter("name", "string")
    .Returns("Role")))
```

- At run time the operation is a `ModelOperation` with `IsUntyped` true. Its parameter and
  return types are stored as written, and the operation rules (CM001, CM008, CM009) apply.
- The reader gives a `ClassModelOperation` with `IsUntyped` true and no conditions. Emit its
  method from your generator. Ramani emits nothing for it.
- The class diagram prints it like any operation: `Rename(name : string [1]) : Role [1]`.
- An untyped operation on a model whose records are on is CM018, at run time and in the
  generator. Use `Operation<T>` there.
