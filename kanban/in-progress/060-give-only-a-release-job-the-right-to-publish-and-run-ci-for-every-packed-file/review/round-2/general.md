# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8022f3686dc9789c9defe1fa733c44dfd9ea190c..bb1899df09ccc3d3e9539700bdd945feeaba38d1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/releasing.md:38

Opportunity, documentation drift. The guide described the old single job as holding `id-token: write`. Fixed in 9fd456a: it now says pull requests and pushes run in `ci` with only `contents: read`, and that only `release` has `id-token: write`, for a published release, a confirmed break-glass dispatch or a probe dispatch. This matches the job conditions and permissions in .github/workflows/workflow.yml.

## Reviewer notes

Reviewed the delta since round 1 (7c0ff90..bb1899d): the trusted publishing paragraph in releasing.md and the work.md record. Checked the paragraph against the `ci` and `release` job conditions, permissions and login step in workflow.yml, and against the rest of the guide (probe, normal release and break-glass sections). The text is accurate and consistent. The fix changed no workflow code. The recorded Results cover the fix with an audit run and a comparison of the guide with the workflow. M1 is fixed and there are no new findings.
