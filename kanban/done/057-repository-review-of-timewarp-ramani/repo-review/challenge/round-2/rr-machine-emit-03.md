# RR-machine-emit-03 by gpt-6.3-astra (reviewer-codex)

RR-machine-emit-03 Revise

**Violation, constructed.** The round-one correction identifies the right failure mechanism, but divergence requires a history transition that reads a retained, nondefault value before another exit overwrites it. The evidence identifies no current org consumer using this combination.

- `machine-emitter.enter-exit.cs:125–150` records history on exit. `machine-emitter.submachine-protocol.cs:201–209,240–250` preserves it across submachine lifetimes.
- `machine-emitter.submachine-states.cs:167–180` omits inactive instances from snapshots. Restore rejects inactive slots at lines 89–113.
- Default entry follows the initial path on both instances (`machine-emitter.submachine-protocol.cs:90–99`). A later history entry reads the remembered value or takes the fallback (`machine-emitter.hierarchy.cs:280–316`). An intervening exit can overwrite the value, and a remembered default can produce identical behavior.

**Corrected claim.** After an inactive submachine is omitted from a snapshot, a restored execution can diverge from uninterrupted execution when a subsequent history transition would have used a previously remembered nondefault substate.

The design choice remains open. Persisting inactive history requires updating restore validation and the active-only configuration contract as well as serialization. Clearing history on termination or rejecting the combination with SM025 remain alternatives. A regression test should compare both executions through the subsequent history transition.

ORACLE_RESULT: Done

Status: complete
