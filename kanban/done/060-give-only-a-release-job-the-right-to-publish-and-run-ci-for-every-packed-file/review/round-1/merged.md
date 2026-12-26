# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2aad8143285fd38d198cd6469150ad4b60a32d2c..8022f3686dc9789c9defe1fa733c44dfd9ea190c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:38

Opportunity, documentation drift caused by this change. The guide says `workflow.yml` grants the job `id-token: write` and then lists when it runs `nuget/login`. That described the old single job. The workflow now has two jobs, and only `release` has the permission (.github/workflows/workflow.yml:149-152); `ci` has `contents: read` only (:49-50). Trigger (produced): anyone reading the release guide to learn which runs can get a publish key. Impact: the guide hides the boundary this task adds, and a later edit could put the permission back on `ci`. Fix: change the sentence to say that only the `release` job has `id-token: write`, that it runs for a `release` event, a confirmed break-glass dispatch or a `probe` dispatch, and that pull requests and pushes run in the `ci` job without it. Recurrence: recommendation T25 of task 057 already proposes a ganda audit check on publish rights; no new check is needed here.

## Reviewer summary

I reviewed commit 8022f36 (the workflow split and the push filter) against the card, the implementer's restatement, the release code in tools/dev-cli, and timewarp-pele's workflow. The change does what the card asks. Pull requests, pushes and merge-mode dispatches run in `ci` with only `contents: read`. Only `release` has `id-token: write`, and it cannot run for a pull request event. It promotes the CI artifact and does not build packages. The push filter is now `paths-ignore: ['kanban/**']`, so the packed root files trigger CI.

There is one open finding, M1 (suggestion). `releasing.md` still says the workflow grants "the job" `id-token: write`, which no longer describes the two-job workflow. It needs a one-sentence edit.

The restatement matches the task, so there is no misread to record. I ran no build, test or audit and relied on the recorded Results: build passed, routing assertions passed, audit passed with two warnings. Those Results record no `./bin/dev test` run, so tests rest on CI. I found no pull request for this branch yet, so there is no CI run of the new workflow to check.

Remaining risks: no live release or probe has run on the new job. The NuGet.org policy is still unchecked, so someone with write access could still edit the workflow on a branch and request a token. The card already records that limit.

## Reviewer detail

fix pass needed for open findings M1
