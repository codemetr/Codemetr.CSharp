# Review SOLID design evidence

Tool 0.5.0 adds opt-in SOLID observations. See the [quick start](../README.md#quick-start)
for installation. The existing [static metrics and dependency graphs](measurement-definitions.md)
are available alongside SOLID evidence. The [runnable archive example](../examples/solid/README.md) walks through compiler capture, all five observations and a failing boundary gate.

## Choose a principle

```bash
codemetr-csharp analyze --solid --format text
codemetr-csharp analyze --solid-principle S
```

Use `codemetr-csharp analyze --solid` to see all available principles or
`--solid-principle S` for one section. JSON and text identify the subjects,
scope and evidence for review. For a dashboard, read each principle's rows in
`solid` and its scope in `solidCoverage`. Each scope records compiler errors,
covered and selected files and types, incomplete inputs, and counts of review,
violation and unavailable rows. `bindingComplete` describes binding within the
supplied inputs. The top-level `passed` field in an analysis report describes
the ordinary metric guard. A successful analysis can contain design review hints.

### S — Single responsibility

S groups implemented instance methods that share an own explicit field or a
declared auto-property, use the same captured class or struct primary-constructor
parameter, or call each other on the current instance. For example,
two methods delegating through the same get-only auto-property share state. Computed getters, inherited properties and properties on other objects fall
outside this connection rule. The ordinary `cohesion` section retains its field-based
definition. Multiple groups invite review of the type's reasons to change.

### O — Open/closed

O groups repeated switch statements and expressions over one enum (including its nullable form), or over
the same two or more directly matched runtime types. Sites in measurable
context participate even when the report selects only one of them. A closed
variant set can legitimately use repeated dispatch. Empty results mean no
matching repetition was observed within that scope. An unavailable row lists
selected sites with unresolved inputs or case labels. A source-only run can
still bind a valid name to a different project’s type when projects share a
namespace or import. For decisions about those sites, use project inputs.

### L — Liskov substitution

L lists overrides, interface implementations and inheritable defaults whose method or accessor
body consists of a direct throw of a newly created `System.NotSupportedException`.
When a subtype first takes on an interface through an inherited nonvirtual method,
the report links that binding to the rejecting source body when available.
Each row identifies the contract or default and the throw location. Check
whether that contract permits the exception. Conditional behavior, indirect
throws and general behavioral substitutability require separate evidence.

### I — Interface segregation

I reports a source interface's public instance operations, each observed
consuming type and the members it uses. Each client's `operations` distinguishes
property reads and writes. Two clients prompt review when their operations are
disjoint or when each uses at least one operation the other does not. The row
identifies the pair and the reason. A shared lifecycle or visitor contract can
explain the difference. For generic interfaces, members use their declaration
signatures. Inherited members belong to their declaring interface. The matrix
covers statically bound uses in measurable context. Calls through concrete
types, dynamic dispatch and clients outside the context are unknown.

### D — Dependency inversion

D checks configured source dependencies. In `codemetr.json`, declare the
source namespace and a namespace it must not reference. Each name also covers
its dotted descendants.

```json
{
  "dependencyBoundaries": [
    { "fromNamespace": "App.Domain", "forbiddenNamespace": "App.Infrastructure" }
  ]
}
```

`codemetr-csharp analyze --solid-principle D` reports the source type, target
and physical location for bound type names and member references in selected
named types, including delegate signatures and measurable partial parts.
The checker resolves target-typed constructors and built-in type keywords.
It uses receiver-based coupling in the selected binding context. Runtime wiring, reflection
and implicit compiler-generated calls are outside this measurement.

To enforce the declared boundaries, use `codemetr-csharp check --solid-principle D`.
This retains the ordinary guard checks and also fails with exit 1 for a forbidden
reference. An unavailable boundary configuration, a compilation error, inactive
source in context, or an unmeasured selected partial declaration makes the
explicit source gate inconclusive (exit 2). A whole-root check with a configured
source namespace matching zero measured types also returns exit 2. A file or
type selection outside that namespace can pass. Use `--project-context` with
`check --solid-principle D` for the captured build configuration. Uncovered
selected files or incomplete compiler input then yield exit 2, including when a
known violation also appears in the report. The JSON `solid.d` section holds the
boundary verdicts. The ordinary baseline still covers its original metric rules.

See the [measurement reference](measurement-definitions.md#solid-evidence-scope)
for inclusion rules. The [17-case calibration](../specs/020-solid-project-evidence/calibration.md)
compares source judgments with reported rows. The [Serilog and Polly calibration](github-solid-calibration.md)
shows how to interpret a review hint, a missed contract failure and an inconclusive boundary check.

## Bind observations to a build

For project-bound results, take the [capture target](../scripts/capture-solid-project.proj)
from the Codemetr.CSharp repository and use it with a project you trust. It
restores and builds the project, runs its compiler
and generators, and saves the compiler arguments and generated-source paths.
It defaults to Release. Choose another configuration with `-p:Configuration=Debug`.
For a multi-target project, pass a framework declared by the project, for example
`-p:CaptureFramework=net10.0`. Run the commands from the checkout being measured
so its SDK selection applies.

```bash
dotnet msbuild /path/to/Codemetr.CSharp/scripts/capture-solid-project.proj \
  "-p:CaptureProject=$PWD/src/App/App.csproj" "-p:CaptureOutput=$PWD/app.json"
codemetr-csharp analyze src/App --root . --solid --project-context app.json
```

Repeat `--project-context` for the projects that should participate. For example,
capturing both a library and the CLI that uses it lets I connect interface members
to their callers. Use one consistent target framework and configuration per
assembly. If distinct captures share an assembly identity, O, L and I report each
capture separately and identify the ambiguous assemblies in
`solidCoverage.<principle>.unjoinedAssemblyIdentities`.
The legacy `--dispatch-context` option supplies compiler inputs solely to O.
Choose one capture option per run. Ordinary metrics and top-level completeness
describe the source compilation.
Pass the physical path of a linked source file to select it outside the analysis root.

Keep the checkout, references and generated files in the project's intermediate
output directory available until analysis finishes. Recapture after a build or
input change. The CLI can also read existing MSBuild JSON captures containing
`MSBuildProjectDirectory`, `AssemblyName` and `CscCommandLineArgs`. Such captures
can omit sources produced in memory by generators.

If a project-bound result is incomplete, inspect its `solidCoverage` entry for
compiler diagnostics and verify that the capture still matches the checkout.
A successful SDK build can still yield a binding error in the analysis
compilation, such as CS7027 when strong-name signing inputs cannot be resolved.
