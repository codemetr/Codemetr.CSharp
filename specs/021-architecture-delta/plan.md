# Implementation plan

Run the ordinary source selection and dependency analysis and use the existing clone matcher for both roots. Keep one effective configuration and record reproducible fingerprints for selected and contextual C# inputs. Keep the compare report separate from the existing analysis and baseline schemas.

Compare cycle membership and directed edges by the graph's type identities. Project edges onto namespaces or configured layer prefixes. Collect exact occupied clone lines on demand and map matching lines across the two file versions. Give text readers the same findings available in the JSON report.

Exercise the CLI against paired source fixtures, then run the Release suite and the published-tool self-guard. Replay a historical consumer refactoring with the compiled CLI and compare the snapshot totals with published 0.5.0. Assert that the preceding total plus additions minus removals equals the later total when every file is aligned.

## Review revisions

Carry exact ambiguous graph identities from each measurement into the change report. Select a current cycle witness from the measured directed edges and label claims affected by ambiguity. Verify that only reordered unordered configuration collections normalize to the same fingerprint. Verify clone-line status across equally good alignments, bounded by the existing resource policy.

## Reference evidence

Reuse the strict coupling binder to record one actual reference per directed type edge on the after side. Follow logical-type aggregation and the existing induced graph to resolve type and namespace witness steps. Compare each step against the matching before graph. Retain the closed witness and its existing fields, and add ordered evidence alongside it. Qualify novelty using the cycle's existing ambiguity decision.

The growth regression starts with a two-type cycle and an existing path to a third type. Only the return reference is introduced. Test both formats and exact repeatability. Exercise ambiguity and namespace projection separately from partial-declaration selection, including excluded context and inactive text. Run locked restore, Release build and tests, project capture, packing and the pinned published-tool self-guard.

## Edge evidence review

Owner: Alexander Bleissem. The repair stays on draft PR #31. The reviewed head is
`5028707409f5749730b6c2a0a09a7e7ba7feaa7b`, the target is
`f4cd535e190b6eb7abc63ed0887213b85763aa72`, and the review evidence SHA-256 is
`a9bec083d64e677c7d0593dcae1f4509222496632a4f7dd1e3a9e80b1d73508f`.

Use deterministic CLI regressions for all three findings. Resolve source identity
within each compilation before projecting onto comparable graph names. Preserve
ordinary analyze and check metrics. Validate relevant inferred binding against
compiler recovery while retaining diagnostics and independent references. For
merges, use directed paths between members of two retained groups to show the
connection. Verify compatible output, repeatable JSON and text, and cost on the
existing dense graph fixture before pushing the draft branch.

### Dispositions

- **CM31-01 resolved in T014.** Compare uses normalized source symbols from the
  same compilation as its measured vertices. Both snapshots project the verified
  edges onto the existing report names. This removes unsupported edges and their
  cycle effects while preserving ordinary analyze and check output.
- **CM31-02 resolved in T015.** Check the operation for the individual inference
  expression only while seeking the first usable reference to a source symbol.
  Reject invalid operations, including invalid descendants. This adds an
  expression-local walk for implicit evidence. Existing compilation diagnostics
  stay visible and independent references remain eligible.
- **CM31-03 resolved in T016.** Join two deterministic directed paths between
  members of distinct retained prior groups. Each path uses a breadth-first
  traversal within the current group. The resulting closed walk may revisit
  a vertex and must include a new edge because the groups were distinct before.

T017 records the red and green results, scope compatibility and runtime
measurements in [tasks.md](tasks.md#edge-evidence-review).

### CM31-04 follow-up

The independent comparison of `5028707409f5749730b6c2a0a09a7e7ba7feaa7b`
and `8cd5e272ef7c1de32f717f7e659d68c77589db3f` found a missing
`Client.Use -> Data.Store` edge at `Use.cs:3` for a bound static
`var()` call in error-free source. The `literal-var-member` fixture and
both JSON reports are in the independent review evidence directory
`codemetr-edge-evidence-check-20261206-UfVDO9`.

**CM31-04 resolved in T018.** The strict binder identifies the declaration's
type node before checking inference recovery. The existing alias and explicit
type binding checks still apply within those sites. See the [regression and
verification results](tasks.md#cm31-04-follow-up).

### CM31-05 follow-up

The independent paired fixtures under
`codemetr-edge-evidence-check-20261206-UfVDO9` show the same
`Client.Use -> Data.Store` edge at `Use.cs:4` in successful and failed
`ref var` and `scoped ref var` cases at
`6a15109f65a0a9b5c0ccb62ccb9e1e58a852558d`. The two failed cases also
report `CS1501` for `GetRef(42)`. The excluded factory participates
in binding, so the call's owner cannot establish that measured edge.

Follow the inner type through `ref` and `scoped` only when it is the
wrapper's type child. Keep the declaration type-slot check and explicit
alias handling. For a by-reference initializer, inspect the operation of
the operand of `ref`. For foreach, inspect the collection expression
through the existing binding check. This validates the operation that
supplies the inferred type. Diagnostics about the surrounding declaration
or use can still occur independently of that operation.

T019 covers the four frozen inputs, `ref readonly`, ref foreach and a
wrapped explicit alias. It also reruns the earlier inference and binding
regressions and the Release and published-tool checks.

**CM31-05 resolved in T019.** Compare follows the wrappers to the
declaration's inference site and checks the existing operation rules
there. The physical evidence still comes from the original type name.
See the [paired replays and regression results](tasks.md#cm31-05-follow-up).

## Origin of new architecture evidence

Preserve the two measured graphs, their semantics and the recorded representative
after locations. Compare the selected path sets separately. Use the
prior snapshot's existing Roslyn compilation to look for bound type references
in uniquely identified source declarations, including its loaded context. Reuse
the strict reference collector and retain physical line locations. Admit
absence as evidence only for comparable endpoints with complete loaded local
declarations. Where data is missing, qualify the affected edge. Relate cycle
summaries to the displayed witness, preserving the distinction between the
namespace projection and its concrete type evidence. If the loaded compiler
paths change, check a proposed code-origin edge under the intersection of the
paths loaded on both sides. This covers exclusion by header or filename
without re-reading unmeasured sources. Preserve both ordinary graphs and
require the prior absence and after presence to survive this check.

Add acceptance tests for the four audited CLI comparisons and for local
uncertainty. Run them against the baseline before implementing. Run the full
Release suite, source-generator integration, pinned source guard and isolated
installation smoke for the exact Release-built tool. Run the package smoke after
pack and before uploading or publishing in the release workflow.

## Namespace edge origins

Keep the concrete reference sorting and use the same group of supporting
references to attribute the namespace pair. An existing pair uses the
previous namespace projection directly. For a new pair, aggregate the
concrete origins independently of the representative. Show both origins in
the witness and summarize the namespace cycle from its projected pairs.
Exercise the file-order permutation and the existing projection on both
report formats.

## Cycle reductions

Index the after strongly connected groups by member for type and namespace
graphs. For each before group, intersect its members with the after groups.
A former pair remains mutually reachable exactly when its endpoints occur in
the same retained group. Compute the difference using the unordered pair
count of the before group and those intersections. Keep measured members
outside cycles visible. Decline an exact count when a former identity is
missing or ambiguous. Exercise splitting, shrinking, resolution and lost
scope in the CLI suite and repeat the historical two-worktree review.
