# Adopt TimeWarp.Builder 2.x and TimeWarp.SourceGenerators beta.16

## Description

`ganda repo audit` (`package-pin-currency`) flags two pins as behind, and `ganda repo audit --fix` bumps both, but the bumps do not build:

- `TimeWarp.Builder` `2.1.0-beta.1` targets only `net11.0`. Every Ramani library targets `net10.0;net11.0`, so restore fails with NU1202 on the `net10.0` leg (library pin, currently `1.0.0`).
- `TimeWarp.SourceGenerators` `1.0.0-beta.16` depends on `Microsoft.CodeAnalysis.CSharp` `>= 5.12.0`. `Directory.Packages.props` pins Roslyn `4.14.0`, so `timewarp-ramani-tests` and `timewarp-ramani-classes-tests` fail with NU1605 (package downgrade). The dev-only pin is currently `1.0.0-beta.11`.

Task 023 (Pele bump) found this and added `package-pin-currency.hold` entries for both packages under `[ganda.audit]` in `.editorconfig`, naming this task. Remove those holds when this task lands.

## Steps

1. Decide the `net10.0` story for `TimeWarp.Builder` 2.x: drop `net10.0` from the Ramani libraries, or ask for a `net10.0` target in the TimeWarp.Builder repo (file a task there; do not work it from here).
2. Move `Microsoft.CodeAnalysis.CSharp` to `5.12.0` or later where it is safe. Check that the Ramani source generators still load in the SDK compiler that builds this repo, since an analyzer cannot reference a newer Roslyn than the compiler running it.
3. Bump both pins and delete their `package-pin-currency.hold` entries.

## Checklist

- [ ] `TimeWarp.Builder` at the latest release, or a hold with a new reason
- [ ] `TimeWarp.SourceGenerators` at the latest release, or a hold with a new reason
- [ ] `package-pin-currency.hold` entries from task 023 removed
- [ ] `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass

## Session

- Created: 302178 (2026-11-15), filed from task 023's audit gate (2026-11-16)

## Notes

Found by `ganda repo audit --fix` on task 023's branch, 2026-11-16. The other pins that fix bumped (Amuru, Build.Tasks, Jaribu, Nuru, Taratibu, Terminal) built and passed tests and landed with 023.
