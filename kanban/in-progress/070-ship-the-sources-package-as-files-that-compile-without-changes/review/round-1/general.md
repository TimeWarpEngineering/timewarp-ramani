# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 249ea9a628bd696ba73159710199b5decd3189a4..aac5ec645aceace5759553737862bde7daa1f474
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes-generators-sources/shared-reader.props:4

Opportunity. Two comments lag the change. shared-reader.props says PackageRelativePath is the path under the package's content folder, but the packed path is now GeneratedPath, with the .g.cs suffix. The AssertPublicNupkg entry in the Design region of tools/dev-cli/endpoints/public-package-publish.cs still says only 'source files under contentFiles' and does not name the .g.cs and header rule. Trigger (produced): someone reads either comment to learn the packed layout. Impact: a misleading comment, with no effect on behavior. Fix: say that the path is the source-relative path and that packing changes the extension to .g.cs, and add the suffix and header rule to the Design entry. Recurrence: AssertReaderSources already enforces the real rule at pack time. Wontfix rationale: comment wording only, the comment beside the PrepareReaderSources target explains the generated copies, and dev pack enforces the behavior, so it should not hold the walk.

## Reviewer notes

Reviewed the pack target in the Sources csproj, the AssertReaderSources check and its two callers (pack and release publish), the package readme, the projects that link the reader files through shared-reader.props, the reader source test, and the Architecture consumer that rewrites the files today.

Packing: PrepareReaderSources runs through BeforePack and writes copies under obj, which the shared-reader.props glob excludes, so the copies cannot leak back into Ramani's own generators. The already packed beta.37 archive holds 22 .g.cs entries, each listed in the nuspec with buildAction Compile. One targeted command compared every packed body with its source, because the target passes file text through MSBuild escaping; all 22 matched after the two header lines.

Check: AssertReaderSources reads every .cs entry and throws InvalidOperationException, which dev pack catches and turns into a failing exit code. It still fails when no source file is present, so the old check was not weakened. This meets the task's done-when condition.

Scope and record: the original source files have no header, as the task requires. The restated goal matches the task. The recorded results cover the build, the pack, a consumer compile without a rewrite target, and rejection of two damaged archives. No automated test covers the new check, but dev pack runs it on the real package in CI. Removing the Architecture target is already filed as timewarp-architecture task 710.

Conclusion: correct and complete, with one comment-wording nit recorded as wontfix.
