# Reading SOLID results against Serilog and Polly

Two source readers judged ten cases before seeing Codemetr output, using Serilog v4.3.0, Polly 8.5.2 and the historical revisions identified below. Each asked whether a specific client, contract or dependency warranted a change. They agreed on nine. The exception was Serilog’s `ILogger`, where the answer depended on the target framework. The cases were chosen deliberately, two per principle, without a separate holdout. The supplementary controls sit outside that count. This selection supports case-level interpretation only.

## The ten preselected cases

A and B are the two premeasurement judgments of **need for change**. The row column gives the result for the named subject or source site. Both analyzer runs gave the same result there. The final column gives the conclusion after checking source, callers, tests or project references. The case reference includes the capture and pinned evidence for each entry. [Calibration data](../specs/020-solid-project-evidence/github-calibration.json)

| Principle and source | A / B | Matched row | What the source supports |
| --- | --- | --- | --- |
| S · [Serilog message template parser][parser] | no / no | unavailable | Parsing a property and treating malformed syntax as text serve one grammar. The type lacks the instance state required by S. |
| S · [Polly circuit state controller][controller] | no / no | observed | A state transition must coordinate timing, state and notification. The controller delegates the decision to its circuit behavior. |
| O · [Serilog value visitor][visitor] | no / no | no matching row | A visitor override adds an operation over existing value kinds. Adding a new value kind would change the question. |
| O · [Polly rate-limiter registration][limiter] | no / no | no matching row | The separate rate-limiting package uses the core builder’s `AddStrategy` extension point. |
| L · [Serilog safe aggregate sink][sink] | no / no | no matching row | `WriteTo` continues delivering after a sink fails. The audit path uses a different aggregate and propagates failure. |
| L · [Polly chaos outcome strategy before PR 2101][chaos] | yes / yes | no matching row | The override mishandled both a missing outcome and an injected exception. The paired tests below confirm a behavioral false negative. |
| I · [Serilog ILogger][logger], netstandard2.0 | yes / unclear | review | The burden on a one-method implementer is real on this target. The reported trigger is a difference between two callers. |
| I · [Polly synchronous cache provider][cache], net6.0 | no / no | observed | The cache engine reads with `TryGet` and conditionally writes with `Put`. Async clients use their own contract. |
| D · [Serilog logger and file sink][core] | no / no | observed | The logger uses the core sink contract. The file-sink package references Serilog. |
| D · [Polly core registry and DI adapter][adapter] | no / no | observed | The DI package depends on the core registry. Its adapter itself declares types in namespace `Polly`. |

Of the ten matches, **one** was a review hint, **four** were observed rows without a hint, **four** had no matching row, and **one** was unavailable for that subject. “No matching row” refers to the selected site within its principle, even if other sites produced findings. Each D case also had a scope-level unavailable row in the original run.

## Controls that change how to read a row

- **An S review with one responsibility.** The stack enumerator was selected after inspecting Serilog’s results. Its S row groups `MoveNext` with `Reset` and places the empty `Dispose` in a group of its own. All three implement one cursor contract. Reading the row as a request to split the type would be a false positive. The context test exercises the observable order of enrichment. [Enumerator][enumerator] · [caller][enricher-caller] · [ordering test][enricher-test]
- **An S review can name the right class and miss the method.** Both readers found that the old static `Wrap` coupled sink creation, wrapper lifetime and minimum-level registration. A batching client needed the constructed sink on its own. Both judged that `CreateSink`, `Wrap` and registration through `Sink` addressed that need. The class moved from **review** to **observed**. Its original row isolated the instance method `Conditional` from the `Logger` and `Sink` overloads. Static `Wrap` never participated in that grouping. Six focused tests passed on the revised net8.0 build. [PR 2060][wrap-pr] · [old Wrap][wrap-before] · [revised API][wrap-after] · [tests][wrap-tests]
- **The same I review can have different consequences.** On both Serilog targets, `SecondaryLoggerSink` uses `Write(LogEvent)` and `LoggerExtensions` uses `ForContext` and `IsEnabled`. The same one-method implementation compiled against the net8.0 assembly, whose interface supplies default implementations. Against the netstandard2.0 assembly it produced 78 CS0535 errors. The caller matrix alone cannot decide the implementer’s burden. [Issue 861][logger-issue] · [PR 1435][logger-pr] · [target definitions][frameworks] · [upstream decorator][decorator]
- **L can miss a tested contract failure.** Polly’s `ExecuteCore` must return failures in an `Outcome`. Before PR 2101 a permitted null generator result threw on nullable access, and an injected exception became a successful default result. The fixed override delegates to the original callback on null and preserves an exception outcome. The same two net8.0 regression tests failed before and passed after the fix. Neither revision produced a matching L row. L looks for a direct `throw new NotSupportedException` and these failures arise from control flow. [Base contract][contract] · [PR 2101][chaos-pr] · [fixed override][fixed] · [regression tests][regressions]
- **D answers a namespace question.** The rules probed `Serilog → Serilog.Sinks.File` across 113 core source types and `Polly → Microsoft.Extensions.DependencyInjection` across 180 Polly.Core source types. Both rows contained zero forbidden references. Package direction required checking the project files. Serilog.Sinks.File v7.0.0 references Serilog. Polly.Extensions references Polly.Core, whose project declares no direct reference to the adapter or either DI package. A rule forbidding namespace `Polly.Extensions` would miss adapter types declared in `Polly`. [Serilog core project][serilog-project] · [file-sink project][file-project] · [Polly DI design][di-design] · [adapter project][ext-project] · [core project][polly-project]

