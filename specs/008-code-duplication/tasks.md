# Tasks: C# code duplication

## Setup

- [x] T001 Validate feature scope, constitution, public contract and existing ignore rules in `specs/008-code-duplication/`.

## US1 - Find copies in a source tree

- [x] T002 [US1] Write and run failing black-box cases for normalization, grouping, positions and per-file counts in `tests/Codemetr.CSharp.Tests/DuplicationCliTests.cs` (FR-001, FR-002, FR-003, FR-004).
- [x] T003 [US1] Implement normalized Roslyn token matching and the public result in `src/Codemetr.CSharp/Duplication*.cs` (FR-002, FR-003, FR-004, FR-006, FR-007, FR-009).
- [x] T004 [US1] Connect opt-in reporting in `src/Codemetr.CSharp.Tool/CliOptions.cs`, `CodemetrService.cs`, `CodemetrReport.cs` and `AdvisoryTextReport.cs` (FR-001, FR-004, FR-007, FR-008).

## US2 - Inspect changed files

- [x] T005 [US2] Test scoped matches, excluded/generated/invalid sources, inactive code and empty selection in `tests/Codemetr.CSharp.Tests/DuplicationCliTests.cs` (FR-005, FR-006).
- [x] T006 [US2] Wire eligible repository sources and selected paths in `src/Codemetr.CSharp.Tool/CodemetrService.cs` (FR-005, FR-006).

## US3 - Set sensitivity and automate reporting

- [x] T007 [US3] Test threshold boundaries, invalid options, opt-out and determinism in `tests/Codemetr.CSharp.Tests/DuplicationCliTests.cs` and `DuplicationTests.cs` (FR-001, FR-007, FR-008).
- [x] T008 [US3] Document command, normalization and aggregation in `README.md` and `docs/measurement-definitions.md` (FR-001 through FR-009).

## Validation

- [x] T009 Run the full test suite and published-tool self guard, then verify JSON/text on real source and record evidence in `specs/008-code-duplication/implementation-evidence.md` (SC-001 through SC-004).

T002, T005 and T007 form the shared red test phase and precede T003, T004 and T006.
T009 follows implementation and documentation.
