# Tasks

- [x] T001 Run failing comparison fixtures for group growth, layer edges, and clone-line identity.
- [x] T002 Measure and identify comparable source snapshots and implement cycle and layer deltas.
- [x] T003 Produce exact added and removed duplicate line positions from the clone matcher.
- [x] T004 Expose advisory JSON and text reports and document preparation of PR inputs.
- [x] T005 Run the Release verification and replay the consumer refactoring with the candidate command.

At `2c6cb79`, the Release suite passed 227 tests. The project-capture integration, packaging and published-tool self-guard passed. The consumer replay matched the published snapshot counts, reported the growing cycle and cross-namespace type edges, and accounted for the duplicate-line total without unaligned files.

## Review of `2c6cb79`

- [x] T006 Reproduce and qualify cycle and edge claims when a duplicate source identity is removed.
- [x] T007 Reproduce ambiguous repeated-line alignment and withhold disputed duplicate positions.
- [x] T008 Reproduce and improve the unhelpful cycle witness on growth.
- [x] T009 Reproduce and accept reordered exclusions while maintaining override precedence.
- [x] T010 Recheck the Release suite and the consumer replay on the review revision.

The review fixtures failed on the original behavior and passed with the changes. The Release suite passed 235 tests, including the comparison fixtures. The project-capture integration, packaging and published-tool self-guard passed. In the consumer replay, the cycle witness passed through an added member and each step matched an observed directed edge. The snapshot duplication totals matched the published tool. Two files were listed without exact position deltas. The reported exact positions and the measured net change in those two files accounted for the full aggregate change.

## Reference evidence

- [x] T011 Pin failing CLI assertions for three-file growth, namespace evidence, eligible reference selection, and ambiguity in JSON and text.
- [x] T012 Record evidence from the strict binding pass and report it with edge novelty and deterministic witness selection.
- [x] T013 Document the evidence fields and verify Release tests, project capture, packing, and the published-tool self-guard.

The four new or extended regression cases failed at `f4cd535e190b6eb7abc63ed0887213b85763aa72` because the evidence fields were absent. All nine architecture compare tests and all 238 Release tests passed after implementation. Locked restore, Release build and packing, project capture, and the full and diff checks with the pinned published tool (0.0.1) passed.

The CLI replay identified the new `C.End -> A.Start` edge at `C/End.cs:4` and the existing edges at `A/Start.cs:3` and `B/Middle.cs:4`. Both formats produced identical output on repeated runs. Existing compare JSON fields matched the base on that fixture. Ordinary analyze and check output also matched the base byte-for-byte in both formats.

## Edge evidence review

| Task | Finding | Priority | Owner | Acceptance |
| --- | --- | --- | --- | --- |
| T014 | CM31-01 | P1 | Alexander Bleissem | Excluded and platform namesakes contribute no measured edge. A genuine file-local reference establishes novelty and points to its own line. |
| T015 | CM31-02 | P2 | Alexander Bleissem | Failed and ambiguous inference contributes no edge. A later bound reference and a valid implicit-only reference retain their locations. |
| T016 | CM31-03 | P2 | Alexander Bleissem | Both graph projections explain a merge with gained members, including a connector that must revisit an articulation vertex. |
| T017 | CM31-01, CM31-02, CM31-03 | P1 | Alexander Bleissem | Record red and green evidence, output compatibility, representative runtime cost and the existing verification gates. |

All four tasks are complete. The same 24 comparison cases produced 10 expected
failures at `5028707409f5749730b6c2a0a09a7e7ba7feaa7b` and passed at
`8cd5e272ef7c1de32f717f7e659d68c77589db3f`. The assertions are in
[ArchitectureCompareEvidenceTests.cs](../../tests/Codemetr.CSharp.Tests/ArchitectureCompareEvidenceTests.cs).

- **T014.** `ExcludedNamesakeDoesNotCreateAMeasuredEdgeOrCycle`,
  `ARealFileLocalReferenceIsNewDespiteEarlierReferencesToAnExcludedNamesake`
  and `InferenceFromPlatformNamesakeDoesNotEstablishALocalEdge` failed before and
  passed after. The genuine file-local edge is new at `Z.cs:2` even with the
  earlier context reference in both snapshots. Generic base, receiver and
  reduced extension references also passed.
