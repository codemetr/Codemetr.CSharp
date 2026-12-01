# Check declared dependency boundaries

## User story

As a reviewer I can check the direction of source dependencies against configured namespace boundaries.

## Requirements and acceptance

- FR-001 — Check the direction of source dependencies against configured namespace boundaries.
- FR-002 — Inspect resolved forbidden references and unknown measurements in JSON and text.
- FR-003 — Opt into a CI verdict with check --solid-principle D while keeping ordinary check and baseline behavior stable.

## Clarified scope

Namespace rules include exact names and dotted descendants. The gate covers static source dependencies of named types in the measured context and retains ordinary guard checks. No runtime container or architectural intent is inferred.

## Acceptance examples

Domain referencing Infrastructure.Sql fails the D gate. Startup wiring and InfrastructureX stay outside the rule. Incomplete binding or missing configuration prevents a successful D check. Ordinary analyze still returns advisory evidence.
