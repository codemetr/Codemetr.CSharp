# Tasks: Duplicated code lines

- [x] T001 Compare the two independent reviews, document the decision and check the feature contract in `specs/009-duplication-line-metrics/`.
- [x] T002 [US1–US3] Write and run failing behavior tests in `tests/Codemetr.CSharp.Tests/DuplicationLineTests.cs` (FR-001 through FR-007, SC-001 and SC-002).
- [x] T003 [US1, US2] Preserve match positions internally in `src/Codemetr.CSharp/CloneMatcher.cs` and implement unique token-line counts and selection aggregation in the library (FR-001 through FR-005, FR-007).
- [x] T004 [US3] Add library/JSON properties and render the new counts in `src/Codemetr.CSharp.Tool/AdvisoryTextReport.cs` (FR-001, FR-005 through FR-007).
- [x] T005 Document the measurement and verify the full suite, published self guard, and released/candidate compatibility on the same real source tree (SC-001 through SC-003).

T002 precedes T003 and T004. T005 verifies the integrated feature.
