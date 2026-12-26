# Boundary review: static-readers

- Reviewer: claude-opus-5-6 / c539ab82-cc3f-4ffe-b01e-85a8aaee88a3 (2026-12-23)
- Snapshot: b4d8a17c8. The source checkout was at 2679c5b, which differs from it only by this review's own `task.md`.
- Scope: `source/timewarp-ramani-roslyn/` and `source/timewarp-ramani-devtools/`, as listed in `scope.md`.
- Method: the files were read, then the builders and writers they mirror, then the org code they read. No build or test was run, and no finding was reproduced by running code. Each trigger below is a trace through the code.

Path prefixes used below:

- `R/` = `source/timewarp-ramani-roslyn/`
- `T/` = `source/timewarp-ramani-devtools/`
- `GEN/` = `source/timewarp-ramani-generators/`
- `AMURU/`, `GANDA/`, `ARCH/`, `DEVTOOLS/` = the `master` checkouts of timewarp-amuru, timewarp-ganda, timewarp-architecture and timewarp-dev-tools

## Summary

| ID | Kind | Title |
|----|------|-------|
| RR-static-readers-01 | Violation | DevTools cannot draw a machine that names a static method from another file, and both org product machines do |
| RR-static-readers-02 | Violation | A class diagram read from source loses the `{pre, post, guarded}` marker |
| RR-static-readers-03 | Violation | `Elements` lists calls that declare nothing, and DevTools can link a state to the wrong line |
| RR-static-readers-04 | Violation | A class model with an error is reported as one the reader cannot follow |
| RR-static-readers-05 | Violation, constructed | The object reader drops statements it cannot read, without a diagnostic |
| RR-static-readers-06 | Violation, constructed | The reader follows three helper members, not the documented four |
| RR-static-readers-07 | Opportunity | Three writers hold the same state diagram mapping, and no test compares the static one |
| RR-static-readers-08 | Opportunity | Nothing checks that the replay tables cover every builder method |
| RR-static-readers-09 | Opportunity | Each DevTools reader reads all six model kinds and keeps one |
| RR-static-readers-10 | Opportunity | Documentation drift: a rename changed words in comments, and two readmes promise too much |

RR-static-readers-01 matters most. It has the same root cause as open task 051, so the two should be planned together.

## Findings

### RR-static-readers-01

**Violation.** DevTools cannot draw a machine that names a static method from another file, and both org product machines do.

- **Location:** `T/ramani-source-compilation.cs:114-130`; the error comes from `GEN/interpreter/machine-interpreter.arguments.cs:225-247`.
- **Cause:**
  - The provider compiles one file. A type it cannot find becomes an empty stub class.
  - `.Effect(TaskActions.Merge)` then names a method the stub does not have. The interpreter needs the method's symbol, so it reports SM012, or SM013 for a guard. Both are errors, and a reading with an error has no drawing.
  - A guard such as `.When(ArchiveAllowed)`, declared in another part of the same partial class, gets no stub and fails the same way.
  - Lambdas are not affected, because the interpreter copies their text.
- **Trigger (produced):** opening either repository in the DevTools Diagrams page.

  | Machine | What it names from other files |
  |---------|-------------------------------|
  | `GANDA/source/timewarp-ganda-host-checks/task-machine/task-machine-definition.cs` | 29 `TaskActions` method groups and 5 uses of `ArchiveAllowed` |
  | `AMURU/source/timewarp-amuru/json-rpc/json-rpc-session-machine.cs` | `StartChildAsync`, `RunReadyAsync` and `StopChildAsync` on `JsonRpcSessionActivities` |

  These are the only two machines found under `source/` in the org, apart from this repository.
- **Impact:** the page lists each machine with errors about code that is correct, and draws nothing. The provider's Design (`:10-17`) says stubs exist so that a machine split across files can be read.
- **Tests:** the fixture machine in `tests/timewarp-ramani-devtools-tests/fixtures/` uses only lambdas, so the tests do not see this.
- **Small fix:** when the reader only draws, accept a method group that does not bind and use its written text as the label. The `requirePlacement: false` path already marks that case.
- **Larger fix, preferred:** give readers the solution's real compilation.
  - `DEVTOOLS/` hands a reader one file (`source/timewarp-dev-tools-diagrams/reading/i-diagram-model-reader.cs`), although it loads the solution in a workspace.
  - With a real compilation, this finding and task 051 are both solved, and the stub and reference code in `ramani-source-compilation.cs` (199 lines) can go.
  - It needs a contract change in timewarp-dev-tools. Task 051 lists that as its option (c).
