# Analyze code and read reports

These commands use the [published tool 0.6.0](../README.md#quick-start).
Run them from the code's root or set `--root DIR` to choose another root.

```bash
codemetr-csharp analyze src --format text
codemetr-csharp analyze --type Shop.Orders.OrderService --top 5 --format text
codemetr-csharp check src --include-metrics > codemetr-report.json
```

## Select files and types

| Input | Effect |
| --- | --- |
| Positional paths | Measure the named C# files or recursively scan the named directories. Missing paths or explicit non-C# files cause an error. |
| `--files-from FILE` | Read one path per line. Use `-` for stdin. Missing paths and non-C# files in the list are skipped. |
| `--type NAME` | Filter selected declarations by simple, full or dotted suffix name. Generic type parameters can be omitted. |
| No paths or file list | Measure the root. An explicitly empty file list produces an empty selection. |

The file list can supplement positional paths. Paths supplied for measurement
and paths passed to `--config`, `--baseline` and `--mutation-report` resolve
against the analysis root. The file that contains a `--files-from` list resolves
from the shell's working directory. Provide plain paths without surrounding
quotes inside the list. See the [changed-files example](quality-gate.md#check-changed-files-locally)
for Git output that includes both sides of a rename.

The [configuration](configuration.md#measurement-scope) controls exclusions and
type-resolution context. Reading a selected C# file over 4 MiB causes exit 2.
File or type filtering changes the scope of findings and baselines.

## Find duplication and import mutation scores

```bash
codemetr-csharp analyze --duplication --format text
codemetr-csharp analyze src --duplication --duplication-min-tokens 75
codemetr-csharp analyze src --mutation-report reports/mutation.json
```

Duplication groups repeated C# token sequences of at least 50 tokens by default.
It measures both affected files and duplicated code lines. A selected file can
match unchanged files anywhere in the root. Duplication is advisory and accepts
file or directory selection. Use `analyze` without `--type` for this metric.
See the [duplication example](../examples/duplication/README.md) and
[definition](measurement-definitions.md#code-duplication).

The mutation option imports the scoring subset of a Stryker
mutation-testing-elements v1/v2 JSON report. It reports the supplied evidence
and leaves the static guard verdict unchanged. See the
[scoring rules](measurement-definitions.md#mutation-report-import) and
[synthetic example](../examples/README.md).

## Read the report

JSON is the default. Use `--format text` for an interactive run.
`--top N` limits the type and member hotspot lists independently. The default
is 10 entries per list. Set it to zero to suppress both.

Each JSON document carries the schema, tool version, command, guard verdict and
summary. Read `violations` for locations, rule IDs, values, limits and hints.
For example, the [member size sample](../examples/member-size/README.md)
reports this violation in `check` with tool 0.4.1.

```json
{
  "rule": "memberCodeLines",
  "status": "new",
  "type": "Sample.FlatWork",
  "member": "Accumulate(int)",
  "file": "FlatWork.cs",
  "line": 6,
  "value": 9,
  "limit": 8,
  "message": "Sample.FlatWork.Accumulate(int): body code lines 9 exceeds max 8.",
  "hint": "Split a long body along cohesive operations; preserve meaningful names and avoid splitting merely to reduce line counts."
}
```

- `stale` lists baseline entries that require attention. See the
  [baseline guide](quality-gate.md#adopt-and-tighten-a-baseline) for the status meanings.
- `types` and `wholeTypes` hold declaration and logical-type metrics. Use
  `analyze` or `check --include-metrics` to request these inventories.
- `hotspots` contains display strings. For structured data, read `types` or
  `memberHotspots`. The latter ranks executable members by body code lines,
  statement count and complexity. See the [ranking definition](measurement-definitions.md#member-size).
- `completeness` and `warnings` describe source-analysis limits, including
  unresolved names, inactive `#if` branches and missing partial parts.
  The source compilation uses its own parse settings and platform references.
  It omits project settings, project-specific preprocessor symbols and package
  references.
- `parseErrors` identifies selected syntax-invalid source files. Metrics omit
  the code in those files.

Schema 1 allows additive fields and preserves rule IDs. JSON mode emits a
single report on stdout and repeats warnings on stderr. Consume the exit code
as the process verdict.

## Exit codes

| Code | `analyze` | `check` and `baseline` |
| --- | --- | --- |
| 0 | Report completed. `passed` can still be false if the ordinary guard found violations. | Guard passed after any baseline updates. |
| 1 | — | New or worsened violations, or stale or unmeasured baseline entries requiring attention. |
| 2 | Input or tool error. | Input or tool error. |

With exit 2, inspect stderr and any report on stdout. A run can emit a report
with syntax errors. A failed configuration or argument parse can leave stdout
empty. A baseline run refuses to record while selected sources fail to parse.
