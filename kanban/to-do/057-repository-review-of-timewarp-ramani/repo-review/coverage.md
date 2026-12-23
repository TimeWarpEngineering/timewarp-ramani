# Coverage

Paths for each boundary are in `scope.md`. Each boundary unit replaces its own row, splitting it by path
where the status differs.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| project manifests, build props, solution, CI workflow | inventory | examined | read for the edge set; not reviewed for defects |
| `machine-emit` product files | machine-emit | skipped | not reached yet |
| `machine-read` product files | machine-read | skipped | not reached yet |
| `machine-dsl` product files | machine-dsl | skipped | not reached yet |
| `class-generator` product files | class-generator | skipped | not reached yet |
| `class-dsl` product files | class-dsl | skipped | not reached yet |
| `hosts` product files | hosts | skipped | not reached yet |
| `static-readers` product files | static-readers | skipped | not reached yet |
| `uml-dsls` product files | uml-dsls | skipped | not reached yet |
| `diagrams` product files | diagrams | skipped | not reached yet |
| `tests/` | all | skipped | not reached yet; each boundary samples its own tests |
