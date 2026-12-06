# Architecture and duplication deltas

A PR reviewer can compare two complete C# source trees with one Codemetr command. The report identifies new or expanded dependency cycles, new dependencies between architectural layers, and newly duplicated code lines. Its findings are advisory.

## Requirements

- **FR-001** `compare --before DIR --after DIR` measures both roots using the same installed Codemetr engine, full-root selection, source configuration and positive clone-token threshold. Detect different automatic configurations and accept an explicit shared `--config FILE`. Include root-relative findings, source fingerprints, scope settings and per-side measurement limitations. A syntax error in a selected file prevents comparison.
- **FR-002** Compare strongly connected groups by member identities. Show added cyclic relationships with current members, a cycle witness and related prior groups where present. Retain the graph's ordinary source binding and expose incomplete evidence for each side.
- **FR-003** Show newly observed directed type dependencies across namespaces by default. Accept repeatable `--layer NAME=NAMESPACE` mappings for explicit boundaries. Use the longest matching dotted prefix, and report unassigned namespaces when mappings are supplied. Indicate whether the layer-to-layer relationship already existed.
- **FR-004** Compare the physical, deduplicated line positions produced by Codemetr's clone tokenization. Use matching source lines at each relative path so an ordinary line-number shift preserves unchanged clone evidence. Report added and removed duplicate positions and the two overall counts. Document the identity limits of the line comparison.
- **FR-005** Produce deterministic JSON and text output. Return 0 for a successfully generated report even with regressions, and 2 for invalid or incompatible inputs.

## Acceptance

- An existing cycle can grow while the number of cyclic groups stays constant. The report shows its actual added members and related prior group, plus newly coupled types even when their layer pair already existed.
- Inserting whitespace or a comment line above a clone keeps the existing duplicate positions matched. A previously non-duplicated line in an unchanged file can become duplicated through a new counterpart.
- Replay a consumer refactoring with known totals. Confirm that the comparison detects a growing cycle and local duplicate additions despite a lower repository total. Verify matching snapshot counts against the published tool and inspect the source-only scope.

## Review of the comparison contract

- **FR-006** Treat ambiguous type identities as a limit on the affected graph comparison. A cycle that relies on such an identity, and an edge involving it, are visible as uncertain observations. A namespace cycle or layer-level relationship may also be uncertain when its scope contains an ambiguous identity. Unrelated deltas remain available.
- **FR-007** Use a closed witness that explains the delta. Where a cycle has gained a member, the witness passes through a gained member. For merged groups it demonstrates a newly connected part of the cycle.
- **FR-008** Suppress exact per-line deltas when equally good source-line mappings disagree on whether a clone position changed. Retain the snapshot totals and identify affected files.
- **FR-009** Accept equivalent reordering of unordered configuration collections. Preserve override order and refuse automatic comparison when it differs.