- **T015.** `FailedInferenceAloneDoesNotEstablishAnEdge`,
  `RecoveredInferenceDoesNotPreemptALaterBoundReference` and
  `ImplicitBindingChecksTheForeachSourceAndOutCall` exercise recovered types
  and retained diagnostics. The mixed fixture selects `Use.cs:5`.
  `ValidImplicitTypeCanBeTheOnlyReferenceToTheTarget` and the successful
  foreach and out cases confirm independent implicit evidence stays eligible.
- **T016.** Both cases of `MergedWitnessConnectsBothPriorGroups` failed before
  and passed after. The articulation case visits the connector twice and both
  cases verify every witness step's endpoints, novelty and physical location
  in both graph projections.
- **T017.** Locked restore, Release build and all 253 Release tests passed.
  Generator project capture and packing passed. The published Codemetr 0.0.1
  full and diff guards passed with zero new findings. Four targeted replays
  produced repeatable compare JSON and text and byte-identical ordinary
  analyze and check output between the two revisions.

Each timing and peak RSS is the median of three alternating runs per revision
on Debian 13 x64 with .NET SDK 10.0.403. The two trees in each fixture are
identical, and comparison output matched byte-for-byte across the revisions.

| Fixture per snapshot | Reviewed head seconds / KiB | Repair seconds / KiB |
| --- | ---: | ---: |
| 192 types, 6,144 directed edges | 2.30 / 206,268 | 2.15 / 210,836 |
| 193 types, 6,144 implicit references plus factory edges | 3.34 / 223,176 | 3.49 / 226,028 |

The inference fixture exercises operation checks on both snapshots. Its
measured overhead is specific to these graphs and does not establish a general
runtime bound. The repair adds no gate.

## CM31-04 follow-up

| Task | Finding | Priority | Owner | Acceptance |
| --- | --- | --- | --- | --- |
| T018 | CM31-04 | P2 | Alexander Bleissem | Bound `var` methods, properties and explicit types retain their reference locations. Inference regressions and Release and published-tool verification pass. |

T018 is complete. At `73f837eff6f03c8744deade85fcfdf85601b46cf`, the
[four new cases](../../tests/Codemetr.CSharp.Tests/ArchitectureCompareEvidenceTests.cs)
compiled without errors. The unqualified method, unqualified property and
qualified type each failed with a missing edge. The explicit alias passed.
All four cases passed with the correction. Each checks both endpoints and
the physical location `Use.cs:3`.

The independent method fixture returned `Client.Use -> Data.Store` at
`Use.cs:3` again, with JSON byte-identical to the original PR report
and repeatable text. The implicit-only, array and span foreach, and mixed
deconstruction reports matched the repair outputs byte-for-byte. The invalid
deconstruction retained `CS1501` and an empty edge list.

All 28 architecture compare cases passed, including the original 24 review
cases, and all 257 Release tests passed. Locked restore, Release build,
generator project capture and local packing passed. The pinned published
Codemetr 0.0.1 passed the full source check, diff check and help smoke test.

## CM31-05 follow-up

| Task | Finding | Priority | Owner | Acceptance |
| --- | --- | --- | --- | --- |
| T019 | CM31-05 | P2 | Alexander Bleissem | Valid wrapped inference supplies `Client.Use -> Data.Store` at `Use.cs:4`. Failed inference retains `CS1501` and supplies no edge. Ref readonly, ref foreach, a wrapped explicit alias and existing regressions pass. |

T019 is complete. The four frozen fixture directories in
`codemetr-edge-evidence-check-20261206-UfVDO9` are `implicit-ref-var`,
`recovered-ref-var`, `implicit-scoped-ref-var` and
`recovered-scoped-ref-var`. The SHA-256 of their combined
`sha256sum` listing in ordinal path order is
`1d8e9143a22f7779b29c17d281f8d4ed0f7954f3681b2dcd9b0b30cd9e6d184f`.

A fresh Release build of `6a15109f65a0a9b5c0ccb62ccb9e1e58a852558d`
reproduced the four reports. Both invalid inputs had the same edge as
their valid counterparts, plus `CS1501`. The four invalid forms in the
[new CLI regressions](../../tests/Codemetr.CSharp.Tests/ArchitectureCompareEvidenceTests.cs)
failed on that implementation. The four valid forms and the wrapped
explicit alias passed.

All nine regressions passed with the correction. Both frozen valid
reports matched byte-for-byte, with `Client.Use -> Data.Store` at
`Use.cs:4`. Both frozen invalid reports retained `CS1501` and had empty
layer edge lists. The additional `ref readonly var` and span ref foreach
pairs showed the same behavior. The wrapped explicit alias retained its
edge and the initializer's `CS1501`, since the alias supplies the type
independently.

