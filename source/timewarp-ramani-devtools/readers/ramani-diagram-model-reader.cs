#region Purpose
// The shared IDiagramModelReader for one Ramani model kind: reads a DevTools SourceFile with TimeWarp.Ramani.Roslyn
// and turns each reading into a ModelReading the Diagrams page draws.
#endregion
#region Design
// Read selects a compilation containing the file's syntax tree (RamaniSourceCompilation), asks RamaniModelReader for
// the chains in that tree, keeps the ones of this reader's RamaniModelKind, and maps each:
// - Name and Line are the reading's name and the line its chain starts on.
// - Diagnostics are the syntax errors inside the chain (the compiler's own `CS1001: ...` text, from
//   SourceFile.SyntaxErrors) and then the reader's, with Ramani's rules prefixed `Ramani: ` (`Ramani: CM003: ...`,
//   `Ramani: RMR002: ...`), each at its 1-based line in the file.
// - Svg is drawn only when no diagnostic is an error and the reading has a model. With an error the page keeps the
//   last good drawing, dimmed, so a broken edit never blanks the viewport. A reading that has no model and no error
//   gets an error unless a view already explains why it cannot draw (a missing machine warns in partial mode).
// - Mermaid is the subclass's text (state machines only), or null.
// - Elements maps each name the SVG draws as a data-id to `path:line — name` for the call that declares it. A
//   declaring call (State, Class, Actor, Package, ...) wins over a call that only refers to the name; with no
//   declaring call the first call that names it is used.
// Nothing here throws for a bad model: RamaniModelReader reports what it cannot read as diagnostics, and a drawing
// Pele refuses (PeleException) becomes an error diagnostic.
//
// A `...Build()` chain whose root is this reader's Marker call, but that RamaniModelReader returned no reading for
// (the root does not bind, so the reader cannot tell it is a Ramani chain), is not dropped: it becomes a reading
// with no drawing whose diagnostics are the compiler's errors inside the chain and a `Ramani: ` error that says the
// chain does not read. Its name is the first argument's string value, or the argument as written. So an edit that
// breaks a chain dims the last drawing under a reason instead of making the model vanish from the sidebar.
//
// Marker:
// The plain text the DevTools catalog looks for before it hands this reader a file. The reader checks it again,
// so a host that calls Read directly gets the same answer.
#endregion

namespace TimeWarp.Ramani.DevTools;

public abstract class RamaniDiagramModelReader : IDiagramModelReader
{
  private static readonly HashSet<string> DeclaringKinds = new(StringComparer.Ordinal)
  {
    "State", "Submachine", "Final", "Choice", "Junction", "EntryPoint", "ExitPoint",
    "Class", "Abstract", "Enumeration",
    "Actor", "UseCase", "Subject",
    "Participant", "Lifeline",
    "Package",
    "Instance",
  };

  private readonly RamaniModelKind RamaniModelKind;

  private protected RamaniDiagramModelReader(RamaniModelKind ramaniModelKind, DiagramKind diagramKind, string marker)
  {
    RamaniModelKind = ramaniModelKind;
    DiagramKind = diagramKind;
    Marker = marker;
  }

  public DiagramKind DiagramKind { get; }

  public string Marker { get; }

  public IEnumerable<ModelReading> Read(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    if (!sourceFile.Text.Contains(Marker, StringComparison.Ordinal))
    {
      return [];
    }

    return ReadCompilation(sourceFile, RamaniSourceCompilation.Create(sourceFile, RamaniModelKind));
  }

  private protected virtual IEnumerable<ModelReading> ReadCompilation(SourceFile sourceFile, CSharpCompilation cSharpCompilation)
  {
    SemanticModel semanticModel = cSharpCompilation.GetSemanticModel(sourceFile.SyntaxTree);
    IReadOnlyList<RamaniModelReading> ramaniModelReadings = RamaniModelReader.Read(semanticModel);
    List<ModelReading> modelReadings =
    [
      .. ramaniModelReadings
        .Where(ramaniModelReading => ramaniModelReading.RamaniModelKind == RamaniModelKind)
        .Select(ramaniModelReading => ToModelReading(sourceFile, ramaniModelReading)),
    ];
    return WithUnreadChains(sourceFile, semanticModel, modelReadings, ramaniModelReadings.Select(ramaniModelReading => ramaniModelReading.RamaniSourceSpan.Start));
  }

