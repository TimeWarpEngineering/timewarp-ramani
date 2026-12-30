# RFC: Unified Model, Package ownership, focused Diagram Views, and cross-diagram links

> **Working material, not a rule.** Decisions are resolved and folded into [`documentation/unified-model.md`](../../../../documentation/unified-model.md) on 2026-12-30. This file is the ballot record. Implement from that spec. Tasks 091-001, 091-002, 091-003, and 091-004 carry the runtime, in that order. Do not implement the runtime from this file.

- **Host task:** `091` in `timewarp-ramani`
- **Date:** 2026-12-30
- **Proving ground:** `timewarp-financial` task 016, open PR https://github.com/TimeWarpEngineering/timewarp-financial/pull/60
- **Out of scope for this pass:** implementing `TimeWarp.Ramani.Model`, the Roslyn reader, or the DevTools reader. No change to the five existing `*.Named` signatures. Object diagrams stay as they are.

## Why this exists

`TimeWarp.Ramani` stores each UML kind as its own builder chain, and each chain is also the diagram. `timewarp-financial` task 016 is the first model-first domain that needs one semantic model, several focused drawings of it, package ownership that matches slice boundaries, and links a tool can follow without guessing names.

A maintainer should be able to adopt the folded design without another ballot on these five questions.

## Out of scope

- Writing the new runtime, Roslyn, or DevTools code in this pass.
- Object models (`ObjectModel.Of`). They stay a separate fragment kind.
- A box-count cap in the library. Four to six elements is the readability target for authors and for Model Explorer on a small screen. It is not a diagnostic.
- A new slice-isolation analyzer. `TWA0009` already rejects a C# type reference from one product slice to another. This design stays inside that rule.
- Moving `timewarp-financial` off PR 60. That repo consumes the package after it exists.
- Replacing `PackageConformance` for observed code edges (Muundo `.slnx` and bound names). The new check is model-internal and calls the same allow-set. It does not take over observed-edge checking.

## Evidence matrix

Paths are in the task 091 worktree unless noted. Claims in this table were read from those files on 2026-12-30.

| Claim | Evidence |
| --- | --- |
| Six fragment kinds, each chain rooted at its own static call. There is no `Model` type and no `View` type. | `RamaniModelKind` is `StateMachine`, `ClassModel`, `ObjectModel`, `UseCaseModel`, `Interaction`, `PackageModel` (`source/timewarp-ramani-roslyn/ramani-model-kind.cs`). `AddRamaniDiagrams` registers one reader per kind (`source/timewarp-ramani-devtools/ramani-diagrams-dev-tools-builder-extensions.cs`). A search of `source/**/*.cs` finds no `Realize` and no view type. |
| The fluent chain is the only front end. A second interpreter (attributes, or a text file) was rejected for machines, and the other DSLs repeat that decision. | `source/timewarp-ramani/machine.cs` Design region. `class-model.cs`, `use-case-model.cs`, `interaction.cs`, and `package-model.cs` say the same. |
| The machine generator emits into the partial class that contains the `Machine.Named` chain. The chain runs twice: runtime definition, and the generator reading syntax. | `machine.cs` Design region, lines 14–17. |
| A package does not own classes, machines, or interactions. It has a name, an optional parent name, and an optional bound namespace or assembly name. | `PackageBuilder.In` and `BoundTo(string)` (`source/timewarp-ramani-packages/package-builder.cs`). `PackageConformance` judges observed edges between bound names, not UML classifiers (`package-conformance.cs` Design region). |
| `Depends(client, supplier)` is the declared allow edge. The allow-set is not transitive and does not cover packages nested under the supplier. `Import`, `Merge`, and `IsolateChildren` are the other edge forms. | `PackageModelBuilder.Depends` (`package-model-builder.cs`). `package-conformance.cs` lines 5–22. |
| Cross-kind bindings that validate today are `Interaction.BoundTo(ClassModelDefinition)` plus a lifeline class name (`IN009`), and `ObjectModel.Of(ClassModelDefinition)`. Message names are not checked against operations. Use cases have no realize link. Machines have no class link. The first draft called `BoundTo` the only such binding. `ObjectModel.Of` is the other. Object models stay out of scope. | `interaction-builder.cs` `BoundTo`. `uml/lifeline.cs` Design region. `definition-validator.cs` lists IN001–IN009. `object-model.cs` `Of`. `use-case-model-builder.cs` has no realize method. |
| Roslyn reads every `Build()` chain in a `Compilation`, tree by tree, without running the target. `BoundTo` / `ObjectModel.Of` can follow a member in another file of that compilation, up to three hops, when the body is one expression. | `ramani-model-reader.cs` Design region and `Read(Compilation)`. `source/timewarp-ramani-roslyn/readme.md` ("When source alone is not enough", and the paragraph on `BoundTo(x)`). |
| DevTools and Model Explorer compile one file. They do not pass the repository compilation into the Ramani readers. | `source/timewarp-ramani-devtools/readme.md` ("How it reads one file"). `timewarp-dev-tools-app` `model-index-server.cs` builds a `SourceFile` from one path and one text. Backlog task 063 records the same one-file limit. |
| `ModelWorkspace` never hands the worked unified root or its contribution to `ModelIndex`. The five fragment markers are the filter for the current tree and for the comparison commit. | `timewarp-dev-tools-app` `model-workspace-server.cs`, read 2026-12-30. `Markers` (line 17) is `ClassModel.Named`, `Machine.Named`, `Interaction.Named`, `UseCaseModel.Named`, and `PackageModel.Named`. The current tree keeps a `.cs` file only when `IsModel` is true (the call at line 85, the method at lines 140–143): the name is `domain-profile-model.cs` or `profile-avatar-limits-ids.cs`, or the text contains one of those five markers. The comparison search (lines 95–105) is `git grep -F` for the same five markers plus `DomainProfile` and `class ProfileAvatarLimits`, then `IsModel` again. The worked root contains `Model.Named` and no fragment marker. The contribution contains `ModelBuilder Contribute` and no fragment marker. Neither file enters `sources` or `previous`. `ModelIndex.Read` (`model-index-server.cs` lines 23–33) then runs a reader only when that one file contains the reader's marker. An index change cannot discover a file this filter dropped, and a root compiled alone does not contain its contribution. The folded spec's "Workspace discovery" section is the app-task handoff, including the two-file discovery and comparison test. |
| Model Explorer groups by the folder after `features/`, otherwise by the parent directory. It does not group by `Package`. | `model-index-server.cs` lines 35–40. The five readers it constructs omit `ObjectModel`. |
| Cross-references compare names and kind flags. A diagram whose name ends in `Machine` also matches the name with that suffix removed. There is no stored link. | `explore-model-contracts.cs` `Related` and `ReferenceTarget`. `Participant` and `Lifeline` match classifiers or packages. `Call` and `Signal` match behavior elements, not operations. |
| One chain is one drawing. "Saved views" in the explorer are named sets of open tabs, not a second projection of one model. | `explore-model-contracts.cs` `Diagram` holds one `Svg`. `ModelIndex.Read` adds one `Diagram` per `ModelReading`. |

