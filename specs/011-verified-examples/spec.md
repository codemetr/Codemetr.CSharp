# Verify the Codemetr examples

- **Feature branch** `011-verified-examples`
- **Owner** Alexander Bleissem
- **Status** In progress

## User scenarios

1. A developer follows the published CSharp examples and reads the actual
   JSON or text for static analysis, a guard finding, and duplication.
2. A developer runs Cover on the existing sample and can distinguish an
   advisory worklist from a failing check. A report cannot replace the
   repository's Cover rules or baseline.
3. A maintainer can copy the marketplace workflows and reproduce their
   documented tool versions and CI diff inputs.

## Requirements

- **FR-001** Verify CSharp usage on NuGet tool 0.4.1. Preserve the partial type,
  member-size, and synthetic mutation examples. Add a runnable duplication
  sample that shows minimum tokens, selected lines, and an unchanged peer.
- **FR-002** Verify Cover using the four-framework sample. Document inspection,
  the full worklist, a passing check, a reference diff and a separate output
  path with observable results.
- **FR-003** Reject a Cover report output that resolves to the default or
  explicitly supplied rules or baseline path before running or mutating a
  verdict. Retain the existing exit code 2 and `usage` input error.
- **FR-004** Make the marketplace setup and pinned smoke tests agree on
  released packages. Its coverage workflow must use event-specific commit
  bases and write an artifact independently of the rules file.
- **FR-005** Record evidence for every finding and its acceptance. Preserve
  consuming projects' pins and the repositories' existing guard policies.

## Success criteria

- **SC-001** The CSharp commands reproduce three declaration rows, two logical
  types, a synthetic mutation score of 50%, the two opt-in member findings,
  and exact duplication counts for the selected file and the whole sample.
- **SC-002** The Cover sample reports 18 of 26 lines and 6 of 10 branch outcomes
  on the tested SDK. All four test projects contribute. An uncovered-line
  diff fails the guard. Protected output paths fail without altering policy.
- **SC-003** Marketplace tests execute installed packages and the read-only
  workflow verification covers PR, merge-queue, push, missing prior commit,
  and the isolated artifact path. Published feature introduction versions
  retain their historical meaning.
