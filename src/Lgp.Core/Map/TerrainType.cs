namespace Lgp.Core.Map;

/// <summary>
/// Terreno predominante de uma província, derivado do bioma e da altura do export do Azgaar.
/// </summary>
/// <remarks>Hoje só orienta onde ficam os depósitos e a cor do mapa; não altera nenhuma regra.</remarks>
public enum TerrainType
{
    /// <summary>Campo e savana.</summary>
    Grassland = 1,

    /// <summary>Floresta.</summary>
    Forest = 2,

    /// <summary>Deserto.</summary>
    Desert = 3,

    /// <summary>Pântano.</summary>
    Wetland = 4,

    /// <summary>Tundra e geleira.</summary>
    Tundra = 5,

    /// <summary>Serra: altura média elevada, qualquer que seja o bioma.</summary>
    Highland = 6,
}
