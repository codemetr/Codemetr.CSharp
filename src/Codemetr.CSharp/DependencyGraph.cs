namespace Codemetr.CSharp;

/// <summary>Source-level dependencies; never a claim about runtime DI, plugins, project or package graphs.</summary>
public sealed record DependencyGraph(string Scope, IReadOnlyList<DependencyNode> Types,
    IReadOnlyList<DependencyCycle> TypeCycles, IReadOnlyList<DependencyCycle> NamespaceCycles,
    IReadOnlyList<string> AmbiguousTypes)
{
    /// <summary>Builds the induced selected graph, excluding ambiguous duplicate type names.</summary>
    public static DependencyGraph Build(IReadOnlyList<TypeMetrics> metrics, IReadOnlyCollection<string>? contextTypes = null) =>
        Build(metrics, contextTypes, captureLocations: false).Graph;

    internal static (DependencyGraph Graph, IReadOnlyDictionary<string, Dictionary<string, ReferenceLocation>>? Locations) Build(
        IReadOnlyList<TypeMetrics> metrics, IReadOnlyCollection<string>? contextTypes, bool captureLocations)
    {
        var groups = metrics.GroupBy(type => type.FullName, StringComparer.Ordinal).ToArray();
        var ambiguous = groups.Where(group => group.Count() != 1).Select(group => group.Key).Order(StringComparer.Ordinal).ToArray();
        var unique = groups.Where(group => group.Count() == 1).Select(group => group.Single()).ToArray();
        var names = unique.Select(type => type.FullName).ToHashSet(StringComparer.Ordinal);
        var context = (contextTypes ?? []).ToHashSet(StringComparer.Ordinal);
        var verified = captureLocations ? BoundTypeReferences.Project(unique) : null;
        var edges = unique.ToDictionary(type => type.FullName, type => Targets(type, names, verified), StringComparer.Ordinal);
        var nodes = unique.Select(type => Node(type, names, context, edges))
            .OrderBy(node => node.Type, StringComparer.Ordinal).ToArray();
        return (new("induced selected source types; fan-in and cycle absence are scope-limited", nodes,
            StrongComponents.Cycles(edges), StrongComponents.Cycles(NamespaceEdges(nodes)), ambiguous), verified);
    }

    static string[] Targets(TypeMetrics type, HashSet<string> names,
        IReadOnlyDictionary<string, Dictionary<string, ReferenceLocation>>? verified)
    {
        var targets = verified is null
            ? type.StrictCoupledTypes.Where(name => names.Contains(name) && name != type.FullName)
            : verified[type.FullName].Keys;
        return targets.Order(StringComparer.Ordinal).ToArray();
    }

    internal static IReadOnlyDictionary<string, string[]> NamespaceEdges(IReadOnlyList<DependencyNode> nodes)
    {
        var namespaces = nodes.ToDictionary(node => node.Type, node => node.Namespace, StringComparer.Ordinal);
        return nodes.GroupBy(node => node.Namespace, StringComparer.Ordinal).ToDictionary(group => group.Key,
            group => group.SelectMany(node => node.Outgoing).Select(name => namespaces[name])
                .Where(ns => ns != group.Key).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);
    }

    static DependencyNode Node(TypeMetrics type, HashSet<string> names, HashSet<string> context, Dictionary<string, string[]> edges)
    {
        var coupled = type.StrictCoupledTypes;
        return new(type.FullName, type.Namespace,
            edges.Where(pair => pair.Value.Contains(type.FullName, StringComparer.Ordinal)).Select(pair => pair.Key).Order(StringComparer.Ordinal).ToArray(),
            edges[type.FullName],
            coupled.Where(name => !names.Contains(name) && context.Contains(name)).Order(StringComparer.Ordinal).ToArray(),
            coupled.Where(name => !name.StartsWith('?') && !names.Contains(name) && !context.Contains(name)).Order(StringComparer.Ordinal).ToArray(),
            coupled.Where(name => name.StartsWith('?')).Order(StringComparer.Ordinal).ToArray());
    }
}
