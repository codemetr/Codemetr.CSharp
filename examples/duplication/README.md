# Duplication example

Use the [example setup](../README.md) for the published tool 0.4.1. Run these
commands from the Codemetr.CSharp repository root.

```bash
codemetr-csharp analyze --root examples/duplication --duplication --format text
codemetr-csharp analyze --root examples/duplication --duplication --format json
printf '%s\n' Copy.cs |
  codemetr-csharp analyze --root examples/duplication --files-from - --duplication --format json
codemetr-csharp analyze --root examples/duplication --duplication --duplication-min-tokens 100 --format text
```

`Copy.cs` and `Original.cs` share a 60-token sequence. The default minimum is
50 tokens. `Totals.cs` contributes eligible lines outside the clone group.

| Scope | Files with clones | Duplicated code lines |
| --- | --- | --- |
| Whole example | 2 of 3 (66.67%) | 22 of 30 (73.33%) |
| `Copy.cs` only | 1 of 1 (100%) | 11 of 13 (84.62%) |

In the selected report, `duplication.groups` still names both occurrences.
`duplication.files` and `duplication.lineDuplication` count only `Copy.cs`.
The 100-token minimum removes the group. All four commands exit 0.
The [measurement definition](../../docs/measurement-definitions.md#code-duplication)
describes token normalization and eligible lines.
