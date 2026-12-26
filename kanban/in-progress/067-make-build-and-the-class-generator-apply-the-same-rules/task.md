# Make `Build()` and the class generator apply the same rules

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 066

## Checklist

- [ ] **RR-class-generator-04:** The class-model rules are written twice, and nothing compares the two.
- [ ] **RR-class-dsl-01:** Constructed: an operation that never reaches `Done()` is missing from the definition, but the generator emits it.
- [ ] **RR-class-dsl-02:** Constructed: a part that inherits a second composition passes CM002, and then no instance of it can be right.
- [ ] **RR-class-dsl-05:** Constructed: a `[StereotypeConstraint]` method that is not public and static is ignored without an error.
- [ ] **RR-class-dsl-09:** A class's member names are collected three times, and the three lists differ.

## What to do

- **First step:** one table of bad models, run through both sides and compared by rule id.
- **Then fix what it shows:**
  - an operation without `Done()`
  - an inherited second composition
  - a `[StereotypeConstraint]` method that is not public and static, reported in the generator only
  - name clashes with inherited members, through one member list on `ClassHierarchy`

## Findings

### RR-class-generator-04

- **Where:** `S/validators/` (three files, 890 lines) against `C/definition-validator.cs`, `C/operation-rules.cs` and `C/profiles/profile-rules.cs` (816 lines).
- **Fix:** move the rules to shared files that work on a small neutral model, and let each side convert to it. CM012 and CM015 need syntax and stay in the generator. CM017 needs compiled code and stays at run time. As a smaller first step, run one table of bad models through both sides and compare the rule ids.

### RR-class-dsl-01

- **Where:** `C/class-builder.cs:87-91` and `:137-146`; the generator's opposite choice is in `S/interpreter/open-class.cs:33-45`.
- **Fix:** let `ClassBuilder` remember its open operation, and throw in `Complete()` when it was never finished. Report the same case as CM010 in the generator. Removing the nested form is the larger alternative: in the org, only tests in this repository use it.

### RR-class-dsl-02

- **Where:** `C/definition-validator.cs:203-221`, which counts compositions by the exact type name; `C/object-model-validator.cs:365-406`. The generator has the same count (`S/validators/generator-model-validator.cs:114-133`).
- **Fix:** count compositions over the class and its generals, in both validators.

### RR-class-dsl-05

- **Where:** `C/profiles/stereotype-reader.cs:141`, which lists only public static methods before it looks for the attribute.
- **Fix:** report both cases in the generator, which sees every method of the stereotype. The run time would need to keep non-public methods through trimming, so it is the wrong place.

### RR-class-dsl-09

- **Fix:** give `ClassHierarchy` one list of members with their kind and owner, and let CM007 and CM008 read it. This removes roughly 60 lines.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T9 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
