# Unified model

Authoritative contract for one UML model that owns its packages and elements, and for the named views that draw subsets of it. Folded from task 091 on 2026-12-30. The ballot record is task 091, file `rfc/rfc.md` in that task's kitchen.

Decisions 1, 2, and 5 were unanimous for option A. Steven resolved Decision 3 (structural edges, model-level shared enumerations) and Decision 4 (staged machine validation) the same day. Tasks `091-001`, `091-002`, `091-003`, and `091-004` implement this document in that order. They do not reopen the five decisions.

`TimeWarp.Ramani.Model` is the package this contract describes. The tasks above add it.

## What already stands

These constraints are part of the contract.

- `Machine.Named`, `ClassModel.Named`, `ObjectModel.Of`, `UseCaseModel.Named`, `Interaction.Named`, and `PackageModel.Named` keep their signatures and their current meaning. A repository that never calls `Model.Named` gains no required call.
- The authoring front end is a fluent chain.
- `Machine.Named<TState, TContext>` stays on the non-static partial class the generator compiles. A model records the machine by name. It does not host that chain. Generation still requires the partial host (`machine-chain-locator.cs`). Drawing a machine does not.
- `PackageConformance.Check` stays the checker for observed bound-name edges. Model-internal structural edges call the same allow-set through `AllowsReference` (task `091-001`). They do not grow a second dependency language.
- `BoundTo(string)` stays a C# namespace or assembly name. It does not assign UML elements to a package.
- `TWA0009` is namespace law. A string that names another slice is not a type reference. This contract adds no slice-isolation analyzer.
- Object models stay a separate fragment kind. They are not views in this version.
- Four to six elements is the readability target for authors and for a small screen. The library has no diagnostic for a larger view.
- `Records(RecordEmission.On)` on a `Model` is an error. Omitted `Records` means `Off`, which is the legal setting (`Financial books` already uses `Off`). Standalone `ClassModel.Named` keeps its own default, including `Records(On)`. Teaching the class generator to read `Model` chains is deferred.

## Package layout

New package `TimeWarp.Ramani.Model`, project `source/timewarp-ramani-model`. It references `TimeWarp.Ramani`, `TimeWarp.Ramani.Classes`, `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Interactions`, and `TimeWarp.Ramani.Packages`. Those projects do not reference it. `TimeWarp.Ramani.Packages` does not gain a reference to Classes.

Import `TimeWarp.Ramani.Models` to use `Model.Named`. The plural namespace keeps `Model` unambiguous in sibling namespaces.

Task `091-002` adds the project to `timewarp-ramani.slnx`, the readme package table, `documentation/developer/guides/releasing.md`, `third-party-notices.md`, and `NuGetOrgPackageIds` in `tools/dev-cli/endpoints/public-package-publish.cs`.

## Model and views

`Model.Named(string name)` is the chain. Classes, enumerations, use cases, and interactions are declared once. Each `View` names a diagram kind and the elements it draws. A view may name elements from several packages. A view does not copy definitions and does not add a dependency.

```csharp
.View("Ledger core", ViewKind.Class, static view => view
  .Show("JournalEntry", "JournalLine", "Account", "FiscalPeriod"))
.View("Posting rules", ViewKind.Class, static view => view
  .Show("ReaEvent", "PostingRule", "PostingRuleLine", "JournalEntry")
  .HideEnumerations())
.View("Journal entry states", ViewKind.StateMachine, static view => view
  .Show("JournalEntryMachine"))
```

`ViewKind` is `Class`, `StateMachine`, `Interaction`, `UseCase`, and `Package`.

`Show` names elements of that kind. `ShowPackage(packageName)` adds every element of that kind that the package owns. On a class view, `ShowPackage` adds that package's classes and its package-owned enumerations. Model-level enumerations are not added by `ShowPackage`. They join a class view only through the attribute closure below, and only when `HideEnumerations()` was not called.

A class view draws the shown classes and the enumerations those classes' attributes name, including model-level enumerations, unless the view calls `HideEnumerations()`. On the real `books-model.cs` attributes, a view that shows `Account`, `FiscalPeriod`, and `JournalEntry` also shows `AccountClass`, `Side`, `PeriodState`, and `EntryState`. `Currency` joins when a shown class names it. The abbreviated sketch further down declares fewer attributes, so its closure is only the attributes that sketch declares.

