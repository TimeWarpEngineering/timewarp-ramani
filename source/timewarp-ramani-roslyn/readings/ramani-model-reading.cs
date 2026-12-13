#region Purpose
// What the reader found for one chain: its kind, name, where it is, its elements, its diagnostics, and a drawing.
#endregion
#region Design
// One subclass per kind carries the typed model (a definition where the run-time builder could replay the
// chain) and the Pele conversion for it. The base class is what a host lists: name, file:line, diagnostics.
// CanRender is true when the reader has a model to draw, even one with warnings. A model with an error the
// diagram cannot show (a refused Build, an unreadable chain) has none, and Render then throws with the first
// error, so a host checks CanRender or shows Diagnostics.
//
// Render:
// Draws the model with Pele and the kind's default diagram options. The subclasses add an overload that takes
// the kind's own options.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public abstract class RamaniModelReading
{
  private protected RamaniModelReading
  (
    RamaniModelKind ramaniModelKind,
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics
  )
  {
    RamaniModelKind = ramaniModelKind;
    Name = name;
    RamaniSourceSpan = ramaniSourceSpan;
    Elements = elements;
    Diagnostics = diagnostics;
  }

  public RamaniModelKind RamaniModelKind { get; }

  public string Name { get; }

  public RamaniSourceSpan RamaniSourceSpan { get; }

  public IReadOnlyList<RamaniModelElement> Elements { get; }

  public IReadOnlyList<RamaniReadDiagnostic> Diagnostics { get; }

  public bool HasErrors => Diagnostics.Any(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);

  public abstract bool CanRender { get; }

  public RenderResult Render(RenderOptions? renderOptions = null)
  {
    RequireModel();
    return RenderModel(renderOptions);
  }

  public override string ToString() => RamaniModelKind + " " + Name + " (" + RamaniSourceSpan + ")";

  private protected abstract RenderResult RenderModel(RenderOptions? renderOptions);

  private protected void RequireModel()
  {
    if (CanRender)
    {
      return;
    }

    RamaniReadDiagnostic? errorRamaniReadDiagnostic = Diagnostics.FirstOrDefault(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
    throw new InvalidOperationException
    (
      $"{RamaniModelKind} '{Name}' at {RamaniSourceSpan} has no model to draw" + (errorRamaniReadDiagnostic is null ? "." : ": " + errorRamaniReadDiagnostic)
    );
  }
}
