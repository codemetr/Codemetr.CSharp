# Review architecture and duplication changes

Use `compare`, available since Codemetr.CSharp.Tool 0.6.0, to review two source revisions. It reports new cyclic relationships, new type dependencies across layers and changed duplicate code positions. A completed report exits with 0 even when it contains regressions. Invalid or incompatible inputs exit with 2.

## Compare a pull request

Prepare two clean source trees. For a PR comparison, use its merge base and head. For a preview of the merge result, compare the target revision with the candidate merge revision. Pass the same kind of trees consistently across reviews.

```bash
base=$(git merge-base origin/main HEAD)
head=$(git rev-parse HEAD)
git worktree add --detach ../app-before "$base"
git worktree add --detach ../app-after "$head"
codemetr-csharp compare \
  --before ../app-before --before-revision "$base" \
  --after ../app-after --after-revision "$head" \
  --format text
```

Run the command with `--format json` or omit `--format` to save a structured PR artifact. The revision labels come from the caller. The report independently records a SHA-256 fingerprint of each tree's measured and context-only C# paths and decoded contents. Tool and .NET versions, effective configuration fingerprint, source selection settings, and per-side measurement limits are also recorded.

Both trees use the ordinary full-root source selection and binding. Repository-level `codemetr.json` settings must match after loading their defaults and normalizing the unordered `exclude`, `context`, and `dependencyBoundaries` collections. Override order is significant. If they differ, pass one `--config FILE` for both trees. Its file path resolves from the working directory. Its `context` paths must stay within each tree. Generated files and other ordinary exclusions follow the [source measurement policy](configuration.md#measurement-scope). A syntax error in a selected source file prevents comparison. Unresolved references, inactive branches, ambiguous names and unmeasured partial declarations limit the result. See the [directed graph definition](measurement-definitions.md#directed-dependencies-and-cycles).

## Read the changes

- **Cycles.** The report compares strongly connected type and namespace groups. A group appears when some pair of its members became mutually reachable. `new` means it retains no previously cyclic pair. `grown` means it contains one full prior group and additional members. `merged` means it retains cyclic pairs from multiple old groups. `reshaped` means it retains part of one prior group and adds other members. The JSON includes the current group, a closed witness through an added member for growth or reshaping, and the previous related groups. A merge witness visits two retained prior groups and may revisit a vertex to connect them. An observed cycle involving an ambiguous type identity is shown as `notComparable`. For a namespace cycle, an ambiguous identity in a participating namespace also makes the comparison uncertain. A smaller group whose members were already mutually reachable produces no new cycle finding.
- **Layers.** By default, namespaces are layers. Use repeated `--layer UI=Shop.Presentation --layer Data=Shop.Storage` to model application boundaries. Each mapping covers the named namespace and its dotted descendants. The longest prefix wins, and several prefixes can map to the same layer name. The report lists unassigned namespaces and omits their edges from the layer projection. `newRelationship` marks the first observed edge between a directed pair of layers. New type edges also appear within layer pairs that already had dependencies. An edge involving an ambiguous identity has `comparisonStatus: notComparable`. When ambiguity can hide an earlier edge, `newRelationship` is `null` even if the reported type edge itself can be compared.
- **Duplication.** Default matching requires 50 normalized tokens. `--duplication-min-tokens N` applies one threshold to both trees. Each reported line comes from an actual clone token and counts once, including within overlapping clones. Added positions refer to the later tree and removed positions to the earlier tree. The result can include unchanged files whose clone counterparts changed. The line comparison aligns identical text in order at the same relative path, ignoring line endings. Edited lines or moved blocks can appear as removed and added positions, and renamed files are treated as removal and addition. Exact positions require agreement across all shortest line alignments. `uncomparedFiles` identifies paths whose duplicate positions are uncertain because equally good alignments disagree or the per-file alignment budget is exhausted. Both overall totals remain available.

### Follow a dependency to its source

Starting with Codemetr.CSharp.Tool 0.7.0, each row in `layerEdges` includes a `location` with `file` and `line` in the after tree. Each cycle includes `witnessEdges` in the same order as the steps in `cycle.witness`. The `from` and `to` fields name the witness nodes, and `fromType` and `toType` name the concrete types supporting that step. Text output shows the same locations and witness statuses.

The location points to a measured, strictly bound reference, using a root-relative path and a one-based physical line even under `#line`. Where several references support an edge, the report chooses by ordinal path, physical line, then ordinal concrete type endpoints. Eligible references can come from any measured partial declaration. Inactive branches and unmeasured sources follow the ordinary graph scope. Both compare snapshots match normalized symbols within their own compilation. A reference to a same-named context or platform symbol cannot establish a measured edge. Inferred types are eligible when their inference expression binds without invalid operations. Failed inference leaves the compilation diagnostics visible and independent bound references remain eligible.

`isNew` is true when the directed witness edge was absent from the before graph, false when it already existed, and null for a `notComparable` cycle. For a namespace witness this describes the namespace pair. Its concrete supporting type edge can change while the namespace edge remains present. A grown cycle's witness includes a new edge so the reference that expanded the cycle can be inspected directly.

### Tell code changes from measurement changes

Starting with Codemetr.CSharp.Tool 0.8.0, `measurementChanges.entered` lists
paths measured only after the change.
`measurementChanges.left` lists paths measured only before it. This includes
file additions and removals, renames and changes to generated-code exclusion.
The text report shows the paths even when both snapshots have the same
counts. For example, moving an `auto-generated` header can bring previously
bound edges into the measured graph.

Each reported layer edge and witness step includes an `origin` for its concrete
type edge. The original graph fields still compare the measured snapshots and,
for namespace witnesses, the projected namespace pair.

| `origin.kind` | Evidence |
| --- | --- |
| `existing` | The concrete edge was measured before. |
| `newInScope` | The previous compilation bound the same type edge outside its measured graph. `beforeLocation` gives the physical reference in that tree. |
| `newInCode` | The prior loaded declarations are comparable and contain no bound edge between these types. This describes a semantic dependency and can reflect changes elsewhere that affect binding. |
| `notComparable` | A `reason` identifies the missing or ambiguous declaration, incomplete prior binding or other limit on the attribution. |

The attribution uses the ordinary source-only compilations, including loaded
context files. It requires uniquely matched declarations and treats unavailable
prior declarations or newly visible parts as uncertain when there is no
positive prior edge evidence. When the loaded compiler paths differ, a
code-origin claim must also hold when each compilation is restricted to their
shared paths. This can expose a scope-driven overload change in an otherwise
unchanged source file. Dependencies that require added or removed inputs may
therefore remain uncertain. Compare uses both trees' ordinary measured scope
for the graph. Use the source diff when reviewing changes in binding or
when files lie outside the available context.

Each namespace witness step also has a `namespaceOrigin` for the projected
namespace pair. An already observed pair has origin `existing`. For a new pair,
the origin accounts for all supporting type edges. It is `mixed` when support
includes both proven code and scope origins, and `notComparable` when attribution
is uncertain. The displayed `origin` still describes the concrete reference.
File ordering can change that reference without changing the namespace origin.

A cycle's `witnessOrigin` summarizes the displayed path. Type cycles use the
concrete type origins and namespace cycles use the projected namespace origins.
The summary is `mixed` when the path contains both code and scope origins and
`notComparable` when any step lacks a reliable attribution. Try the [runnable
comparison example](../examples/compare/README.md) to see both origins in one
witness.

### Review reduced cycles

`typeCycleReductions` and `namespaceCycleReductions` show previous cyclic
groups with fewer mutually reachable pairs. `previousMembers` lists the old
group. Each entry in `retainedGroups` lists at least two of those members that
remain mutually reachable in an after group. `outsideCycles` lists former
members that are still measured and belong to no after cycle.

| `change` | Measured result |
| --- | --- |
| `split` | Multiple after groups retain pairs from the old group. |
| `shrunk` | One after group retains pairs from the old group. |
| `resolved` | No former pair remains mutually reachable. |
| `notComparable` | `unverifiedMembers` lists former identities that are unavailable or ambiguous. The report omits the exact pair count. |

`lostPairs` counts unordered pairs of former members that were mutually
reachable before and no longer share an after group. A four-member cycle
that becomes two pairs loses four relationships. New members of the after
groups contribute to the addition findings where applicable. These numbers
describe the measured source graphs and inherit the scope and binding
limits of both snapshots.
