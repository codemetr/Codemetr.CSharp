# Implementation Plan: Self-audit duplication cleanup

Reuse the existing candidate-path sequence in the two baseline scope views.
Extract the common stack traversal with caller-supplied start order and
adjacency. Visit each node at most once on that traversal. Use ordinal sorting
within a group. Cohesion supplies its symmetric method graph in ordinal start
order. The second pass of Kosaraju supplies the transposed graph in reverse
finishing order. Witness building continues to use the original directed edges.

Measure the starting and final tree with the published 0.4.0 tool. Run focused
regressions and the full Release suite. Compare reports from the published
binary and the candidate over an archived copy of the same starting tree.
Merge after the current-head build, Codacy and review checks pass.
