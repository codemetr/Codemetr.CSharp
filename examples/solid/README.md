# Review and enforce SOLID evidence

A small archive library exposes a read/write contract, two clients, a read-only implementation and a preview. Its domain namespace must not depend on its storage namespace. Use the [example setup](../README.md) to install the published 0.5.0 tool. Run these commands from the repository root with .NET 10.

## Capture the build and inspect the findings

```bash
dotnet msbuild scripts/capture-solid-project.proj \
  -p:CaptureProject=examples/solid/ArchiveExample.csproj \
  -p:CaptureOutput=examples/solid/artifacts/context.json
codemetr-csharp analyze src --root examples/solid \
  --solid --project-context artifacts/context.json
```

The capture builds the Release configuration. Both commands exit 0. The CLI resolves `src` and `artifacts/context.json` relative to `examples/solid`. In the JSON output, each `solidCoverage` entry has `context: "project"`, `bindingComplete: true`, three covered files and zero compilation errors. The rows under `solid` explain the findings.

| Principle | Finding in this project |
| --- | --- |
| S | `TransferCounts` updates two independent fields. `ReadOnlyArchive` has one method that reads its captured text and another that rejects writes. Each type has disconnected method groups marked `review`. |
| O | `Extension` and `MediaType` both switch on `Format`. Review both mappings when adding a format. |
| L | `ReadOnlyArchive.Write` directly throws `NotSupportedException`. Check whether the `IArchive` contract permits a read-only implementation. |
| I | `Reader` uses only `IArchive.Read` and `Writer` uses only `IArchive.Write`. Consider whether each client needs the full interface. |
| D | `Preview.ReadTitle` constructs `Archive.Storage.ReadOnlyArchive`. The `violation` row identifies `src/Preview.cs` and the dependency forbidden by [the example configuration](codemetr.json). |

## Run the boundary gate

```bash
codemetr-csharp check src --root examples/solid \
  --solid-principle D --project-context artifacts/context.json
```

The supplied example exits **1**. The D finding is under `solid.d`. The ordinary structural rules pass. S, O, L and I supply evidence for engineering review.

To try a passing full-project gate, change `ReadTitle` in `src/Preview.cs` to accept the domain interface.

```csharp
public string ReadTitle(IArchive archive) => archive.Read();
```

Repeat the capture and the same `check` command. It now exits **0** with an `observed` D row and no forbidden references. An incomplete compiler capture or an input error can produce exit **2**. The [SOLID guide](../../docs/solid-observations.md) describes the scope and limits of each principle.
