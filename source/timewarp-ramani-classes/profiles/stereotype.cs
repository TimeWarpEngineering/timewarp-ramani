#region Purpose
// Base record of a UML 2.5.1 stereotype (clause 12.3.3.4).
#endregion
#region Design
// A stereotype is a record nested in its profile. Its tags (stereotype properties) are the parameters of
// its primary constructor, so a tag default is an optional-parameter default. That default is metadata,
// which the generator reads from IParameterSymbol.ExplicitDefaultValue without running code. A parameter
// with no default is a required tag (lower bound 1), and the C# compiler enforces it at the call site.
// Tag values are compile-time constants: primitives, strings and enums. An array tag cannot have a
// constant value, so the generator reports it as CM015.
// Stereotype generalization is record inheritance. An abstract stereotype is an abstract record, which
// `new` cannot apply. A specific stereotype inherits the general's extensions and constraints.
// Only the primary constructor is read. An init-only property set in an object initializer is not a tag.
#endregion

namespace TimeWarp.Ramani.Classes;

public abstract record Stereotype;
