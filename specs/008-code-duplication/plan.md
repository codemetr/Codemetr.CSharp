# Implementation Plan: C# code duplication

**Branch**: `008-code-duplication`
**Spec**: [spec.md](spec.md)

## Summary

Add an opt-in, local C# clone report on the existing `analyze` command. The
library measures token matches and the CLI supplies the source corpus and
selection. Keep the existing guard, baseline and default report contracts.

## Technical Context

C# and .NET 10, the existing Microsoft.CodeAnalysis.CSharp dependency, xUnit,
and JSON schema 1. Use current Roslyn parse options, source collection, and
report formatters. The library has no new package references.

## Constitution Check

- Public positional constructors, default reports, guard rule IDs and baseline
  behavior stay compatible. Feature JSON is emitted only on request.
- CLI contract tests exercise the old tool first. Retain the failures as
  regressions after implementing the metric.
- Language normalization, coordinates, exclusions, diagnostics and source scope
  are explicit. All matching is local and static.
- Use a topic branch and PR to main. Require current-head build, Codacy and review
  checks before merge. Publishing is a separate release operation.

## Project Structure

- `src/Codemetr.CSharp` owns source tokenization, matching, and the public result.
- `src/Codemetr.CSharp.Tool` owns the optional flags, selection, and rendering.
- `tests/Codemetr.CSharp.Tests` owns contract and matching regressions.
- The README and measurement definitions carry the public usage and formula.

## Design & Verification

Review [research.md](research.md), [data-model.md](data-model.md), and the
[report contract](contracts/duplication.md) before implementation. Use
[quickstart.md](quickstart.md) for a source-backed verification run. Validate
matching, CLI scope, JSON determinism, opt-out compatibility and the published
self guard. Measure runtime and memory on a real repository.
