# Use the analysis library from C#

`Codemetr.CSharp` is the Roslyn-based library bundled in the
`Codemetr.CSharp.Tool` package. The release workflow publishes the CLI package.
To call the library in your own .NET 10 project, add a reference to
[`src/Codemetr.CSharp/Codemetr.CSharp.csproj`](../src/Codemetr.CSharp/Codemetr.CSharp.csproj)
from a source checkout at the revision you want to use.

Load the repository's configuration, collect selected sources and compilation
context, then measure matching types. In this example, `root` is the repository's
absolute path and `codemetr.json` exists there.

```csharp
using Codemetr.CSharp;

var config = CodemetrConfig.Load(Path.Combine(root, CodemetrConfig.FileName));
var documents = SourceCollector.Collect(root, ["src"], config.Exclude);
var context = SourceCollector.CollectContext(root, config.Context);
var result = CodeAnalyzer.Analyze(documents, context,
    typeQuery: "OrderService", cancellationToken: default, excluded: config.Exclude);
var violations = config.AggregatePartialTypes
    ? GuardEvaluator.EvaluateWhole(result.WholeTypes, config)
    : GuardEvaluator.Evaluate(result.Types, config);
```

`result.Types` contains per-declaration metrics. The evaluator returns
violations before comparison against any baseline. Check `result.ParseErrors`
before using the metrics as a quality gate.

For clone detection and the newer SOLID library entry points on `main`, see the
[measurement reference](measurement-definitions.md).
