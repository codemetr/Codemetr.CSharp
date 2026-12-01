# Scan Codemetr with CodeQL

## User story

A maintainer can inspect CodeQL security alerts for the two Codemetr tools on
GitHub. A pull request, a merge-queue check, or a push to `main` analyzes the
corresponding revision. A weekly scan checks the default branch with updated
queries. Maintainers can also start a scan manually.

## Requirements

- **FR-001** Scan C# sources and GitHub Actions workflows in both
  `codemetr/Codemetr.CSharp` and `codemetr/Codemetr.CSharp.Cover`.
- **FR-002** Publish each language's results to GitHub code scanning. Limit write
  permission to publishing security events in the analysis jobs.
- **FR-003** Keep the existing build, Codacy, and release workflows independent.
  The CodeQL workflow reports results and leaves the existing merge policy in place.

## Acceptance

- **SC-001** GitHub Actions passes both language jobs in each pull request.
- **SC-002** GitHub code scanning records both language analyses on the merged
  `main` revision in each repository.
