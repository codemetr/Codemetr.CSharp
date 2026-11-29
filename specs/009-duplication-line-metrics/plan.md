# Implementation Plan: Duplicated code lines

**Branch** `009-duplication-line-metrics`

**Spec** [spec.md](spec.md)

## Design

Use the existing Roslyn tokenization and clone matching. Retain the start and
length of each reported match internally until report projection so that the
line metric uses token positions directly. Per selected file, union matched
token intervals, map token spans to physical lines and count unique lines.
Use the same line calculation over all comparison tokens as the denominator.
The selection aggregate sums the file counters and computes one percentage.

## Constitution Check

- Add fields under schema 1 and preserve the existing public record constructors.
- Verify the missing behavior with failing contract tests before implementing.
- Keep source exclusions, token normalization, clone detection and baseline
  behavior of the existing option.
- Run the Release suite and the published self guard. Compare the real output
  with the published version and verify existing fields independently.
- Merge through the repository's required build, Codacy and review checks.

Read [the data model](data-model.md), [report contract](contracts/line-duplication.md),
[review decisions](research.md) and [quickstart](quickstart.md).
