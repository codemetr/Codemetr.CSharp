# Implementation plan

Run the ordinary source selection and dependency analysis and use the existing clone matcher for both roots. Keep one effective configuration and record reproducible fingerprints for selected and contextual C# inputs. Keep the compare report separate from the existing analysis and baseline schemas.

Compare cycle membership and directed edges by the graph's type identities. Project edges onto namespaces or configured layer prefixes. Collect exact occupied clone lines on demand and map matching lines across the two file versions. Give text readers the same findings available in the JSON report.

Exercise the CLI against paired source fixtures, then run the Release suite and the published-tool self-guard. Replay a historical consumer refactoring with the compiled CLI and compare the snapshot totals with published 0.5.0. Assert that the preceding total plus additions minus removals equals the later total when every file is aligned.

## Review revisions

Carry exact ambiguous graph identities from each measurement into the change report. Select a current cycle witness from the measured directed edges and label claims affected by ambiguity. Verify that only reordered unordered configuration collections normalize to the same fingerprint. Verify clone-line status across equally good alignments, bounded by the existing resource policy.
