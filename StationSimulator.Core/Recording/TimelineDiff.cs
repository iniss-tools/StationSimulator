namespace StationSimulator.Core.Recording;

/// <summary>
/// Porovnanie postupnosti dvoch zaznamov (stavy tabule, hlasenia kanala alebo fronty) ako <c>diff</c> (Myers): na case
/// nezalezi, len na poradi, takze zaznamy mozu zacat inokedy. Susedne odobrane a pridane polozky sa sparuju ako zmenene.
/// </summary>
public static class TimelineDiff
{
    /// <summary>Najviac rozdielov, pre ktore sa hlada najkratsi rozdiel; pri viacerych sa zvysok paruje po poradi.</summary>
    public const int MaxDifferences = 2000;

    private enum Op
    {
        Equal,
        Delete,
        Insert
    }

    /// <summary>Porovnanie stavov tabule podla textu (<see cref="BoardState.Key" />).</summary>
    public static IReadOnlyList<DiffStep<BoardState>> Compare(IReadOnlyList<BoardState> a, IReadOnlyList<BoardState> b) => Compare(a, b, s => s.Key);

    /// <summary>Porovnanie postupnosti podla kluca polozky <paramref name="key" />.</summary>
    public static IReadOnlyList<DiffStep<T>> Compare<T>(IReadOnlyList<T> a, IReadOnlyList<T> b, Func<T, string> key) where T : class
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(key);
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        var x = a.Select(s => Id(ids, key(s))).ToArray();
        var y = b.Select(s => Id(ids, key(s))).ToArray();

        // spolocny zaciatok a koniec netreba hladat
        var prefix = 0;
        while (prefix < x.Length && prefix < y.Length && x[prefix] == y[prefix])
            prefix++;
        var suffix = 0;
        while (suffix < x.Length - prefix && suffix < y.Length - prefix && x[x.Length - 1 - suffix] == y[y.Length - 1 - suffix])
            suffix++;

        var steps = new List<DiffStep<T>>();
        for (var i = 0; i < prefix; i++)
            steps.Add(new DiffStep<T>(DiffKind.Same, a[i], b[i]));

        var middleA = x[prefix..(x.Length - suffix)];
        var middleB = y[prefix..(y.Length - suffix)];
        var ops = Myers(middleA, middleB)
                  ?? [.. Enumerable.Range(0, middleA.Length).Select(i => (Op.Delete, i, -1)), .. Enumerable.Range(0, middleB.Length).Select(j => (Op.Insert, -1, j))];
        var removed = new List<T>();
        var added = new List<T>();
        foreach (var (op, i, j) in ops)
        {
            switch (op)
            {
                case Op.Delete:
                    removed.Add(a[prefix + i]);
                    break;
                case Op.Insert:
                    added.Add(b[prefix + j]);
                    break;
                default:
                    Flush(steps, removed, added);
                    steps.Add(new DiffStep<T>(DiffKind.Same, a[prefix + i], b[prefix + j]));
                    break;
            }
        }

        Flush(steps, removed, added);
        for (var i = 0; i < suffix; i++)
            steps.Add(new DiffStep<T>(DiffKind.Same, a[x.Length - suffix + i], b[y.Length - suffix + i]));
        return steps;
    }

    private static int Id(Dictionary<string, int> ids, string key)
    {
        if (!ids.TryGetValue(key, out var id))
            ids[key] = id = ids.Count;
        return id;
    }

    /// <summary>Odobrane a pridane polozky medzi dvoma rovnakymi: najprv dvojice zmenenych, potom zvysok.</summary>
    private static void Flush<T>(List<DiffStep<T>> steps, List<T> removed, List<T> added) where T : class
    {
        var pairs = Math.Min(removed.Count, added.Count);
        for (var i = 0; i < pairs; i++)
            steps.Add(new DiffStep<T>(DiffKind.Changed, removed[i], added[i]));
        steps.AddRange(removed.Skip(pairs).Select(s => new DiffStep<T>(DiffKind.Removed, s, null)));
        steps.AddRange(added.Skip(pairs).Select(s => new DiffStep<T>(DiffKind.Added, null, s)));
        removed.Clear();
        added.Clear();
    }

    /// <summary>Najkratsia postupnost uprav (Myers); null, ak je rozdielov viac nez <see cref="MaxDifferences" />.</summary>
    private static List<(Op Op, int A, int B)>? Myers(int[] a, int[] b)
    {
        int n = a.Length, m = b.Length, max = n + m;
        var offset = max + 1;
        var v = new int[2 * max + 3];
        // pre kazdy krok stav v pred nim (k od -d-1 po d+1) na spatne prejdenie
        var trace = new List<int[]>();
        for (var d = 0; d <= max; d++)
        {
            if (d > MaxDifferences)
                return null;
            var snapshot = new int[2 * d + 3];
            Array.Copy(v, offset - d - 1, snapshot, 0, snapshot.Length);
            trace.Add(snapshot);
            for (var k = -d; k <= d; k += 2)
            {
                var x = k == -d || (k != d && v[offset + k - 1] < v[offset + k + 1]) ? v[offset + k + 1] : v[offset + k - 1] + 1;
                var y = x - k;
                while (x < n && y < m && a[x] == b[y])
                {
                    x++;
                    y++;
                }

                v[offset + k] = x;
                if (x >= n && y >= m)
                    return Backtrack(trace, n, m);
            }
        }

        return Backtrack(trace, n, m);
    }

    private static List<(Op Op, int A, int B)> Backtrack(List<int[]> trace, int n, int m)
    {
        var ops = new List<(Op Op, int A, int B)>();
        int x = n, y = m;
        for (var d = trace.Count - 1; d >= 0; d--)
        {
            var v = trace[d];
            var k = x - y;
            var prevK = k == -d || (k != d && v[k - 1 + d + 1] < v[k + 1 + d + 1]) ? k + 1 : k - 1;
            var prevX = v[prevK + d + 1];
            var prevY = prevX - prevK;
            while (x > prevX && y > prevY)
            {
                ops.Add((Op.Equal, x - 1, y - 1));
                x--;
                y--;
            }

            if (d > 0)
                ops.Add(x == prevX ? (Op.Insert, -1, y - 1) : (Op.Delete, x - 1, -1));
            x = prevX;
            y = prevY;
        }

        ops.Reverse();
        return ops;
    }
}
