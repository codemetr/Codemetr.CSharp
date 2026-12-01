# Inspect single responsibility through method groups

## User story

As a reviewer I can inspect state-based method groups for each selected logical type.

## Requirements and acceptance

- FR-001 — Inspect state-based method groups for each selected logical type.
- FR-002 — Request all available SOLID principles with --solid or one with --solid-principle S.
- FR-003 — See unavailable types and review hints in JSON and text without changing existing guard outcomes.

## Clarified scope

Disconnected groups prompt a review of reasons to change. Static evidence alone cannot identify the responsible business actor.

## Acceptance examples

Two methods using unrelated fields produce two named groups. A stateless type is unavailable. An ordinary analyze call omits the SOLID section.
