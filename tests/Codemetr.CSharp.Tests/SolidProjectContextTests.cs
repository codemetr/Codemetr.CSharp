using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class SolidProjectContextTests
{
    const string Rules = """{ "dependencyBoundaries": [{ "fromNamespace": "Domain", "forbiddenNamespace": "Infra" }] }""";

    [Fact]
    public async Task AllPrinciplesUseTheActualBuildDefinesAndReportTheirScope()
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rules);
        root.Write("Project.cs", """
            #if CAPTURE
            namespace Domain {
                interface I { void Read(); void Write(); }
                class Reader { void F(I d) => d.Read(); }
                class Writer { void F(I d) => d.Write(); }
                class Bad : I { public void Read() => throw new System.NotSupportedException(); public void Write() {} }
                enum Mode { On }
                class Rule {
                    int x; int y;
                    void A() { x++; } void B() { y++; }
                    int C(Mode m) => m switch { Mode.On => 1, _ => 0 };
                    int D(Mode m) => m switch { Mode.On => 2, _ => 0 };
                    Infra.Db Create() => new();
                }
            }
            namespace Infra { class Db {} }
            #endif
            """);
        Capture(root, "Project.cs");
        var run = await SolidCli.Run(root, "analyze", "--solid", "--project-context", "context.json");
        Assert.True(run.Exit == 0, run.Output);
        using var doc = JsonDocument.Parse(run.Output);
        foreach (var key in new[] { "s", "o", "l", "i", "d" })
        {
            var scope = doc.RootElement.GetProperty("solidCoverage").GetProperty(key);
            Assert.Equal("project", scope.GetProperty("context").GetString());
            Assert.Equal(1, scope.GetProperty("coveredFiles").GetInt32());
            Assert.True(scope.GetProperty("coveredTypes").GetInt32() > 0);
            Assert.True(scope.GetProperty("bindingComplete").GetBoolean());
            Assert.True(scope.GetProperty(key == "d" ? "violationObservations" : "reviewObservations").GetInt32() > 0);
            var expected = key == "d" ? "violation" : "review";
            Assert.Contains(doc.RootElement.GetProperty("solid").GetProperty(key).EnumerateArray(),
                row => row.GetProperty("status").GetString() == expected);
        }
        Assert.Equal(1, (await SolidCli.Run(root, "check", "--solid-principle", "D", "--project-context", "context.json")).Exit);
    }

    [Fact]
    public async Task BoundaryVerdictUsesProjectDiagnosticsAndDetectsMissingCoverage()
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rules);
        root.Write("Project.cs", "#if CAPTURE\nnamespace Domain { class Order {} }\n#else\nclass Broken : Missing {}\n#endif");
        Capture(root, "Project.cs");
        var args = new[] { "check", "--solid-principle", "D", "--project-context", "context.json" };
        Assert.Equal(0, (await SolidCli.Run(root, args)).Exit);
        root.Write("Outside.cs", "class Outside {}");
        Assert.Equal(2, (await SolidCli.Run(root, args)).Exit);
        Assert.Equal(0, (await SolidCli.Run(root, [.. args, "Project.cs"])).Exit);
        root.Write("Project.cs", "#if CAPTURE\nnamespace Domain { class Broken : Missing {} }\n#endif");
        Assert.Equal(2, (await SolidCli.Run(root, [.. args, "Project.cs"])).Exit);
    }

    [Fact]
    public async Task ParseFailuresAndFilesMissingFromAllCapturesAreDistinguishable()
    {
        using var root = new TempDirectory();
        root.Write("Project.cs", "#if CAPTURE\nclass Broken { void F( }\n#else\nclass Good {}\n#endif");
        root.Write("Uncaptured.cs", "class Uncaptured {}");
        Capture(root, "Project.cs");
        var run = await SolidCli.Run(root, "analyze", "--solid-principle", "D", "--project-context", "context.json");
        using var doc = JsonDocument.Parse(run.Output);
        var scope = doc.RootElement.GetProperty("solidCoverage").GetProperty("d");
        Assert.False(scope.GetProperty("bindingComplete").GetBoolean());
        Assert.Equal(0, scope.GetProperty("coveredFiles").GetInt32());
        Assert.Equal(["Project.cs", "Uncaptured.cs"], scope.GetProperty("uncoveredFiles").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(["Project.cs"], scope.GetProperty("unparsedFiles").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task LegacyDispatchContextOnlyChangesOScope()
    {
        using var root = new TempDirectory();
        root.Write("App.cs", "class App {}");
        Capture(root, "App.cs");
        var run = await SolidCli.Run(root, "analyze", "--solid", "--dispatch-context", "context.json");
        using var report = JsonDocument.Parse(run.Output);
        var coverage = report.RootElement.GetProperty("solidCoverage");
        Assert.Equal("source", coverage.GetProperty("s").GetProperty("context").GetString());
        Assert.Equal("project", coverage.GetProperty("o").GetProperty("context").GetString());
        Assert.Equal(2, (await SolidCli.Run(root, "analyze", "--solid", "--dispatch-context", "context.json", "--project-context", "context.json")).Exit);
        Assert.Equal(2, (await SolidCli.Run(root, "analyze", "--project-context", "context.json")).Exit);
    }

    [Fact]
    public async Task ProjectAnalysisIncludesExplicitlySelectedLinkedSources()
    {
        using var root = new TempDirectory();
        using var shared = new TempDirectory();
        root.Write("codemetr.json", Rules);
        root.Write("Types.cs", "public enum Mode { On } namespace Infra { public class Db {} }");
        var first = Path.GetRelativePath(root.Path, shared.Write("First.cs", """
            namespace Domain;
            class First {
                Infra.Db Create() => new();
                int Read(Mode mode) => mode switch { Mode.On => 1, _ => 0 };
            }
            """)).Replace(Path.DirectorySeparatorChar, '/');
        var peer = Path.GetRelativePath(root.Path, shared.Write("Peer.cs", """
            class Peer { int Read(Mode mode) => mode switch { Mode.On => 1, _ => 0 }; }
            """)).Replace(Path.DirectorySeparatorChar, '/');
        Capture(root, "Types.cs", first, peer);

        var check = await SolidCli.Run(root, "check", "--solid-principle", "D", "--project-context", "context.json", first);
        Assert.Equal(1, check.Exit);
        using var report = JsonDocument.Parse(check.Output);
        var coverage = report.RootElement.GetProperty("solidCoverage").GetProperty("d");
        Assert.Equal(1, coverage.GetProperty("coveredFiles").GetInt32());
        Assert.Equal(1, coverage.GetProperty("coveredTypes").GetInt32());
        var evidence = report.RootElement.GetProperty("solid").GetProperty("d")[0].GetProperty("evidence");
        Assert.All(evidence.EnumerateArray(), site => Assert.Equal(first, site.GetProperty("file").GetString()));

        var oneSite = await SolidCli.Section(root, "O", "--project-context", "context.json", first);
        Assert.Empty(oneSite.EnumerateArray());
        var bothSites = await SolidCli.Section(root, "O", "--project-context", "context.json", first, peer);
        Assert.Equal(2, Assert.Single(bothSites.EnumerateArray()).GetProperty("evidence").GetArrayLength());
    }

    static void Capture(TempDirectory root, params string[] sources)
    {
        string[] args = ["/define:CAPTURE", "/target:library", "/reference:" + typeof(object).Assembly.Location, .. sources];
        root.Write("context.json", JsonSerializer.Serialize(new {
            Properties = new { MSBuildProjectDirectory = root.Path, AssemblyName = "App" },
            Items = new { CscCommandLineArgs = args.Select(arg => new {Identity=arg}) }
        }));
    }
}
