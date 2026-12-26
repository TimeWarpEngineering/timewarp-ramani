# RR-static-readers-09 by gpt-6.3-astra (reviewer-codex)

RR-static-readers-09 Revise

Corrected claim: Each matching DevTools reader recompiles the file and reads every recognized chain before filtering by kind.

`diagram-catalog-builder.cs:229–240`, `ramani-diagram-model-reader.cs:68–76` and `ramani-model-reader.cs:45–85` establish the repeated work. `tests/timewarp-ramani-interactions-tests/examples/posting-flow.cs:22–45` contains actual class and interaction chains. The originally cited `unreadable-arguments.cs` contains source strings, which can trigger marker matching without producing those syntax nodes. A single matching reader does not repeat compilation. Share the compilation and readings across matching readers, then filter by kind. The timing impact remains unmeasured.

ORACLE_RESULT: Done

Status: complete
