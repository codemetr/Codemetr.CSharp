# Feature Specification: Duplicated code lines

**Feature Branch** `009-duplication-line-metrics`

**Status** Ready

## User Scenarios & Testing

### US1 - Compare the extent of duplication in two files (P1)

A maintainer can tell whether a short block or a large share of a file
participates in duplication, even when both files have clone occurrences.

Given selected files with unequal numbers of code lines, the report contains
the number of eligible code lines, the number of duplicated code lines and
their percentage for each file and for the selection. The total is weighted
by the number of eligible lines. Overlapping occurrences count a line once.

### US2 - Measure changed files against unchanged originals (P1)

A contributor can inspect the extent of duplication in selected files while
seeing the originals elsewhere in the repository.

Given a matching unchanged file, a focused run retains both locations in the
clone group. Only the selected measured files enter the line counters.

### US3 - Read and compare results reliably (P2)

A consumer can distinguish a measured zero from an unavailable percentage and
keep using existing machine-readable reports.

Given an eligible file with no clone, its percentage is zero. For an empty
denominator the percentage is unavailable. Text and JSON agree on the counts.
A comparison without the duplication option carries the existing report.

## Requirements

- **FR-001** Report eligible and duplicated physical line counts and their
  percentage per measured selected file and across the measured selection.
- **FR-002** A line is eligible when a token used by the clone comparison
  occupies it. A line is duplicated when such a token belongs to one or more
  reported clone occurrences. Each path and line combination counts once.
- **FR-003** Ignored trivia, comments, using directives, attributes and inactive
  source contribute only if on a line occupied by a comparison token. Include
  brace tokens and every physical line occupied by a multiline token.
- **FR-004** Keep the current file selection and comparison corpus. Eligible and
  duplicated line counts both use selected, successfully parsed files.
- **FR-005** The total is a sum of the counts with percentage computed from
  those sums. Report null for a zero denominator and zero for an eligible
  selection without duplicated lines.
- **FR-006** Keep existing public constructor signatures, clone groups, file
  counts, flags, default reports, guard behavior and baseline semantics.
- **FR-007** Expose the metrics under the existing duplication option in text,
  JSON schema 1 and the library result. Preserve deterministic ordering and
  disclose the same exclusions and analysis limits.

## Key Entities

- **Eligible line** A physical source line occupied by a comparison token.
- **Duplicated line** An eligible line occupied by a token in a reported clone.
- **Line duplication** Eligible and duplicated line counts with their ratio.

## Success Criteria

- **SC-001** Fixtures verify separate file and line percentages, exact per-file
  and weighted totals, and deduplication of overlapping and same-line matches.
- **SC-002** Fixtures verify excluded content, multiline tokens, empty and
  syntax-invalid selections, and unchanged counterparts in focused runs.
- **SC-003** The full suite and published self guard pass. Repeated JSON is
  deterministic, and removing the new fields reproduces the earlier metrics
  on the same real source tree.

## Scope Decisions

The reviewed candidates and disposition are in [research.md](research.md).
The approved work is one metric with per-file and selection aggregates. Lines
measure clone participation and can change when formatting changes. Thresholds
and changes to clone detection are outside this feature.
