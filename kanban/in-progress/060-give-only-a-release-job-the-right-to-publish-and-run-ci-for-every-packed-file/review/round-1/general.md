# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2aad8143285fd38d198cd6469150ad4b60a32d2c..8022f3686dc9789c9defe1fa733c44dfd9ea190c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:38

Opportunity, documentation drift caused by this change. The guide says `workflow.yml` grants the job `id-token: write` and then lists when it runs `nuget/login`. That described the old single job. The workflow now has two jobs, and only `release` has the permission (.github/workflows/workflow.yml:149-152); `ci` has `contents: read` only (:49-50). Trigger (produced): anyone reading the release guide to learn which runs can get a publish key. Impact: the guide hides the boundary this task adds, and a later edit could put the permission back on `ci`. Fix: change the sentence to say that only the `release` job has `id-token: write`, that it runs for a `release` event, a confirmed break-glass dispatch or a `probe` dispatch, and that pull requests and pushes run in the `ci` job without it. Recurrence: recommendation T25 of task 057 already proposes a ganda audit check on publish rights; no new check is needed here.

## Reviewer notes

Scope: the workflow diff, the release and CI code it calls in tools/dev-cli/endpoints, dev.jsonc, the release guide, the RR-hosts-01 and RR-hosts-04 rows of task 057, and timewarp-pele's workflow as the named model.

Routing: I read both job conditions against each event and input. Push, pull request and merge dispatch reach only `ci`. A release event, a confirmed release dispatch and a probe reach only `release`. An unconfirmed release dispatch reaches `ci` and fails in its first step, before checkout and without OIDC. Pele uses a third job for that case; folding it into `ci` keeps the two jobs the card asks for.

Permissions: `ci` lost `actions: read`. In tools/dev-cli, the only gh calls I found are in the release code, which runs in the job that keeps that permission. Pele's workflow calls the same pull request classifier, and its recent pull request runs passed.

Release path: it looks up the successful workflow.yml run for the commit, skips runs without a Packages artifact, and downloads that artifact. The artifact name and upload are unchanged, so promotion still works by reading. The NuGet key now passes through an environment variable instead of being written into the script text, which is safer. Publishing was not exercised live, and the Results say so.

Push filter: `paths-ignore` covers readme.md, third-party-notices.md and assets/**, the packed inputs that dev.jsonc lists.

Record: Results and How to validate cover the change and state what was not tested. They list no `./bin/dev test` run; I raised no finding because only the workflow file changed outside the kitchen and CI runs the tests. The restatement matches the task, so there is no misread.

Conclusion: no correctness defect found. One documentation drift finding, M1, is open.
