using Lgp.Core.Map;

namespace Lgp.MapImport;

/// <summary>Bioma e altura do Azgaar para o terreno do jogo.</summary>
internal static class TerrainClassifier
{
    /// <summary>Altura média (0 a 100) a partir da qual a província é serra.</summary>
    private const double HighlandHeight = 48;

    public static TerrainType Classify(IReadOnlyList<AzgaarCell> cells)
    {
        if (cells.Average(cell => cell.Height) >= HighlandHeight)
        {
            return TerrainType.Highland;
        }

        return cells
            .GroupBy(cell => FromBiome(cell.Biome))
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .First()
            .Key;
    }

    /// <summary>Ids de bioma padrão do FMG 1.164.0.</summary>
    private static TerrainType FromBiome(int biome) => biome switch
    {
        1 or 2 => TerrainType.Desert,
        3 or 4 => TerrainType.Grassland,
        5 or 6 or 7 or 8 or 9 => TerrainType.Forest,
        10 or 11 => TerrainType.Tundra,
        12 => TerrainType.Wetland,
        _ => throw new InvalidDataException($"Unknown Azgaar biome {biome} on a land cell."),
    };
}
