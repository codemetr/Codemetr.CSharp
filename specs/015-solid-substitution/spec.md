# Locate contract members that reject every call

## User story

As a reviewer I can review overridden and interface operations that unconditionally throw System.NotSupportedException.

## Requirements and acceptance

- FR-001 — Review overridden and interface operations that unconditionally throw System.NotSupportedException.
- FR-002 — Identify the implementation, contract member and physical location.
- FR-003 — Exclude conditional exceptions and unrelated methods.

## Clarified scope

Methods and property/indexer accessors are inspected. The exception can be permitted by the contract. Runtime substitutability requires separate behavioral evidence.

## Acceptance examples

An explicit implementation and an overriding property that always throw are reported. A conditional throw, an unrelated same-named exception, and a method with no contract are omitted.
