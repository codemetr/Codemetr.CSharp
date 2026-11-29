# Verify C# code duplication

From a source repository, using the Codemetr CLI built from this feature:

```bash
codemetr-csharp analyze --duplication --format text
codemetr-csharp analyze --duplication --duplication-min-tokens 75 --format json
git -c core.quotePath=false diff --name-only HEAD |
  codemetr-csharp analyze --files-from - --duplication --format text
```

Confirm that focused matches can show originals in unchanged files. Compare JSON
from repeated runs, and check that the normal report omits the opt-in field.
