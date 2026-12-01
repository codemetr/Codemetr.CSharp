using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class ResponsibilityTests
{
    [Fact]
    public async Task ReportsMethodGroupsAndUnavailableTypes()
    {
        using var dir = new TempDirectory();
        dir.Write("State.cs", "class State { int x,y; void Left() => x++; void Right() => y++; } class Empty {}");
        var rows = await SolidCli.Section(dir, "S");
        Assert.Equal("unavailable", rows[0].GetProperty("status").GetString());
        Assert.Equal("review", rows[1].GetProperty("status").GetString());
        Assert.Equal(2, rows[1].GetProperty("evidence").GetArrayLength());
        var text = await SolidCli.Run(dir, "analyze", "--solid", "--format", "text");
        Assert.Contains("State.Left()", text.Output);
        Assert.Contains("State.Right()", text.Output);
        using var ordinary = JsonDocument.Parse((await SolidCli.Run(dir, "analyze")).Output);
        Assert.False(ordinary.RootElement.TryGetProperty("solid", out _));
    }
}
