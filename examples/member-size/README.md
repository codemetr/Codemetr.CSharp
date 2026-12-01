# Member-size example

Use the [example setup](../README.md) for .NET 10 and the published tool
**0.4.1**. Run the commands from the Codemetr.CSharp repository root.

```bash
codemetr-csharp analyze --root examples/member-size --format json --top 2
codemetr-csharp analyze --root examples/member-size --format text --top 2
codemetr-csharp check --root examples/member-size --include-metrics
```

Paths are relative to `--root`. `Accumulate(int)` has 9 body code lines, 9 statements,
cyclomatic complexity 1 and cognitive complexity 0. Short(int) has one code line
and one statement. The long flat method ranks first in memberHotspots despite its
low complexity. Both memberCodeLines and memberStatements exceed this example's
opt-in limit of 8; analyze exits 0, check exits 1. Equal-to-limit values pass.
The limits come from `examples/member-size/codemetr.json`. These measurements
come from the source. Use Codemetr.CSharp.Cover to measure test coverage.
