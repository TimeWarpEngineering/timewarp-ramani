# Glossary

Shared meanings for words this repository uses.

When an agent or reviewer has to ask what a term or acronym means, or sees one used two ways, the definition goes into `glossary.md` in the same PR.

## Terms

| Term | Meaning |
|------|---------|
| Ramani | TimeWarp's home for UML modeling DSLs. The name is Swahili for map. |
| Class model | A UML 2.5.1 structural model (classes, attributes, associations, generalizations, enumerations, invariants) authored with `ClassModel.Named`. |
| Interaction | A UML 2.5.1 interaction (chapter 17), the model behind a sequence diagram, authored with `Interaction.Named` in `TimeWarp.Ramani.Interactions`. |
| Lifeline | One participant in an interaction. It may be drawn as an actor and may name a class in a bound class model. |
| Message | One communication in an interaction: a synchronous call, an asynchronous signal, a reply, a create, a delete, or a found or lost message. |
| Combined fragment | A region of an interaction under one operator (`alt`, `opt`, `loop`, `par`, `break`, `critical`, `neg`, `ref`, `seq`, `strict`, `ignore`, `consider`) and one or more operands. An operand may carry a guard. |
| Interaction use | A reference from one interaction to another interaction in the same model. The use graph is acyclic. |
| Execution specification | The activation of a lifeline between a synchronous call and its reply. Pele draws it as a bar on the receiving lifeline. |
| Gate | The named end of a found or lost message that is not a lifeline of this interaction. |
| Use case model | A UML 2.5.1 use case model (chapter 18): actors, subjects, use cases, extension points, include, extend, and generalization, authored with `UseCaseModel.Named` in `TimeWarp.Ramani.UseCases`. `DefinitionValidator` checks it with rules UC001 to UC008. |
| Profile | A UML 2.5.1 profile (clause 12.3): an abstract class deriving `Profile` that owns stereotypes as nested records. A class model applies it with `ApplyProfile<T>()` (the ProfileApplication). |
| Stereotype | A record nested in a profile, deriving `Stereotype`, that extends one or more metaclasses (`[Extends]`). Applied to a model element with `.Apply(new X(...))`. |
| Tagged value | The value of one stereotype tag (stereotype property) on one element. Tags are the stereotype record's primary-constructor parameters, and their values are compile-time constants. |
| Package model | A UML 2.5.1 package model (clause 12, with Dependency from clause 7): packages, nesting, package import, package merge, and dependency, authored with `PackageModel.Named` in `TimeWarp.Ramani.Packages`. It declares which dependencies are allowed. `DefinitionValidator` checks it with rules PK001 to PK005. `PackageConformance.Check` judges observed edges (PK010 to PK012). |
| Unified model | One semantic UML model authored with `Model.Named` in `TimeWarp.Ramani.Model`. It owns packages and their elements once. Named views draw subsets. Contract: `documentation/unified-model.md` (task 091). |
| Diagram view | A named projection of one unified model (`View(name, ViewKind, ...)`). It draws a subset. It does not copy definitions or add a dependency. |
| Compose | The call that adds a slice contribution to a unified model (`Compose(LedgerModels.Contribute)`). The use-case relationship keeps the name `Include`. |
| UML package | A named package in a package model. It may name a parent package and one bound name, a C# namespace or an assembly name. Distinct from a NuGet package. |
| Package import | A package's use of another package (UML PackageImport). The importer may depend on the imported package. A public import does not allow a further package to depend on the imported package. |
| Package merge | A receiving package takes another package's contents (UML PackageMerge). The receiver may depend on the merged package, and the merged package's bound names also count as the receiver's. A source-only package is this relationship. The model does not compute merged contents. |
| IsolateChildren | The group rule on a package model: the children of one package, and packages nested under different children, do not depend on each other unless the depending package declares its own dependency, import, or merge to the other. |
| Subject | The system a use case belongs to, drawn as a system boundary (`systemBoundary` in Pele's `usecase-beta`). It may name the class or component that implements it. |
| Extension point | A named point in a use case where an extending use case may add behavior. An extend names one or more of them. |
| Invariant | A named C# boolean expression on a class. The generator pastes it into the record, and `Violations()` reports each one that does not hold. |
| Operation | A UML 2.5.1 behavioral feature of a class (clause 9.6), declared with `Operation<T>("Name")`. It has parameters, an optional return type, and named preconditions and postconditions. The generator emits a public method with that signature, backed by a private partial `NameCore` the author implements. |
| Precondition | A named static C# lambda over the pre-state, declared with `Pre(name, static e => ...)`. It must hold before the operation runs. |
| Postcondition | A named static C# lambda over the pre-state and the post-state, declared with `Post(name, static (before, after) => ...)`, the way OCL `@pre` reads the value before the call. The post-state is the returned record when the operation returns its own class, otherwise the receiver. |
| Contract guard | The opt-in check `Guarded()` adds to a generated operation: each precondition before `NameCore`, each postcondition after it, and a `ContractViolationException` that names the first condition that does not hold. |
| Object model | A set of UML 2.5.1 instance specifications (clause 9.8) bound to one class model, authored with `ObjectModel.Of(classModel).Instance<T>(...)`. Ramani's class-model conformance fixtures; drawn as an object diagram. `ObjectModelValidator` checks it with rules OM001 to OM009. |
| Instance specification | One named instance in an object model. Its classifier is the generated record `T` passed to `Instance<T>`. |
| Slot | The values an instance gives one attribute. A value is a CLR value or an `ObjectModel.Ref` to another instance (UML InstanceValue). |
| Link | One instance of an association between two instances, written once as a role on the source instance. The opposite end is implied. |
| Materialize | Build the generated records from an object model. One direction of each link holds the full record; the back-reference holds a shell. |
| Shell | A record built for a back-reference during materialization: the same attribute values, empty collection navigations, and shells for its single navigations. An invariant that follows a back-reference to a shell sees empty collections even when the full record has links. |
| Pele | The SVG diagram renderer. A class model is drawn by filling a Pele `ClassDb` and calling `PeleRenderer.RenderClass`. An object model is still drawn as state statements with `PeleRenderer.RenderState`. A package model is drawn by filling a Pele `PackageDiagram` and calling `PeleRenderer.RenderPackage` (`RamaniPackageDiagram`). |
| Static reader | `RamaniModelReader` in `TimeWarp.Ramani.Roslyn`: finds each Ramani model chain in a Roslyn `Compilation` and reads it without running the target code. Each reading carries source spans, diagnostics (the model's own rules, plus RMR001 to RMR009 for what source alone cannot say) and a Pele diagram. |
| Diagrams provider | `TimeWarp.Ramani.DevTools`: the `IDiagramModelReader`s a TimeWarp DevTools host adds with `AddRamaniDiagrams()`, so its Diagrams page draws each Ramani model kind. Each reader builds a one-file `Compilation` and reads it with the static reader. |

## Acronyms

| Acronym | Expansion |
|---------|-----------|
| UML | Unified Modeling Language. Class models in this repo follow UML 2.5.1 chapters 9 to 11, plus multiplicity from clause 7.5.4. Interactions follow chapter 17. Use case models follow chapter 18. Package models follow clause 12, with Dependency from clause 7. |
| SVG | Scalable Vector Graphics. `RamaniClassDiagram.Render` and `RamaniObjectDiagram.Render` return an SVG document. |
