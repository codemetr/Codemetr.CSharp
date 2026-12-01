# Tasks for verified examples

- [x] T001 Audit the live docs, fixtures, and workflows against the NuGet
  executables. Reproduce the report/rules collision in an isolated sample.
- [x] T002 [US1] Modernize CSharp `examples/` and verify the reports.
- [x] T003 [US2] Add a failing Cover regression for the report/rules
  collision and guard the selected policy paths before executing.
- [x] T004 [US2] Document and execute the existing Cover sample for worklists,
  passing checks, and uncovered changes.
- [ ] T005 [US3] Align marketplace examples, workflow bases, artifact path,
  and published-tool smoke tests.
- [ ] T006 Correlate findings, verification and repository PRs. Publish a
  Cover patch for the CLI correction using the existing release workflow.

## Verification

| Finding | Executable evidence |
| --- | --- |
| EX-001 | The [CSharp examples](../../examples/README.md) ran with NuGet 0.4.1. Static analysis reports three declarations and two logical types. The synthetic mutation input scores 1/2. The member guard exits 1 with the expected two rules. The duplication report counts 22/30 lines across the fixture and 11/13 in the selected file. The 100-token setting removes the clone. All 162 Release tests and the self metrics guard passed. |
| EX-002 | Running Cover 0.1.3 with `--output codemetr-cover.json` replaced the rules in a disposable copy. The Cover regression tests cover default and custom rules/baselines, file and directory symlinks, and a nested link. They verify exit 2, the `usage` error, unchanged policy, and rejection before coverage collection. All 69 Cover Release tests and both self guards passed. See [the Cover correction](https://github.com/codemetr/Codemetr.CSharp.Cover/pull/5). |
| EX-003 | The [Cover sample](https://github.com/codemetr/Codemetr.CSharp.Cover/tree/main/tests/fixtures/Sample) runs all four projects and reports 18/26 lines and 6/10 branches. `Abs(int)` shows 4/5 lines and 1/2 branches. An empty diff passes, and the uncovered `return a;` makes the supplied diff fail with `diffLineCoverage`. |
| EX-004 | The marketplace regression tests fail on the starting revision. They compare the install examples against the tool manifest and exercise the workflow's shell with a valid, empty, and all-zero base. Marketplace CI restores both pins from NuGet and verifies the CSharp reports and Cover's refusal to overwrite policy. |
