# Implementation evidence

The five new line-metric contract tests failed against the implementation at
`d329aad` because the `lineDuplication` field was absent. After the change,
all five passed within the 20 duplication tests. The full Release run passed
158 tests. The pinned published self guard (Codemetr.CSharp.Tool 0.0.1) passed
83 production types in 72 files with zero findings and parse errors.

The published tool 0.3.1 and the feature branch's Release CLI analyzed the same
working tree with the default 50-token threshold. The JSON reports were
identical after removing the executable version and the new line metric
objects. Two candidate JSON reports were byte-identical. The candidate text
and JSON reports gave two clone groups, three affected files out of 76
and 12 duplicated lines out of 2,363 eligible lines (0.51%). The per-file
counts summed to both reported totals.

The focused CLI fixture kept the unchanged counterpart in the clone group.
Its only selected file contributed two duplicated lines out of four eligible
lines. Separate fixtures verified overlapping ranges, multiple occurrences on
the same line, ignored source, raw string lines and the explicit null
percentage for an empty denominator.

Both Astra roles reviewed the frozen implementation at `ebb48ee`. The
pro-extension role checked the interval union and rendering, and found a
missing text assertion for the empty denominator. The CLI regression now
checks the explicit `unavailable` text. The status-quo role independently
checked scope, JSON nulls and equivalent ordering by source token position.
It found no blocking counterexample. The roles used two calls each and
reported five and six seconds of measured source review, respectively.