  private protected IEnumerable<ModelReading> WithUnreadChains
  (
    SourceFile sourceFile,
    SemanticModel semanticModel,
    List<ModelReading> modelReadings,
    IEnumerable<int> starts,
    Func<InvocationExpressionSyntax, bool>? skip = null
  )
  {
    HashSet<int> readStarts = [.. starts];
    foreach ((InvocationExpressionSyntax chainInvocationExpressionSyntax, InvocationExpressionSyntax rootInvocationExpressionSyntax) in MarkerChains(sourceFile.SyntaxTree.GetRoot()))
    {
      if (!readStarts.Contains(chainInvocationExpressionSyntax.SpanStart) && skip?.Invoke(rootInvocationExpressionSyntax) != true)
      {
        modelReadings.Add(UnreadChain(sourceFile, semanticModel, chainInvocationExpressionSyntax, rootInvocationExpressionSyntax));
      }
    }

    modelReadings.Sort(static (leftModelReading, rightModelReading) => leftModelReading.Line.CompareTo(rightModelReading.Line));
    return modelReadings;
  }

  private protected virtual string? Mermaid(RamaniModelReading ramaniModelReading) => null;

  private protected static SyntaxNode ChainNode(SourceFile sourceFile, RamaniSourceSpan ramaniSourceSpan) =>
    sourceFile.SyntaxTree.GetRoot().FindNode(new Microsoft.CodeAnalysis.Text.TextSpan(ramaniSourceSpan.Start, ramaniSourceSpan.Length));

  private protected ModelReading ToModelReading
  (
    SourceFile sourceFile,
    RamaniModelReading ramaniModelReading,
    string? entryName = null,
    IEnumerable<DiagramDiagnostic>? syntaxErrors = null
  )
  {
    RamaniSourceSpan chainRamaniSourceSpan = ramaniModelReading.RamaniSourceSpan;
    int line = chainRamaniSourceSpan.StartLine;
    List<DiagramDiagnostic> diagnostics = [.. syntaxErrors ?? sourceFile.SyntaxErrors(ChainNode(sourceFile, chainRamaniSourceSpan))];
    diagnostics.AddRange(ramaniModelReading.Diagnostics.Select(ramaniReadDiagnostic => ToDiagramDiagnostic(sourceFile, ramaniReadDiagnostic, line)));

    string? svg = null;
    string? mermaid = null;
    if (!diagnostics.Any(static diagramDiagnostic => diagramDiagnostic.IsError))
    {
      if (ramaniModelReading.CanRender)
      {
        try
        {
          svg = ramaniModelReading.Render().Svg;
          mermaid = Mermaid(ramaniModelReading);
        }
        catch (PeleException peleException)
        {
          svg = null;
          mermaid = null;
          diagnostics.Add(DiagramDiagnostic.Error("Pele: " + peleException.Message, sourceFile.RelativePath, line));
        }
      }
      else if (diagnostics.Count == 0 || ramaniModelReading is not ModelViewReading)
      {
        diagnostics.Add(DiagramDiagnostic.Error($"Ramani: '{ramaniModelReading.Name}' has no model to draw.", sourceFile.RelativePath, line));
      }
    }

    return new ModelReading
    (
      DiagramKind,
      entryName ?? ramaniModelReading.Name,
      line,
      svg,
      mermaid,
      [.. diagnostics],
      svg is null ? ImmutableDictionary<string, string>.Empty : ElementReferences(sourceFile, ramaniModelReading.Elements, svg)
    );
  }

