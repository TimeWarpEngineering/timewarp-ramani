# Glossary

Shared meanings for words this repository uses.

When an agent or reviewer has to ask what a term or acronym means, or sees one used two ways, the definition goes into `glossary.md` in the same PR.

## Terms

| Term | Meaning |
|------|---------|
| Ramani | TimeWarp's home for UML modeling DSLs. The name is Swahili for map. |
| Class model | A UML 2.5.1 structural model (classes, attributes, associations, generalizations, enumerations, invariants) authored with `ClassModel.Named`. |
| Invariant | A named C# boolean expression on a class. The generator pastes it into the record, and `Violations()` reports each one that does not hold. |
| Pele | The SVG diagram renderer. A class model is drawn by mapping it to Pele statements and calling `PeleRenderer.RenderState`. |

## Acronyms

| Acronym | Expansion |
|---------|-----------|
| UML | Unified Modeling Language. Class models in this repo follow UML 2.5.1 chapters 9 to 11, plus multiplicity from clause 7.5.4. |
| SVG | Scalable Vector Graphics. `RamaniClassDiagram.Render` returns an SVG document. |
