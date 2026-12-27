using Lgp.Core.Map;

namespace Lgp.MapImport;

/// <summary>Traça o contorno de um grupo de células pelas arestas que só uma célula do grupo usa.</summary>
internal static class OutlineTracer
{
    public static List<MapPoint> Trace(ProvinceGroup group, AzgaarPack pack)
    {
        // Aresta interna aparece duas vezes, uma em cada sentido. As que sobram são a fronteira.
        HashSet<(int From, int To)> edges = [];
        foreach (int id in group.Cells)
        {
            int[] ring = pack.Cells[id].Vertices;
            for (int i = 0; i < ring.Length; i++)
            {
                (int From, int To) edge = (ring[i], ring[(i + 1) % ring.Length]);
                if (!edges.Remove((edge.To, edge.From)))
                {
                    edges.Add(edge);
                }
            }
        }

        Dictionary<int, int> next = [];
        foreach ((int from, int to) in edges)
        {
            if (!next.TryAdd(from, to))
            {
                throw new InvalidDataException(
                    $"Province {group.NameProvince} touches itself at vertex {from}; its outline is not a single ring.");
            }
        }

        int start = next.Keys.Min();
        List<int> loop = [start];
        for (int vertex = next[start]; vertex != start; vertex = next[vertex])
        {
            loop.Add(vertex);
        }

        if (loop.Count != next.Count)
        {
            throw new InvalidDataException(
                $"Province {group.NameProvince} has a hole or is split; choose another province count or seed.");
        }

        return loop.Select(vertex => ToPoint(pack.Vertices[vertex].Position)).ToList();
    }

    public static MapPoint ToPoint(double[] position) =>
        new((int)Math.Round(position[0]), (int)Math.Round(position[1]));
}
