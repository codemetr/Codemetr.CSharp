# Implementation evidence

The pre-implementation CLI run on base `ff35493` failed all ten new contract
cases because the command did not yet recognise the feature options. On the
feature branch, all ten passed, together with five library regressions for
location identity, overlap, file boundaries, literal normalization, ordering,
cancellation and threshold validation.

The full Release suite passed all 153 tests. The pinned NuGet self guard
(`bash scripts/check-metrics.sh`, tool 0.0.1) passed 80 production types in
71 files with zero findings or parse errors.

The feature branch's Release CLI analyzed the Codemetr.CSharp repository at
the default threshold of 50. Both formats reported two clone groups in 75
parsed files, with three affected files (4%). No syntax-invalid or inactive
files were reported. Two JSON runs were byte-identical. The first JSON run
took 2.41 seconds and had a peak RSS of 220,956 KiB, measured with
`/usr/bin/time` on the local workspace host.

A separate file-list run selected `src/Codemetr.CSharp/CohesionAnalysis.cs`.
It reported its 50-token match against the unchanged
`src/Codemetr.CSharp/StrongComponents.cs` and kept the selection denominator
at one file. The unrelated same-file clone group in
`src/Codemetr.CSharp.Tool/BaselineScopeFactory.cs` was omitted.

## Pull request review

The Codacy check for `a047b5e` reported that the internal `Seed` value type in
`CloneMatcher.cs` lacked `IEquatable<T>`. The seed is now a record struct,
which generates the equality implementation and retains inline dictionary
storage. The matching algorithm and report contract are unchanged.
[Codacy annotation on PR 9](https://github.com/codemetr/Codemetr.CSharp/pull/9/checks?check_run_id=141490279358)
