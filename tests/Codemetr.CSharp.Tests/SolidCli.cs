using System.Text.Json;
using Codemetr.CSharp.Tool;

namespace Codemetr.CSharp.Tests;

internal static class SolidCli
{
    internal static async Task<(int Exit, string Output)> Run(TempDirectory dir, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync([.. args, "--root", dir.Path], TextReader.Null, output, error);
        return (exit, exit == 2 ? error.ToString() : output.ToString());
    }

    internal static async Task<JsonElement> Section(TempDirectory dir, string principle, params string[] selection)
    {
        var result = await Run(dir, ["analyze", "--solid-principle", principle, .. selection]);
        Assert.True(result.Exit == 0, result.Output);
        using var json = JsonDocument.Parse(result.Output);
        return json.RootElement.GetProperty("solid").GetProperty(principle.ToLowerInvariant()).Clone();
    }
}
