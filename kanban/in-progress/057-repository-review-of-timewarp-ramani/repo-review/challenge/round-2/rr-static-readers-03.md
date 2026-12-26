# RR-static-readers-03 by gpt-6.3-astra (reviewer-codex)

RR-static-readers-03 Revise

Corrected claim: `ChainElements` accepts unrelated calls and DevTools can prefer a reference over a declaration.

`chain-elements.cs:46–53` accepts any lambda-parameter receiver, including the fixture’s `log.Add("opened")`. Its Design explicitly includes referring calls. `ramani-diagram-model-reader.cs:37–45,224–247` omits `Submachine`, so `stacked-task-set-machine.cs:262–263` selects `Initial` for `Walking`. Keep legitimate references, restrict collection to builder calls and give declarations precedence. `Initial` names a target and should remain a reference.


Status: complete
