# Implementation evidence

Published Codemetr.CSharp.Tool 0.4.0 ran from the global tool installation.
Both duplication scans used `analyze --duplication` from the repository root,
the existing `codemetr.json`, and the 50-token default.

| Measure | Before at `50ec0a2` | Refactored tree |
| --- | ---: | ---: |
| Parsed source files | 76 | 77 |
| Clone groups | 2 | 0 |
| Duplicated lines | 12 | 0 |
| Eligible lines | 2,363 | 2,366 |
| Guard findings on `src` | 0 | 0 |

The 56-token group in `BaselineScopeFactory.cs` was removed by computing
candidate paths once before applying separate scope rules. The 50-token group
in `CohesionAnalysis.cs` and `StrongComponents.cs` was removed by using one
stack traversal with each caller's adjacency and start order.

The zero-clone acceptance probe failed before both changes. The two new
behavioral regression cases passed on both implementations. The Release suite
passed all 160 tests after refactoring. The repository's pinned self guard
also passed, with 84 production types in 73 files and zero findings.

The published 0.4.0 and the candidate Release build both analyzed an archived
copy of `50ec0a2`. Their JSON was identical after removing the tool version.
The comparison included baseline output, cohesion groups, dependency cycles,
and clone positions.
