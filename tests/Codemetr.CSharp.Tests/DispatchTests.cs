namespace Codemetr.CSharp.Tests;

public sealed class DispatchTests
{
    [Fact]
    public async Task RepeatedDispatchRetainsUnselectedCounterparts()
    {
        using var dir = new TempDirectory();
        dir.Write("Types.cs", "enum Mode { A, B } enum Other { A, B }");
        const string expression = "int F(Mode m) => m switch { Mode.A => 0, _ => 1 };";
        const string patterns = "int G(object x) => x switch { string s => 1, int i => 2, _ => 0 };";
        dir.Write("A.cs", $"class A {{ {expression} {patterns} }}");
        dir.Write("B.cs", $"class B {{ {patterns} int F(Mode m) {{ switch(m) {{ case Mode.A: return 0; default: return 1; }} }} }}");
        dir.Write("C.cs", $"class C {{ {expression.Replace("Mode", "Other")} }}");
        dir.Write("D.g.cs", $"class D {{ {expression} }}");
        var rows = await SolidCli.Section(dir, "O", "A.cs");
        Assert.Equal(2, rows.GetArrayLength());
        foreach (var row in rows.EnumerateArray())
            Assert.Equal(["A.cs", "B.cs"], row.GetProperty("evidence").EnumerateArray().Select(e => e.GetProperty("file").GetString()));
        Assert.Empty((await SolidCli.Section(dir, "O", "C.cs")).EnumerateArray());
    }
}
