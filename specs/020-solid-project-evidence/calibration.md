# Calibration against source review

Seventeen deliberately selected cases cover sprechen-io/sprechen-io, Codemetr.CSharp and Codemetr.CSharp.Cover. Two reviewers classified the source before seeing analyzer results. They considered whether a case merited design follow-up under its named principle. The four D cases instead ask whether a single file violates an explicitly configured test policy. The adjudicator checked source, contracts and caller context, then matched each case to a compiler-context report.

The reviewers agreed on 16 of 17 cases. Of 9 cases with a review or policy violation, 6 had a source-supported concern or prohibited dependency and 3 had an ordinary contextual explanation. Of 8 measured cases without a signal, 2 still merited follow-up. The number of unavailable cases was 0.

| Case | Source question | Review A / B | Adjudicated | Analyzer |
| --- | --- | --- | --- | --- |
| S1 | Capture peak level | yes / yes | yes | review |
| S2 | Cached delegate dispatcher | no / no | no | observed |
| S3 | Analysis scope | yes / yes | yes | observed |
| S4 | Coverage file layer | no / no | no | observed |
| O1 | Audio MIME boundary mappers | yes / yes | yes | review |
| O2 | New coverage file format | yes / yes | yes | no matching row |
| O3 | New C# syntax forms | no / no | no | no matching row |
| L1 | Default ring read | yes / yes | yes | review |
| L2 | In-memory ring override | no / no | no | no matching row |
| L3 | Recording speech test double | no / yes | no | review |
| I1 | Form speech service | yes / yes | yes | review |
| I2 | Wake result visitor | no / no | no | review |
| I3 | Continuous recording lifecycle | no / no | no | review |
| D1 | Normalizer → System.Text | yes / yes | yes | violation |
| D2 | Normalizer → System.Net.Http | no / no | no | observed |
| D3 | Report reader → System.Xml.Linq | yes / yes | yes | violation |
| D4 | Scope → tool namespace | no / no | no | observed |

“Observed” means that Codemetr emitted a row without a review suggestion. “No matching row” means the reviewed expression or member had no finding in the selected projects. An unavailable or unselected file would be identified separately. These outcomes do not establish that a design satisfies the principle.

## What explains the differences?

- **S3 and O2 were silent.** Shared implementation state connects file selection with baseline reconciliation in AnalysisScope, although they have separate reasons to change. The coverage reader uses one XML-root string switch for its file formats. Repeated enum or type dispatch cannot see that extension point.
- **L3 produced the only reviewer disagreement.** The recording test double does always refuse the interface capture call. Reviewer B treated that refusal as an actionable substitution problem. In CaptureTurnFixture.Create, lines 27–31 give the recording double to error handling and an independent capture service to the transcript reader. Lines 58–60 configure capture on a mock. For the specified playback test role the adjudicated judgment is no. If the criterion were nominal substitutability in every role, L3 would move from “signal / no” to “signal / yes”.
- **I2 and I3 produced real but intentional differences in use.** Every wake result dispatches to its own visitor operation. The stream coordinator splits starting and reading from terminal cleanup. Both findings identify clients worth inspecting, and neither example demonstrates an interface split is needed.
- **I1 has stronger evidence.** The matrix identifies the read-only speaker using SpeakSafeAsync alone. The code review also found four rejected operations on its playback double. The report names a separate pair of clients as the trigger, so the case is matched at the interface and verified against the read-only speaker’s own matrix entry.
- **D matched the four laboratory policies.** The selected normalizer references System.Text and the selected report reader references System.Xml.Linq. The two control namespaces were absent from their respective files. The owners supplied no corresponding production architecture policy in this experiment.

## Scope and reproducibility

The machine-readable supplement records source commits, source-file digests, reviewer labels, the adjudication and its source locations. Every returned row is identified by principle, exact subject and available capture context. It records the matching file and lines, evidence count and the relevant interface clients. Missing rows remain explicit. Report digests identify the exact local inputs. [Calibration data](calibration.json)

- **sprechen-project** covered 897 of 897 selected files across 11 captures, with 0 compiler errors and 3 unmeasured partial files.
- **self-frozen-project** covered 84 of 84 selected files across 2 captures, with 0 compiler errors and 0 unmeasured partial files.
- **cover-project** covered 47 of 47 selected files across 2 captures, with 0 compiler errors and 1 unmeasured partial files.

All four D probes selected one file under their stated namespace policy. The scope class and complexity cases were assessed on the frozen analyzer revision. The test fixture used to interpret L3 and the protocol definition used to interpret O1 were read from the pinned source outside the reported C# types. Generated partial files, external consumers and unselected configurations can affect whole-project conclusions. The cases were purposefully selected, some share an interface or implementation, and judgments cover only the named roles. These counts do not estimate project-wide precision, recall or an overall SOLID score.

A separate [Serilog and Polly calibration](../../docs/github-solid-calibration.md) examines ten preselected cases and supplementary controls, including a behavioral regression tested before and after its fix.