### Proving ground (`timewarp-financial` task 016)

All nine chains live under `source/container-apps/web/financial-models/`, namespace `TimeWarp.Financial.Models`. That folder is a sibling of `features/`, not a slice. The only project that compiles it is `tests/container-apps/web/web-domain-tests/web-domain-tests.csproj` (explicit `Compile` and `EmbeddedResource`). Feature folders on that tree are `admin`, `agent-chat`, `agent-links`, `agentic-checkout`, `authorization`, `browser-logs`, `chat`, `feedback`, `hello`, `identity`, `metered-capability`, `profile`, `settings`, and `tip`. There is no `features/ledger/`, `features/rea-events/`, or `features/reconciliation/`. The package model binds those names as future namespaces.

| Chain | File | What it contains |
| --- | --- | --- |
| `PackageModel.Named("Financial slices")` | `financial-packages-model.cs` | 10 packages, each `BoundTo("TimeWarp.Financial.Features.<Name>")`, no parent. 18 `Depends(client, supplier)` edges. No `Import` or `Merge`. |
| `UseCaseModel.Named("Financial capabilities")` | `financial-use-cases-model.cs` | Subject `Books`. Actors `OwnerOperator`, `Bookkeeper`, `BankFeed`, `TaxAuthority`. 24 use cases, all `.In("Books")`. 26 `Associate` edges (lines 40–65) and 6 `Include` edges (lines 66–71). No `Extend` or `Generalize`. No link to an interaction. The first draft of this cell said "Include edges only". That was wrong. Corrected after the ballots. |
| `ClassModel.Named("Financial books")` | `books-model.cs` | `Records(RecordEmission.Off)`. 9 enumerations and 14 classes in one chain, then the associations. This is the 23-box diagram. |
| `Interaction.Named` × 3 | `financial-interactions-model.cs` | `RecordAndPostEvent`, `CloseAndLockPeriod`, `ReconcileBankStatement`. No `BoundTo`. Participants are package names (`Ledger`, `ReaEvents`, …). Actors match the use-case actors. No lifeline names a class. |
| `Machine.Named` × 3 | `fiscal-period-machine.cs`, `journal-entry-machine.cs`, `reconciliation-line-machine.cs` | `FiscalPeriodMachine` / `PeriodState`, `JournalEntryMachine` / `EntryState`, `ReconciliationLineMachine` / `LineState`. Each file also declares a C# enum with the same literals as the class-model enumeration of that name. The machine partial class is what the generator fills. |

The books enumerations are `Currency`, `AccountClass`, `Side`, `AmountBasis`, `AccountRole`, `PeriodState`, `EntryState`, `LineState`, and `EventKind`. The classes are `LegalEntity`, `ChartOfAccounts`, `Account`, `FiscalPeriod`, `FxRate`, `SourceDocument`, `JournalEntry`, `JournalLine`, `ReaEvent`, `PostingRule`, `PostingRuleLine`, `BankAccount`, `BankStatementLine`, and `ReconciliationMatch`.

Name-matching happens to relate `JournalEntryMachine` to class `JournalEntry` (suffix stripped) and participant `Ledger` to package `Ledger`. It does not relate `ReconciliationLineMachine` to `BankStatementLine` or `ReconciliationMatch`. It does not relate use case `PostJournalEntry` to interaction `RecordAndPostEvent`.

`Depends("Ledger", "Entities")` means Ledger is the client and Entities is the supplier (`Depends(string client, string supplier)`).

## What is not up for a vote

These are constraints the options have to respect. They are not separate decisions.

1. Existing `Machine.Named`, `ClassModel.Named`, `ObjectModel.Of`, `UseCaseModel.Named`, `Interaction.Named`, and `PackageModel.Named` keep their signatures and their current meaning. A repository that never adopts `Model` sees no new required call.
2. The authoring front end stays a fluent chain. Attributes and a text DSL were already rejected on `Machine`.
3. State-machine chains stay inside the partial class the generator compiles. A `Model` chain must not become a second home for `Machine.Named`, or the generator and the runtime chain diverge.
4. `PackageConformance.Check` stays the checker for observed bound-name edges. Model-internal UML edges reuse that allow-set. They do not grow a second dependency language.
5. `TWA0009` is namespace law. A file under `features/ledger/` is slice-owned only when its namespace is under SliceRoot. A string literal that names another slice is not a type reference.
6. This pass does not add the implementation. Child tasks wait until the ballot is folded in.

## Decision 1 — Model vs Diagram View separation

**Question.** How does one UML model own packages, classes, enumerations, state machines, use cases, and interactions once, while named diagram views draw focused subsets?

### Option A — `Model.Named` owns elements; `View` projects one kind by name (author lean)

`Model.Named` is a new chain. Classes, enumerations, use cases, and interactions are declared on it once. Each view names a diagram kind and the elements it draws. A class view draws the named classes and the enumerations those classes' attributes reference, unless the view calls `HideEnumerations()`. A view may name elements from several packages. The view does not copy definitions and does not add a dependency.

State machines stay `Machine.Named<TState, TContext>` on their partial class. The model records the machine by name (Decision 4), it does not wrap the machine builder.

Object models are not views in this version.

