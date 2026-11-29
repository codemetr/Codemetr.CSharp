# Metric selection and contrarian review

Both independent GPT-6.2 Astra roles examined commit
`d329aad24159719c94a1b63bc8ee611f2cab65e3`. The pro-extension role chose the
line ratio because the share of affected files saturates even when clones are
small. The status-quo role accepted the line ratio as the only immediate
extension because its scope and evidence can stay aligned with the existing
clone report. Its strongest alternative was a method call graph. Both roles
called out formatting sensitivity and the risk of treating an entire clone
location's first-to-last line range as duplicated code.

| Candidate | Disposition |
| --- | --- |
| Duplicated code lines | Implement. Existing normalized token spans determine both counts. The ratio complements the existing proportion of affected files. |
| Method fan-in and fan-out | Separate feature candidate. Requires overload and local-function identity, dispatch and unresolved-call semantics, and an explicit caller scope. |
| Direct state writes | Separate feature candidate. Requires rules for symbols, receivers, assignments and indirect effects. |
| Public API surface and API diff | Separate feature candidates. Counts and diffs answer different questions. A compatibility diff also needs comparable project, reference and target-framework inputs. |
| Architectural boundaries | Defer until there is a concrete configurable boundary policy. Existing source graph edges can supply evidence. |

Root verified the token spans in `DuplicationSource`, match grouping in
`CloneMatcher`, file selection in `CodemetrService`, and type-level fan-in
and fan-out in `DependencyNode` at the same revision. Token indices preserve
gaps left by ignored content. The matching algorithm stays the basis for what
is counted. The denominator is selected source lines with comparison tokens.
The aggregate weights every eligible physical line equally.

Reviewer measurements reported by the roles: 10 seconds and three tool calls
for the pro-extension source review, and 12 seconds and three tool calls for
the status-quo source review. The roles produced recommendations, not
implementation changes.
