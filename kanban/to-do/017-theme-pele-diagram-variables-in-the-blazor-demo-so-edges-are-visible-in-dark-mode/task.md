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

## Checklist

- [ ] `--pele-*` variables mapped in `:root`
- [ ] `--pele-*` variables remapped under `@media (prefers-color-scheme: dark)`
- [ ] Edges, arrowheads, labels and nodes legible in dark mode
- [ ] Light mode unchanged in appearance
- [ ] `./bin/dev build` and `./bin/dev test` pass
- [ ] `ganda repo audit` clean

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-07)

## Notes

Reported from a screenshot of the TaskPhaseMachine page in dark mode on 2026-11-07. Pele snapshot SVGs under `tests/timewarp-ramani-pele-tests/snapshots/` show the exact variable names and fallbacks on the root `<svg>` style attribute.
