using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;

namespace Lgp.Core.Factions;

/// <summary>
/// Uma facção é dado, não caso especial (doc 40 §1). Vem de <c>Data/factions.json</c>.
/// </summary>
/// <param name="Color">Cor em hexadecimal, <c>#RRGGBB</c>.</param>
/// <param name="Ladders">Tier inicial e preço relativo de subir, para cada bem com ladder.</param>
/// <param name="Extraction">Percentual de extração, para cada bem bruto.</param>
/// <param name="SoldierTrainingPercent">Tempo relativo para formar um soldado.</param>
/// <param name="MaxUnits">Limite de unidades em campo (doc 20 §3).</param>
public sealed record FactionDefinition(
    FactionId Id,
    string Name,
    string Summary,
    string Color,
    IReadOnlyList<FactionLadder> Ladders,
    IReadOnlyList<GoodPercent> Extraction,
    StartingWorkforce Workforce,
    int SoldierTrainingPercent,
    int MaxUnits,
    IReadOnlyList<StockAmount> StartingGoods,
    IReadOnlyList<StartingUnits> StartingUnits)
{
    public FactionLadder LadderOf(GoodId good) => Ladders.Single(ladder => ladder.Good == good);

    public int ExtractionPercentOf(GoodId good) => Extraction.Single(entry => entry.Good == good).Percent;
}

public sealed record FactionLadder(GoodId Good, ProductionTier StartingTier, int CostPercent);

public sealed record GoodPercent(GoodId Good, int Percent);

public sealed record StartingWorkforce(int Workers, int Specialists, int Soldiers);

public sealed record StartingUnits(UnitType Type, ProductionTier Tier, int Count);
