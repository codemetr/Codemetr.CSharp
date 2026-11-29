# Research: C# code duplication

- Use Roslyn tokens to keep C# syntax support consistent with Codemetr's
  existing parser. PMD-CPD is Codacy's engine. The native engine needs no Java
  and has its own match and counting rules.
- Use fixed-width rolling hashes to index candidate positions. Confirm equal
  tokens before extending a match, and confirm full sequences when grouping.
  Tokenized sources use integer IDs, keeping comparison independent of source
  formatting. Partition each seed's occurrences by previous token so repeated
  interior windows do not cause all-pairs extension.
- Extend starting positions with distinct preceding tokens or a file boundary
  to the longest common rightward span. For a same-file pair, cap the span at
  the distance between its starts. Group pairs with the same full sequence and
  union their occurrences. Keep all distinct groups that reach the threshold.
- The full repository corpus uses normal source collection. Compilation-only
  context can contain excluded and generated sources and is unsuitable as a
  clone corpus. A targeted report projects full matching onto selected files.
- Report syntax-invalid inputs separately from files that contain inactive
  sections. Preserve exit semantics for the primary analysis.
