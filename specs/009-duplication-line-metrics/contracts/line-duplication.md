# Line duplication report contract

The existing `codemetr-csharp analyze --duplication` adds an object named
`lineDuplication` at `duplication.lineDuplication` and in each
`duplication.files[]` row. Both have the same structure.

```json
{
  "eligibleLines": 12,
  "duplicatedLines": 3,
  "percentage": 25
}
```

For an empty denominator the object has two zero counts and an explicit
JSON null percentage. The text format renders both counts and the
percentage with two decimal places, or `unavailable`. Existing percentages
continue to use files as the unit. The .NET result and file row expose a
`LineDuplication` property of type `DuplicationLineMetrics` without changing
their positional constructors.
