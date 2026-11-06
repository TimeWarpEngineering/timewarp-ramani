# Glossary

Shared meanings for words this repository uses.

When an agent or reviewer has to ask what a term or acronym means, or sees one used two ways, the definition goes into `glossary.md` in the same PR.

## Terms

| Term | Meaning |
|------|---------|
| Ramani | TimeWarp's home for UML modeling DSLs. The name is Swahili for map. |
| Class model | A UML 2.5.1 structural model (classes, attributes, associations, generalizations, enumerations, invariants) authored with `ClassModel.Named`. |
| Invariant | A named C# boolean expression on a class. The generator pastes it into the record, and `Violations()` reports each one that does not hold. |
| Object model | A set of UML 2.5.1 instance specifications (clause 9.8) bound to one class model, authored with `ObjectModel.Of(classModel).Instance<T>(...)`. Ramani's class-model conformance fixtures; drawn as an object diagram. `ObjectModelValidator` checks it with rules OM001 to OM009. |
| Instance specification | One named instance in an object model. Its classifier is the generated record `T` passed to `Instance<T>`. |
| Slot | The values an instance gives one attribute. A value is a CLR value or an `ObjectModel.Ref` to another instance (UML InstanceValue). |
| Link | One instance of an association between two instances, written once as a role on the source instance. The opposite end is implied. |
| Materialize | Build the generated records from an object model. One direction of each link holds the full record; the back-reference holds a shell. |
| Shell | A record built for a back-reference during materialization: the same attribute values, empty collection navigations, and shells for its single navigations. |
| Pele | The SVG diagram renderer. A class model is drawn by mapping it to Pele statements and calling `PeleRenderer.RenderState`. |

## Acronyms

| Acronym | Expansion |
|---------|-----------|
| UML | Unified Modeling Language. Class models in this repo follow UML 2.5.1 chapters 9 to 11, plus multiplicity from clause 7.5.4. |
| SVG | Scalable Vector Graphics. `RamaniClassDiagram.Render` and `RamaniObjectDiagram.Render` return an SVG document. |
