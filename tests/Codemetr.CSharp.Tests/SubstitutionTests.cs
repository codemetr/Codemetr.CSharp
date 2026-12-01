namespace Codemetr.CSharp.Tests;

public sealed class SubstitutionTests
{
    [Fact]
    public async Task OnlyUnconditionalFrameworkExceptionsOnContractsAreReported()
    {
        using var dir = new TempDirectory();
        dir.Write("Contracts.cs", "interface I { void M(); } abstract class Base { public abstract int Size { get; } }");
        dir.Write("Types.cs", """
            class Bad : Base, I {
                void I.M() { throw new System.NotSupportedException(); }
                public override int Size => throw new System.NotSupportedException();
                public void Extra() => throw new System.NotSupportedException();
            }
            class Sometimes : I { public void M() { if (System.DateTime.Now.Day == 2) throw new System.NotSupportedException(); } }
            class NotSupportedException : System.Exception {}
            class Other : I { public void M() => throw new NotSupportedException(); }
            """);
        var rows = await SolidCli.Section(dir, "L", "Types.cs");
        Assert.Equal(2, rows.GetArrayLength());
        var contracts = rows.EnumerateArray().Select(row => row.GetProperty("evidence")[0].GetProperty("description").GetString()).ToArray();
        Assert.Contains("I.M()", contracts);
        Assert.Contains("Base.Size", contracts);
        Assert.All(rows.EnumerateArray(), row => Assert.Equal("Types.cs", row.GetProperty("evidence")[0].GetProperty("file").GetString()));
    }
}
