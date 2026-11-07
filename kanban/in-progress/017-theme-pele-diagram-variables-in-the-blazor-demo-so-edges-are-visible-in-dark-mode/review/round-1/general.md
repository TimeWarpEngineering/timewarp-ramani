# Round 1 — general
**Date:** 2026-11-08
**Scope reviewed:** `samples/ramani-blazor-demo/wwwroot/css/tokens.css` (branch vs master), task screenshots, Pele snapshot SVGs

## Summary

The change adds eight `--pele-*` custom properties to `:root` and again under the dark media query. It maps background, foreground, line, and accent straight to `--demo-panel`, `--demo-ink`, and `--demo-accent`. It gets muted text, the two surfaces, and the border by mixing ink into the panel (`color-mix`). The risk is low because only a sample stylesheet changes.

Checks made:
- The variable names match exactly what Pele emits on the root `<svg>` (`tests/timewarp-ramani-pele-tests/snapshots/claim-machine.verified.svg`: `--pele-bg`, `-fg`, `-muted`, `-line`, `-surface`, `-surface-alt`, `-border`, `-accent`).
- `--pele-fg-on-light` stays unset on purpose. Pele uses it only for text on nodes the user has filled with an explicit light color (`style="fill:white"` in `task-work-submachine.verified.svg`), so the dark `#1f1f1f` fallback is correct in both themes.
- No other rule overrides `--demo-panel`, `--demo-ink`, or `--demo-accent` below `:root`, so `var()` resolving on `:root` gives the right values.
- No component, `StateMachineDiagram`, or Pele emitter change. No `<style>` element was added.
- `task-phase-dark.png` shows cream edges, arrowheads, labels, and outlined state boxes on the dark panel.
- Light mode changes slightly: the diagram background goes from Pele's `#fff` fallback to the cream `--demo-panel` (`#fffdf8`). The task's own suggested mapping (`--pele-bg: var(--demo-panel)`) causes this, and the implementer disclosed it in Results. It is not a regression.

The goal restatement matches the task. It is not a misread.

## Issues

None.
