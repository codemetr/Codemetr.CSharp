# Codemetr.CSharp

[![ci](https://github.com/codemetr/Codemetr.CSharp/actions/workflows/ci.yml/badge.svg)](https://github.com/codemetr/Codemetr.CSharp/actions/workflows/ci.yml)
[![Codacy Badge](https://app.codacy.com/project/badge/Grade/f2556b0ce71d40fb80dee252a944ca53)](https://app.codacy.com/gh/codemetr/Codemetr.CSharp/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_grade)

Codemetr measures C# code per **type and member** with Roslyn. Use it to find
complex or oversized methods, inspect dependencies and duplication, or enforce
configurable limits in CI. A baseline lets an existing codebase adopt the guard
while preventing new or worsened violations.

## Quick start

Install the [published .NET tool](https://www.nuget.org/packages/Codemetr.CSharp.Tool/0.8.0)
with the .NET 10 SDK. Run the commands from the root of the code you want to measure.

```bash
dotnet tool install --global Codemetr.CSharp.Tool --version 0.8.0
codemetr-csharp analyze --format text
codemetr-csharp analyze --solid --format text
codemetr-csharp check
```

`analyze` shows metrics and hotspots. `check` emits JSON by default and returns
exit 1 for new or worsened findings or a stale baseline. Exit 2 indicates an
input or tool error.

## Documentation

- [Analyze code and read reports](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/analyze.md) for file or type selection, hotspots, duplication and mutation reports.
- [Review architecture and duplication changes](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/compare.md) across two revisions.
- [Configure rules and analysis scope](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/configuration.md) for thresholds, overrides, exclusions and partial types.
- [Run a CI gate and maintain a baseline](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/quality-gate.md) for gradual adoption and checking changed files.
- [Measurement definitions](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/measurement-definitions.md) for formulas, supported syntax and analysis limits.
- [Runnable examples](https://github.com/codemetr/Codemetr.CSharp/blob/main/examples/README.md) for comparison, whole partial types, member size, duplication and a compiler-bound SOLID guard.
- [Review SOLID design evidence](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/solid-observations.md) for opt-in source and project observations.
- [Use the analysis library](https://github.com/codemetr/Codemetr.CSharp/blob/main/docs/library.md) for direct C# calls.

[Changelog](https://github.com/codemetr/Codemetr.CSharp/blob/main/CHANGELOG.md) · [MIT license](https://github.com/codemetr/Codemetr.CSharp/blob/main/LICENSE)