- **Recurrence:** a fixture machine with a method group and a guard declared in other files.

### RR-static-readers-02

**Violation.** A class diagram read from source loses the `{pre, post, guarded}` marker.

- **Location:** `R/classes/class-model-conversion.cs:130-144` and `:101-105`; the marker is written by `ClassDiagramWriter.Signature` in `source/timewarp-ramani-classes-pele/class-diagram-writer.cs`.
- **Cause:** the conversion rebuilds each operation without its conditions. The writer decides the marker from those conditions, so it writes none. The conversion later adds the `pre` and `post` lines back, but not the marker.
- **Trigger (produced):** `tests/timewarp-ramani-classes-tests/examples/ledger-model.cs:66-95`. The built model draws `Post() : JournalEntry [1] {pre, post, guarded}`. The same model read from source draws `Post() : JournalEntry [1]`.
- **Impact:** the two drawings of one model differ, and the difference is not in the Design's list of what is not drawn (`:9-14`).
- **Fix:** let the writer take the marker facts and stereotype names as input, instead of drawing first and patching the result. That also removes the code that adds stereotypes and condition lines back by position.
- **Smaller fix:** append the marker in `ToClassDb`. The read model already holds the conditions and `IsGuarded`.
- **Recurrence:** compare the SVG with the run-time one, as the use case, interaction and package tests already do (`tests/timewarp-ramani-roslyn-tests/reader/replayed-models.cs`). The ledger test checks only that some names appear.

### RR-static-readers-03

**Violation.** `Elements` lists calls that declare nothing, and DevTools can link a state to the wrong line.

- **Location:** `R/replay/chain-elements.cs:46-53`; `T/readers/ramani-diagram-model-reader.cs:37-45` and `:224-247`.
- **Two causes:**
  - **The collector accepts too much.** It takes any call on another call or on a lambda parameter, if the first argument is a constant string. The Design says this limits it to builder calls (`chain-elements.cs:10`).
  - **The list of declaring calls does not match the builders.** It has `Fork`, `Join` and `Interface`, which no builder has. It lacks `Submachine`, `Abstract`, `EntryPoint` and `ExitPoint`.
- **Trigger (produced):**
  - In the DevTools fixture `door-machine.cs`, `log.Add("opened")` becomes an element of kind `Add`, and the refusal text "the door is already closed" becomes the name of a `Refuse` element.
  - In `tests/timewarp-ramani-tests/examples/stacked-task-set-machine.cs`, line 262 is `.Initial(SetState.Walking)` and line 263 is `.Submachine<TaskWorkMachine>(SetState.Walking, …)`. `Submachine` is not in the list, so the first call wins and the link points to line 262.
- **Impact:** a host that lists `Elements` shows entries that are not part of the model. The `T/` readme says a click copies the call that declares the element, which is not true for these calls. DevTools hides most of the extra entries, because it keeps only names that appear in the drawing.
- **Fix:** accept a call only when its method belongs to a Ramani builder type, and put a `Declares` flag on `RamaniModelElement`, set by the reader. Then delete the list in `T/`.
- **Recurrence:** a test that compares the full `Elements` list of the door machine and of one submachine example.

### RR-static-readers-04

**Violation.** A class model with an error is reported as one the reader cannot follow.

- **Location:** `R/objects/object-model-chain-reader.cs:45-61`; `R/classes/class-model-argument.cs:24-33`.
- **Cause:** `Follow` finds the chain and returns its diagnostics, but the model is null when it has an error. Both callers look only at the null.
- **Trigger (produced):** any mistake in a class model that an object model or an interaction uses, for example while editing it.
- **Impact:**
  - `ObjectModel.Of(...)` reports RMR007, "cannot be followed to a ClassModel chain", and draws links by role only.
  - `BoundTo(...)` reports RMR001, "is not a compile-time value", and the interaction is read without its class-name checks.
  - The user looks for a problem in the call, but the problem is in the class model. If the class model is in the same compilation, its own reading shows the real error.
- **Fix:** when `Follow` returns a chain with errors, say that the class model has errors, and name the first one with its location.
- **Recurrence:** one test for each of the two calls, with a class model that breaks a CM rule.