The earlier implicit-only, array and span foreach, deconstruction, and
bound method CLI reports matched byte-for-byte. The existing suite also
covered ordinary failed inference, out arguments, and a bound property
named `var`. Ordinary analyze and check JSON and text matched the prior
head on the failed `scoped ref var` input.

Locked restore, Release build, all 37 architecture comparison tests and
all 266 Release tests passed. Generator project capture and local packing
passed. The pinned published Codemetr 0.0.1 passed the full source check,
diff check and help smoke test.

## Origin of new architecture evidence

| Task | Origin | Priority | Owner | Acceptance |
| --- | --- | --- | --- | --- |
| T020 | Compare scope audit, 0.7.0 at `ae0c48b` | P2 | Alexander Bleissem | FR-013 through FR-015 pass for selection-only, code-only, mixed, resolved, incomplete evidence and scope-driven rebinding cases. Existing fields and exit behavior remain compatible. |
| T021 | Release workflow audit, run 47665920830 | P2 | Alexander Bleissem | The freshly packed artifact installs in an isolated path and reports the requested version and expected compare evidence before any publication. The self-guard still restores 0.0.1. |

- [x] Add failing CLI regression tests for T020 and implement graph evidence origin.
- [x] Add and verify the exact package smoke in the release workflow for T021.
- [x] Run compatibility and acceptance validation and record the results.

Five origin tests failed at `ae0c48b` because the scope and origin fields were
absent. The resolved-cycle control passed. A separate partial-type test showed
that an unavailable prior part must prevent a code-origin assertion, even when
both endpoint types have a measured declaration.

The candidate still misclassified an unchanged call when a third file entered
or left the loaded compiler context and changed overload resolution. Checks
for a generated header and a generated filename failed in both directions
before comparing on shared compiler paths. They pass now, and the independent
code-origin finding remains attributable in the same comparison.

All 278 Release tests passed after implementation. The four audit cases retain
their 0.7.0 JSON fields and repeat byte for byte in both formats. The Release
build, generator capture, and full and diff checks with the published 0.0.1
guard passed. The isolated package smoke accepted the exact
`0.7.1-ci.scope` validation artifact. It installed the preceding 0.7.0
package successfully and rejected its compare report, which lacks the origin
fields. The validation artifact was used for local testing.

## Namespace edge origins

| Task | Origin | Priority | Owner | Acceptance |
| --- | --- | --- | --- | --- |
| T022 | Namespace witness audit at `91276e6` | P2 | Alexander Bleissem | FR-017 and FR-018 pass for reordered references and a previously observed namespace pair. |

- [x] Reproduce the file-order dependency in a failing CLI regression.
- [x] Separate the projected namespace origin from the concrete type origin.
- [x] Validate JSON, text, compatibility and the pinned guard.

Three regression cases failed at `91276e6`. The two filename orders produced
`newInScope` and `newInCode` for the same namespace witness. The existing-pair
case lacked separate namespace evidence. After the correction both sort
orders report `mixed` with different physical representatives, and the old
namespace pair stays `existing`. All 281 Release tests and the pinned
published guard passed.

## Cycle reductions

| Task | Origin | Priority | Owner | Acceptance |
| --- | --- | --- | --- | --- |
| T023 | Historical PR review pilot after T022 | P2 | Alexander Bleissem | Run compare over two complete worktrees and retain a reproducible advisory JSON report with its source and tool identities. |
| T024 | Cycle reduction gap observed in the historical PR pilot | P2 | Alexander Bleissem | FR-019 and FR-020 pass. The replay shows the old largest group and computes its reduced pair count from the retained groups. |

- [x] Run the historical pilot after the namespace-origin correction.
- [x] Prove the cycle reduction output is absent on the baseline and add the measured comparison.
- [x] Repeat the pilot with the reduction view and verify legacy fields and the pinned guard.

Four baseline cases failed because the reduction fields were absent. Five
regression cases now cover splitting, shrinking, resolution, missing scope,
and new members joining former pairs. All 286 Release tests and the pinned
published guard passed.

The two complete consumer worktrees were replayed with the namespace-origin
candidate and again with the reduction view. Each replay was byte-identical
on repetition. The existing fields, apart from the candidate version, matched
between the two runs. The new view showed the former largest group, its
retained groups, members outside cycles and the exact reduction in former
mutual-reachability pairs in the measured graph.
