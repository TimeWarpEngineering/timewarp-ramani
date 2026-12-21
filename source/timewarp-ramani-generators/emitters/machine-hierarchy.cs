#region Purpose
// Compile-time view of a machine's state hierarchy: parents, ancestor chains, the least common
// ancestor of each transition, and the exit and entry paths the emitter writes out as call lists.
#endregion
#region Design
// 060-006. The emitter precomputes every path it can at generation time (parent draft: "a
// precomputed least-common-ancestor exit and entry path per transition ... arrays of method calls,
// not computed at runtime"). Only the part that depends on the active configuration is left to run
// time: the active states below a composite source (ExitBelow) and the remembered history.
//
// UML 2.5.1 rules this encodes:
// - 14.2.3.9.6 Transition execution sequence and 14.2.3.8.1 kinds. The LCA of a transition is the
//   innermost state that contains both its source and its target and is not exited:
//     external, target state t   innermost proper ancestor of the source that is also a proper
//                                ancestor of t (so a transition from a composite into its own
//                                substate exits and re-enters the composite, and a self-transition
//                                exits and re-enters the state);
//     external, history of c     innermost proper ancestor of the source that is c or an ancestor
//                                of c (the history pseudostate is a vertex of c's region);
//     local, target t inside s   the source s itself (it is not exited, 14.2.3.8.1 local);
//     choice or junction         the top region (null): those pseudostates are vertices of the top
//                                region (StateMachineBuilder Design), so the first segment exits up
//                                to it and the branch target is entered from it.
//   Null means the top region: everything on the source's chain is exited.
// - 14.2.3.4.6 Exiting a State: exit innermost first. ExitPath lists the source and its ancestors
//   below the LCA, innermost first; the active states below the source come first, at run time.
// - 14.2.3.4.5 Entering a State, explicit entry: the ancestors of the target below the LCA are
//   entered outermost first, then the target; a composite target then gets default entry.
//
// SelfAndAncestors:
// Name, its parent, ..., the top-level ancestor.
//
// ExitPath:
// The source and its ancestors strictly below lca, innermost first.
//
// EntryPath:
// The ancestors of target strictly below lca, then target, outermost first.
//
// ChildrenOf:
// The direct substates of a composite, in declaration order.
//
// DescendantsOf:
// Every state strictly inside a composite, in declaration order.
//
// ChildOn:
// The direct substate of composite on the chain of a state inside it.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed class MachineHierarchy
{
  private readonly Dictionary<string, StateModel> ByName;

  public MachineHierarchy(MachineModel machineModel)
  {
    ByName = machineModel.StatesEquatableArray.ToDictionary(static stateModel => stateModel.Name, StringComparer.Ordinal);
    States = machineModel.StatesEquatableArray.ToArray();
  }

  public StateModel[] States { get; }

  public StateModel this[string name] => ByName[name];

  public string? ParentOf(string name) => ByName[name].Parent;

  public List<string> SelfAndAncestors(string name)
  {
    List<string> chain = [];
    for (string? level = name; level is not null; level = ParentOf(level))
    {
      chain.Add(level);
    }

    return chain;
  }

  public bool IsInside(string name, string ancestor) => SelfAndAncestors(name).Skip(1).Contains(ancestor, StringComparer.Ordinal);

  public string? Lca(TransitionModel rowTransitionModel)
  {
    if (rowTransitionModel.IsLocal)
    {
      return rowTransitionModel.Source;
    }

    HashSet<string> containers = rowTransitionModel.TransitionTargetKind switch
    {
      TransitionTargetKind.State => new(SelfAndAncestors(rowTransitionModel.Target).Skip(1), StringComparer.Ordinal),
      TransitionTargetKind.History => new(SelfAndAncestors(rowTransitionModel.Target), StringComparer.Ordinal),
      _ => new(StringComparer.Ordinal),
    };
    return SelfAndAncestors(rowTransitionModel.Source).Skip(1).FirstOrDefault(containers.Contains);
  }

  public List<string> ExitPath(string source, string? lca) =>
    SelfAndAncestors(source).TakeWhile(level => level != lca).ToList();

  public List<string> EntryPath(string? lca, string target)
  {
    List<string> path = SelfAndAncestors(target).TakeWhile(level => level != lca).ToList();
    path.Reverse();
    return path;
  }

  public IEnumerable<StateModel> ChildrenOf(string composite) => States.Where(stateModel => stateModel.Parent == composite);

  public IEnumerable<StateModel> DescendantsOf(string composite) => States.Where(stateModel => IsInside(stateModel.Name, composite));

  public string ChildOn(string composite, string inside) => SelfAndAncestors(inside).First(level => ParentOf(level) == composite);
}
