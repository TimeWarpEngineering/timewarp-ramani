## Goal (implementer restatement)

- Point class model errors to the right call, and reject members named like their class
- **RR-class-generator-01:** A role or attribute named like its own class passes validation, and the generated record does not compile.
- **RR-class-generator-02:** Diagnostics for a call point to the start of the chain, not to the call.
- **Location:** start it at the method name, as `CallLocation` does in the machine reader.
- **CM007:** report it in both validators for a member named like its class, and for the names every record has. Correct a text fixture only when the new rule makes it fail.
- **Done when:** a test checks the reported line, and a test covers each reserved name.
- **Where:** `S/validators/generator-model-validator.cs:56-95` (the member check never compares a member with the class name); `G/emitters/class-model-emitter.cs:136-153`. The run-time rule has the same gap (`C/definition-validator.cs:119-170`).
- **Fix:** report CM007 for a member with its class's name, and say in the message that a role belongs to the class beside it. Add the duplicate literal check and the reserved names. Make the same change in `DefinitionValidator`. Correct the 14 fixtures.
- **Where:** `S/models/location-info.cs:9`, called with the whole invocation in `S/interpreter/class-model-interpreter.cs:116`, `:163`, `:247` and `:453`, `S/interpreter/profile-interpreter.cs:102`, and `S/interpreter/operation-interpreter.cs:281`.
- **Fix:** start the location at the method name. The state machine reader already does this in `CallLocation` (`source/timewarp-ramani-generators/interpreter/machine-interpreter.cs:372-376`). Where one argument is wrong, point to that argument. Locations for the other rules are a second step.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- M1. Describe the shared CM007 rule in CSharpNames and both validators and widen the descriptor title.
- M2. Test operations named like their class or a reserved member in both validators and check the reported line for a nonconstant tag in a multiline Apply call.

## Session

Implementing task 066 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:24:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session db666287-083e-4410-ba8a-85333d25bcc9, max-turns 120, artifacts verdict.json — 2026-12-26T22:29:33Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T22:32:18Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The review identified one local text fixture and 13 in timewarp-dev-tools. Only the local Door fixture is in this claim. Its roles now name the opposite types. The shared CSharpNames rule covers the five names in review 057 plus PrintMembers and reserves Violations when the class declares invariants. The runtime builder already rejects duplicate literals before validation, so its exception now identifies CM007 too.

## Results

The generator and runtime reject class-name collisions, reserved record members and duplicate enumeration literals with CM007. The diagnostic explains which class owns a role. Fluent call diagnostics start at the method name, and invalid arguments get their own spans. The Door fixture now follows the same ownership rule.

### How to validate

Smoke the affected test classes with the Release test executables and the filters below. Expect CM007 with no generated source for invalid names, CM010 on the offending line, CM015 on the line containing Holder.TableName() and successful reading of the Door model. These are project tests without standalone JARIBU_MULTI guards. CI runs them as part of the suite.

- `./bin/dev build` passed with 0 errors and 162 warnings on the final build.
- `generator/class-model-generator.member-names.cs` — `timewarp-ramani-classes-tests --filter-class ClassModelMemberNames` passed 4/4.
- `generator/class-model-generator.profiles.cs` — `timewarp-ramani-classes-tests --filter-class ClassModelGeneratorProfiles` passed 17/17.
- `generator/class-model-generator.diagnostics.cs` — `timewarp-ramani-classes-tests --filter-class ClassModelGeneratorDiagnostics` passed 18/18.
- `reader/diagram-readers.cs` covers the text fixture `door-class-model.cs` — `timewarp-ramani-devtools-tests --filter-class DiagramReaders` passed 15/15.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 2 warnings (build-code-style and written-paths).

### Review

- Round 1: effort 2, roster `general`, reviewed 1b668bd2b97d5c6835e60588cc156116036dba99.
- Findings: 2 suggestions open (M1 stale Purpose and Design text, M2 untested operation and `Apply` paths), 1 nit wontfix (M3, constructed trigger). No bugs.
- Fix pass addressed M1 by documenting the shared name check and updating the CM007 title. For M2, both validators now have tests for operations named Entry and Clone on Entry, and the profile test checks the line of the nonconstant tag. Files are under `review/round-1/`.
- Round 2: effort 1, roster `general`, reviewed the fix delta at a4b18155e6f066cf0aadad55981da7d67dbd4985. M1 and M2 are fixed, and there are no new findings. Files are under `review/round-2/`.
- Final counts: 0 open, 2 suggestions fixed, 1 nit wontfix.
- Disposition: accepted-exceptions. M3 stays wontfix because its trigger is constructed: no org model found in the round 1 scan has an invariant or overload with a reserved name.
- Follow-up outside this claim: 13 fixture models in timewarp-dev-tools still use the swapped roles and report CM007 when that repository takes the next Ramani version.
