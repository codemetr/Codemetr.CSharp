# Implementation plan

Reuse the existing source analysis and captured Roslyn compilations. Keep ordinary cohesion and the ordinary guard stable. Carry selection intent through the D gate and report coverage per principle. Use compiler identity and operation kinds to distinguish local types, constructed dependencies and interface roles. Confirm expected changes with paired test fixtures. Examine real examples independently of the analyzer verdict and report disagreements.

## Verification

The Release suite exercises CLI, library, project-context and source-context behavior.
The capture integration test builds two SDK projects with source generators. It checks
a missing generated implementation, the isolation of project references, a repeated
capture with stale output and a failed compiler invocation.

The full source comparison uses all 4,715 tracked C# files of
`sprechen-io/sprechen-io@84bf718`. The external build copy and the source scan
match all 4,715 Git blobs. Eleven compiler captures cover 897 selected files with
zero compiler errors. Three generated partial files participate in binding but
are outside the measurement policy. The two Codemetr production projects cover
89 files and 109 types. Including its test project covers 126 files and 146 types
with zero compiler errors and complete binding. All these project scopes refer
to a single Release configuration.

The runtime control executes the same empty read against the real in-memory ring
and a subtype inheriting the base implementation. The former returns null and the
latter throws. Eighteen focused consumer tests cover the voice-command speaker
and runtime selection. The semantic judgments for the five principles, their
source locations and disagreements are recorded in [the calibration](calibration.md).
