# Tasks: Self-audit duplication cleanup

- [x] T001 Record the published 0.4.0 guard and duplication measurements, and confirm the zero-clone acceptance probe fails before editing (FR-001 through FR-003, SC-001).
- [x] T002 Add targeted graph ordering and membership regressions in `tests/Codemetr.CSharp.Tests/AdvisoryMetricsTests.cs` (FR-002, SC-002).
- [x] T003 Share candidate paths in `src/Codemetr.CSharp.Tool/BaselineScopeFactory.cs` (FR-001).
- [x] T004 Share group traversal in `src/Codemetr.CSharp/GraphTraversal.cs`, `CohesionAnalysis.cs` and `StrongComponents.cs` (FR-002).
- [x] T005 Run the Release suite, published guard and before/after report comparison. Record evidence in `implementation-evidence.md` (FR-003, SC-001 through SC-003).

T002 captures existing behavior. T003 and T004 precede the full verification.