  private IEnumerable<(InvocationExpressionSyntax Chain, InvocationExpressionSyntax Root)> MarkerChains(SyntaxNode rootSyntaxNode)
  {
    int dotIndex = Marker.LastIndexOf('.');
    string receiverName = Marker[..dotIndex];
    string methodName = Marker[(dotIndex + 1)..];
    foreach (MemberAccessExpressionSyntax memberAccessExpressionSyntax in rootSyntaxNode.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
    {
      if (memberAccessExpressionSyntax.Name.Identifier.ValueText != methodName
        || memberAccessExpressionSyntax.Parent is not InvocationExpressionSyntax rootInvocationExpressionSyntax
        || memberAccessExpressionSyntax.Expression is not (IdentifierNameSyntax or MemberAccessExpressionSyntax)
        || !(memberAccessExpressionSyntax.Expression.ToString() == receiverName || memberAccessExpressionSyntax.Expression.ToString().EndsWith("." + receiverName, StringComparison.Ordinal)))
      {
        continue;
      }

      SyntaxNode chainSyntaxNode = OuterChain(rootInvocationExpressionSyntax);
      if (chainSyntaxNode is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Build" }, ArgumentList.Arguments.Count: 0 } chainInvocationExpressionSyntax)
      {
        yield return (chainInvocationExpressionSyntax, rootInvocationExpressionSyntax);
      }
    }
  }

  private static SyntaxNode OuterChain(SyntaxNode syntaxNode)
  {
    while (syntaxNode.Parent is InvocationExpressionSyntax or MemberAccessExpressionSyntax)
    {
      syntaxNode = syntaxNode.Parent;
    }

    return syntaxNode;
  }

  private ModelReading UnreadChain
  (
    SourceFile sourceFile,
    SemanticModel semanticModel,
    InvocationExpressionSyntax chainInvocationExpressionSyntax,
    InvocationExpressionSyntax rootInvocationExpressionSyntax
  )
  {
    int line = SourceFile.LineOf(chainInvocationExpressionSyntax);
    List<DiagramDiagnostic> diagnostics = [.. sourceFile.SyntaxErrors(chainInvocationExpressionSyntax)];
    foreach (Diagnostic diagnostic in semanticModel.GetDiagnostics(chainInvocationExpressionSyntax.Span))
    {
      if (diagnostic.Severity != DiagnosticSeverity.Error)
      {
        continue;
      }

      DiagramDiagnostic diagramDiagnostic = DiagramDiagnostic.Error
      (
        diagnostic.Id + ": " + diagnostic.GetMessage(CultureInfo.InvariantCulture),
        sourceFile.RelativePath,
        diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1
      );
      if (!diagnostics.Contains(diagramDiagnostic))
      {
        diagnostics.Add(diagramDiagnostic);
      }
    }

    diagnostics.Add(DiagramDiagnostic.Error($"Ramani: this {Marker} chain does not read, so it has no drawing.", sourceFile.RelativePath, line));
    return new ModelReading(DiagramKind, ChainName(rootInvocationExpressionSyntax), line, null, null, [.. diagnostics], ImmutableDictionary<string, string>.Empty);
  }

  private static string ChainName(InvocationExpressionSyntax rootInvocationExpressionSyntax)
  {
    if (rootInvocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault()?.Expression is not ExpressionSyntax nameExpressionSyntax)
    {
      return "?";
    }

    return nameExpressionSyntax is LiteralExpressionSyntax literalExpressionSyntax && literalExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression)
      ? literalExpressionSyntax.Token.ValueText
      : nameExpressionSyntax.ToString();
  }

  private protected static DiagramDiagnostic ToDiagramDiagnostic(SourceFile sourceFile, RamaniReadDiagnostic ramaniReadDiagnostic, int chainLine)
  {
    RamaniSourceSpan? ramaniSourceSpan = ramaniReadDiagnostic.RamaniSourceSpan;
    bool isThisFile = ramaniSourceSpan is not null && ramaniSourceSpan.StartLine > 0
      && string.Equals(ramaniSourceSpan.FilePath, sourceFile.SyntaxTree.FilePath, StringComparison.Ordinal);
    int line = isThisFile ? ramaniSourceSpan!.StartLine : chainLine;
    string message = (ramaniReadDiagnostic.Id.StartsWith("CS", StringComparison.Ordinal) ? string.Empty : "Ramani: ")
      + ramaniReadDiagnostic.Id + ": " + ramaniReadDiagnostic.Message;
    return ramaniReadDiagnostic.RamaniReadSeverity switch
    {
      RamaniReadSeverity.Error => DiagramDiagnostic.Error(message, sourceFile.RelativePath, line),
      RamaniReadSeverity.Warning => DiagramDiagnostic.Warning(message, sourceFile.RelativePath, line),
      _ => DiagramDiagnostic.Info(message, sourceFile.RelativePath, line),
    };
  }

  private static ImmutableDictionary<string, string> ElementReferences(SourceFile sourceFile, IReadOnlyList<RamaniModelElement> elements, string svg)
  {
    Dictionary<string, RamaniModelElement> chosen = new(StringComparer.Ordinal);
    foreach (RamaniModelElement ramaniModelElement in elements)
    {
      if (!IsDrawn(svg, ramaniModelElement.Name))
      {
        continue;
      }

      if (!chosen.TryGetValue(ramaniModelElement.Name, out RamaniModelElement? currentRamaniModelElement)
        || (!DeclaringKinds.Contains(currentRamaniModelElement.Kind) && DeclaringKinds.Contains(ramaniModelElement.Kind)))
      {
        chosen[ramaniModelElement.Name] = ramaniModelElement;
      }
    }

    return chosen.ToImmutableDictionary
    (
      static keyValuePair => keyValuePair.Key,
      keyValuePair => DiagramReferences.Format(sourceFile.RelativePath, keyValuePair.Value.RamaniSourceSpan.StartLine, keyValuePair.Key),
      StringComparer.Ordinal
    );
  }

  private static bool IsDrawn(string svg, string name) =>
    svg.Contains("data-id=\"" + name + "\"", StringComparison.Ordinal)
    || svg.Contains("data-id=\"" + System.Net.WebUtility.HtmlEncode(name) + "\"", StringComparison.Ordinal);
}
