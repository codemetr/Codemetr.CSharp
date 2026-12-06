using System.Text.Json;
using Codemetr.CSharp.Tool;

namespace Codemetr.CSharp.Tests;

public sealed class DuplicationCompareCliTests
{
    [Fact]
    public async Task RepeatedLineWithDifferentCloneStatusDoesNotProduceExactPositions()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        const string clone = "One();\nTwo();";
        before.Write("A.cs", clone);
        before.Write("B.cs", clone);
        after.Write("A.cs", "One();\n" + clone);
        after.Write("B.cs", clone);
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["compare", "--before", before.Path, "--after", after.Path, "--duplication-min-tokens", "8"],
            TextReader.Null, output, error);

        Assert.True(exit == 0, error.ToString());
        using var json = JsonDocument.Parse(output.ToString());
        var duplication = json.RootElement.GetProperty("duplication");
        Assert.Equal(4, duplication.GetProperty("before").GetProperty("duplicatedLines").GetInt32());
        Assert.Equal(4, duplication.GetProperty("after").GetProperty("duplicatedLines").GetInt32());
        Assert.Empty(duplication.GetProperty("files").EnumerateArray());
        Assert.Equal("A.cs", Assert.Single(duplication.GetProperty("uncomparedFiles").EnumerateArray()).GetString());
    }
}