The model lowers to the builders that already exist:

- one `ClassModelDefinition` for every class and every enumeration, model-level enumerations included
- one `PackageModelDefinition` for packages and edges
- one interaction definition per interaction
- one use-case definition for the use cases

Ownership, views, links, and the diagnostics in this document live on `ModelDefinition`. The lowered class model has no package owner of its own.

`TimeWarp.Ramani.Model` does not reference the Pele packages. It exposes the filtered definition for a view. The host that already references the writer draws it. Task `091-004` is that host for DevTools. The filter builds the drawing input from the already validated model. It does not run `DefinitionValidator` again. A class-view association or generalization is drawn only when every class it names is in the shown set. An end whose other class is outside the view is omitted. That omission is how a filtered drawing stays legal: re-checking the subset with CM005 would reject an end that names a hidden class, and attribute types are allowed to name types outside the drawn set.

A state-machine view draws the linked `Machine.Named` chain. The model does not store the machine's states. When that chain is not available, the view has nothing to draw. Interaction, use-case, and package views filter the lowered definition the same way: a relationship is omitted when an end is outside the view.

`Model.Named(...).Build()` returns a `ModelDefinition`. Errors throw, as `ClassModelBuilder.Build` throws through `BuildErrors.ThrowIfAny`. Warnings stay on `ModelDefinition.Diagnostics` and `Build()` returns. The definition exposes packages, elements with owners, views, links, diagnostics, and the lowered definitions so existing drawers and `PackageConformance.Check` run on them.

## Composition across slices

The composition method is `Compose`. The use-case relationship keeps the name `Include`.

```csharp
namespace TimeWarp.Financial.Models;

internal static class FinancialModel
{
  internal static ModelDefinition Definition() =>
    Model.Named("TimeWarp.Financial")
      .Compose(LedgerModels.Contribute)
      .Compose(ReconciliationModels.Contribute)
      .Build();
}
```

`Contribute` is `static ModelBuilder Contribute(ModelBuilder model)`. Its body is a fluent chain on that parameter: expression-bodied, or a single return of that chain. A local, a branch, a loop, or a call that is not the fluent chain is an error when the Roslyn reader follows it. Runtime `Build()` is an ordinary C# call. The compiler has already bound `Compose`.

`Compose` takes that method group. A lambda, a delegate variable, or a method with another signature is an error. Composing the same method twice is an error. A contribution that composes a method already on the compose stack is an error. Today's chain replayer reports a method group as RMR002. Following `Compose` into another tree is new reader work (task `091-003`). Other method groups stay RMR002.

The contribution's declaring type may live in a product-slice namespace. It may name other slices only with strings. It must not call another product slice's method. That call is a C# reference, and `TWA0009` already rejects it.

The composition root's namespace stays outside SliceRoot, so a reference from that root into a product slice is legal. `TimeWarp.Financial.Models` is that root for the proving ground. `internal` contributions and the root compile into the same assembly. Accessibility is the C# compiler's rule. Deleting a slice deletes its `Contribute` method, and the root's `Compose` line becomes an ordinary compile error.

A slice contribution file that should stay out of the product projects must not match `*-model.cs`. `feature-filename-grammar.g.props` compiles `$(WebFeatureTreeRoot)/**/*-model.cs` into those projects. The domain test project compiles `financial-models/*.cs` only, so a contribution under `features/<slice>/` also needs a `Compile` entry in that test project when the financial repo adopts this. That entry is the financial repo's work.

A `Build()` nested inside a contribution is not a second top-level model.

## Package ownership

Elements declared inside `Package(name, configure)` belong to that package. A package with no elements is legal. An empty package is a boundary reserved before its types exist.

Declared inside exactly one package: classes, state machines, interactions, and use cases. A second declaration of the same class name, machine name, or interaction name is an error. Actors and subjects are model-level. `In(subject)` is the use-case subject. It is not ownership.

Model-level shared enumerations are declared on the model, outside `Package`. `Currency` and `Side` are the proving-ground cases. They have no owning package. An attribute, parameter, or return type that names one is not a cross-package reference, so the packages that use them do not gain a `Depends` edge for that name. A second declaration of the same enumeration name is an error.