## Analyzer and binding scope

The original analysis used development commit [a2b6e375][analyzer] with project compiler captures. Public tool 0.4.1 lacked `--solid`. Every signed project produced CS7027 when the analyzer reconstructed its compilation, so every original scope had `bindingComplete: false`. In particular, both original D gates were inconclusive despite their observed boundary rows.

A diagnostic-only replay used identical inputs and supplied a `DesktopStrongNameProvider` to the captured compilation options. Compiler errors fell to zero. Eight of nine replay scopes had complete binding. The ninth covered all 197 selected files across Polly.Core, Polly.Extensions and Polly.RateLimiting but still had one unmeasured generated partial file in Polly.Extensions. Its S controller and O registration cases were in the other two projects. The replay helps isolate the signing limitation. It describes a modified analyzer.

The earlier study has its own cases, judgments and totals. [Historical 17-case calibration](../specs/020-solid-project-evidence/calibration.md)

[parser]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Parsing/MessageTemplateParser.cs#L17-L75
[controller]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/src/Polly.Core/CircuitBreaker/Controller/CircuitStateController.cs#L5-L46
[visitor]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Data/LogEventPropertyValueVisitor.cs#L35-L62
[limiter]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/src/Polly.RateLimiting/RateLimiterResiliencePipelineBuilderExtensions.cs#L101-L127
[sink]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Core/Sinks/SafeAggregateSink.cs#L17-L40
[chaos]: https://github.com/App-vNext/Polly/blob/66e97a0a596933e222e0e79ba4585ec0cbd0578f/src/Polly.Core/Simmy/Outcomes/ChaosOutcomeStrategy.cs#L19-L44
[logger]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/ILogger.cs#L126-L151
[cache]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/src/Polly/Caching/ISyncCacheProvider.cs#L31-L54
[core]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Core/Logger.cs#L26-L55
[adapter]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/src/Polly.Extensions/DependencyInjection/PollyServiceCollectionExtensions.cs#L62-L84
[enumerator]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Context/EnricherStack.cs#L55-L89
[enricher-caller]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Context/LogContext.cs#L201-L211
[enricher-test]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/test/Serilog.Tests/Context/LogContextTests.cs#L140-L168
[wrap-pr]: https://github.com/serilog/serilog/pull/2060
[wrap-before]: https://github.com/serilog/serilog/blob/73325f64a1e4192751c3c067a300c1f541a7d443/src/Serilog/Configuration/LoggerSinkConfiguration.cs#L268-L314
[wrap-after]: https://github.com/serilog/serilog/blob/e28690fa779f6cf6a437d260d5cab25eca683e1b/src/Serilog/Configuration/LoggerSinkConfiguration.cs#L291-L345
[wrap-tests]: https://github.com/serilog/serilog/blob/e28690fa779f6cf6a437d260d5cab25eca683e1b/test/Serilog.Tests/Configuration/LoggerSinkConfigurationTests.cs
[logger-issue]: https://github.com/serilog/serilog/issues/861
[logger-pr]: https://github.com/serilog/serilog/pull/1435
[frameworks]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Serilog.csproj#L24-L46
[decorator]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/test/Serilog.Tests/Support/DelegatingLogger.cs#L1-L21
[contract]: https://github.com/App-vNext/Polly/blob/66e97a0a596933e222e0e79ba4585ec0cbd0578f/src/Polly.Core/ResilienceStrategy.TResult.cs#L20-L30
[chaos-pr]: https://github.com/App-vNext/Polly/pull/2101
[fixed]: https://github.com/App-vNext/Polly/blob/41d27ff055df2175d6b048a823d3131158ff20b1/src/Polly.Core/Simmy/Outcomes/ChaosOutcomeStrategy.cs#L19-L46
[regressions]: https://github.com/App-vNext/Polly/blob/41d27ff055df2175d6b048a823d3131158ff20b1/test/Polly.Core.Tests/Simmy/Outcomes/ChaosOutcomeStrategyTests.cs#L158-L216
[serilog-project]: https://github.com/serilog/serilog/blob/1b461379f4e218a939d5c94897df2a1dbbf90573/src/Serilog/Serilog.csproj#L48-L76
[file-project]: https://github.com/serilog/serilog-sinks-file/blob/53280f51d74deaa3e1bcde686a1653737832422d/src/Serilog.Sinks.File/Serilog.Sinks.File.csproj#L18-L22
[di-design]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/docs/advanced/dependency-injection.md#L3-L15
[ext-project]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/src/Polly.Extensions/Polly.Extensions.csproj#L32-L40
[polly-project]: https://github.com/App-vNext/Polly/blob/a953ba8119074d7f63cc69643d4ef1d1de52ee3f/src/Polly.Core/Polly.Core.csproj#L22-L37
[analyzer]: https://github.com/codemetr/Codemetr.CSharp/commit/a2b6e37527efa031e5a730498e5478be15ad9cce
