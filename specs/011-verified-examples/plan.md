# Implementation plan for verified examples

Use NuGet versions 0.4.1 of Codemetr.CSharp and 0.1.3 of Cover to establish the
starting behavior in disposable directories. Reuse the repository member
fixture and the Cover sample solution. Keep a single specification here
and bind the Cover and marketplace pull requests to it.

| Finding | Evidence | Owner and task | Acceptance |
| --- | --- | --- | --- |
| EX-001 | CSharp `examples/README.md` selects 0.2.0 and lacks a runnable duplication example | Alexander Bleissem, T002 | Example commands and fields pass against 0.4.1 |
| EX-002 | The marketplace Cover workflow writes `codemetr-cover.json`. On 0.1.3 the sample's rules file is replaced by the report | Alexander Bleissem, T003 and T005 | Existing rules and baseline stay byte-identical. CI artifacts use a separate path |
| EX-003 | The Cover sample describes its frameworks without a runnable user workflow. The README gate example relies on a branch fallback | Alexander Bleissem, T004 and T005 | Fixture worklist, pass and diff failure reproduce. Pull request, merge queue and push use their own commit inputs |
| EX-004 | Marketplace setup, manifest, and smoke tests disagree on tool versions | Alexander Bleissem, T005 | Install commands, manifest, plugin references, and CI use the same released pins |

Capture failures before implementation. Add focused regression cases for
report destinations and the consumer workflow. Run the existing suites, the
published examples and CI on the actual PR heads. Apply existing release
governance to any Cover tool fix.