```csharp
.Enumeration("Currency", static enumeration => enumeration.Literal("USD").Literal("EUR"))
.Enumeration("Side", static enumeration => enumeration.Literal("Debit").Literal("Credit"))
.Package("Ledger", static package => package
  .Enumeration("EntryState", static enumeration => enumeration
    .Literal("Draft").Literal("Posted").Literal("Reversed"))
  .Class("JournalEntry", static journalEntry => journalEntry
    .Attribute("State", "EntryState"))
  .StateMachine("JournalEntryMachine", className: "JournalEntry", enumeration: "EntryState"))
```

Associations stay on the model, with the same signature they have on `ClassModelBuilder`. A cross-package association is not inside one package. `Depends`, `Import`, `Merge`, and `IsolateChildren` stay on the model, with the same signatures they have on `PackageModelBuilder`. `Depends(string client, string supplier, bool allowCycle = false, string? because = null)` keeps client then supplier.

Use-case `Associate`, `Include`, `Extend`, and `Generalize` stay on the model, with the same signatures they have on `UseCaseModelBuilder`. `Include` here is the use-case relationship. Inside a package, a use case is `UseCase(name).In(subject).RealizedBy(...).RealizedByPackage(...).Done()`, and `Done()` returns the package builder.

## Structural edges

At `Build()`, and in the Roslyn reading, each of these is a reference from the owning package of the source to the owning package of the target:

- a navigable association end (a non-navigable end is not a reference)
- a generalization, from the specific to the general
- an attribute type, operation parameter, or return type that names a class or a package-owned enumeration in this model
- a state-machine class link, and a state-machine enumeration link when the enumeration is set and the enumeration has an owning package

`string`, `decimal`, `bool`, `DateOnly`, a model-level enumeration, and any other name that is not a class or a package-owned enumeration of this model are not references. A same-package reference is allowed. A cross-package reference is allowed only when `PackageConformance.AllowsReference` returns true for those two package names. That method is the public face of the allow-set `IsAllowed` already uses: the package's own `Depends`, `Import`, or `Merge`, or the allow-set it inherits when it declares no `Depends`, with `IsolateChildren` and PK012 unchanged. The allow-set names exact packages. It is not transitive through a supplier, and it does not cover packages nested under the supplier.

`AllowsReference(definition, fromPackage, toPackage)` returns true when the two names are equal. It returns false when the names differ and either package is absent. Null or empty names throw. Task `091-001` adds this method as a wrapper over the existing allow-set. It does not copy the rule, and it does not add `InternalsVisibleTo` for the model assembly.

A missing allow edge is an error and names both packages, the element, and that a `Depends`, `Import`, or `Merge` from the source package to the target package would allow it. `Build()` throws.

Interaction lifelines and participants are collaboration and navigation links. They are not `Depends` edges. `RealizedBy` and `RealizedByPackage` are not `Depends` edges either. `RecordAndPostEvent` can be owned by `Ledger` and name `ReaEvents` without `Depends("Ledger", "ReaEvents")`. The declared `Depends("ReaEvents", "Ledger")` stays one-way, and PK005 does not see a cycle from that interaction. `CloseAndLockPeriod` can be owned by `FiscalPeriods` while its participants name `Ledger` and `Reconciliation`.

## Typed links

