#region Purpose
// One named element of a read model and where it is declared: a state, a class, an actor, a lifeline, a package.
#endregion
#region Design
// Kind is the chain call that declares the element (`State`, `Class`, `Attribute`, `Actor`, `UseCase`,
// `Participant`, `Call`, `Package`, `Depends`, `Instance`, ...). Name is the call's first argument when it is a
// constant string or an enum member, so a relationship call is named by its first end. The span runs from the
// call's name to its closing parenthesis, the line a host shows for that element.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed record RamaniModelElement(string Kind, string Name, RamaniSourceSpan RamaniSourceSpan);
