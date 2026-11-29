# Feature Specification: Self-audit duplication cleanup

**Feature Branch** `010-self-audit-duplicates`

**Status** Ready

## User Scenarios & Testing

A maintainer uses the published Codemetr 0.4.0 tool to improve Codemetr's own
source. At the default 50-token minimum, the starting revision `50ec0a2`
reports two clone groups and 12 duplicated lines. Both groups should disappear
through consolidation of real shared logic.

## Requirements

- **FR-001** Compute baseline-scope candidate paths once. Preserve the
  distinction between measured paths and missing, unparsed, or restricted paths.
- **FR-002** Use one traversal for collecting graph groups. Preserve cohesion
  group membership and order, and keep both passes for strongly connected
  components and real cycle witnesses.
- **FR-003** Evaluate the changes with published Codemetr 0.4.0 on the same
  source scope and threshold. Preserve the report contract and guard verdict.

## Success Criteria

- **SC-001** The production and example scope reports zero clone groups and
  zero duplicated lines using the unchanged default threshold and configuration.
- **SC-002** Existing baseline and graph tests pass. Regression cases cover
  multiple cycles connected by a one-way bridge and transitive cohesion groups.
- **SC-003** The released tool and candidate produce the same report, apart from
  executable version, when they analyze the same frozen source tree.
