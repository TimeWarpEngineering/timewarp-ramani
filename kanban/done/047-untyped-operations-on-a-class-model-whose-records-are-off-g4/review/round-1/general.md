# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/047-untyped-operations-on-a-class-model-whose-records` vs merge-base `a7d89cb`. Product diff for untyped operations (CM018), the Sources reader, tests, readmes, and the beta.30 version bump. Kitchen `## Goal (implementer restatement)` checked against the original to-do task.

## Summary

`ClassBuilder.Operation(name, configure)` builds a `ModelOperation` with `IsUntyped` through `OperationSignatureBuilder`, which exposes only `Parameter` and `Returns`. `OperationRules.CheckUntyped` reports CM018 unless `RecordEmission` is `Off`, and `Build()` throws that diagnostic. The generator reader treats a non-generic `Operation` call as untyped, keeps `TypeName` as written, rejects `Pre`, `Post`, and `Guarded` as CM010, and `GeneratorOperationValidator` reports CM018 when emission is `On`. `ClassModelResolver` already drops a model that has an error other than CM004 or CM011, so the emitter never sees that model. Pele's existing `Signature` prints `name : type [multiplicity]` from `TypeName`, and the new diagram test locks the Role lines. The restatement matches the original task: CM018 is the diagnostic the task asked for, the version bump was already on the checklist, and emitting C# stays out of scope. Recorded build and filtered test results cover the new builder, conformance, generator, and diagram classes. No product defect.

## Issues

<!-- None. -->
