using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class DispatchContextTests
{
    [Fact]
    public async Task ProjectContextsKeepIdenticalTypeNamesInSeparateAssemblies()
    {
        using var root = new TempDirectory();
        foreach (var project in new[] { "One", "Two" })
        {
            root.Write(project + "/Types.cs", "namespace Lib; public enum Mode { On }");
            root.Write(project + "/Consumers.cs", "namespace Lib; class A { int F(Mode m) => m switch { Mode.On => 1, _ => 0 }; }");
            root.Write(project + "/Peer.cs", "namespace Lib; class B { int G(Mode m) => m switch { Mode.On => 3, _ => 2 }; }");
            Capture(root, project);
        }
        File.Copy(Path.Combine(root.Path, "One.json"), Path.Combine(root.Path, "Copy.json"));
        var rows = await SolidCli.Section(root, "O", "One/Consumers.cs", "--dispatch-context", "One.json", "--dispatch-context", "Two.json", "--dispatch-context", "Copy.json");
        var group = Assert.Single(rows.EnumerateArray());
        Assert.Equal("enum Lib.Mode", group.GetProperty("subject").GetString());
        Assert.Equal(["One/Consumers.cs", "One/Peer.cs"], group.GetProperty("evidence").EnumerateArray().Select(e => e.GetProperty("file").GetString()));
        Assert.Equal(2, (await SolidCli.Run(root, "analyze", "--solid-principle", "O", "--dispatch-context", "absent.json")).Exit);
        Assert.Equal(2, (await SolidCli.Run(root, "analyze", "--dispatch-context", "One.json")).Exit);
    }

    [Fact]
    public async Task TypeFilterUsesConditionalDeclarationsInTheCapturedProject()
    {
        using var root = new TempDirectory();
        root.Write("One/Types.cs", "enum Mode { On }");
        root.Write("One/Consumers.cs", "#if PROJECT\nclass A { int F(Mode m) => m switch { Mode.On => 1, _ => 0 }; }\n#endif");
        root.Write("One/Peer.cs", "class B { int G(Mode m) => m switch { Mode.On => 3, _ => 2 }; }");
        Capture(root, "One");
        var rows = await SolidCli.Section(root, "O", "--type", "A", "--dispatch-context", "One.json");
        Assert.Equal("enum Mode", Assert.Single(rows.EnumerateArray()).GetProperty("subject").GetString());
        var missing = await SolidCli.Run(root, "analyze", "--solid-principle", "O", "--type", "Missing", "--dispatch-context", "One.json");
        Assert.Equal(2, missing.Exit);
    }

    static void Capture(TempDirectory root, string project)
    {
        string[] args = ["/define:PROJECT", "/target:library", "/out:" + project + ".dll", "/reference:" + typeof(object).Assembly.Location,
            "Types.cs", "Consumers.cs", "Peer.cs"];
        root.Write(project + ".json", JsonSerializer.Serialize(new {
            Properties = new { MSBuildProjectDirectory = Path.Combine(root.Path, project), AssemblyName = project },
            Items = new { CscCommandLineArgs = args.Select(arg => new { Identity = arg }) }
        }));
    }
}
