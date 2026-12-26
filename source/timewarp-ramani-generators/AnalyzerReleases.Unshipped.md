; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
SM001 | TimeWarp.Ramani | Warning | State is not reachable from the initial state
SM002 | TimeWarp.Ramani | Error | Duplicate transition
SM003 | TimeWarp.Ramani | Error | Nondeterministic transition
SM004 | TimeWarp.Ramani | Error | Region has no initial pseudostate
SM005 | TimeWarp.Ramani | Error | Initial transition has a guard or trigger
SM006 | TimeWarp.Ramani | Error | Choice or junction without Else
SM007 | TimeWarp.Ramani | Error | History pseudostate outside a composite state
SM008 | TimeWarp.Ramani | Warning | History pseudostate has no default transition
SM010 | TimeWarp.Ramani | Warning | Non-final state has no outgoing transitions
SM011 | TimeWarp.Ramani | Error | Transition into another orthogonal region without fork
SM012 | TimeWarp.Ramani | Error | Unrecognized call or argument in the machine chain
SM013 | TimeWarp.Ramani | Error | Guard is not a static method or non-capturing lambda
SM014 | TimeWarp.Ramani | Error | Deferred signal is always handled by a transition
SM015 | TimeWarp.Ramani | Error | Completion transition declares a trigger
SM016 | TimeWarp.Ramani | Warning | Completion transition from a state that cannot complete
SM017 | TimeWarp.Ramani | Error | Unknown entry or exit point
SM018 | TimeWarp.Ramani | Warning | Submachine exit point has no ViaExit binding
SM019 | TimeWarp.Ramani | Error | Invariant on a pseudostate or final state
SM020 | TimeWarp.Ramani | Error | Invariant is not a static method or non-capturing lambda
SM021 | TimeWarp.Ramani | Error | Submachine recursion
SM022 | TimeWarp.Ramani | Warning | Machine chain does not generate a machine type
SM023 | TimeWarp.Ramani | Error | Machine chain breaks a rule that Build() enforces
SM024 | TimeWarp.Ramani | Warning | Fault transition on a state without a doActivity
SM025 | TimeWarp.Ramani | Error | Feature not supported with submachines yet
SM026 | TimeWarp.Ramani | Error | Feature not supported with orthogonal regions yet
SM027 | TimeWarp.Ramani | Error | Exhaustive machine leaves a (state, signal) pair undecided
SM028 | TimeWarp.Ramani | Warning | A (state, signal) pair is undecided and the signal is ignored
SM029 | TimeWarp.Ramani | Info | RefuseOthers weakens the exhaustiveness proof
SM030 | TimeWarp.Ramani | Warning | Refused signal is always handled by a transition
SM031 | TimeWarp.Ramani | Warning | OnUnhandled can never run beside a machine-wide RefuseOthers
SM032 | TimeWarp.Ramani | Warning | Violation transition on a state without an invariant
