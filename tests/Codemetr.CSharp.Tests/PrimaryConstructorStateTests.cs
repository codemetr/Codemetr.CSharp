namespace Codemetr.CSharp.Tests;

public sealed class PrimaryConstructorStateTests
{
    [Theory]
    [InlineData("int Read() => dependency; int Compare() => dependency + 1;", "observed")]
    [InlineData("int Read() => dependency; int Compare(int dependency) => dependency;", "review")]
    [InlineData("int Read() => nameof(dependency).Length; int Compare() => 0;", "unavailable")]
    [InlineData("int Read(int dependency) => dependency; int Compare() => 0;", "unavailable")]
    [InlineData("Service Create() => new Service(dependency: 2); int Compare() => 0;", "unavailable")]
    public async Task OnlyCapturedInstanceParametersSupplyResponsibilityState(string methods, string expected)
    {
        using var root = new TempDirectory();
        root.Write("Service.cs", $"class Service(int dependency) {{ {methods} }}");
        var rows = await SolidCli.Section(root, "S", "--type", "Service");
        Assert.Equal(expected, rows[0].GetProperty("status").GetString());
        var ordinary = Source.Analyze($"class Service(int dependency) {{ {methods} }}").Cohesion.Single();
        Assert.False(ordinary.Applicable);
    }
}
