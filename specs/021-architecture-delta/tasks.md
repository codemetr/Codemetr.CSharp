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
