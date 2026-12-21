#region Purpose
// Builds the trigger models from the listed signal types and reports ambiguous triggers (SM003).
#endregion
#region Design
// Compatible triggers (14.2.3.9.2): BuildTriggers orders the listed signal types most specific
// first and gives each one its fallbacks (see TriggerModel). One state with transitions on two
// incomparable signal types that one signal can match (two interfaces, or an interface and an
// unsealed class) is SM003: the outcome would depend on arm order (review 060-002 M1).
//
// BuildTriggers:
// Specificity order: Rank descending, then Id (see TriggerModel).
//
// MayShareSubtype:
// Pairs of listed signal types that are incomparable (neither converts to the other) but can
// still both match one signal, because a type can derive from or implement both. Single
// inheritance rules this out for two classes, and a sealed class, record or struct has fixed
// supertypes, so at least one side must be an interface and the other an interface or an
// unsealed class.
//
// ReportAmbiguousTriggers:
// UML 2.5.1 14.2.3.9.2: one signal of a type compatible with two triggers of one state enables
// both transitions. They conflict (14.2.3.9.3: both exit the same State) and have no priority
// difference (14.2.3.9.4: priority comes only from state nesting), so UML picks one arbitrarily.
// The parent draft makes that SM003 at build time where detectable (fail fast).
//
// IsSignalCompatible:
// UML 2.5.1 14.2.3.9.2: a signal occurrence of the same or a compatible type matches the trigger.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private ImmutableArray<TriggerModel> BuildTriggers(bool[,] mayShareSubtype)
  {
    Compilation compilation = SemanticModel.Compilation;
    int count = TriggerTypes.Count;
    bool[,] converts = new bool[count, count];
    int[] ranks = new int[count];
    for (int from = 0; from < count; from++)
    {
      for (int to = 0; to < count; to++)
      {
        if (from != to && IsSignalCompatible(compilation, TriggerTypes[from], TriggerTypes[to]))
        {
          converts[from, to] = true;
          ranks[from]++;
        }
      }
    }

    HashSet<string> duplicateNames = new
    (
      TriggerTypes.GroupBy(static typeSymbol => typeSymbol.Name).Where(static grouping => grouping.Count() > 1).Select(static grouping => grouping.Key),
      StringComparer.Ordinal
    );

    int[] order = Enumerable.Range(0, count).OrderByDescending(id => ranks[id]).ThenBy(static id => id).ToArray();
    ImmutableArray<TriggerModel>.Builder triggersBuilder = ImmutableArray.CreateBuilder<TriggerModel>(count);
    for (int id = 0; id < count; id++)
    {
      ImmutableArray<int>.Builder fallbacksBuilder = ImmutableArray.CreateBuilder<int>();
      for (int position = Array.IndexOf(order, id) + 1; position < order.Length; position++)
      {
        int other = order[position];
        if (converts[id, other] || mayShareSubtype[id, other])
        {
          fallbacksBuilder.Add(other);
        }
      }

      ITypeSymbol typeSymbol = TriggerTypes[id];
      string simpleName = duplicateNames.Contains(typeSymbol.Name) ? $"Signal{id}" : typeSymbol.Name;
      triggersBuilder.Add
      (
        new TriggerModel
        (
          id,
          typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
          typeSymbol.Name,
          $"{simpleName}SignalId",
          ranks[id],
          new EquatableArray<int>(fallbacksBuilder.ToImmutable())
        )
      );
    }

    return triggersBuilder.MoveToImmutable();
  }

  private bool[,] MayShareSubtype()
  {
    Compilation compilation = SemanticModel.Compilation;
    int count = TriggerTypes.Count;
    bool[,] result = new bool[count, count];
    for (int a = 0; a < count; a++)
    {
      for (int b = 0; b < count; b++)
      {
        ITypeSymbol leftTypeSymbol = TriggerTypes[a];
        ITypeSymbol rightTypeSymbol = TriggerTypes[b];
        result[a, b] = a != b
          && IsOpen(leftTypeSymbol)
          && IsOpen(rightTypeSymbol)
          && (leftTypeSymbol.TypeKind == TypeKind.Interface || rightTypeSymbol.TypeKind == TypeKind.Interface)
          && !IsSignalCompatible(compilation, leftTypeSymbol, rightTypeSymbol)
          && !IsSignalCompatible(compilation, rightTypeSymbol, leftTypeSymbol);
      }
    }

    return result;

    static bool IsOpen(ITypeSymbol typeSymbol) =>
      typeSymbol.TypeKind == TypeKind.Interface || typeSymbol.TypeKind == TypeKind.Class && !typeSymbol.IsSealed && !typeSymbol.IsStatic;
  }

  private void ReportAmbiguousTriggers(List<TransitionModel> transitions, bool[,] mayShareSubtype)
  {
    for (int second = 0; second < transitions.Count; second++)
    {
      for (int first = 0; first < second; first++)
      {
        TransitionModel earlierTransitionModel = transitions[first];
        TransitionModel laterTransitionModel = transitions[second];
        if (earlierTransitionModel.Source == laterTransitionModel.Source && earlierTransitionModel.TriggerId >= 0 && laterTransitionModel.TriggerId >= 0 && mayShareSubtype[earlierTransitionModel.TriggerId, laterTransitionModel.TriggerId])
        {
          Diagnostics.Add
          (
            DiagnosticInfo.Create
            (
              RamaniDiagnostics.NondeterministicTransitionDiagnosticDescriptor,
              laterTransitionModel.LocationInfo,
              MachineName,
              $"state '{laterTransitionModel.Source}'",
              $"has transitions on {TriggerTypes[earlierTransitionModel.TriggerId].ToDisplayString()} and on {TriggerTypes[laterTransitionModel.TriggerId].ToDisplayString()}, " +
              "and one signal can be both",
              "Handle a common signal type in one transition instead"
            )
          );
          break;
        }
      }
    }
  }

  private static bool IsSignalCompatible(Compilation compilation, ITypeSymbol fromTypeSymbol, ITypeSymbol toTypeSymbol)
  {
    Microsoft.CodeAnalysis.CSharp.Conversion conversion = ((CSharpCompilation)compilation).ClassifyConversion(fromTypeSymbol, toTypeSymbol);
    return conversion.IsImplicit && !conversion.IsUserDefined && (conversion.IsReference || conversion.IsBoxing);
  }
}