| Link | Rule | Missing or wrong |
| --- | --- | --- |
| State machine → class | Required. `className` is a class in the model. | Error. `Build()` throws. |
| State machine → enumeration | Optional `enumeration:` name. When set, the enumeration is in the model. The enumeration's literals and the machine's state ids are the same set when the machine is supplied. | Unknown enumeration is an error. Omitted enumeration is legal. A set mismatch is an error where the machine is supplied (below). |
| State machine present | `Build()` does not load the machine. The chain may land in a later edit. | `Build()` does not fail for absence. |
| `CheckLinkedMachines` | `ModelDefinition.CheckLinkedMachines(params StateMachineDefinition[] definitions)` is the test hook. The domain tests pass the three machine definitions. Extra definitions are ignored. | Error when a registered name is absent. Error when the enumeration is set and the state ids differ from its literals. |
| Roslyn, partial read | `RamaniModelReader.ReadUnified(Compilation)` is partial. A one-file DevTools read is partial. A `Compilation` has no bit that means "this is the whole project", so partial is the default. | The machine chain is absent: warning. The state-machine view for that machine does not draw. Other views still draw. The chain is present and the state sets differ: error. |
| Roslyn, complete read | `ReadUnified(Compilation, MachineLinkResolution.Required)`. A host that built the project compilation passes `Required`. Task 063 in `timewarp-dev-tools-app` is that host. This contract does not implement task 063. | The machine chain is absent: error. The chain is present and the state sets differ: error. |
| Use case → interaction | Optional `.RealizedBy("RecordAndPostEvent")`. | Unknown name is an error. Absence of the call is legal. |
| Use case → package | Optional `.RealizedByPackage("Ledger")`. | Unknown name is an error. Absence of the call is legal. |
| Lifeline or participant | An unqualified name matches exactly one package, class, or model-level actor. `.AsPackage()`, `.AsClass()`, or `.AsActor()` pins it. A lifeline `className` still means a class, and IN009 applies against the model's class definition. `ChartOfAccounts` is both a package and a class, so an unqualified lifeline of that name is an error until it is pinned. | Ambiguous name is an error. Zero matches is a warning, so a sketch still builds. |
| Actor on an interaction | When the model declares any actors, an interaction actor names one of them. | Error. A model that declares no actors keeps today's free actor names. |
| Call / Signal / Reply vs operations | When the receiver lifeline is bound to a class that declares at least one operation, the message name is one of those operations. | Warning. A class with no operations produces no finding. The books classes have invariants and no operations, so those interactions stay quiet. |
| Include, extend, generalize, associate, fragments, notes, guards, interaction `Use` / `Also` | Unchanged, validated inside their own definition. | Existing diagnostics. |
| Object model links | Out of this version. | — |

Lifeline checks are navigation. They do not add a row to the structural-edge list.

## Readers

`RamaniModelReader.Read(Compilation)` and `Read(SemanticModel)` stay `IReadOnlyList<RamaniModelReading>` (`ramani-model-reader.cs`). Both return the six fragment kinds only. `UnifiedModelReading` is not a `RamaniModelReading`: `RamaniModelReading` has one `CanRender` and one `Render()`, and a unified model has one of each per view. It cannot be an element of that list. DevTools fragment readers call `Read(SemanticModel)` and consume that list (`ramani-diagram-model-reader.cs`). A `Model.Named` chain adds nothing to it. Those two overloads do not gain a `MachineLinkResolution` parameter.

The composed read is additive:

```csharp
public static UnifiedCompilationReading ReadUnified(
  Compilation compilation,
  CancellationToken cancellationToken = default)

public static UnifiedCompilationReading ReadUnified(
  Compilation compilation,
  MachineLinkResolution machineLinkResolution,
  CancellationToken cancellationToken = default)
```

`UnifiedCompilationReading` exposes `Fragments` and `Models`. `Fragments` is the list `Read(compilation)` returns for that compilation, in that order. `Models` is one `UnifiedModelReading` per `Model.Named` chain whose `Compose` targets were followed. The overload with no `MachineLinkResolution` is the partial read. `ReadUnified(compilation, MachineLinkResolution.Required)` is the complete read.

Roslyn gains `RamaniModelKind.Model` for the view readings below. The unified type is not named `ModelReading`. DevTools already uses `ModelReading` for one diagram (`ramani-diagram-model-reader.cs`).

`UnifiedModelReading` carries the model name, packages, elements (kind, name, owning package or model-level, span), links (resolved, or a diagnostic), diagnostics, and one `ModelViewReading` per view. Each element span is a `RamaniSourceSpan`. That type already carries `FilePath`. An element declared in a contribution carries the contribution file's path.

`ModelViewReading` extends `RamaniModelReading` with `RamaniModelKind.Model`. Its `CanRender` and `Render()` draw that one view by filtering the lowered definition and calling the existing Pele writer. A state-machine view renders from the linked machine chain when the compilation contains it. A `ModelViewReading` is not inserted into `Read`'s list or into `Fragments`. A host reaches it only from `UnifiedModelReading`.

