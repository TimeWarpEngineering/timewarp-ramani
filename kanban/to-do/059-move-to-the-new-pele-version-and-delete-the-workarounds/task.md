# Move to the new Pele version and delete the workarounds

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-pele#066
- TimeWarpEngineering/timewarp-pele#074
- TimeWarpEngineering/timewarp-pele#077
- TimeWarpEngineering/timewarp-pele#078
- TimeWarpEngineering/timewarp-pele#079

This waits for the next release of `TimeWarp.Pele` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-host-api-01:** `RenderOptions` cannot be copied with a change; eight hand-written copies.
- [ ] **RR-host-api-02:** Default measurer (Arial) and default font (sans-serif) do not match.
- [ ] **RR-host-api-03:** `Images` and `ImageSchemes` options have no effect.
- [ ] **RR-state-class-06:** Closed sets are plain text and numbers; a misspelled value draws something else.
- [ ] **RR-state-class-07:** `ClassMember` has no literal line; Ramani works around its parser.
- [ ] **RR-state-class-08:** Reserved state ids are not checked; hosts keep their own lists.
- [ ] **RR-sequence-package-05:** Half of the sequence model serves a parser that is not here, and hosts cannot reach some features without it (owner decision, with RR-host-api-04).
- [ ] **RR-sequence-package-08:** Sequence text is always read as markup; its one host believes it is plain.

## What to do

- Replace six copies of the options with `with`, and delete the font constants and `PinFont` methods.
- Use the new enums, the literal class line, the participant methods, and plain sequence text.
- Reduce the two lists of reserved state ids to what Pele refuses.

## Findings

### RR-host-api-01

- **Where:** `lib/render-options.cs:33`, `:75-98`
- **Fix:** declare `public sealed record RenderOptions`. `WithResolved` becomes
  `this with { Responsive = responsive, IconResolver = iconResolver }`, and each consumer copy becomes one `with`.

### RR-host-api-02

- **Where:** `lib/render-options.cs:24-26`, `lib/pele-renderer.cs:95`; the default font is at `lib/svg/theme.cs:115`
- **Fix:** when both options are unset, let `Render` resolve `FontFamily` to that Arial stack. With RR-host-api-01 it
  is one more value in the same `with`. The consumers then delete seven constants and seven `PinFont` methods.

### RR-host-api-03

- **Where:** `lib/render-options.cs:67`, `:71`; `lib/util/url.cs:58`, `:89-93`
- **Fix:** delete both options, `Url.ImageUrl`, `DefaultImageSchemes` and the probe line. A diagram that draws images
  can bring them back with its first caller.

### RR-state-class-06

- **Where:** `state/state-stmt.cs:34`; `state/state-note.cs:31`; `state/direction-stmt.cs:27`; `state/state-node.cs:37`,
  `:49`, `:51`; `state/state-edge.cs:45`; `class/class-db.cs:42-54`; `class/relation-end.cs:28`;
  `class/class-relation-ends.cs:29`; `class/class-member.cs:35`, `:37`, `:39`; `class/class-graph-builder.cs:98`, `:112`, `:268`
- **Fix:** public enums for the state type, the note position, the direction, the relation end, the line and the member
  kind. Make `EndMarker` the public relation end and delete `RelationEnd`, the five number constants and the marker table.
  Ramani has about 16 uses of the constants to change.

### RR-state-class-07

- **Where:** `class/class-member.cs:49`, `:58`, `:63`
- **Fix:** add a factory such as `ClassMember.Line(text)` that is drawn exactly as given, with the stereotypes and the
  classifier still available, and use it in both places in Ramani.

### RR-state-class-08

- **Where:** `state/state-graph-builder.cs:216`; `state/state-db.cs:142`
- **Fix:** have `SetRootDoc` throw a `PeleException` (`Semantic`) for a host state named `root`, or one equal to a generated
  start or end id. The exception names the id. Ramani's two Pele lists can then shrink to those ids. Recorded upstream
  cases that use such an id would need an exception from this rule; that was not checked.

### RR-sequence-package-05

- **Where:** `sequence/sequence-statement.cs:42`; `sequence/sequence-db.apply.cs:52`, `:65-94`, `:96`, `:198`, `:233-317`;
  `sequence/sequence-db.cs:88`, `:94`, `:257`; `sequence/sequence-colors.cs:27`
- **Fix:** make the statement type, `Apply`, the menu methods and the two parse methods internal, which the fixtures can
  still use. Add public methods to end a box, set numbering, and create and destroy a participant, and have `Apply` call them.
  If the owner decides that no parser will come, delete the menu methods with their JSON reader as well.

### RR-sequence-package-08

- **Where:** `sequence/sequence-renderer.layout.cs:124-130`; `package/package-renderer.cs:46`;
  `lib/diagrams/use-case/use-case-renderer.cs:77`
- **Fix:** move `Literal` to one shared place and let a host say that its sequence text is plain, for example with a flag on
  `SequenceDbOptions`. Ramani sets it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 28e86b5a2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T18 of the repository review in TimeWarpEngineering/timewarp-pele#063. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
