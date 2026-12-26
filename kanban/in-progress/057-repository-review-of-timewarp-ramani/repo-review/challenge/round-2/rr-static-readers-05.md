# RR-static-readers-05 by gpt-6.3-astra (reviewer-codex)

RR-static-readers-05 Revise

Corrected claim: A constructed instance lambda mixing valid calls and unsupported statements can silently lose part of its model.

`object-model-chain-reader.cs:140–146` filters unsupported statements before checking whether any expressions remain. An entirely unsupported block already produces RMR005. A conditional link alongside an unconditional slot loses the link silently. Reject each unsupported statement with RMR005 while retaining `ReadInstanceCall` for `Slot` and `Link`. `chain-replayer.cs:256–305` supplies the validation pattern, but its `Run` dispatch cannot directly replace object interpretation.


Status: complete
