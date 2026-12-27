namespace Lgp.Core.Map;

/// <summary>
/// A geografia de uma partida: províncias, vizinhança e contornos. Gerada por
/// <c>tools/Lgp.MapImport</c> a partir de um export do Azgaar; não se edita à mão.
/// </summary>
/// <param name="Source">De onde o mapa saiu, para conseguir gerá-lo de novo.</param>
public sealed record MapDefinition(
    string Source,
    int Width,
    int Height,
    IReadOnlyList<ProvinceGeography> Provinces);

/// <summary>Uma província no mapa: a menor unidade capturável.</summary>
/// <param name="Id">Identificador, igual à posição na lista mais 1.</param>
/// <param name="Center">Ponto interior onde ficam o nome e os exércitos.</param>
/// <param name="Neighbors">Ids das províncias vizinhas, em ordem crescente.</param>
/// <param name="Outline">Contorno fechado (o último ponto liga ao primeiro).</param>
public sealed record ProvinceGeography(
    int Id,
    string Name,
    TerrainType Terrain,
    MapPoint Center,
    IReadOnlyList<int> Neighbors,
    IReadOnlyList<MapPoint> Outline);