Internally the model lowers to the builders that already exist: one `ClassModelDefinition` for every class and enumeration (so today's association rules and the class diagram writer still apply to a subset), one `PackageModelDefinition` for packages and edges, one interaction definition per interaction, one use-case definition for the use cases. Views filter those definitions at draw time. There is no second drawing engine.

`Records(RecordEmission.On)` on a `Model` is an error until a later task teaches the class generator to read `Model` chains. `Records(Off)` is the legal setting, which is what `Financial books` already uses. Standalone `ClassModel.Named` keeps `Records(On)`.

No diagnostic fires because a view has more than six elements.

### Option B — Keep the five fragment chains; add a filter type beside each

`ClassDiagram.Of(definition).Show(...)` (and the same for the other kinds) draws a subset. Nothing owns a class and a machine together. Package ownership and cross-kind links stay extra maps the author maintains beside the fragments.

### Option C — Status quo

A focused drawing is a second chain that repeats the types it shows. Model Explorer keeps one SVG per chain.

### Trade-offs

| | A | B | C |
| --- | --- | --- | --- |
| One definition, many drawings | Yes | Per kind only | No |
| Fits the financial 23-box case | Views over one books model | A class filter only; packages and links still fragmented | Copy the classes into three chains |
| Generator risk | Machines stay where the generator looks. Class records on a Model wait for a follow-up. | None, filters sit on today's definitions | None |
| New public surface | One package, one chain | One filter type per kind | None |
| Compact for agents | Names in `Show`, definitions once | Definitions once per kind, still five files to keep aligned | Repeated definitions |

**Author lean: A.** B solves the unreadable class diagram and leaves the rest of the task open. C is the limitation this RFC exists to close. The generator constraint is why A does not inline `Machine.Named`.

## Decision 2 — Multi-file composition across slices (`TWA0009`)

**Question.** How is one model composed from slice-owned `.cs` files without a single monolithic file and without a product slice referencing another product slice?

Today the financial chains are already outside SliceRoot: namespace `TimeWarp.Financial.Models`, folder `financial-models/`, compiled by the domain test project. The bound namespaces (`TimeWarp.Financial.Features.Ledger` and the rest) have no folders yet. The design has to be legal both for that composition root and for a later file whose namespace is `TimeWarp.Financial.Features.Ledger`.

### Option A — Explicit `Include` of a contribution method (author lean)

A composition root outside SliceRoot calls each slice:

```csharp
namespace TimeWarp.Financial.Models;

internal static class FinancialModel
{
  internal static ModelDefinition Definition() =>
    Model.Named("TimeWarp.Financial")
      .Include(LedgerModels.Contribute)
      .Include(ReaEventModels.Contribute)
      .Include(ReconciliationModels.Contribute)
      .Build();
}
```

`Contribute` is `static ModelBuilder Contribute(ModelBuilder model)`. Its body is a fluent chain on that parameter (expression-bodied, or a single return of a chain). The Roslyn reader replays that method the way it already replays a configure lambda. The method is named by the `Include` argument, so this is not the three-hop `BoundTo` search.

The contribution's declaring type may live in the product slice namespace, in a file under that slice. It may name other slices only with strings (`Depends("Ledger", "ChartOfAccounts")`, association end type names, lifeline names). It must not call another product slice's method. That call would be a C# reference, and `TWA0009` already rejects it. This RFC does not add an analyzer.

The composition root's namespace stays outside SliceRoot, so Outside → product is legal. `TimeWarp.Financial.Models` is that root for the proving ground. Deleting a slice deletes its `Contribute` method. The root's `Include` line is then an ordinary compile error, the same signal as any other slice deletion.

A host that holds the project `Compilation` sees every included chain. A one-file host that cannot resolve `Include` produces an error reading and does not draw the fragment as if it were the whole model (Decision 5). Runtime `Build()` is an ordinary call: the C# compiler has already bound `Include`.

### Option B — One partial class, files placed in feature folders

`partial class FinancialModel` is split across files. Roslyn already reads every tree and needs no `Include` follower. Partials share one namespace. That namespace has to sit outside SliceRoot, otherwise the partials are one product slice and cannot be split across Ledger and Reconciliation. A file under `features/ledger/` whose namespace is `TimeWarp.Financial.Models` is not slice-owned: the analyzer's slice id is the namespace, not the folder.

### Option C — Implicit merge of every `Model.Named("TimeWarp.Financial")`

Every chain with the same name in the compilation is one model. There is no root to read. Two unrelated models that share a name become one model. Declaration order follows compilation order.

### Trade-offs

| | A | B | C |
| --- | --- | --- | --- |
| Slice-owned file (namespace under SliceRoot) | Yes, the contribution method | No, one namespace outside the slices | Only if each chain's class is in that slice, and then the chains cannot call each other |
| Reader cost | Replay one named method per `Include` | None beyond today's tree walk | Merge pass, plus a rule for duplicate element names |
| Who composes the model | The `Include` list, greppable | The partial list, also greppable | Every matching name, not greppable as a list |
| Accidental merge | No | No | Yes |
| One-file DevTools / Model Explorer | Error until the host passes the contributing trees | Same, unless every partial is pasted into one file | Same |

**Author lean: A.** B is easier on the reader and fails the slice-ownership half of the question, because the folder is not the slice. C hides the composition and merges on a collision. The financial models can keep living in `TimeWarp.Financial.Models` as the root, and only the slice that actually owns elements gains a `Contribute` method when that slice exists.

## Decision 3 — Package ownership and dependency validation

**Question.** How does a package own its classes, state machines, and interactions, and how do cross-package references get checked against the declared package edges?

### Option A — Nested package scope; reuse the existing allow-set (author lean)

Elements are declared inside `Package(name, configure)`. That package owns them. A package with no elements is legal (a boundary reserved before its types exist, as `FxRates` is today). An element declared on a `Model` has exactly one owning package. Actors and subjects are model-level; they are not packaged. Use-case `In(subject)` stays the subject, and it is not ownership.

```csharp
.Package("Ledger", static package => package
  .Enumeration("EntryState", static enumeration => enumeration
    .Literal("Draft").Literal("Posted").Literal("Reversed"))
  .Class("JournalEntry", static journalEntry => journalEntry
    .Attribute("State", "EntryState"))
  .StateMachine("JournalEntryMachine", className: "JournalEntry", enumeration: "EntryState")
  .Interaction("RecordAndPostEvent", static interaction => interaction
    .Actor("Bookkeeper").Participant("Ledger")))
```

Associations stay on the model, with the same signature they have on `ClassModelBuilder`, because a cross-package association is not inside one package. `Depends`, `Import`, `Merge`, and `IsolateChildren` stay on the model with the same signatures they have on `PackageModelBuilder`. `BoundTo(namespace)` stays on the package and still means the C# namespace or assembly. It does not assign UML elements to the package. `Records(Off)` models have no CLR types to discover.

At `Build()`, and in the Roslyn reading, each of these is a reference from the owning package of the source to the owning package of the target:

- a navigable association end (a non-navigable end is not a reference)
- a generalization, from the specific to the general
- an attribute type, operation parameter, or return type that names a class or enumeration in the model
- a lifeline bound to a class or a package (Decision 4)
- a state-machine class link, and a state-machine enumeration link when one is set

`string`, `decimal`, `bool`, `DateOnly`, and any other name that is not a class or enumeration of this model are not references. Same-package references are allowed. A cross-package reference is allowed only when `PackageConformance`'s allow-set would allow a reference edge between those two package names (own `Depends` / `Import` / `Merge`, inherited allow when the package declares none, `IsolateChildren` / PK012 behavior unchanged). The check calls that rule. It does not reimplement a shorter one and it does not walk suppliers transitively.

A missing allow edge is an error and names both packages, the element, and the `Depends` (or `Import` / `Merge`) that would allow it. `PackageConformance.Check` is still how a host checks observed code edges against `BoundTo` names.

### Option B — Ownership is the `BoundTo` namespace

A class belongs to the package whose bound namespace contains it. Machines and interactions belong only if they carry a namespace too. `Financial books` uses `Records(Off)` and has no CLR types, so this option does not own those classes. It also does not own an interaction whose participants are package names.

### Option C — Flat `.In("Ledger")` on every element

Same allow-set as A. The package name is repeated on each element instead of a nested scope. Closer to today's `UseCase.In(subject)` and `Package.In(parent)`.

### Trade-offs

| | A | B | C |
| --- | --- | --- | --- |
| Owns classes on a `Records(Off)` model | Yes | No | Yes |
| Owns machines and interactions | Yes, by declaration | Only with an extra namespace convention | Yes |
| `BoundTo` keeps its meaning | Yes, code binding only | Overloaded as ownership | Yes |
| Boilerplate | One package lambda | None, and it does not work for this proving ground | Package name on every element |
| Allow-set | The one `PackageConformance` already implements | A new namespace matcher | Same as A |

**Author lean: A.** B cannot see the financial classes. C is the same rule with more repetition; nested scope matches `Package(name)` followed by a configure lambda, which the Roslyn replayer already knows how to read. Associations stay outside the package lambda so a Ledger contribution can name an Entities class by string without a C# reference to that slice.

## Decision 4 — Typed cross-diagram links

**Question.** Which links are validated bindings, and which stay lightweight?

### Option A — Kind-specific bindings, severity matched to what the proving ground can know (author lean)

| Link | Rule | Missing or wrong |
| --- | --- | --- |
| State machine → class | Required on every `StateMachine` registration. `className` is a class in the model. | Error at `Build()` |
| State machine → enumeration | Optional `enumeration:` name. When set, the enumeration's literals and the machine's state ids are the same set. The machine chain itself stays on the partial class. Runtime `Build()` checks the class and, when the enumeration is set, the literal names only if the caller also supplies the machine's state names through `CheckLinkedMachines`. The Roslyn reading, looking at the compilation, checks the literals against the `Machine.Named` chain. | Error when the link is set and the sets differ. Omitted enumeration is legal. |
| State machine exists | `Build()` does not load the machine (model-first: the chain may land in a later edit). `CheckLinkedMachines(definitions)` is the test hook and errors when the name is absent. The Roslyn reading errors when the compilation has the model and no `Machine.Named` with that name. | Error on the hook and on the reading. `Build()` alone does not fail. |
| Use case → interaction | Optional `.RealizedBy("RecordAndPostEvent")`. | Unknown name is an error. Absence is legal (24 use cases, 3 interactions). |
| Use case → package | Optional `.RealizedByPackage("Ledger")`. | Unknown name is an error. Absence is legal. |
| Lifeline or participant | Inside a model, an unqualified name must match exactly one package, class, or model-level actor. `.AsPackage()`, `.AsClass()`, or `.AsActor()` pins it. A lifeline `className` still means a class, and `IN009` applies against the model's class definition. | Ambiguous name is an error. Zero matches is a warning, so a sketch still builds. |
| Actor on an interaction | When the model declares any actors, an interaction actor names one of them. | Error. A model that declares no actors keeps today's free actor names. |
| Call / Signal / Reply vs operations | When the receiver lifeline is bound to a class that declares at least one operation, the message name should be one of those operations. | Warning. A class with no operations produces no finding. Financial classes today have invariants and no operations, so the books interactions stay quiet. |
| Include, extend, generalize, fragments, notes, guards, interaction `Use` / `Also` | Unchanged, already validated inside their own definition. | Existing diagnostics. |
| Object model links | Not in this version. | — |

Two packages must not register the same machine name, the same class name, or the same interaction name. That is an error.

`ReconciliationLineMachine` is registered on the package that owns `BankStatementLine` (or `ReconciliationMatch` if that is the class the author names). The link is the class argument, not a `Machine` suffix.

### Option B — Every new link is a warning

Same spellings as A. Unknown classes, unknown realizations, ambiguous lifelines, and missing allow edges from Decision 3 are warnings. `Build()` succeeds. The explorer shows the finding and still draws.

### Option C — Do not extend the DSL

Model Explorer keeps `Related`: suffix stripping, and the first element whose name and kind flags overlap. Authors encode links by choosing names (`JournalEntryMachine` beside `JournalEntry`).

### Trade-offs

| | A | B | C |
| --- | --- | --- | --- |
| `PostJournalEntry` can point at `RecordAndPostEvent` | Yes, optional and checked | Yes, a typo only warns | No, the names differ |
| `ReconciliationLineMachine` points at a real class | Required class argument | Warning if the class is absent | No match after suffix stripping |
| Sketching a lifeline before the class exists | Warning | Warning | Silent heuristic |
| A bad `Depends` can ship | No, Decision 3 errors stand | Yes, if B also softens Decision 3 | Not checked |
| Standalone `Interaction.Named` | Unchanged. These rules apply on a `Model` | Unchanged | Unchanged |

**Author lean: A.** C is the heuristic the task is replacing. B makes a wrong realize link look like a successful model in the test suite, which is where `Financial books` is reviewed (the domain test project is what compiles these files). Warnings remain the right severity where the proving ground has nothing to check yet (operations) or where a name is still a sketch (unresolved lifeline).

## Decision 5 — Roslyn, DevTools, and Model Explorer contract, and compatibility

**Question.** How do readers expose `Model → Package → elements + views` and real cross-references, while today's fragments keep working?

### Option A — Additive package and a seventh reading (author lean)

New package `TimeWarp.Ramani.Model` (project `source/timewarp-ramani-model`). It references the existing DSL packages (`TimeWarp.Ramani`, `TimeWarp.Ramani.Classes`, `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Interactions`, `TimeWarp.Ramani.Packages`). Those packages do not reference it, so their public surface and their dependency edges stay put. Interactions already reference Classes, because of `BoundTo`. Packages does not reference Classes, and it should not start.

`Model.Named(...).Build()` returns a `ModelDefinition` a test can hold without Roslyn: packages, elements with owners, views, links, and the diagnostics from Decision 3 and Decision 4. It also exposes the lowered `ClassModelDefinition`, `PackageModelDefinition`, interaction definitions, and use-case definition so existing drawers and `PackageConformance.Check` run on them.

Roslyn gains `RamaniModelKind.Model`. `RamaniModelReader.Read(Compilation)` returns a `ModelReading` beside the fragment readings that still come from any nested or standalone chains. The reading carries packages, elements (kind, name, owning package, span), views, links (resolved or a diagnostic), and diagnostics. `Include` methods in other trees of that compilation are part of the reading. A `Build()` nested inside a contribution is not published as a second top-level model.

`TimeWarp.Ramani.DevTools` registers a seventh reader in `AddRamaniDiagrams`. Each view is one diagram entry (one SVG), produced by filtering the lowered definition and calling the existing Pele writer. The sidebar group is the model name, then the view name. A fragment chain is still its own group, as today.

A one-file compilation that contains `Include` and cannot see the target method is an error reading: diagnostics set, `CanRender` false, no SVG that pretends to be the whole model. A one-file `Model` chain with no `Include` still reads. Fragment readers do not change their one-file behavior. Task 063 remains the work that feeds DevTools a project compilation; this decision says a composed model is complete only when that compilation contains the contributions. It does not do task 063's implementation.

Model Explorer (`timewarp-dev-tools-app`, downstream of this repo) changes only after the package exists:

- If the index contains a `ModelReading`, the tree is model, then package, then elements, plus a views node. Cross-references are the reading's links, not `Related`.
- Fragment diagrams, and a repository that has no `Model`, keep folder grouping and `Related`.
- The app's DevTools host today does not call `AddRamaniDiagrams`. That is a host wiring fact, not part of this contract. The contract is the reader and the reading shape.

No existing method signature changes. `Package.BoundTo(string)` and `Interaction.BoundTo(ClassModelDefinition)` keep their meaning on fragments. On a model, lifelines resolve inside the model, so `BoundTo` is not required there. Calling it on an interaction that is also a standalone fragment remains legal.

### Option B — Infer the tree in Model Explorer only

No new package. The app joins fragments whose names overlap and invents packages from `PackageModel` plus folder groups. Views stay "open a second chain". `Build()` in the financial test project gains no ownership check.

### Option C — Replace the fragment roots with `Model`

`ClassModel.Named` and the others become obsolete in the same release. Every sample, the Blazor demo, and every consumer chain must move.

### Trade-offs

| | A | B | C |
| --- | --- | --- | --- |
| Tests can `Build()` ownership without Roslyn | Yes | No | Yes, after a breaking move |
| Fragments keep working | Yes | Yes | No |
| Explorer shows real links | After the downstream app task, from `ModelReading.Links` | Heuristic only | Yes, and every old file breaks |
| New NuGet | One, `TimeWarp.Ramani.Model` | None | None, but major breaks across the existing packages |
| One-file composed model | Error, not a silent partial drawing | Explorer still draws each file | Same host limit |

**Author lean: A.** B cannot answer Decisions 1–4, because those are authoring rules, not an explorer skin. C contradicts the compatibility constraint. A new package is the way to reference all five DSLs without making Packages depend on Classes or teaching every existing package about views.

## Sketch — `TimeWarp.Financial` after the design

Not implemented. This is the shape a later task would write. Ellipses stand for invariants and associations copied from `books-model.cs`, not for new rules.

Composition root, outside SliceRoot, in `financial-models/`:

```csharp
namespace TimeWarp.Financial.Models;

internal static class FinancialModel
{
  internal static ModelDefinition Definition() =>
    Model.Named("TimeWarp.Financial")
      .Include(LedgerModels.Contribute)
      .Include(ReconciliationModels.Contribute)
      .Actor("OwnerOperator").Actor("Bookkeeper").Actor("BankFeed").Actor("TaxAuthority")
      .Subject("Books")
      .Package("Reporting", static package => package
        .UseCase("PostJournalEntry").In("Books").RealizedBy("RecordAndPostEvent").Done())
      .Depends("Reporting", "Ledger")
      .View("Ledger core", ViewKind.Class, static view => view
        .Show("JournalEntry", "JournalLine", "Account", "FiscalPeriod"))
      .View("Posting rules", ViewKind.Class, static view => view
        .Show("ReaEvent", "PostingRule", "PostingRuleLine", "JournalEntry")
        .HideEnumerations())
      .View("Reconciliation", ViewKind.Class, static view => view
        .Show("BankAccount", "BankStatementLine", "ReconciliationMatch", "JournalLine"))
      .View("Journal entry states", ViewKind.StateMachine, static view => view
        .Show("JournalEntryMachine"))
      .Build();
}
```

Slice contribution. Namespace is the slice. Strings name other slices. There is no type reference to Reconciliation or ChartOfAccounts.

```csharp
namespace TimeWarp.Financial.Features.Ledger;

internal static class LedgerModels
{
  internal static ModelBuilder Contribute(ModelBuilder model) => model
    .Package("Ledger", static package => package
      .Class("JournalEntry", static journalEntry => journalEntry
        .Attribute("Date", "DateOnly").Attribute("State", "EntryState"))
      .Class("JournalLine", static journalLine => journalLine
        .Attribute("Debit", "decimal").Attribute("Credit", "decimal"))
      .StateMachine("JournalEntryMachine", className: "JournalEntry", enumeration: "EntryState")
      .Interaction("RecordAndPostEvent", static interaction => interaction
        .Actor("Bookkeeper").Participant("ReaEvents").Participant("Ledger")
        .Call("ApplyPostingRule", "ReaEvents", "Ledger")))
    .Depends("Ledger", "Entities")
    .Depends("Ledger", "ChartOfAccounts")
    .Association("JournalLine", "Account", "1", "Account", "Postings", "0..*",
      end2: static end => end.NonNavigable());
}
```

The navigable end is `JournalLine.Account` → `Account`. If `Account` is owned by `ChartOfAccounts`, the `Depends("Ledger", "ChartOfAccounts")` edge allows it. The reverse end is non-navigable, so it is not a second edge.

The three machine partial classes stay in the composition root (or in the owning slice when that slice is the partial class's namespace). They keep `Machine.Named<EntryState, object>("JournalEntryMachine")` and the rest of the chain. The domain tests call `FinancialModel.Definition().CheckLinkedMachines(...)` with those three definitions.

`View("Ledger core")` draws four classes plus `EntryState`, because `JournalEntry.State` names it. `View("Posting rules")` hides enumerations. Neither view repeats attributes.

## Reviewer opinions

Reviewers append a ballot under this heading. The author does not rewrite a ballot. The template is:

```markdown
### <agent/model name> — <date>
**Overall:** <one line>
**Decision 1 (Model vs View):** <A|B|C or a named third option> — <why>
**Decision 2 (multi-file composition):** <A|B|C or a named third option> — <why>
**Decision 3 (package ownership):** <A|B|C or a named third option> — <why>
**Decision 4 (typed links):** <A|B|C or a named third option> — <why>
**Decision 5 (reader contract):** <A|B|C or a named third option> — <why>
**Anything the author missed:** <…>
```

### Opus 5.6 (`claude-opus-5-6`) — 2026-12-30

**Overall:** The direction is right (A on 1, 2 and 5), but Decisions 3 and 4 as written reject the proving ground's own interactions, so amend them before fold-in.

**Decision 1 (Model vs View):** A — It is the only option that gives `timewarp-financial` one definition with several drawings across packages. Keeping `Machine.Named` in its partial class is correct, because the generator emits there (`machine.cs` Design region). `Records(On)` as an error is acceptable, since `Financial books` already uses `Off`. The spec should also say what a class view does with an association whose other end is not shown. I would omit it, with no diagnostic.

**Decision 2 (multi-file composition):** A, with three amendments — B's shared namespace cannot be slice-owned under TWA0009, and C merges by accident.
- **Rename it.** `Include` already means the UML relationship (`.Include("SaleInvoice", "ApplyPostingRule")`), and use cases move onto this builder. Use `Compose` or similar.
- **Correct the reader cost.** `ChainReplayer.Configure` rejects a method group today (RMR002), and a replayer holds one `SemanticModel`. Following a method into another tree is new work, not the existing lambda replay.
- **State the assembly rule.** `internal` contributions and the root must compile into the same assembly.

**Decision 3 (package ownership):** Third option, "A without lifeline references" — Keep nested ownership, the existing allow-set, and errors for associations, generalizations, attribute and operation types, and state-machine links. Remove "a lifeline bound to a class or a package" from the dependency references. An interaction shows runtime collaboration, and `financial-packages-model.cs` says these edges go through ports, with adapters supplied at the composition root. With the rule as written:
- **`RecordAndPostEvent`:** it fails under every possible owner. Owned by `Ledger`, as in the sketch, it needs `Ledger → ReaEvents`. That forms a cycle with the existing `ReaEvents → Ledger`, which is PK005 unless every edge on it is marked `allowCycle`. Owned by `ReaEvents`, it lacks `ReaEvents → FiscalPeriods`.
- **`CloseAndLockPeriod`:** it passes only if `Reconciliation` owns it. Its natural owner, `FiscalPeriods`, has no edge to `Ledger` or `Reconciliation`.

**Decision 4 (typed links):** A, with amendments — Required machine-to-class links, optional checked `RealizedBy`, and warnings for unresolved sketches are the right severities. Option C cannot link `PostJournalEntry` to `RecordAndPostEvent`. Amendments:
- Lifeline links are for navigation and name checking only, not package dependencies (see Decision 3).
- `ChartOfAccounts` is both a package and a class, so an unqualified lifeline with that name is an error. Say so, and show `.AsPackage()` in the example.
- `Build()` cannot see a missing machine, so the financial tests must call `CheckLinkedMachines`. The spec should make that an explicit adoption step.

**Decision 5 (reader contract):** A — It is additive, leaves standalone fragments alone, and lets tests check ownership without Roslyn. An error reading for an unresolved composition is better than a partial drawing. Two contract fixes:
- **Name:** `ModelReading` is already the DevTools type that `ramani-diagram-model-reader.cs` returns. Use a distinct Roslyn name derived from `RamaniModelReading`.
- **Shape:** `RamaniModelReading` has one `CanRender` and one `Render`. A model with several views needs a per-view render contract, which the RFC does not define.

**Anything the author missed:**
- **False claim:** the proving-ground table says the use-case model has "`Include` edges only". `financial-use-cases-model.cs` has 26 `Associate` edges and 6 `Include` edges. The sketch gives no home for `Associate`. I did not rely on this claim.
- **Shared enumerations break the declared graph.** `Currency` is used by `LegalEntity`, `FxRate`, `JournalLine`, `ReaEvent` and `BankAccount`. Under the natural owners, no single existing package can own it without new `Depends` edges. `Side` has the same problem between `Account` and `PostingRuleLine`. The design needs a shared-kernel package or model-level value types, with a worked example.
- **The allow-set is not callable from a new package.** `PackageConformance.IsAllowed` is private and `AllowedTargets` is internal. The public `Check` works on bound names and lists unbound packages as unclaimed, not as violations. Reuse needs a small public package-name API or `InternalsVisibleTo`, so "their public surface stays put" is not quite true.
- **TWA0009 may not protect these files where they compile today.** The default SliceRoot is `{RootNamespace}.Features`. `web-domain-tests.csproj` sets neither `RootNamespace` nor `TimeWarpSliceRoot`, and I found neither set for it in the props files. By the documented default, `TimeWarp.Financial.Features.*` would fall outside that project's SliceRoot. I inferred this from the skill and project files and did not run the analyzer. Setting `TimeWarpSliceRoot` there would close it.
- **Slice-owned files will not compile yet.** That project globs only `financial-models/*.cs`, so a contribution under `features/ledger/` needs a new `Compile` entry.
- **The sketch is incomplete beyond its stated ellipses.** `LedgerModels` links `EntryState` without declaring that enumeration, and it depends on `Entities` and `ChartOfAccounts`, which no shown code declares. Fold in a version that would pass its own rules.

### Codex adversarial — 2026-12-30

**Overall:** Amend before adoption. The architecture holds, but the financial posting example fails its own dependency rule, and the reader contract needs an explicit answer for incomplete machine resolution.

**Decision 1 (Model vs View):** A — Keep one semantic model and project views. Inlining machines would simplify ownership, but `machine-chain-locator.cs` requires a non-static partial host for generation. Keep the link. Add a package-based class selector so authors can draw every classifier owned by a package without maintaining a second list. `class-diagram-writer.cs` draws the supplied classes and enumerations independently of record emission.

**Decision 2 (multi-file composition):** A — Partials avoid a new method follower, but the financial repo’s `tw-slice-isolation` rules assign ownership by namespace. A shared partial outside SliceRoot cannot represent independently owned product slices. Explicit contributions preserve ownership and deterministic composition. Specify rejection of recursive includes and unsupported method bodies.

**Decision 3 (package ownership):** Nested ownership with separate participation rules — Keep A’s ownership and allow-set for structural references. Treat package participation in an interaction as descriptive unless explicitly declared a dependency. The RFC puts `RecordAndPostEvent` in Ledger, but `financial-packages-model.cs` allows ReaEvents → Ledger. A would require the reverse edge too, creating a PK005 cycle under the existing declarations. `financial-interactions-model.cs` also documents period-close participants whose implementations communicate through ports.

**Decision 4 (typed links):** Staged validation — Error on invalid explicit targets, ambiguous lifelines and verified state-set mismatches. Warn on unresolved sketches, skip operation checks where none exist, and distinguish an unavailable machine source from a confirmed missing machine. Require complete resolution in `CheckLinkedMachines` or a complete compilation. `books-model.cs` declares no operations, and `journal-entry-machine.cs` demonstrates why a single-file reading cannot establish absence.

**Decision 5 (reader contract):** A — A separate runtime package is justified. Folding into Interactions saves a NuGet but adds unrelated DSL dependencies to existing consumers. Folding into Roslyn couples runtime tests to tooling. Keep the seventh reading and require source paths alongside spans for included elements. Resolve the contradictory fragment grouping promises in favor of existing folder grouping, as implemented in `model-index-server.cs`.

**Anything the author missed:** `PackageConformance.AllowedTargets` is internal, and the Packages project grants internal access only to its tests. Specify a shared callable validation API before promising reuse from a new assembly. Also define projection rules for hidden association endpoints and enumeration closure. The full financial `Ledger core` selection includes `Account` and `FiscalPeriod`, whose attributes reference `AccountClass`, `Side` and `PeriodState` in addition to `EntryState`. The advertised five-box result understates the actual drawing.

### Grok reviewer — 2026-12-30

**Overall:** A on all five: one `Model` with focused views, slice-namespace `Include`, nested package ownership, typed links, and an additive reader. B and C each miss that shape.

**Decision 1 (Model vs View):** A — `books-model.cs` is one `Records(Off)` chain (9 enumerations, 14 classes). B only filters a class drawing and still leaves packages, machines, and interactions as separate definitions. C copies types into more chains. A keeps `Machine.Named` on the partial the generator fills (`machine.cs` lines 14–17) and draws subsets of one definition. Standalone `ClassModel.Named` stays.

**Decision 2 (multi-file composition):** A — TWA0009’s slice id is the namespace under SliceRoot, not the folder. B’s partials share one namespace, so a file under `features/ledger/` in `TimeWarp.Financial.Models` is not Ledger-owned. C merges any same name with no greppable root. A’s root stays `TimeWarp.Financial.Models` (outside SliceRoot; Outside → product is legal) and a `Contribute` method may sit in a product-slice namespace using only strings, which is what the nine chains already do. They are compiled only by `web-domain-tests.csproj`.

**Decision 3 (package ownership):** A — B keys off `BoundTo` namespaces, and these classes have no CLR types (`Records(Off)`), so B does not own them. The allow-set is already exact package names, not transitive through suppliers (`package-conformance.cs`). Nested `Package(...)` matches the configure-lambda shape the reader replays and does not change `BoundTo`. C is the same rule with the package name repeated on every element.

**Decision 4 (typed links):** A — `Related` only suffix-strips `Machine` and matches names (`explore-model-contracts.cs`). That ties `JournalEntryMachine` to `JournalEntry` and does not tie `ReconciliationLineMachine` to `BankStatementLine` or `PostJournalEntry` to `RecordAndPostEvent`. Optional `RealizedBy` matches 24 use cases and 3 interactions. The books classes have invariants and no `.Operation`, so an operation warning stays quiet. A wrong class or a bad realize name should fail `Build()` in `web-domain-tests`, which is what compiles these files. Standalone fragments stay as they are.

**Decision 5 (reader contract):** A — `TimeWarp.Ramani.Packages` has no project reference; Interactions already references Classes. A new package can reference all five without reversing that or changing the six roots. C breaks every current chain. B never gives the test project an ownership check. A one-file `Include` must error rather than draw a partial model. `program.cs` does not call `AddRamaniDiagrams`; folder groups and `Related` stay until a `ModelReading` exists.

**Anything the author missed:** `financial-use-cases-model.cs` is not “Include edges only”: lines 40–65 are `Associate`, then six `Include`s. No `Extend` or `Generalize`. `ObjectModel.Of` plus OM001–OM009 is another cross-kind check, so “the only validating cross-kind binding is `Interaction.BoundTo`” is false. Use cases still have no realize link, machines still have no class link, and message names are still not checked against operations. `PackageConformance.Check` looks up `BoundTo` strings, not UML package names, and `AllowedTargets` is `internal`, so “the check calls that rule” is not today’s public API. `Ledger` is not `TimeWarp.Financial.Features.Ledger`. Decision 3’s reference list omits `RealizedBy`, while the sketch pairs Reporting’s realize link with `Depends("Reporting", "Ledger")`. A filtered class view that keeps an association end whose type is outside the view fails CM005 (ends must name a declared class). Attribute types may be external names, so they do not. Under the stated enumeration rule, `View("Ledger core")` also pulls `PeriodState`, `Currency`, `AccountClass`, and `Side`, not only `EntryState`. Package `ChartOfAccounts` and class `ChartOfAccounts` already collide, so an unqualified lifeline of that name is an ambiguity error until pinned. A `Contribute` file under `features/<slice>/**/*-model.cs` is compiled by `feature-filename-grammar.g.props` into product projects. The slice namespace does not require that glob. The test-only compile used today still satisfies TWA0009.

## Re-verification before the tally

Checked on 2026-12-30 against the files named here. These corrections do not pick a winner. They are what the maintainer has in front of them.

| Claim in a ballot or in the first draft | Result |
| --- | --- |
| Use cases are not "Include edges only" | True. Lines 40–65 are 26 `Associate` calls. Lines 66–71 are 6 `Include` calls. The evidence row above is corrected. |
| `ObjectModel.Of` is another cross-kind binding | True. `object-model.cs` takes a `ClassModelDefinition`. The evidence row above is corrected. Object models stay out of scope. |
| A lifeline-as-dependency rule fights the financial edges | True as far as the declared edges go. `Depends("ReaEvents", "Ledger")` is in `financial-packages-model.cs`. There is no `Depends("Ledger", "ReaEvents")` and no `Depends("ReaEvents", "FiscalPeriods")`. `FiscalPeriods` depends only on `Entities`. `Reconciliation` depends on `ChartOfAccounts`, `FiscalPeriods`, and `Ledger`. PK005 (`definition-validator.cs`) errors on a cycle when any edge on it is not marked `allowCycle`. Only a `Depends` edge can be marked. |
| `AllowedTargets` is not callable from a new package | True. `AllowedTargets` is `internal` and `IsAllowed` is `private` (`package-conformance.cs`). `timewarp-ramani-packages.csproj` has `InternalsVisibleTo` for `timewarp-ramani-packages-tests` only. Public `Check` takes observed bound names. |
| A method group is not today's lambda replay | True. `chain-replayer.cs` Design region: "A method group or a delegate variable is RMR002." The replayer is constructed with one `SemanticModel`. Following `Include` into another tree is new reader work. |
| `ModelReading` is already a DevTools type, and a Roslyn reading renders once | True. `ramani-diagram-model-reader.cs` returns `ModelReading` (one SVG). `ramani-model-reading.cs` has one `CanRender` and one `Render()`. `RamaniSourceSpan` already carries `FilePath`. |
| A filtered class model re-checked with CM005 rejects an end whose other class is hidden | True. `definition-validator.cs`: "CM005: an association end or a generalization names a declared class. Attribute types may be C# types that are not in the model." |
| `Ledger core` on the real books classes shows more than `EntryState` | True. `Account` has `AccountClass` and `Side`. `FiscalPeriod` has `PeriodState`. `JournalEntry` has `EntryState`. The sketch sentence that stops at `EntryState` describes the abbreviated classes in the sketch, not `books-model.cs`. |
| `ChartOfAccounts` is both a package and a class | True. `financial-packages-model.cs` and `books-model.cs`. |
| `*-model.cs` under a feature tree is compiled into the product projects | True. `feature-filename-grammar.g.props` has `Compile Include="$(WebFeatureTreeRoot)/**/*-model.cs"`. The domain test project compiles `financial-models/*.cs` only. |
| `Currency` is an attribute type on several classes | True in `books-model.cs`: `LegalEntity`, `FxRate`, `JournalLine`, `ReaEvent`, and `BankAccount`. Where those classes sit in different packages, one owner for `Currency` needs a `Depends` from each user's package. That consequence is not a numbered option. |
| Codex: the machine locator requires a non-static partial host | True for generation. `machine-chain-locator.cs` lines 23–24: the machine type must be a non-static partial class, and every containing type must be partial. The Roslyn reader passes a flag that allows a chain with no generated partial (`machine-chain-locator.cs` lines 44–46). Drawing does not need the partial. Generation does. |

`Ledger` is not a C# namespace on the task 016 tree. The package model does bind it to the string `TimeWarp.Financial.Features.Ledger`. Both sentences are true. The Grok note "Ledger is not `TimeWarp.Financial.Features.Ledger`" does not make the `BoundTo` string false.

Claude's note that `web-domain-tests` may not set `TimeWarpSliceRoot` was not re-run through the analyzer. It is not used as a tally fact.

## Tally

| # | Topic | Opus 5.6 | Codex (adversarial) | Grok | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Model vs View | A | A | A | Folded 2026-12-30. 3–0 A, plus `ShowPackage`. |
| 2 | Multi-file composition | A | A | A | Folded 2026-12-30. 3–0 A. The method is `Compose`. |
| 3 | Package ownership | Third: structural edges only, not lifelines | Third: participation is not a dependency unless declared | A, lifelines are references | Folded 2026-12-30. Steven: structural edges only, lifelines are navigation links, model-level shared enumerations. |
| 4 | Typed links | A, and lifelines are not dependencies | Third: staged validation | A | Folded 2026-12-30. Steven: staged validation. |
| 5 | Reader contract | A | A | A | Folded 2026-12-30. 3–0 A. The Roslyn type is `UnifiedModelReading`. |

### Maintainer resolution (2026-12-30, Steven)

1. **Decision 3 — Resolved (Opus + Codex: structural edges only + model-level shared enumerations):** Validate structural edges (associations, generalizations, attribute/operation types, state-machine links) against package `Depends`/allow-set. Interaction lifelines are collaboration/navigation links, not compile-time `Depends` edges (avoiding `PK005` cycles on `RecordAndPostEvent` and `CloseAndLockPeriod`). Allow model-level shared enumerations/value types (e.g., `Currency`, `Side`) so slices do not need artificial `Depends` edges just to share an enum.
2. **Decision 4 — Resolved (Codex: staged validation):** Error on invalid explicit targets, ambiguous lifelines, and verified state-set mismatches; error on missing linked `Machine.Named` in `CheckLinkedMachines(...)` and complete multi-file compilations where absence is proven; emit a non-fatal warning on partial/single-file Roslyn reads.
3. **All verified ballot constraints below stand** for fold-in (use `Compose` rather than `Include`, public/IVT allow-set API, distinct Roslyn type name with per-view render contract, filter validated model on Class views omitting hidden-endpoint associations, non-`*-model.cs` slice contribution naming, `ChartOfAccounts` disambiguation, `Associate` on model). Proceed with fold-in into `documentation/` and mint ordered implementation child tasks via `ganda kanban reserve --parent 091 --title ...` (`Lands-with: 091`). Do not implement the new runtime/Roslyn/DevTools packages in this PR.

### What the maintainer decides

Resolved on 2026-12-30. The answers are the maintainer resolution above, and they are the rules in `documentation/unified-model.md`. The questions are kept so a reader can see what was open.

1. **Decision 3.** When an interaction lifeline names a package (or a class in another package), is that a dependency the allow-set must permit (author A, Grok), or is it participation that does not require `Depends` (Opus and Codex)? On the proving ground, `RecordAndPostEvent` names both `ReaEvents` and `Ledger`, and the declared edge is only `ReaEvents → Ledger`. Treating both directions as dependencies is a PK005 cycle unless those edges are marked `allowCycle`. `CloseAndLockPeriod` matches the existing edges only when `Reconciliation` owns it. `FiscalPeriods` has no edge to `Ledger` or `Reconciliation`.

2. **Decision 4.** When a Roslyn compilation contains the model and does not contain the linked `Machine.Named` chain, is that an error (author A), or only an error when the compilation is complete enough to prove the machine is absent (Codex)? A one-file read cannot see `journal-entry-machine.cs`. All three ballots keep `CheckLinkedMachines` as the test hook that does require the definitions.

These notes are not extra decisions. They are constraints a fold-in of the unanimous rows should keep:

- Do not name the composition method `Include`. That name is the use-case relationship. The ballots did not pick the replacement.
- `Compose` (or whatever replaces it) of a method group is new reader work. Today's replayer reports a method group as RMR002.
- The allow-set needs a public package-name API, or `InternalsVisibleTo` for the model assembly. `AllowedTargets` is internal.
- The Roslyn type must not be named `ModelReading`. Rendering is per view. One `RamaniModelReading.Render()` draws one diagram.
- A class view filters the drawing of the already validated model. It does not build a second class model and run CM005 on the subset. An end whose other class is outside the view is omitted from that drawing.
- A slice contribution file must not use the `*-model.cs` suffix if it should stay out of the product projects. That glob compiles feature `*-model.cs` files into those projects.
- `ChartOfAccounts` collides as a package name and a class name. An unqualified lifeline of that name is the ambiguity error option A already states.
- `Associate` needs a home on the model. The sketch did not show one. The use-case builder already has it.
