# Verify line duplication

```bash
codemetr-csharp analyze --duplication --format text
codemetr-csharp analyze --duplication --format json | jq '.duplication.lineDuplication'
git -c core.quotePath=false diff --name-only HEAD |
  codemetr-csharp analyze --files-from - --duplication
```

Inspect per-file and total eligible and duplicated lines. A focused report
can show an unselected counterpart while computing line counts only from
selected files.
