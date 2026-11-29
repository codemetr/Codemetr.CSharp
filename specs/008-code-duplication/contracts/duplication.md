# Duplication report contract

`codemetr-csharp analyze [PATH...] --duplication [--duplication-min-tokens N]`

- Default N is 50. N must be a positive integer, with the flag present.
- The options are valid on `analyze`. The file metric rejects `--type`.
- Full scope is `repository`. Explicit paths or a file list use
  `selection`. An empty selection does no clone scan. Explicit files outside
  the root, if selected by the existing CLI, also enter the corpus.
- JSON schema 1 adds `duplication` when requested. It contains
  `scope`, `minimumTokens`, `corpusFileCount`, `files`
  (`file`, `occurrenceCount`), `filesWithClones`,
  `filePercentage`, `groups` (`tokenCount`, `occurrences`),
  `unparsedFiles` and `inactiveFiles`. An unmeasurable percentage is
  explicitly null. Occurrences carry `file`, `startLine`, `startColumn`,
  `endLine` and `endColumn`.
- Text renders the same counts and all source locations. Findings are advisory.
- The library takes source documents and an optional set of focused paths. It
  evaluates eligible C# source; CLI source collection enforces repository exclusions.
