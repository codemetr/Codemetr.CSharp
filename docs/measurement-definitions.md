# Measurement definitions

The CLI measures C# source with Roslyn. Use these definitions to interpret a
[report](analyze.md#read-the-report) or choose
[guard thresholds](configuration.md#rule-defaults).

## Declaration and member metrics

Each type declaration is measured on its own, nested types included. Members belong to the
type that declares them and carry their parameter types, so overloads stay apart (`Save(Order)`,
`.ctor(int, string)`, `Total.get`). Local functions are separate members
(`Method(int).Local(string)`), lambdas count toward the member that contains them.

| Metric | Level | Definition |
| --- | --- | --- |
| Cyclomatic complexity | member | 1 + `if`, loops, `catch`, `case` labels other than `default`, switch arms other than unguarded discard or `var` patterns, `?:`, `?.`, `&&`, `\|\|`, `??`, `??=`, `when` guards and catch filters, `and`/`or` patterns |
| Nesting depth | member | deepest control-flow nesting; body statements are depth 0, `else if` stays flat |
| Parameters | member | declared parameters |
| Maintainability index | type | `max(0, (171 - 5.2 ln V - 0.23 CC - 16.2 ln LOC) * 100 / 171)`, V = Halstead volume (token approximation), CC = sum of member complexities, LOC = lines with code tokens other than braces |
| Class coupling | type | distinct types referenced by the type's own code: declarations, `new`, attributes, static and extension calls, and the receiver type of instance member access. Types with a C# keyword (`int`, `string`, `object`, ...), `Nullable<T>`, tuples, type parameters, `nameof` operands and the type itself do not count; framework types such as `IEnumerable<T>` or `DateTime` do. The report lists the names. |
| Depth of inheritance | class | base classes above the class, `System.Object` excluded |
| Size and surface | type | line span, constructor arity (classes only), public methods, instance fields |

Coupling and inheritance are resolved with a semantic model over selected files and the configured [compilation context](configuration.md#measurement-scope) plus the running .NET platform. The source compilation loads no project or package references. Unresolved
references can still count and appear with a leading `?`, for example `?BackgroundService`.
An unresolved base class counts as one level, unless its name follows the interface convention
(`I` + upper-case letter). A type declared twice in the context (not as `partial`) is reported in
`warnings`, because Roslyn merges such declarations and their metrics mix.

Top-level statements appear as a type named `Program` with kind `top-level`.
C# 14 extension blocks count as members of their static class, with names
such as `extension(string).Name()`. Field and property initializers, including
lambdas assigned to fields, are outside the executable-member inventory.
Line span, logical line counts and maintainability index depend on source
layout. Compare maintainability values within one codebase using the same
measurement settings.

## Whole partial types and guard admission

`wholeTypes` groups all-partial declaration sets by their Roslyn symbol in the
configured synthetic compilation. It retains declaration file/line/eligibility
and each executable member's actual file. A non-partial duplicate is not merged.
A selected type pulls in available measurable partial counterparts from context;
unrelated types in those counterpart files are not selected. Generated, excluded
and parse-failing counterparts are disclosed as unmeasured and contribute no
measured value. Missing files, oversized context, inactive branches, different
project options and missing package references remain limitations. Source-only
analysis cannot establish that same-named partial declarations in separate
projects belong to one real project. Narrow `context` accordingly.

Aggregate definitions:

- Executable members concatenate; total cyclomatic complexity sums, maximum takes
  the maximum. Public partial definition/implementation pairs count once.
- Coupling unions distinct names; constructor arity takes the maximum. Explicit
  fields and public method counts combine eligible parts.
- `lines` sums eligible declaration spans, including repeated partial headers.
  Logical lines use `(file, line)` identity for own non-brace tokens. Halstead and
  MI are recomputed from eligible own tokens. Neither physical size nor MI is
  invariant under adding repeated declaration syntax.
- Inheritance is taken from the shared symbol. Each declaration remains available
  through the original `types` collection for comparison.

Existing guards remain per declaration by default. To explicitly adopt whole-type
checks, configure `"aggregatePartialTypes": true` in `codemetr.json`. This changes
measurement policy and requires reviewing its impact on existing debt; never
recreate an established baseline merely to admit the new values. Whole-type
thresholds are checked at every eligible declaration file using that file's
existing overrides. Member thresholds apply only to members actually declared in
that file. Thus adding or renaming a canonical anchor cannot select another
file's member threshold. Type-level findings can occur at several contributing
files; that is intentional, not independent debt to sum. Counterpart files and
selected type identities enter comparison scope together. Existing hidden-code
and inactive-code baseline protections remain in force.

`completeness` exposes compilation-error count/ids (syntax and semantic diagnostics) for the context,
unresolved coupling names, unmeasured partial declarations and inactive files.
`contextFilesWithLimits` also lists syntax-error/inactive context files whose
unmeasured declarations cannot safely be attributed to any selected type. This
avoids guessing identities from malformed or disabled source text.
Semantic errors are advisory because project/package references are unavailable.
An empty unresolved list is not a claim of project completeness. `summary.skipped`
counts generated or excluded selected files. For build-specific SOLID evidence,
see [project capture](solid-observations.md#bind-observations-to-a-build).

## Directed dependencies and cycles

`dependencies` is the induced graph of selected, uniquely named source types.
An edge requires successful symbol binding, not Roslyn candidate fallback.
Unresolved names stay explicit. Types present only in available context are listed
separately; resolved references outside that source context are platform references
under the current analysis model. Package identity is not inferred from namespace.
Duplicate full names are disclosed and excluded as graph vertices. Nested types
remain separate vertices. Generic references use original definitions.

`fanIn` counts distinct incoming selected types; `fanOut` counts outgoing selected
types. Incoming edges from unselected types are not counted. Filtering can hide
cycles and reduce fan-in, so neither zero means global independence. Namespace
edges collapse type edges to their declared namespaces and omit self edges.
Both type and namespace cycles report strongly connected groups and one real
closed edge path per group. Iterative Kosaraju traversal avoids stack growth with
graph size. These are source graphs, not runtime DI, plugin or event topology.
Definitions of directed coupling: [NDepend](https://www.ndepend.com/docs/code-metrics).

## Cognitive complexity

`members[].cognitiveComplexity` is a documented C# heuristic inspired by
[SonarSource's model](https://www.sonarsource.com/docs/CognitiveComplexity.pdf),
not a claim of exact Sonar analyzer compatibility or objective readability.
The starting value is zero. Each `if`, loop, catch, switch statement/expression
and ternary contributes one plus its current control nesting. An `else if`
contributes one without another nesting penalty; a plain `else` contributes one.
A switch contributes once rather than once per case. A `goto` contributes one.
Each contiguous same-operator `&&`/`||` expression sequence contributes one;
operator changes start a new sequence. Parentheses around a sequence do not reset
it. Binary `and`/`or` patterns use the same syntactic operator-change rule.

Child bodies/arms of these control constructs increase nesting; `try` and
`finally` do not. Lambda bodies increase nesting without a standalone increment.
Local functions are measured separately and excluded from their enclosing
member, matching existing member ownership. Recursion, higher-order semantic
flow, implicit compiler state machines and arbitrary jumps are not inferred;
`return`, `break`, `continue`, null-coalescing and null-conditional syntax do not
add increments. This metric has no default threshold and does not change existing
cyclomatic or nesting calculations.

## State-based cohesion

`cohesion` reports connected groups of implemented ordinary instance methods,
linked by a shared explicitly declared own instance field or direct implicit/this
method calls. Symbol identity distinguishes overloads and shadowed locals. Calls
and fields accessed on another receiver do not connect the current instance.
Constructors, operators, static members, inherited state, accessors and implicit
backing fields are outside this variant. Local functions/lambdas contribute to
their enclosing method's state references. `nameof` is not state access or a call.

At least one explicit own instance field and two implemented instance methods are
required for applicability. Stateless/data-only/auto-property-only types receive
`applicable: false`, not a failing or perfect score. Several groups are a review
prompt, not proof of an SRP violation. This connected-group variant is not labelled
as an implementation of a particular LCOM formula and imposes no guard threshold.

## Mutation report import

`--mutation-report FILE` imports the scoring subset of
[mutation-testing-elements JSON](https://github.com/stryker-mutator/mutation-testing-elements/blob/master/packages/report-schema/src/mutation-testing-report-schema.json),
versions `1` and `2` (up to three numeric version components). It accepts known
mutant statuses, a files object and arrays of mutants with unique nonempty string
ids per file. It validates this scoring subset, not every optional or unrelated
schema field. The importer neither runs Stryker nor verifies the report against
current source. The report's exact SHA256, supplied path, version, scope and all
status counts remain visible. Input larger than 32 MiB is rejected.

`Killed` and `Timeout` are detected; `Survived` and `NoCoverage` are undetected.
`CompileError`, `RuntimeError`, `Ignored` and `Pending` do not enter the denominator.
Score is `100 * detected / (detected + undetected)`; no denominator means `null`,
not 100. Any pending mutant also makes the score `null`: a partial run must not
appear to be a final success. Unknown statuses/versions, duplicate ids and malformed
JSON fail with input exit 2. Imported scores are advisory and cannot change the
static guard verdict. Equivalent mutants, timeouts and report selection still
require interpretation; the importer does not establish test quality by itself.

## Member size

Introduced in published tool 0.2.0: additive `members[].codeLines` and `statementCount` preserve
the positional MemberMetrics constructor and existing `lines` declaration span.
Code lines count distinct physical lines occupied by non-brace body tokens. Ignore
signatures, attributes, comments, trivia and braces; include every line within a
multiline token, even a blank line inside a literal. This is lexical body size,
not an IL-instruction or runtime execution count. A semicolon-only body occupies
a code line but contributes no counted statement.

Statement count includes each StatementSyntax except blocks, empty statements
and local-function declarations. Controls and declarations count alongside their
child statements. Else clauses are not statements. Expression-bodied members add
one root statement; expression lambdas do not add a separate statement. Statements
in lambda blocks belong to the containing member. Local functions and nested
types are pruned and measured separately, including nested top-level functions.
Auto-accessors, abstract/extern declarations and initialisers remain outside the
executable-member inventory. Partial members retain declaration-file provenance.

Nullable rules `maxMemberCodeLines` and `maxMemberStatements` are disabled by
default, inclusive when configured, and use existing file/type overrides and
baseline ratchets. Their IDs are `memberCodeLines` and `memberStatements`.
Opting in is a deliberate policy decision, not an automatic upgrade consequence.

`memberHotspots` is a structured list independent of `types` inclusion. It exposes
type/member/kind/file/line, codeLines, statementCount, cyclomaticComplexity,
cognitiveComplexity, nestingDepth and parameterCount. Rank descending by body
code lines, statements, cognitive and cyclomatic complexity; ties use ordinal
file, type, member and then line. --top independently limits both existing type
hotspots and this list; zero suppresses both. File/type selection limits its scope.
No coverage is inferred or joined. Empty lists mean no selected executable members
(or --top 0), not proof that a project has no risks. Short code does not prove SRP.

## Code duplication

`analyze --duplication` reports repeated C# token sequences. The default
minimum is 50 tokens, inclusive. `--duplication-min-tokens N` sets a positive
override for that run. The two formats expose an advisory file metric.

Token comparison ignores whitespace, comments, using directives and attributes.
Numeric, character and string token contents are ignored within each token kind,
including raw strings and interpolated string text. The spelling of identifiers,
operators, keywords and tokens inside interpolation expressions is compared.
Using statements and declarations still participate. The active syntax selected
by Codemetr's parse options supplies the token stream. Syntax-invalid files are
listed in `unparsedFiles`, and files with disabled source in `inactiveFiles`.

Candidate pairs start at a file boundary or follow different normalized tokens.
Extend each pair to the longest equal sequence ending before a differing token,
a file boundary or overlap between same-file spans. A clone group combines the
distinct locations of pairs whose longest sequence is identical. A group can
include several locations in one file. Each location has an ordinal,
root-relative report path and one-based inclusive physical line and column
coordinates. Groups are sorted longest first, with source order breaking ties.

The eligible corpus follows existing generated-file, build-directory and
configuration exclusions. A full run compares all eligible files. If you supply
paths or `--files-from`, the corpus also includes eligible unchanged files
throughout the root, regardless of compilation `context`. A group appears
when at least one of its occurrences belongs to a selected file. All locations
in that group are shown. The per-file table lists successfully parsed selected
files and counts each occurrence once for each group it belongs to.

`filePercentage` is 100 times the number of selected files with one or more
occurrences divided by the number of successfully parsed selected files. It is
zero when all measured selected files are clean and null when no selected file
is measured. An empty selection skips the clone scan. JSON reports the metric
under `duplication` in the existing schema. Path and file-list selection are
supported. A type query is incompatible with this file-level metric.

The library entry point is `DuplicationAnalyzer.Analyze`. It measures supplied
source documents and an optional selection of paths. Callers use
`SourceCollector` when they need the CLI's source exclusions.
The default threshold follows
[Codacy's C# configuration](https://docs.codacy.com/repositories-configure/codacy-configuration-file/#pmd-cpd-duplication).
Codemetr uses Roslyn and the matching and aggregation rules above. Use the same
engine, inputs and metrics definition when comparing numbers across tools.

### Duplicated code lines (0.4.0)

`duplication.lineDuplication` and `duplication.files[].lineDuplication` both
report `eligibleLines`, `duplicatedLines` and `percentage`. An eligible line
is a physical source line occupied by at least one token used in the clone
comparison. A duplicated line is an eligible line occupied by a token belonging
to a reported clone occurrence.

Each line counts once per file, including when multiple groups use it. A
standalone comment, blank line, using directive or attribute between matching
tokens contributes only if a comparison token occupies that line. Braces are
comparison tokens. A multiline token occupies every line it spans, including a
blank line inside a raw string literal. Physical lines in inactive branches
follow the existing duplication tokenization rules.

Each selected, successfully parsed file supplies both counts. An unselected
counterpart can support a clone group without contributing its lines. The
selection percentage is 100 times total duplicated lines divided by total
eligible lines. It is zero for eligible lines without matches and null when
there are no eligible lines. Formatting can change this line-based percentage
even when it preserves the token sequences and clone groups.

## SOLID evidence scope

The [SOLID observations on `main`](solid-observations.md) require a source checkout.

S uses connected components of implemented instance methods. Two methods that
use the same own field or explicitly declared instance auto-property are connected,
including calls made through that member. A captured primary-constructor parameter
used in measured instance methods supplies the same connection in classes and
structs. A named argument, shadowing parameter or name-only reference supplies
no state edge. Only properties from measurable parts
with bodyless accessors and concrete instance storage qualify. Synthesized
positional record properties, custom accessors and static or inherited properties
are outside this measurement. The ordinary `cohesion` report measures explicit
fields and direct instance calls as before. Library callers use
`SolidAnalysis.Analyze` with the S selector for the source-based measurement.
`SolidAnalysis.Responsibility(AnalysisResult)` summarizes the cohesion groups
already present in the supplied result.

O checks diagnostics on switch inputs and case patterns independently of arm
results. A selected unresolved site receives unavailable status. With evaluated
project inputs, each physical switch counts once per variant group, even if a
linked file occurs in multiple captures. A review group requires at least two
distinct sites. L records a direct unconditional rejection at its declaration,
including inheritable class and interface defaults, once per rejecting body.
The behavioral promise and the effect on a real caller require separate review.
I reports observed consumer sets. D enforces explicit namespace boundaries.

The CLI exposes the scope of each principle in `solidCoverage`. File counts
use distinct physical paths. Project type counts apply to the supplied
compilations, including active conditional declarations and measurable partial
parts. Missing selected input can make the total selected type count unknown.
`bindingComplete` concerns the compiler inputs and measured parts. Review,
violation and unavailable counts describe the rows produced within that scope.
A syntactically complete project can contain a contract whose behavioral intent
requires independent review.

Use `SolidAnalysis.AnalyzeDetailed` for the per-principle scope and named project
compilations. Ordinary metrics use the source context on both code paths.
The library caller supplies full-root intent for a whole-repository D verdict.

The [17-case calibration](../specs/020-solid-project-evidence/calibration.md)
pairs actual project observations with independent source reviews. It includes
signals in a visitor and a recording lifecycle, and a missed case where baseline
policy and path selection share state in the same class.