### RR-static-readers-05

**Violation, constructed.** The object reader drops statements it cannot read, without a diagnostic. No object model in the org uses a block lambda with other statements.

- **Location:** `R/objects/object-model-chain-reader.cs:140-146`.
- **Trigger (constructed):** `.Instance<Order>("o1", o => { if (x) { o.Link("Lines", "l1"); } o.Slot("Total", 1); })`. Statements that are not calls are filtered out, and the rest is read.
- **Impact:** the drawing misses the link and nothing says so. `RamaniModelReader` promises a diagnostic for what it cannot read (`R/ramani-model-reader.cs:15-16`).
- **Fix:** share `ChainReplayer.ReplayLambda`'s walk (`R/replay/chain-replayer.cs:256-305`), which reports RMR005 for this case. The object reader has its own copy of that walk, and deleting it fixes the bug.
- **Recurrence:** the shared walk, plus the object version of the existing RMR005 test.

### RR-static-readers-06

**Violation, constructed.** The reader follows three helper members, not the documented four. Every followed example found needs one.

- **Location:** `R/classes/class-model-argument.cs:22` and `:37-54`; `R/readme.md`, "When source alone is not enough".
- **Cause:** the loop runs four times, and each pass checks an expression and then steps into the next body. The fourth body is reached but never checked.
- **Trigger (constructed):** `BoundTo(A())`, where `A` calls `B`, `B` calls `C`, `C` calls `D`, and `D` holds the chain.
- **Impact:** RMR001 or RMR007 for a case the readme says is read.
- **Fix:** remove the limit and stop when a symbol repeats. That is the only case the limit protects against.
- **Recurrence:** none needed without the limit.

### RR-static-readers-07

**Opportunity.** Three writers hold the same state diagram mapping, and no test compares the static one.

- **Location:** `R/machines/machine-pele-writer.cs` (378 lines); `source/timewarp-ramani-pele/statement-writer*.cs`; `GEN/emitters/mermaid-emitter*.cs`.
- **Trigger (produced):** any change to the notation has to be made three times. All three repeat the state ids, the order of statements, the compartment lines and the style classes. The Design of each writer says it follows the generator's order.
- **Constraint:** Pele does not parse Mermaid text, so the Mermaid output cannot simply be rendered.
- **Evidence of the gap:** for state machines, the reader tests check that an SVG contains some names and that `ToStateDb` is not null. No test compares `PeleWriter` with either of the other two.
- **Fix, first step:** a test that draws the example machines from source and from the built definition, and compares the statements. Behavior text differs by design, so pass the same text through `DescribeBehavior` or leave labels out.
- **Fix, second step:** build one neutral list of statements from `MachineModel`, and print it as Mermaid or as Pele statements. That would merge two of the three.
- **Recurrence:** the test.

### RR-static-readers-08

**Opportunity.** Nothing checks that the replay tables cover every builder method.

- **Location:** `R/replay/interaction-replay.cs:36-108`; `R/replay/use-case-replay.cs:30-53`; `R/replay/package-replay.cs:31-55`.
- **State today:** the three tables were compared with the public builder methods, and none is missing.
- **Trigger (produced):** the next method added to one of these builders. The build stays green, and a valid model that uses it stops with RMR004 in DevTools.
- **Fix:** a test that lists the public methods of the seven builder types and checks that each name has a case. Reflection is fine in a test.
- **Not proposed:** a generator for the tables. They are about 90 lines and change rarely.
- **Recurrence:** the test.

### RR-static-readers-09

**Opportunity.** Each DevTools reader reads all six model kinds and keeps one.

- **Location:** `T/readers/ramani-diagram-model-reader.cs:68-76`; `R/ramani-model-reader.cs:45-72`.
- **Evidence (read in the code):** the catalog calls each reader whose marker is in the file. Each call builds a new compilation and reads every chain in the file, including validation. A file with two kinds does all of that twice.
- **Trigger (produced):** a file with an interaction and the class model it uses, such as `tests/timewarp-ramani-roslyn-tests/reader/unreadable-arguments.cs`. Most org files hold one kind, so the cost there is only the compilation.
- **Impact:** hypothesis: small. Timing a catalog load of timewarp-architecture would settle it.
- **Fix:** an optional `RamaniModelKind` parameter on `RamaniModelReader.Read`, checked right after `Classify`. If RR-static-readers-01 gives readers a shared compilation, the repeated compilation goes too.
- **Recurrence:** none proposed.

