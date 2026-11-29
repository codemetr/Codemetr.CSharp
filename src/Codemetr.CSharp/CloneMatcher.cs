using System.Runtime.InteropServices;

namespace Codemetr.CSharp;

/// <summary>Indexes minimum-length windows and extends verified, leftmost matches.</summary>
internal sealed class CloneMatcher(IReadOnlyList<DuplicationSource> sources, int minimumTokens, CancellationToken cancellationToken)
{
    readonly Dictionary<ulong, Seed> seeds = [];
    readonly TokenFingerprints fingerprints = new(sources);
    readonly Dictionary<Sequence, HashSet<Position>> groups = new(new SequenceComparer(sources));

    internal static CloneMatch[] Find(IReadOnlyList<DuplicationSource> sources, int minimumTokens, HashSet<string>? selected,
        CancellationToken cancellationToken)
    {
        if (!sources.Any(source => source.Tokens.Length >= minimumTokens)) return [];

        var matcher = new CloneMatcher(sources, minimumTokens, cancellationToken);
        for (var file = 0; file < sources.Count; file++)
            matcher.IndexFile(file);

        return matcher.Report(selected);
    }

    void IndexFile(int file)
    {
        var source = sources[file];
        for (var start = 0; start <= source.Tokens.Length - minimumTokens; start++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var position = new Position(file, start);
            var predecessor = Predecessor(position);
            var hash = fingerprints.Window(position, minimumTokens);
            ref var seed = ref CollectionsMarshal.GetValueRefOrAddDefault(seeds, hash, out var exists);
            if (!exists)
            {
                seed = new Seed(position, predecessor);
                continue;
            }

            // Equal preceding tokens imply that the same match can be reached from an earlier window.
            // Partition the bucket so a repeated interior window can skip all such positions at once.
            MatchEarlier(seed, position, predecessor);
            seed.Add(position, predecessor);
        }
    }

    void MatchEarlier(Seed seed, Position current, int predecessor)
    {
        if (seed.ByPredecessor is null)
        {
            if (seed.Predecessor != predecessor) Match(seed.First, current);
            return;
        }

        foreach (var (previous, positions) in seed.ByPredecessor)
            if (previous != predecessor)
                foreach (var position in positions)
                    Match(position, current);
    }

    void Match(Position first, Position second)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var firstTokens = sources[first.File].Tokens.AsSpan(first.Start);
        var secondTokens = sources[second.File].Tokens.AsSpan(second.Start);
        var limit = Math.Min(firstTokens.Length, secondTokens.Length);
        if (first.File == second.File) limit = Math.Min(limit, second.Start - first.Start);
        if (limit < minimumTokens || !firstTokens[..minimumTokens].SequenceEqual(secondTokens[..minimumTokens])) return;

        var length = minimumTokens;
        while (length < limit && firstTokens[length] == secondTokens[length])
            length++;

        var key = new Sequence(first, length, fingerprints.Window(first, length));
        if (!groups.TryGetValue(key, out var positions)) groups.Add(key, positions = []);
        positions.Add(first);
        positions.Add(second);
    }

    CloneMatch[] Report(HashSet<string>? selected) => groups
        .Where(group => selected is null || group.Value.Any(position => selected.Contains(sources[position.File].Path)))
        .Select(group => new CloneMatch(group.Key.Length, group.Value.OrderBy(position => position.File).ThenBy(position => position.Start).ToArray()))
        .OrderByDescending(group => group.TokenCount).ThenBy(group => group.Positions[0].File)
        .ThenBy(group => group.Positions[0].Start)
        .ToArray();

    int Predecessor(Position position) => position.Start == 0 ? -position.File - 1 : sources[position.File].Tokens[position.Start - 1];

    internal readonly record struct Position(int File, int Start);

    internal sealed record CloneMatch(int TokenCount, Position[] Positions)
    {
        internal CloneGroup Locate(IReadOnlyList<DuplicationSource> files) =>
            new(TokenCount, Positions.Select(position => files[position.File].Locate(position.Start, TokenCount)).ToArray());
    }

    readonly record struct Sequence(Position First, int Length, ulong Hash);

    record struct Seed(Position First, int Predecessor)
    {
        internal Dictionary<int, List<Position>>? ByPredecessor { get; private set; }

        internal void Add(Position position, int previous)
        {
            ByPredecessor ??= new Dictionary<int, List<Position>> { [Predecessor] = [First] };
            if (!ByPredecessor.TryGetValue(previous, out var positions))
                ByPredecessor.Add(previous, positions = []);
            positions.Add(position);
        }
    }

    sealed class SequenceComparer(IReadOnlyList<DuplicationSource> sources) : IEqualityComparer<Sequence>
    {
        public bool Equals(Sequence left, Sequence right) => left.Length == right.Length && left.Hash == right.Hash
            && sources[left.First.File].Tokens.AsSpan(left.First.Start, left.Length)
                .SequenceEqual(sources[right.First.File].Tokens.AsSpan(right.First.Start, right.Length));

        public int GetHashCode(Sequence sequence) => HashCode.Combine(sequence.Length, sequence.Hash);
    }

    sealed class TokenFingerprints
    {
        const ulong Factor = 1_099_511_628_211;
        readonly ulong[] powers;
        readonly ulong[][] prefixes;

        internal TokenFingerprints(IReadOnlyList<DuplicationSource> sources)
        {
            powers = new ulong[sources.Max(source => source.Tokens.Length) + 1];
            powers[0] = 1;
            for (var index = 1; index < powers.Length; index++)
                powers[index] = unchecked(powers[index - 1] * Factor);
            prefixes = sources.Select(source => Prefix(source.Tokens)).ToArray();
        }

        internal ulong Window(Position start, int length)
        {
            var prefix = prefixes[start.File];
            return unchecked(prefix[start.Start + length] - prefix[start.Start] * powers[length]);
        }

        static ulong[] Prefix(int[] tokens)
        {
            var prefix = new ulong[tokens.Length + 1];
            for (var index = 0; index < tokens.Length; index++)
                prefix[index + 1] = unchecked(prefix[index] * Factor + (ulong)tokens[index]);
            return prefix;
        }
    }
}
