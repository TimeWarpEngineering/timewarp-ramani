# Theme Pele diagram variables in the Blazor demo so edges are visible in dark mode

## Description

In the Ramani Blazor demo (`samples/ramani-blazor-demo`, task 015), transitions are invisible when the OS is in dark mode. Only the state boxes and the floating transition labels render; no edge lines or arrowheads show.

Cause: the SVG that `StateMachineDiagram` emits (TimeWarp.Pele) takes its colors from `--pele-*` CSS custom properties on the root `<svg>`, each with a light-mode fallback:

- `--pele-bg` (#fff), `--pele-fg` (#1f1f1f), `--pele-muted` (#6e6e6e), `--pele-line` (#1f1f1f), `--pele-surface` (#f3f3f3), `--pele-surface-alt` (#e6e6e6), `--pele-border` (#8a8a8a), `--pele-accent` (#5b7bd5).

Edges and arrowheads are drawn with `stroke="var(--_l)"`, which resolves to `--pele-line`. The demo's `wwwroot/css/tokens.css` redefines its own `--demo-*` tokens under `@media (prefers-color-scheme: dark)` but never sets any `--pele-*` variable, so the panel goes dark while the edge lines stay near-black.

## Fix

In `samples/ramani-blazor-demo/wwwroot/css/tokens.css`, map the Pele variables to the demo tokens in `:root` and again under the dark media query, for example:

- `--pele-bg: var(--demo-panel)`
- `--pele-fg: var(--demo-ink)`
- `--pele-line: var(--demo-ink)`
- `--pele-border: var(--demo-line)`
- `--pele-muted`, `--pele-surface`, `--pele-surface-alt`, `--pele-accent`: pick values that read on both themes (surface slightly lighter than the panel in dark mode, slightly darker in light mode; accent from `--demo-accent`).

Keep the change in the demo. The `StateMachineDiagram` component and the Pele mapping are correct; they are designed to be themed by the host page. Do not add a `<style>` element to a component (tw-blazor-css-strategy). The demo's light mode must keep looking as it does now.

Verify by running the demo (`dev run`) with the browser in dark mode and in light mode, and confirm edges, arrowheads, labels and state boxes are all legible in both. Screenshots under `review/` or the kitchen are welcome.

## Goal (implementer restatement)

The demo page goes dark with the operating system, but the state diagram does not. Pele paints edges and arrowheads from `--pele-line` on the SVG, and every `--pele-*` color still falls back to a near-black light-theme value because `tokens.css` never sets them. The diagram component is already built to take its colors from the host page. I will set those variables in the demo stylesheet only, in the light `:root` and again under `prefers-color-scheme: dark`, so lines, arrowheads, labels, and state boxes stay readable in both themes.

Acceptance:

- `:root` maps `--pele-bg`, `--pele-fg`, `--pele-muted`, `--pele-line`, `--pele-surface`, `--pele-surface-alt`, `--pele-border`, and `--pele-accent` onto the demo tokens.
- The dark media query sets those same variables again. State fills sit a step darker than the panel in light mode and a step lighter in dark mode. Accent comes from `--demo-accent`.
- Node outlines stay about as strong as Pele's current gray. `--demo-line` is a hairline on the panel, so the border is an ink mix that holds roughly 3:1 on the state fill in both themes. That keeps light mode looking like the drawing people see now.
- No change to `StateMachineDiagram` or the Pele mapping, and no `<style>` element in a component.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.
- The running demo shows `TaskPhaseMachine` with visible edges, arrowheads, labels, and state boxes in dark mode and in light mode.

## Checklist

- [x] `--pele-*` variables mapped in `:root`
- [x] `--pele-*` variables remapped under `@media (prefers-color-scheme: dark)`
- [x] Edges, arrowheads, labels and nodes legible in dark mode
- [x] Light mode unchanged in appearance
- [x] `./bin/dev build` and `./bin/dev test` pass
- [x] `ganda repo audit` clean

## Results

`samples/ramani-blazor-demo/wwwroot/css/tokens.css` now sets every Pele color variable in `:root` and again under `@media (prefers-color-scheme: dark)`. Background, foreground, line, and accent follow the demo tokens (`--demo-panel`, `--demo-ink`, `--demo-accent`). Fills and the muted label mix ink into the panel, so they step darker in light mode and lighter in dark mode. The node border is an ink mix (54% light, 50% dark) rather than `--demo-line`. That token is the page hairline, about 1.6:1 on the panel, and it would wash out the state outline and shift the light drawing away from Pele's gray. The mix holds about 3:1 on the state fill, near the gray Pele uses when the page sets nothing (`#8a8a8a` on `#f3f3f3` is 3.11:1).

`StateMachineDiagram` and the Pele emitter are unchanged. No component `<style>` element.

`./bin/dev build` succeeded (0 errors; the existing CM004 warning on `abstract-leaf.cs` remains). `./bin/dev test` passed 720, failed 0. `ganda repo audit` passes all checks. `--fix` wrote the ignored `.vscode/settings.json` window title so `vscode-window-icon` passes in this worktree; that file stays untracked (task 010).

Browser check on `http://127.0.0.1:5295/` with `prefers-color-scheme` emulated, after the Blazor circuit settled:

- Light `TaskPhaseMachine`: 17 edges, 17 arrowheads, 10 nodes. Edge and arrowhead `rgb(28, 25, 21)` on panel `rgb(255, 253, 248)` at 17.23:1. Label on the state fill 15.24:1. Border on the state fill 3.34:1.
- Dark `TaskPhaseMachine`: same counts. Edge and arrowhead `rgb(243, 236, 223)` on panel `rgb(34, 31, 26)` at 13.98:1. Label on the state fill 11.31:1. Border on the state fill 3.62:1.
- Dark `ReviewLoopMachine`: 3 composite regions, 19 edges, 16 arrowheads. Region fill, muted entry text, edges, and arrowheads all read on the dark panel.

Screenshots: `task-phase-light.png`, `task-phase-dark.png`, `review-loop-dark.png` beside this file. Light mode keeps dark ink on a light panel. The diagram background now matches the cream panel (`#fffdf8`) instead of Pele's pure white fallback. Page chrome tokens are unchanged.

### How to validate

Smoke:

```bash
./bin/dev build
./bin/dev test
ganda repo audit
./bin/dev run
```

Open the printed URL. Compare `TaskPhaseMachine` with the operating system in light mode and in dark mode (or emulate `prefers-color-scheme`).

Expect:

- Build exits 0. The only warning is the existing CM004 on `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs`.
- Test summary `failed: 0` and `succeeded: 720`.
- `ganda repo audit` ends with "Repository passes all audit checks."
- Light mode: dark edges and arrowheads, dark labels, light state boxes. Edge color near `#1c1915` on `#fffdf8`.
- Dark mode: cream edges and arrowheads (`#f3ecdf`) on the dark panel (`#221f1a`), with state boxes a step lighter than the panel and outlines still visible.

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: 0 bug, 0 suggestion, 0 nit (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No wontfix entries and no escalations.
- Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-07)
- Implemented: Grok session 01a1b788-5bb3-7153-a380-e4c4122da201 (2026-11-08). Mapped `--pele-*` in the demo tokens, checked both color schemes in the browser, and recorded the contrast above.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b788-5bb3-7153-a380-e4c4122da201, max-turns 500, Done — 2026-11-07T19:54:09Z
- Review oracle: claude-opus-5-5 (Claude Code, print mode), effort 1, roster general, turn cap 80. Round 1 clean, 0 findings — 2026-11-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 46a3c5fe-56d2-42e0-96d4-02ca980a17ea, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-07T19:55:59Z

## Review

- Round 1: Done

## Notes

Reported from a screenshot of the TaskPhaseMachine page in dark mode on 2026-11-07. Pele snapshot SVGs under `tests/timewarp-ramani-pele-tests/snapshots/` show the exact variable names and fallbacks on the root `<svg>` style attribute.
