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

- **Cycles.** The report compares strongly connected type and namespace groups. A group appears when some pair of its members became mutually reachable. `new` means it retains no previously cyclic pair. `grown` means it contains one full prior group and additional members. `merged` means it retains cyclic pairs from multiple old groups. `reshaped` means it retains part of one prior group and adds other members. The JSON includes the current group, a closed path through an added member or across prior groups, and the previous related groups. An observed cycle involving an ambiguous type identity is shown as `notComparable`. For a namespace cycle, an ambiguous identity in a participating namespace also makes the comparison uncertain. A smaller group whose members were already mutually reachable produces no new cycle finding.
- **Layers.** By default, namespaces are layers. Use repeated `--layer UI=Shop.Presentation --layer Data=Shop.Storage` to model application boundaries. Each mapping covers the named namespace and its dotted descendants. The longest prefix wins, and several prefixes can map to the same layer name. The report lists unassigned namespaces and omits their edges from the layer projection. `newRelationship` marks the first observed edge between a directed pair of layers. New type edges also appear within layer pairs that already had dependencies. An edge involving an ambiguous identity has `comparisonStatus: notComparable`. When ambiguity can hide an earlier edge, `newRelationship` is `null` even if the reported type edge itself can be compared.
- **Duplication.** Default matching requires 50 normalized tokens. `--duplication-min-tokens N` applies one threshold to both trees. Each reported line comes from an actual clone token and counts once, including within overlapping clones. Added positions refer to the later tree and removed positions to the earlier tree. The result can include unchanged files whose clone counterparts changed. The line comparison aligns identical text in order at the same relative path, ignoring line endings. Edited lines or moved blocks can appear as removed and added positions, and renamed files are treated as removal and addition. Exact positions require agreement across all shortest line alignments. `uncomparedFiles` identifies paths whose duplicate positions are uncertain because equally good alignments disagree or the per-file alignment budget is exhausted. Both overall totals remain available.
