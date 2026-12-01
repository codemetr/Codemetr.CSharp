# Find repeated variant dispatch

## User story

As a reviewer I can inspect switches over the same resolved enum or matching runtime type alternatives.

## Requirements and acceptance

- FR-001 — Inspect switches over the same resolved enum or matching runtime type alternatives.
- FR-002 — See the physical locations of every matching switch in measurable context when a selected type participates.
- FR-003 — Distinguish isolated dispatchers and unbound types from actionable evidence.

## Clarified scope

This source-only heuristic observes extension points through repeated dispatch. Closed enum designs can intentionally have several dispatchers.

## Acceptance examples

A selected switch over Mode finds a counterpart in an unchanged file. Switches over different enums or different runtime type sets stay separate. Generated files supply no evidence.
