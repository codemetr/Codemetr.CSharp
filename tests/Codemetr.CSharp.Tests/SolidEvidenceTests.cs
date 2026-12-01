namespace Codemetr.CSharp.Tests;

public sealed class SolidEvidenceTests
{
    [Fact]
    public async Task MemberReceiverUsesItsOwnField()
    {
        using var dir = new TempDirectory();
        dir.Write("Receivers.cs", """
            class Own {
                readonly System.Collections.Generic.List<int> items = new();
                void Put() => items[0] = 1;
                void Remove() => items.Clear();
            }
            class Other {
                readonly System.Collections.Generic.List<int> items = new();
                void Put() => items[0] = 1;
                void Remove(Other other) => other.items.Clear();
            }
            """);
        var rows = await SolidCli.Section(dir, "S");
        Assert.Equal("review", rows[0].GetProperty("status").GetString());
        Assert.Equal("observed", rows[1].GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("m switch { Mode.ExternalOnly => 1, _ => 0 }", true)]
    [InlineData("m switch { Mode.On => MissingResult(), _ => 0 }", false)]
    public async Task EnumEvidenceRequiresBoundLabelsButNotArmResults(string body, bool unavailable)
    {
        using var dir = new TempDirectory();
        dir.Write("Base.cs", "global using Core; namespace Core { enum Mode { On } } class A { int F(Mode m) => m switch { Mode.On => 1, _ => 0 }; }");
        dir.Write("Peer.cs", $"using Generated; class Peer {{ int F(Mode m) => {body}; }}");
        var rows = await SolidCli.Section(dir, "O", "Peer.cs");
        var row = Assert.Single(rows.EnumerateArray());
        Assert.Equal(unavailable ? "unavailable" : "review", row.GetProperty("status").GetString());
        Assert.Equal(unavailable ? 1 : 2, row.GetProperty("evidence").GetArrayLength());
    }

    [Fact]
    public async Task RejectingDefaultIsReportedOnceAtTheContract()
    {
        using var dir = new TempDirectory();
        dir.Write("Contracts.cs", """
            abstract class Reader {
                public virtual int Read() => throw new System.NotSupportedException();
                public int Helper() => throw new System.NotSupportedException();
            }
            class Inherits : Reader {}
            class Works : Reader { public override int Read() => 1; }
            interface IDefault { int Value => throw new System.NotSupportedException(); }
            """);
        var rows = await SolidCli.Section(dir, "L");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.All(rows.EnumerateArray(), row => Assert.Contains("default", row.GetProperty("detail").GetString()));
        Assert.Contains(rows.EnumerateArray(), row => row.GetProperty("subject").GetString() == "Reader.Read()");
    }
}
