namespace Lgp.MapImport;

/// <summary>
/// Agrupa as províncias do Azgaar até sobrar a quantidade de territórios da partida
/// (doc 00 §2: 30 a 50). O Azgaar gera ao menos duas províncias por Estado, então não há
/// configuração dele que entregue esse número diretamente.
/// </summary>
internal static class ProvinceGrouping
{
    /// <returns>Os grupos de células, cada um com o id da província original que lhe dá nome.</returns>
    public static List<ProvinceGroup> Group(AzgaarExport export, int targetCount)
    {
        AzgaarCell[] cells = export.Pack.Cells;
        List<ProvinceGroup> groups = cells
            .Where(cell => cell.IsLand)
            .GroupBy(cell => cell.Province)
            .OrderBy(group => group.Key)
            .Select(group => new ProvinceGroup(group.Key, group.Select(cell => cell.Id).ToHashSet()))
            .ToList();

        if (groups.Any(group => group.NameProvince == 0))
        {
            throw new InvalidDataException(
                "The export has land cells without a province; generate the map with another seed.");
        }

        while (groups.Count > targetCount)
        {
            ProvinceGroup smallest = groups.OrderBy(group => Area(group, cells)).ThenBy(group => group.NameProvince).First();

            // Junta com quem divide mais fronteira em relação ao tamanho: evita corredores compridos
            // e não deixa uma província engolir todas as outras.
            ProvinceGroup absorber = groups
                .Where(group => group != smallest)
                .Select(group => (Group: group, Border: SharedBorder(smallest, group, cells)))
                .Where(candidate => candidate.Border > 0)
                .OrderByDescending(candidate => candidate.Border / Math.Sqrt(Area(candidate.Group, cells)))
                .ThenBy(candidate => candidate.Group.NameProvince)
                .Select(candidate => candidate.Group)
                .FirstOrDefault()
                ?? throw new InvalidDataException(
                    $"Province {smallest.NameProvince} is an island; the map must be a single landmass.");

            absorber.Cells.UnionWith(smallest.Cells);
            groups.Remove(smallest);
        }

        return groups;
    }

    public static double Area(ProvinceGroup group, AzgaarCell[] cells) => group.Cells.Sum(id => cells[id].Area);

    private static int SharedBorder(ProvinceGroup a, ProvinceGroup b, AzgaarCell[] cells) =>
        a.Cells.Sum(id => cells[id].Neighbors.Count(b.Cells.Contains));
}

internal sealed record ProvinceGroup(int NameProvince, HashSet<int> Cells);
