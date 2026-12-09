using System.Text.Json.Serialization;

namespace Codemetr.CSharp.Tool;

internal sealed record AmbiguousType(string Type, string Namespace);

internal sealed record LayerEdge(string FromLayer, string ToLayer, string FromType, string ToType);

internal sealed record LayerEdgeChange(string FromLayer, string ToLayer, string FromType, string ToType,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] bool? NewRelationship,
    string ComparisonStatus, IReadOnlyList<string> AmbiguousTypes, ReferenceLocation Location, ReferenceOrigin Origin);

internal static class ArchitectureChanges
{
    internal const string NotComparable = "notComparable";

    public static IReadOnlyList<LayerEdgeChange> LayerEdges(ComparisonSource before, ComparisonSource after,
        IReadOnlyList<LayerMapping> mappings, ComparisonOrigins origins)
    {
        var previous = Edges(before.Graph, mappings).ToHashSet();
        var relationships = previous.Select(edge => (edge.FromLayer, edge.ToLayer)).ToHashSet();
        var byType = before.Ambiguities.Select(item => item.Type).ToHashSet(StringComparer.Ordinal);
        var byLayer = before.Ambiguities.ToLookup(item => Layer(item.Namespace, mappings), item => item.Type, StringComparer.Ordinal);
        return Edges(after.Graph, mappings).Where(edge => !previous.Contains(edge)).Select(edge => DescribeEdge(edge,
            relationships.Contains((edge.FromLayer, edge.ToLayer)), byType, byLayer, after.References[(edge.FromType, edge.ToType)].Location, origins))
            .OrderBy(edge => edge.FromLayer, StringComparer.Ordinal).ThenBy(edge => edge.ToLayer, StringComparer.Ordinal)
            .ThenBy(edge => edge.FromType, StringComparer.Ordinal).ThenBy(edge => edge.ToType, StringComparer.Ordinal).ToArray();
    }

    static LayerEdgeChange DescribeEdge(LayerEdge edge, bool relationshipExisted, HashSet<string> byType,
        ILookup<string?, string> byLayer, ReferenceLocation location, ComparisonOrigins origins)
    {
        var endpoints = new[] { edge.FromType, edge.ToType }.Where(byType.Contains).Order(StringComparer.Ordinal).ToArray();
        var origin = origins.Explain(edge.FromType, edge.ToType, endpoints.Length == 0);
        if (endpoints.Length > 0)
            return new(edge.FromLayer, edge.ToLayer, edge.FromType, edge.ToType, null, NotComparable, endpoints, location, origin);

        // The type edge can be compared even if earlier binding hid another edge in the same layer pair.
        var possibleEarlier = relationshipExisted ? [] : byLayer[edge.FromLayer].Concat(byLayer[edge.ToLayer])
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return new(edge.FromLayer, edge.ToLayer, edge.FromType, edge.ToType,
            possibleEarlier.Length > 0 ? null : !relationshipExisted, "comparable", possibleEarlier, location, origin);
    }

    public static IReadOnlyList<string> Unassigned(DependencyGraph graph, IReadOnlyList<LayerMapping> mappings) => mappings.Count == 0 ? []
        : graph.Types.Select(type => type.Namespace).Distinct(StringComparer.Ordinal)
            .Where(name => Layer(name, mappings) is null).Order(StringComparer.Ordinal).ToArray();

    static IEnumerable<LayerEdge> Edges(DependencyGraph graph, IReadOnlyList<LayerMapping> mappings)
    {
        var layers = graph.Types.ToDictionary(type => type.Type, type => Layer(type.Namespace, mappings), StringComparer.Ordinal);
        foreach (var node in graph.Types)
        {
            var from = layers[node.Type];
            if (from is null) continue;
            foreach (var target in node.Outgoing)
            {
                var to = layers[target];
                if (to is not null && from != to) yield return new(from, to, node.Type, target);
            }
        }
    }

    static string? Layer(string name, IReadOnlyList<LayerMapping> mappings) => mappings.Count == 0 ? name
        : mappings.FirstOrDefault(layer => name == layer.Namespace || name.StartsWith(layer.Namespace + ".", StringComparison.Ordinal))?.Name;
}
