# Feature Specification: C# code duplication

**Feature Branch**: `008-code-duplication`
**Status**: Ready
**Input**: Add a C# duplication metric to Codemetr, inspired by Codacy.

## User Scenarios & Testing

### User Story 1 - Find copies in a source tree (Priority: P1)

A maintainer analyzes a C# repository and identifies which files and locations
contain repeated blocks. The metrics distinguish a group of copies from its
individual occurrences.

**Independent Test**: Analyze a repository with a known copied block in two files,
two occurrences in one file, and a file without any clones.

1. **Given** an eligible block repeated at least twice, **when** duplication is
   requested, **then** the report lists the occurrences, their paths, line and
   column ranges, group token counts, and occurrence counts by file.
2. **Given** a measured file with no clones, **then** its count is zero. Given no
   measured files, the percentage of files with clones is unavailable.

### User Story 2 - Inspect copies relevant to changed files (Priority: P1)

A contributor lists changed files and finds copies shared with unchanged files.

**Independent Test**: Give the analyzer one file from two different clone groups
in a synthetic repository and check that only the group touching that file appears.

1. **Given** a selected file and an eligible unchanged counterpart, **when** the
   contributor requests duplication for the selection, **then** both occurrences
   appear and only selected files contribute to the summary.
2. **Given** an empty changed-file list, **then** it reports no groups or measured
   selected files. Generated and configured excluded files never become matches.

### User Story 3 - Set the sensitivity and automate reporting (Priority: P2)

A maintainer configures the minimum block size and reads the same metric in a
terminal or in machine-readable output.

**Independent Test**: Measure a known match at its exact length and one token above.

1. **Given** no threshold override, **then** the detection threshold is 50 tokens.
2. **Given** a positive override, **then** only groups meeting it appear. Invalid
   options receive a usage error. Existing guard and baseline behavior stays intact.

### Edge Cases

- A repeated sliding window is extended into one block for the pair of locations.
- Two occurrences in one file need non-overlapping token spans. Distinct locations
  on one line retain their own column ranges.
- Syntax-invalid counterpart files are disclosed and omitted. Existing errors for
  selected files keep their normal exit status. Inactive code is disclosed.
- Input order, repeated file-list entries and formatting changes do not affect
  clone counts. Formatting may change the reported source coordinates.

## Requirements

### Functional Requirements

- **FR-001**: Provide an opt-in metric with a default minimum of 50 tokens and a
  positive integer override.
- **FR-002**: Compare contiguous normalized token sequences within and across files.
  Ignore whitespace, comments, using directives and attributes. Normalize
  numeric, character and string contents. Preserve identifiers and operators.
- **FR-003**: Group matching blocks by normalized token sequence and report at least
  two distinct occurrences per group, with a non-overlapping pair in the same
  file or occurrences in different files. A match never crosses a file boundary.
- **FR-004**: Report group token counts, all corresponding source coordinates,
  selected per-file occurrence counts, the number of selected files with clones,
  and their percentage of measured selected files.
- **FR-005**: For path and changed-file selection, compare eligible selected
  sources against the eligible repository corpus. Only groups touching the
  selection appear, and the report names the selection and corpus sizes.
- **FR-006**: Apply existing source exclusions to the corpus and disclose
  syntax-invalid and inactive files. Distinguish zero clones from unavailable
  analysis when there are no eligible selected files.
- **FR-007**: Supply deterministic text and JSON output and a reusable library
  entry point. JSON remains additive under schema 1 when the metric is requested.
- **FR-008**: Preserve default reports, exit semantics, guard checks and baseline
  operations. Duplication is an advisory file metric requested with `analyze`.
- **FR-009**: Keep the analysis local, with no external engine or test execution.

### Key Entities

- **Clone group**: Repeated normalized token sequence and its source occurrences.
- **Occurrence**: Source file and inclusive start and end coordinates.
- **File result**: A measured selected file and its number of occurrences.
- **Analysis scope**: Measured corpus, measured selection and known input limits.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Synthetic fixtures report the expected positions and counts for
  cross-file, same-file and threshold-boundary cases.
- **SC-002**: A changed-file run finds the unchanged counterpart, ignores a
  wholly unrelated group, and reports the correct selection denominator.
- **SC-003**: Repeated runs write identical results for the same inputs, and
  choosing the metric only adds the requested information to existing reports.
- **SC-004**: Measure one real C# repository in both text and JSON and verify
  zero false matches for excluded or unparseable fixture sources.

## Assumptions

- Codacy supplies the reference threshold and file-level concept. This feature
  defines native matching and reports files with one or more occurrences.
  PMD-CPD result parity, PR base comparison and quality-gate rules are out of scope.

## Clarifications

- Use an explicit opt-in and select report scope by files. A type query combined
  with duplication receives a usage error because a type query does not define a
  file-level selection.
- A filtered report keeps the other occurrences in each reported group. Only
  selected, successfully parsed files enter the per-file table and percentage.
- Count distinct occurrences per group within each selected file. A source span
  may belong to groups of different token lengths and each membership counts.