`CanRender` follows the fragment rule: true when that view has a model to draw, including when the reading has warnings. False when an error applies to the model as a whole (unresolved `Compose`, a structural-edge error, an unknown realize target, an ambiguous lifeline, a duplicate name) or when that view itself has nothing to draw (a state-machine view whose chain is absent). A partial missing-machine warning does not turn class, interaction, use-case, or package views off. A `Required` missing-machine error turns the state-machine view off and is an error on the reading. Other views still draw when their own input is intact. `Render()` on a view with `CanRender` false throws, as `RamaniModelReading.Render` does today.

Each interaction or state-machine view draws one definition. If a selection includes several, RMR015 names the view and its selections, and only that view has `CanRender` false for this reason. Split the selection into one view per definition.

A compilation that contains `Compose` and does not contain the target method is an error reading. Every view has `CanRender` false. The host does not draw an SVG of a partial model. A one-file `Model` chain with no `Compose` still reads. Fragment readers keep their one-file behavior.

`TimeWarp.Ramani.DevTools` registers a seventh reader in `AddRamaniDiagrams` (task `091-004`). That reader calls `ReadUnified` on the file's compilation. It does not look for a unified model in the list `Read` returns. Each view is one diagram entry and one SVG. The entry name is the model name and the view name. Fragment chains are still read as they are today, through `Read`.

This repo does not change Model Explorer. The app does that, in its own task, after the workspace actually supplies the model files. `ModelWorkspace` drops a file before `ModelIndex` runs unless the text contains one of five fragment markers (`model-workspace-server.cs`, inventoried in the task 091 evidence matrix). The worked `Model.Named` root and its contribution match none of them. An index change cannot discover a file that filter already dropped, and `ModelIndex.Read` compiles one file per reader call, so a root that does arrive still lacks its contribution. The app task discovers `Model.Named` roots and contribution files for the current tree and for the comparison commit, and it passes both texts into `ReadUnified`. Until that task supplies the contribution, a one-file `Compose` stays the error reading above.

A repository with no `Model` keeps folder grouping and `Related`. `Related` is the name-overlap heuristic in `timewarp-dev-tools-app`. When the index contains a `UnifiedModelReading`, the tree is model, then package, then elements, plus a views node, and cross-references are the reading's links. Fragment diagrams in that repository keep folder grouping. The app's DevTools host today does not call `AddRamaniDiagrams`. That wiring is the app's task. The contract here is the reader and the reading shape.

On a model, lifelines resolve inside the model, so `Interaction.BoundTo(ClassModelDefinition)` is not required there. Calling `BoundTo` on a standalone fragment remains legal.

## Worked example

Abbreviated on purpose. Ellipses in the earlier RFC sketch hid declarations the rules require. This example is a legal subset: `EntryState` is declared, `Currency` and `Side` are model-level, the navigable association has a `Depends`, the lifeline does not, and `Associate` has a home. It is not a port of all 14 classes. It does declare class `ChartOfAccounts` inside package `ChartOfAccounts`. The full `books-model.cs` has that namesake class. Leaving it out of this example made `Participant("ChartOfAccounts")` a unique package match, which is the opposite of the collision the lifeline rule names. `Ledger` stays the unique match: a package, and no class of that name.

Composition root, outside SliceRoot:

```csharp
namespace TimeWarp.Financial.Models;

internal static class FinancialModel
{
  internal static ModelDefinition Definition() =>
    Model.Named("TimeWarp.Financial")
      .Compose(LedgerModels.Contribute)
      .Enumeration("Currency", static enumeration => enumeration.Literal("USD").Literal("EUR"))
      .Enumeration("Side", static enumeration => enumeration.Literal("Debit").Literal("Credit"))
      .Actor("Bookkeeper")
      .Subject("Books")
      .Package("Reporting", static package => package
        .UseCase("PostJournalEntry").In("Books").RealizedBy("RecordAndPostEvent").Done())
      .Associate("Bookkeeper", "PostJournalEntry")
      .View("Ledger core", ViewKind.Class, static view => view
        .Show("JournalEntry", "JournalLine", "Account"))
      .View("Journal entry states", ViewKind.StateMachine, static view => view
        .Show("JournalEntryMachine"))
      .Build();
}
```

