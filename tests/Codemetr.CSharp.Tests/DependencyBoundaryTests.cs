using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class DependencyBoundaryTests
{
    const string Config = """{"dependencyBoundaries":[{"fromNamespace":"App.Domain","forbiddenNamespace":"App.Infrastructure"}]}""";

    [Fact]
    public async Task ConfiguredGateSeparatesPolicyFromWiring()
    {
        using var dir = new TempDirectory();
        dir.Write("codemetr.json", Config);
        dir.Write("Detail.cs", "namespace App.Infrastructure.Sql { public class Db {} } namespace App.InfrastructureX { public class DTO {} }");
        dir.Write("Domain.cs", "namespace App.Domain.Orders; class Order { public App.Infrastructure.Sql.Db Load() => new(); }");
        dir.Write("Allowed.cs", "namespace App.Domain; class Allowed { App.InfrastructureX.DTO Load() => new(); }");
        dir.Write("Startup.cs", "namespace App; class Startup { App.Infrastructure.Sql.Db Open() => new(); }");
        var rows = await SolidCli.Section(dir, "D", "Domain.cs");
        Assert.Contains(rows.EnumerateArray(), row => row.GetProperty("status").GetString() == "violation"
            && row.GetProperty("evidence")[0].GetProperty("file").GetString() == "Domain.cs");
        var blocked = await SolidCli.Run(dir, "check", "--solid-principle", "D");
        Assert.Equal(1, blocked.Exit);
        using var json = JsonDocument.Parse(blocked.Output);
        Assert.False(json.RootElement.GetProperty("passed").GetBoolean());
        Assert.Equal(0, (await SolidCli.Run(dir, "check")).Exit);
        Assert.Equal(0, (await SolidCli.Run(dir, "check", "--solid-principle", "D", "Allowed.cs", "Startup.cs")).Exit);
        Assert.Equal(2, (await SolidCli.Run(dir, "baseline", "--solid-principle", "D")).Exit);
    }

    [Fact]
    public async Task SelectionIncludesTheOtherPartialPartAndMakesInactiveContextInconclusive()
    {
        using var dir = new TempDirectory();
        dir.Write("codemetr.json", Config);
        dir.Write("Part.cs", "namespace App.Domain; partial class Order {}");
        dir.Write("Other.cs", "using Storage = App.Infrastructure.Db; namespace App.Domain; partial class Order { Storage Open() => new(); }");
        dir.Write("Detail.cs", "namespace App.Infrastructure; class Db {}");
        var rows = await SolidCli.Section(dir, "D", "Part.cs");
        Assert.Contains(rows[0].GetProperty("evidence").EnumerateArray(), site => site.GetProperty("file").GetString() == "Other.cs");
        dir.Write("Other.cs", "#if BUILD_ONLY\nnamespace App.Domain; partial class Order { App.Infrastructure.Db Open() => new(); }\n#endif");
        Assert.Equal(2, (await SolidCli.Run(dir, "check", "--solid-principle", "D", "Part.cs")).Exit);
    }

    [Fact]
    public async Task AllPrinciplesAreIndependentlyAddressableInBothFormats()
    {
        using var dir = new TempDirectory();
        dir.Write("Source.cs", "namespace App.Domain; class Order {}");
        var all = await SolidCli.Run(dir, "analyze", "--solid");
        using var json = JsonDocument.Parse(all.Output);
        var solid = json.RootElement.GetProperty("solid");
        foreach (var letter in "SOLID")
        {
            var key = char.ToLowerInvariant(letter).ToString();
            Assert.Equal(solid.GetProperty(key).GetRawText(), (await SolidCli.Section(dir, key)).GetRawText());
            var text = await SolidCli.Run(dir, "analyze", "--solid-principle", key, "--format", "text");
            Assert.Contains($"SOLID {letter}:", text.Output);
        }
    }

    [Fact]
    public async Task UnavailableEvidenceCannotPassTheExplicitGate()
    {
        using var dir = new TempDirectory();
        dir.Write("Domain.cs", "namespace App.Domain; class Order { MissingType Load() => new(); }");
        Assert.Equal(2, (await SolidCli.Run(dir, "check", "--solid-principle", "D")).Exit);
        dir.Write("codemetr.json", Config);
        var rows = await SolidCli.Section(dir, "D");
        Assert.Contains(rows.EnumerateArray(), row => row.GetProperty("status").GetString() == "unavailable");
        Assert.Equal(2, (await SolidCli.Run(dir, "check", "--solid-principle", "D")).Exit);
        dir.Write("codemetr.json", """{"dependencyBoundaries":[{"fromNamespace":" ","forbiddenNamespace":"App.Infrastructure"}]}""");
        Assert.Equal(2, (await SolidCli.Run(dir, "analyze", "--solid")).Exit);
    }
}