### RR-static-readers-10

**Opportunity.** Documentation drift: a rename changed words in comments, and two readmes promise too much.

| Where | What it says | What is true |
|-------|--------------|--------------|
| `R/ramani-model-reader.cs:17`, `R/replay/chain-replayer.cs:7`, `R/replay/chain-elements.cs:8`, `R/replay/static-argument.cs:3` and `:6` | "argumentsSeparatedSyntaxList" in the middle of a sentence | the word was "arguments" |
| `R/classes/class-model-conversion.cs:9` | "applied stereotypesEquatableArray" | the word was "stereotypes" |
| `T/readme.md:3` | draws "every Ramani model in the repository" | only a chain written as one expression is found. `ARCH/tests/architecture/architecture-conformance-tests/architecture-package-model.cs:293` builds its model in loops, so it is not listed and nothing says so |
| `R/readme.md`, "What it reads" | `Elements` holds every state, class and so on | see RR-static-readers-03 |
| `T/ramani-source-compilation.cs:19` | adds the implicit usings of a net11.0 project | `System.IO`, `System.Net.Http` and `System.Threading` are missing. Inside a machine chain, a name such as `Timeout` then becomes a stub signal class |

- **Trigger (produced):** a reader of these files.
- **Fix:** correct the text, and add the three usings.
- **Recurrence:** none proposed. The rename tool should skip comments; that belongs to timewarp-source-generators.

## Considered and dropped

- **DevTools cannot read a profile declared in another file.** Open task 051 covers it.
- **A submachine's inner states are not shown.** Stated in the Design and in the readme.
- **The object model rules OM001 to OM009 are not run.** Stated in the readme.
- **Stereotypes on associations and generalizations, and tagged values, are not drawn.** Stated in the Design. Task 051 asks for tagged values.
- **Skipping a call with RMR001 can cause a later error.** For example, a skipped `ExtensionPoint` makes an `Extend` fail. The warning comes first and explains it.
- **An exception other than the two builder types could escape the replay.** No builder call was found that throws another type.
- **Assembly loading in `LoadReferences`.** A host without files on disk is handled by skipping them, as the Design says.

## Notes for other boundaries

- `diagrams`: `PinFont` exists six times. Five copies are in the Pele projects and one is `R/pele-text.cs:50`. Each lists all 20 properties of `RenderOptions` by hand. No test that mentions `PinFont` or `LinkSchemes` was found for the interactions, classes or Roslyn copies. A public copy method in timewarp-pele would remove all six.
- `diagrams`: RR-static-readers-02 and RR-static-readers-07 both need changes in its writers.
- `machine-read`: RR-static-readers-01's small fix changes `ReadMethodGroup`.
- `class-generator`: class model errors shown by these readers have the wrong position described in RR-class-generator-02.
- Synthesis: the preferred fix for RR-static-readers-01 needs work in timewarp-dev-tools.

## Coverage

- **Examined:** all 28 code files, the project file and the readme in `R/`; all 11 code files, the project file and the readme in `T/`.
- **Tests, read in full:** in `tests/timewarp-ramani-roslyn-tests/`, the four reader files and `support/source-compilation.cs`; in `tests/timewarp-ramani-devtools-tests/`, `reader/diagram-readers.cs`, most of `reader/provider-registration.cs` and the three fixtures.
- **Neighbours read:**
  - from `machine-read`: the machine chain locator, and parts of the interpreter and validator;
  - from `diagrams`: `statement-writer.cs`, the class diagram writer and the object diagram code;
  - from `uml-dsls` and `class-dsl`: the public builder signatures and `class-hierarchy.cs`.
- **Other repositories:** the product machines in ganda and amuru, the reader contract and catalog in timewarp-dev-tools, `PeleRenderer` and `RenderOptions` in timewarp-pele, and searches of the org's `master` checkouts.
- **Linked files:** the generator sources that `R/` compiles belong to `machine-read`, `machine-emit` and `class-generator`, and were not reviewed again here.
- **Not checked:** nothing was run. The Diagrams page was not opened, so RR-static-readers-01 is a trace, not an observation.

Status: complete