Slice contribution. The file name does not end in `-model.cs`. Strings name other slices.

```csharp
namespace TimeWarp.Financial.Features.Ledger;

internal static class LedgerModels
{
  internal static ModelBuilder Contribute(ModelBuilder model) => model
    .Package("Ledger", static package => package
      .Enumeration("EntryState", static enumeration => enumeration
        .Literal("Draft").Literal("Posted").Literal("Reversed"))
      .Class("JournalEntry", static journalEntry => journalEntry
        .Attribute("Date", "DateOnly").Attribute("State", "EntryState"))
      .Class("JournalLine", static journalLine => journalLine
        .Attribute("Currency", "Currency").Attribute("Side", "Side"))
      .StateMachine("JournalEntryMachine", className: "JournalEntry", enumeration: "EntryState")
      .Interaction("RecordAndPostEvent", static interaction => interaction
        .Actor("Bookkeeper").Participant("ReaEvents").Participant("Ledger")
        .Call("ApplyPostingRule", "ReaEvents", "Ledger")))
    .Package("ChartOfAccounts", static package => package
      .Class("ChartOfAccounts", static chartOfAccounts => chartOfAccounts
        .Attribute("Name", "string"))
      .Class("Account", static account => account.Attribute("Side", "Side")))
    .Depends("Ledger", "ChartOfAccounts")
    .Association(
      "JournalLine", "Account", "1",
      "Account", "Postings", "0..*",
      end2: static end => end.NonNavigable());
}
```

`JournalLine.Account` navigates to `Account`, owned by `ChartOfAccounts`, so `Depends("Ledger", "ChartOfAccounts")` is required. The reverse end is non-navigable, so it is not a second edge. `Currency` and `Side` are model-level, so `JournalLine` and `Account` do not need a dependency for them. `Participant("ReaEvents")` does not need `Depends("Ledger", "ReaEvents")`. `Participant("Ledger")` matches that package and no class or actor, so it resolves with no pin. `Participant("ChartOfAccounts")` matches the package and the class of that name, so it is an ambiguity error until `.AsPackage()` or `.AsClass()`.

`View("Ledger core")` draws `JournalEntry`, `JournalLine`, `Account`, and the enumerations those attributes name: `EntryState`, `Currency`, and `Side`. Class `ChartOfAccounts` is not in the shown set, so the view does not draw it. The view omits any association whose other class is hidden. The domain tests call `Definition().CheckLinkedMachines(...)` with `JournalEntryMachine`'s `StateMachineDefinition`. `Build()` alone accepts the model before that call.

## Diagnostics the implementer allocates

Task `091-002` allocates `UM` ids, in this order, on the model package. Task `091-003` allocates the next `RMR` ids after `RMR009`, in the reader order below. Messages name the element.

| Rule | Severity | When |
| --- | --- | --- |
| `Records(On)` on a model | Error | `Build()` |
| Duplicate class, enumeration, machine, or interaction name | Error | `Build()` and the reading |
| Class, state machine, interaction, or use case declared outside a package | Error | `Build()` |
| Structural reference with no allow edge | Error | `Build()` and the reading |
| State machine `className` is not a class | Error | `Build()` |
| State machine `enumeration` is set and is not an enumeration | Error | `Build()` |
| `RealizedBy` or `RealizedByPackage` names an unknown element | Error | `Build()` |
| Ambiguous lifeline or participant, including unqualified `ChartOfAccounts` | Error | `Build()` |
| Interaction actor names no declared actor, when the model has actors | Error | `Build()` |
| Unresolved lifeline or participant (zero matches) | Warning | `Build()` returns |
| Message name is not an operation of a class that declares operations | Warning | `Build()` returns |
| `CheckLinkedMachines` name absent, or state ids differ | Error | The test hook |
| `Compose` target is not in the compilation | Error | Reading. No view draws |
| `Compose` body is not one fluent chain, or the compose stack repeats | Error | Reading |
| Machine chain absent, partial read | Warning | Reading. That state view does not draw |
| Machine chain absent, `MachineLinkResolution.Required` | Error | Reading. That state view does not draw |
| Machine chain present and state ids differ | Error | Reading, both modes |

## Implementation order

