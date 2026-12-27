namespace Lgp.Core.Simulation;

/// <summary>Caminho mais rápido entre províncias, em dias de marcha.</summary>
public static class Pathfinder
{
    /// <summary>As províncias a atravessar, sem a origem e com o destino. Vazio se já está lá.</summary>
    public static IReadOnlyList<int> Find(MatchContext context, int from, int to)
    {
        int[] previous = Explore(context, from).Previous;
        List<int> path = [];
        for (int step = to; step != from; step = previous[step])
        {
            path.Insert(0, step);
        }

        return path;
    }

    /// <summary>Dias de marcha da origem até cada província, indexados pelo id.</summary>
    public static IReadOnlyList<int> DaysFrom(MatchContext context, int from) => Explore(context, from).Days;

    private static (int[] Days, int[] Previous) Explore(MatchContext context, int from)
    {
        int count = context.Content.Map.Provinces.Count;
        int[] days = Enumerable.Repeat(int.MaxValue, count + 1).ToArray();
        int[] previous = new int[count + 1];
        bool[] settled = new bool[count + 1];
        days[from] = 0;

        // Dijkstra por varredura: com 36 nós não paga uma fila de prioridade, e a varredura em
        // ordem de id resolve empates sempre do mesmo jeito.
        for (int visited = 0; visited < count; visited++)
        {
            int current = 0;
            for (int id = 1; id <= count; id++)
            {
                if (!settled[id] && days[id] != int.MaxValue && (current == 0 || days[id] < days[current]))
                {
                    current = id;
                }
            }

            settled[current] = true;
            foreach (int neighbor in context.Content.Geography(current).Neighbors)
            {
                int candidate = days[current] + context.MarchDays(current, neighbor);
                if (candidate < days[neighbor])
                {
                    days[neighbor] = candidate;
                    previous[neighbor] = current;
                }
            }
        }

        return (days, previous);
    }
}
