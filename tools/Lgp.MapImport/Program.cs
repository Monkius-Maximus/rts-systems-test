// Converte um export "Pack Cells" (JSON) do Azgaar no mapa do jogo.
//
//   dotnet run --project tools/Lgp.MapImport -- <export.json> <quantidade> <map.json>
using Lgp.Core.Content;
using Lgp.Core.Map;
using Lgp.MapImport;

if (args.Length != 3 || !int.TryParse(args[1], out int provinceCount))
{
    Console.Error.WriteLine("Uso: Lgp.MapImport <export.json> <quantidade de províncias> <map.json de saída>");
    return 1;
}

AzgaarExport export = AzgaarExport.Load(args[0]);
AzgaarCell[] cells = export.Pack.Cells;

// Numeradas de cima para baixo, da esquerda para a direita, para o id ser fácil de achar no mapa.
List<(ProvinceGroup Group, MapPoint Center)> groups = ProvinceGrouping.Group(export, provinceCount)
    .Select(group => (group, Center(group)))
    .OrderBy(entry => entry.Item2.Y)
    .ThenBy(entry => entry.Item2.X)
    .ToList();

Dictionary<int, int> provinceByCell = groups
    .SelectMany((entry, index) => entry.Group.Cells.Select(cell => (cell, Id: index + 1)))
    .ToDictionary(entry => entry.cell, entry => entry.Id);

ProvinceGeography[] provinces = groups
    .Select((entry, index) => new ProvinceGeography(
        index + 1,
        export.Pack.Provinces[entry.Group.NameProvince].GetProperty("name").GetString()!,
        TerrainClassifier.Classify([.. entry.Group.Cells.Order().Select(id => cells[id])]),
        entry.Center,
        entry.Group.Cells
            .SelectMany(id => cells[id].Neighbors)
            .Where(provinceByCell.ContainsKey)
            .Select(id => provinceByCell[id])
            .Where(id => id != index + 1)
            .Distinct()
            .Order()
            .ToArray(),
        OutlineTracer.Trace(entry.Group, export.Pack)))
    .ToArray();

MapPoint[] points = provinces.SelectMany(province => province.Outline).ToArray();
MapDefinition map = new(
    $"Azgaar FMG {export.Info.Version}, seed {export.Info.Seed}, agrupado em {provinceCount} províncias",
    points.Max(point => point.X),
    points.Max(point => point.Y),
    provinces);

File.WriteAllText(args[2], ContentJson.Serialize(map));
Console.WriteLine($"{provinces.Length} províncias em {args[2]}");
return 0;

// A célula do grupo mais longe da fronteira: um centro de massa pode cair fora de uma província
// em forma de lua, e é nesse ponto que o exército fica parado.
MapPoint Center(ProvinceGroup group)
{
    List<AzgaarCell> border = group.Cells
        .Select(id => cells[id])
        .Where(cell => cell.Neighbors.Any(neighbor => !group.Cells.Contains(neighbor)))
        .ToList();

    AzgaarCell deepest = group.Cells
        .Order()
        .Select(id => cells[id])
        .MaxBy(cell => border.Min(edge => Distance(cell, edge)))!;
    return OutlineTracer.ToPoint(deepest.Position);
}

static double Distance(AzgaarCell a, AzgaarCell b) =>
    Math.Pow(a.Position[0] - b.Position[0], 2) + Math.Pow(a.Position[1] - b.Position[1], 2);
