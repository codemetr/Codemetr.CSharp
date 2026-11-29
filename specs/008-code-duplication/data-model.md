# Data model: C# code duplication

| Entity | Identity and fields |
| --- | --- |
| Occurrence | Ordinal source path and 1-based inclusive start/end line and column |
| Clone group | Equal normalized token sequence, token count, and distinct occurrences |
| Selected file | Ordinal source path and number of group memberships |
| Result | Scope, threshold, corpus count, selected file rows, groups, syntax-invalid paths and paths with inactive source |

Sort groups by descending token count, then by first occurrence in source order.
The number of selected files with at least one occurrence divided by the number
of parsed selected files gives the percentage. It is null for an empty
denominator and 0 for a non-empty denominator with no matches.
