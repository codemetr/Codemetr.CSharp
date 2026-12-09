# Inspect the published measurements

Use .NET 10 and the published `Codemetr.CSharp.Tool` **0.8.0**. From the
repository root, install the example tool in a temporary directory.

```bash
tool_dir="$(mktemp -d)"
dotnet tool install Codemetr.CSharp.Tool --version 0.8.0 --tool-path "$tool_dir"
export PATH="$tool_dir:$PATH"
codemetr-csharp --version
```

Run the partial type, guard, and mutation examples from the same directory.

```bash
codemetr-csharp analyze src --root examples/metrics --format json
codemetr-csharp analyze src --root examples/metrics --mutation-report synthetic-mutation.json --format json
codemetr-csharp check src --root examples/metrics --include-metrics --format json
```

Paths supplied to these commands, including `synthetic-mutation.json`, are
relative to the selected `--root examples/metrics`, not the shell working
directory. Do not prepend `examples/metrics` to the mutation path again.

The third command exits 0. This example enables whole-partial-type checks in
its own configuration. Invoke the executable on `PATH` for these examples.
The repository's separate self guard uses its pinned local tool manifest.

## What to inspect

- `types` has three declaration rows; `wholeTypes` combines the two `Ledger`
  parts and retains `LedgerPeer` as the second logical type.
- `Ledger.AddIfPositive` has cyclomatic complexity 2 and cognitive complexity 1.
  `ReadBalance` remains a separate executable member in the other partial file.
- The dependency graph contains `Ledger` → `LedgerPeer` → `Ledger`, including
  a type-cycle witness. Both types share a namespace, so this is not an
  inter-namespace cycle. The cycle is intentional teaching input, not a design
  recommendation or a runtime call trace.
- The two ordinary `Ledger` methods use its `balance` field and form one
  instance-state cohesion group. `LedgerPeer`, which has no explicit instance
  field and fewer than two ordinary instance methods, is not applicable.
- `completeness` discloses source-analysis limits; it does not certify that a
  real project, its package references or every build configuration was loaded.

The mutation file is **synthetic scoring input**, not the output of a Stryker
run on this sample. Its killed, survived and ignored statuses demonstrate a
50% imported score: one detected / two scored mutants. The ignored mutant is
excluded. Report identity and status counts remain visible; importing a report
does not run mutation tests or attest current source coverage. A pending mutant
or empty denominator would prevent a final score.

The advisory cycle, cognitive and cohesion measurements and imported mutation
score do not create new default failure thresholds. A passing `check` means the
configured static guard passed, not that the sample architecture or tests are
proven good. See [precise definitions](../docs/measurement-definitions.md).


## More examples

- [Compare](compare/README.md) distinguishes new code dependencies from
  dependencies newly visible in the measured scope.
- [Member size](member-size/README.md) shows a flat method that exceeds
  opt-in limits for body code lines and statements.
- [Duplication](duplication/README.md) shows line counts over the sample
  and over a file selection with a matching peer outside the selection.
- [SOLID](solid/README.md) compiles a small archive project, reports S, O, L and I review findings, and enforces a namespace boundary with D.