| Order | Where | What |
| --- | --- | --- |
| 1 | `091-001` in this repo | Public `PackageConformance.AllowsReference`, one implementation with the existing allow-set. |
| 2 | `091-002` in this repo | `TimeWarp.Ramani.Model` runtime: `Compose`, ownership, model-level enumerations, views, links, `CheckLinkedMachines`. Depends on `091-001`. |
| 3 | `091-003` in this repo | Roslyn `ReadUnified` returns `UnifiedCompilationReading`. Existing `Read` overloads stay fragment lists. Per-view `ModelViewReading`, `Compose` across trees, staged machine resolution. Depends on `091-002`. |
| 4 | `091-004` in this repo | DevTools seventh reader calls `ReadUnified`, one diagram entry per view. Depends on `091-003`. |
| 5 | A task filed in `timewarp-dev-tools-app` after `091` merges | Discover `Model.Named` roots and contribution files in the working tree and in the comparison commit, and pass both texts to `ReadUnified`, as "Workspace discovery" requires. Then the tree is model, package, elements, and views, and cross-references are the reading's links. Fragments keep folder grouping and, in a repository with no unified model, `Related`. Feeding DevTools a project compilation stays that repo's task 063. Until the workspace supplies the contribution, a one-file `Compose` is an error reading. |
| 6 | A task filed in `timewarp-financial` after the package ships | Move the task 016 chains onto this DSL. Domain tests call `CheckLinkedMachines`. Contribution files under a feature tree do not use the `*-model.cs` suffix. PR 60 stays the consumer. This repo does not edit it. |

`Depends on` in each child kitchen is the schedule. `ganda kanban depend` lands a kitchen on the default branch, so these children record the edge in `task.md` and keep `Lands-with: 091`.

## Workspace discovery

This is the handoff for the `timewarp-dev-tools-app` task in row 5. This repo does not implement it.

`ModelWorkspace` builds the current source map and the comparison source map before `ModelIndex.Read` or `ModelIndex.Compare` runs. Both maps keep a `.cs` file only when its text contains one of `ClassModel.Named`, `Machine.Named`, `Interaction.Named`, `UseCaseModel.Named`, or `PackageModel.Named`, or when the file name is one of the two profile exceptions. The comparison commit is found with `git grep -F` for those five markers plus `DomainProfile` and `class ProfileAvatarLimits`, and the same predicate runs again. The worked composition root contains `Model.Named`. The worked contribution contains `ModelBuilder Contribute`. Neither string is in that set, so neither file is passed to `ModelIndex`. `ModelIndex.Read` also compiles one file at a time and runs a reader only when that file contains the reader's marker. A contribution file has no fragment marker and no `Model.Named`, so it never starts a reader of its own. The root's composed read has to be given the contribution text.

The app task therefore does all of the following.

- The current-tree filter admits a file whose text contains `Model.Named` (a unified root) or `ModelBuilder Contribute` (a contribution). The comparison `git grep -F` pattern list admits the same two strings, and the comparison predicate keeps those files. The five fragment markers stay.
- For a root, the current read and the comparison read each call `ReadUnified` with a compilation that contains that root and every contribution file discovered for that same tree or that same commit. A root compiled without its contribution is the unresolved-`Compose` error, not a drawing of the model.
- After that reading exists, the explorer tree for a `UnifiedModelReading` is model, then package, then elements, plus a views node, and cross-references are the reading's links. Fragments keep folder grouping. A repository with no unified model keeps `Related`.
- One test uses two files: a composition root (`Model.Named` and `Compose`, and none of the five fragment markers) and a contribution (`ModelBuilder Contribute`, and neither `Model.Named` nor a fragment marker). Discovery for the current tree returns both files. Discovery for a comparison commit that contains the same two files returns both files. The current `ReadUnified` and the comparison `ReadUnified` are each handed both texts. The test fails if either file is dropped, or if either read sees the root without the contribution.

## Deferred

- The class generator reading `Model` chains, and `Records(On)` on a model.
- Object models as views.
- A box-count diagnostic.
- Promoting the operation-name warning to an error. The proving ground declares no operations.
- A Blazor component that takes a `ModelDefinition`. The first host is the DevTools SVG.
- A new slice-isolation analyzer, and any change to `PackageConformance.Check` for observed code edges.
