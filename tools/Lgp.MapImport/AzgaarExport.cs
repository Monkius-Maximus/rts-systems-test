using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lgp.MapImport;

/// <summary>
/// Os campos que lemos do export "Pack Cells" do Azgaar FMG (<c>src/services/io/export-json.ts</c>,
/// versão 1.164.0). O resto do arquivo é ignorado.
/// </summary>
/// <remarks>
/// Usamos o JSON de células, não o GeoJSON: ele traz os vértices com id, então a fronteira entre
/// duas províncias é a mesma sequência de vértices dos dois lados, sem buraco nem sobreposição.
/// </remarks>
internal sealed record AzgaarExport(
    [property: JsonPropertyName("info")] AzgaarInfo Info,
    [property: JsonPropertyName("cells")] AzgaarPack Pack)
{
    public static AzgaarExport Load(string path) =>
        JsonSerializer.Deserialize<AzgaarExport>(File.ReadAllText(path))
        ?? throw new InvalidDataException($"'{path}' is empty.");
}

internal sealed record AzgaarInfo(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("seed")] string Seed);

internal sealed record AzgaarPack(
    [property: JsonPropertyName("cells")] AzgaarCell[] Cells,
    [property: JsonPropertyName("vertices")] AzgaarVertex[] Vertices,
    [property: JsonPropertyName("provinces")] JsonElement[] Provinces);

/// <param name="Vertices">Ids dos vértices, em ordem ao redor da célula.</param>
/// <param name="Neighbors">Ids das células vizinhas.</param>
/// <param name="Height">Altura bruta de 0 a 100; abaixo de 20 é água.</param>
internal sealed record AzgaarCell(
    [property: JsonPropertyName("i")] int Id,
    [property: JsonPropertyName("v")] int[] Vertices,
    [property: JsonPropertyName("c")] int[] Neighbors,
    [property: JsonPropertyName("p")] double[] Position,
    [property: JsonPropertyName("h")] int Height,
    [property: JsonPropertyName("area")] double Area,
    [property: JsonPropertyName("biome")] int Biome,
    [property: JsonPropertyName("province")] int Province)
{
    private const int SeaLevel = 20;

    [JsonIgnore]
    public bool IsLand => Height >= SeaLevel;
}

internal sealed record AzgaarVertex([property: JsonPropertyName("p")] double[] Position);
