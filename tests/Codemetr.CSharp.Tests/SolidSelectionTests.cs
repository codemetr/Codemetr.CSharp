using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp.Tests;

public sealed class SolidSelectionTests
{
    [Fact]
    public async Task AddingAFileListKeepsAnExplicitWholeRootSelection()
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", """{"dependencyBoundaries":[{"fromNamespace":"Absent","forbiddenNamespace":"Infra"}]}""");
        root.Write("Subject.cs", "namespace Domain; class Service {}");
        var list = root.Write("files.txt", "Subject.cs");
        var options = new[] { "check", "--solid-principle", "D", "--files-from", list };

        Assert.Equal(0, (await SolidCli.Run(root, options)).Exit);
        Assert.Equal(2, (await SolidCli.Run(root, [.. options, "."])).Exit);
    }

    [Fact]
    public void LegacyDispatchAnalysisReportsAnUnmatchedTypeToLibraryCallers()
    {
        var source = new SourceDocument("Subject.cs", "class Subject {}");
        var project = CSharpCompilation.Create("App", [CSharpSyntaxTree.ParseText(source.Text, path: source.Path)],
            PlatformReferences.All, new CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary));
        var error = Assert.Throws<InvalidDataException>(() =>
            SolidAnalysis.Analyze([source], [], "Missing", new(), "O", [project], default));
        Assert.Contains("Missing", error.Message);
    }
}
