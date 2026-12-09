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
- **FR-007** Use a closed witness that explains the delta. A grown or reshaped cycle's witness passes through a gained member. For merged groups it demonstrates a newly connected part of the cycle.
- **FR-008** Suppress exact per-line deltas when equally good source-line mappings disagree on whether a clone position changed. Retain the snapshot totals and identify affected files.
- **FR-009** Accept equivalent reordering of unordered configuration collections. Preserve override order and refuse automatic comparison when it differs.

## Reference evidence

- **FR-010** Each reported cross-layer type edge and each consecutive edge of a displayed cycle witness carries a root-relative after-tree file and a one-based physical line. The location comes from a successfully bound Roslyn reference that contributed to that edge in the measured graph. If multiple references qualify, choose by ordinal path, physical line, then ordinal concrete type endpoints.
- **FR-011** Each witness step identifies its concrete type endpoints and marks whether its directed edge is new. For namespace witnesses, novelty compares the projected namespace pair. For a `notComparable` cycle, the reference remains visible and the novelty marker is unknown. A grown cycle witness includes a new edge with evidence even when its old short loop survives.
- **FR-012** Preserve the induced graph's vertex selection and the existing compare fields, scope disclosures, and exit semantics. Compare edge eligibility uses the bound evidence rules below. Ordinary analyze and check retain their graph and metrics. Evidence follows the existing eligibility rules for partial declarations, excluded sources, and inactive branches.

### Evidence acceptance

A three-file group grows when one new reference closes a path that already leaves the old group. The JSON and text identify that reference and distinguish it from both pre-existing witness steps. Verify concrete type evidence in a namespace witness, stable reference selection across partial files and multiple references, physical lines under `#line`, and an unknown novelty marker under ambiguity. The partial-type fixture uses a bound call whose target type is absent from the source line and an earlier call with a rejected candidate.

## Edge evidence review

- **CM31-01** Both snapshots admit a compare edge only when the bound reference's normalized Roslyn symbol is the measured target symbol in that compilation. A display-name collision with excluded or platform code cannot support an edge. A genuine later reference still supplies its physical location and can establish novelty.
- **CM31-02** An inferred type recovered from a failed or ambiguous binding cannot support a compare edge. A genuinely bound implicit type remains eligible, and a failure elsewhere in the source does not disqualify an independently bound reference.
- **CM31-03** A merged cycle's witness visits members from two distinct retained prior groups and closes along observed edges. A connector may revisit a vertex. The gained-member rule applies to growth and reshaping.
- **CM31-04** Apply the inference recovery check only when a bound `var` serves as an inferred type at a declaration site. Keep bound members named `var` and explicit types, including aliases named `var`, eligible at their physical reference locations.
- **CM31-05** Apply the inference check to an inferred `var` type under `ref`, `ref readonly`, or `scoped` wrappers, including by-reference foreach declarations. A successful inference can establish an edge at the physical `var` location. A failed operation supplying the inferred type retains its compiler diagnostic and supplies no edge. A bound explicit type remains eligible even if its initializer fails.

## Origin of new architecture evidence

- **FR-013** List paths that are measured on only one side, including those that cross a generated-code exclusion. Report the same paths in JSON and text, even when both sides measure the same number of files and types.
- **FR-014** Retain the graph meaning of `change`, `isNew`, `comparisonStatus` and `newRelationship`. Each reported layer edge and each displayed witness step separately states the origin of its concrete type edge. Classify it as `existing` when already measured, `newInScope` when the previous compilation can prove the bound edge outside the measured graph, `newInCode` when comparable loaded prior source establishes its absence, or `notComparable` when evidence is insufficient. Supply a prior physical location when proving `newInScope`.
- **FR-015** Summarize the origin of the displayed witness on each reported cycle. If a necessary step lacks evidence, report `notComparable`. If new steps include both proven origins, report `mixed`. Namespace witnesses qualify the concrete supporting type edges separately from the namespace graph fields. Keep unresolved cycle reporting and advisory exits consistent with the existing contract.
- **FR-016** Before publishing, verify that the exact packed tool installs into a fresh tool path from an isolated feed containing only that artifact and runs with the requested version and a valid `compare` report. The repository self-guard still uses its pinned published version.

### Origin acceptance

- Moving only the generated header from B.cs to C.cs preserves the old graph-delta fields and identifies both new observations as `newInScope` with physical prior locations. In a separate run, adding a return edge at B.cs:2 with stable scope identifies it as `newInCode`.
- Combining the header move with the truly new return edge produces one scope edge and one code edge, with `mixed` cycle witnesses. An independent new edge remains attributable even when another pair lacks evidence.
- If admitting or excluding a third file by header or filename changes overload resolution for an unchanged reference, qualify the affected edge as `notComparable` without obscuring unrelated new code edges.
- When a previously skipped declaration is unavailable to the prior compiler or binding is incomplete at an endpoint, make no absence claim for the affected edge. Match real symbols before matching graph names. A moved or changed physical line by itself supplies no proof of novelty.

## Namespace edge origins

- **FR-017** For each step of a namespace witness, report `namespaceOrigin`
  for the projected namespace pair and keep `origin` for the displayed
  concrete type edge. An already observed namespace pair is `existing`. For
  a newly observed pair, use all current supporting type edges. Report
  `mixed` for proven code and scope origins together, and `notComparable`
  when the pair or any of its contributions lacks reliable evidence.
- **FR-018** Summarize the namespace witness from the namespace origins.
  Keep the deterministic choice of a concrete physical reference and all
  type-witness origins. Equivalent file renames in both inputs may change
  the concrete reference and its own origin. They do not change the
  namespace origin when the graph and the supporting edge origins agree.

### Namespace origin acceptance

Construct a newly cyclic namespace pair supported by one code edge and one
scope edge. Change the sorting of their source files identically in both
snapshots. The shown edge changes and the projected origin remains `mixed`.
When the namespace pair already existed, a different concrete edge may be
`newInCode` while the namespace origin is `existing`.

## Cycle reductions

- **FR-019** Report previous type and namespace groups that retain fewer
  mutually reachable pairs in the after graph. Keep addition and reduction
  findings separate. A reduction is `split` when two or more retained groups
  still contain prior pairs, `shrunk` when one does, and `resolved` when
  none does. Use only former members when counting relationships, even when
  a retained after group also contains new members.
- **FR-020** List the previous members, the retained groups of former
  members and the former members that are measured outside all after cycles.
  Give the difference in unordered mutually reachable pairs for the group.
  If a former identity becomes unavailable or ambiguous, mark the reduction
  `notComparable`, list the affected identities and omit the exact pair
  count. Counts describe the measured graph. Report them in text and JSON
  without changing the advisory exit contract or introducing a score.

### Cycle reduction acceptance

A measured four-member group that becomes two pairs loses four mutually
reachable pairs. A group that loses all mutual reachability is `resolved`.
A measured member moved outside the selection is unverified. For the
historical consumer replay, verify the previous largest group against the
ordinal source identities and the group-based pair formula.
