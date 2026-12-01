# Measure observed interface usage by client

## User story

As a reviewer I can inspect a usage matrix of source interface members and consuming types.

## Requirements and acceptance

- FR-001 — Inspect a usage matrix of source interface members and consuming types.
- FR-002 — See consumers outside the selected file when an interface or consumer is selected.
- FR-003 — Distinguish disjoint member usage and interfaces with no observed clients.

## Clarified scope

Use directly declared public instance methods, properties, indexers and events. Attribute inherited members to their declaring interface. Dynamic calls, concrete-typed access and consumers outside measurable source are unknown.

## Acceptance examples

Two clients reading and writing separate members appear together for a single-file selection. An untouched member remains in the inventory and an interface without observable calls is unavailable.
