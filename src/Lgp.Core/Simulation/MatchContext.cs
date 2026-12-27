using Lgp.Core.Content;
using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.State;
using Lgp.Core.Workforce;

namespace Lgp.Core.Simulation;

/// <summary>
/// Conteúdo e estado juntos, com as contas que cruzam os dois. É o que regras, comandos, IA e
/// telas consultam, para cada conta existir num lugar só.
/// </summary>
public sealed class MatchContext(GameContent content, MatchState state)
{
    public GameContent Content { get; } = content;

    public MatchState State { get; } = state;

    public GameRules Rules => Content.Rules;

    /// <summary>Quem não está num sítio, numa unidade ou em treinamento.</summary>
    public WorkforceCount FreeWorkforce(FactionId id)
    {
        WorkforceCount total = State.Faction(id).Workforce;
        IEnumerable<ProvinceState> provinces = State.Provinces.Where(province => province.Owner == id);

        int workers = 0;
        int specialists = 0;
        int soldiers = 0;
        foreach (ProvinceState province in provinces)
        {
            workers += province.Deposits.Sum(deposit => deposit.Crew)
                + province.Buildings.Sum(building => building.Workers);
            specialists += province.Buildings.Sum(building => building.Specialists);
            soldiers += province.Training.Sum(training => Rules.Unit(training.Type).Soldiers);
        }

        soldiers += UnitsOf(id).Sum(unit => Rules.Unit(unit.Type).Soldiers);
        return new WorkforceCount(total.Workers - workers, total.Specialists - specialists, total.Soldiers - soldiers);
    }

    /// <summary>Quantas pessoas as províncias da facção sustentam.</summary>
    public int PopulationCap(FactionId id) =>
        State.Provinces.Where(province => province.Owner == id).Sum(province => Content.Setup(province.Id).Population);

    /// <summary>Unidades em campo e em treinamento, contra <see cref="FactionDefinition.MaxUnits"/>.</summary>
    public int UnitCount(FactionId id) =>
        UnitsOf(id).Count()
        + State.Provinces.Where(province => province.Owner == id).Sum(province => province.Training.Count);

    public Cost LadderCost(FactionId id, LadderState ladder)
    {
        ProductionTier next = ladder.NextTier
            ?? throw new InvalidOperationException($"{ladder.Good} is already at the top of its ladder.");
        return Rules.LadderStepTo(ladder.Good, next).Cost
            .WithGoodsAtPercent(Content.Faction(id).LadderOf(ladder.Good).CostPercent);
    }

    /// <summary>O preço de converter uma pessoa. Formar soldado leva mais ou menos tempo conforme a facção.</summary>
    public Cost ConversionCost(FactionId id, WorkforceType to)
    {
        Cost cost = Rules.ConversionTo(to).Cost;
        return to == WorkforceType.Soldier
            ? cost.WithDaysAtPercent(Content.Faction(id).SoldierTrainingPercent)
            : cost;
    }

    /// <summary>Milésimos de unidade por dia que o depósito rende com a equipe dada.</summary>
    public int ExtractionPerDayMilli(FactionId owner, DepositState deposit) =>
        Rules.Extraction.MilliPerDay
        * Content.Faction(owner).ExtractionPercentOf(deposit.Good)
        * deposit.Crew
        / (100 * Rules.Extraction.Crew);

    /// <summary>
    /// Poder de combate: a efetividade do interlock (doc 20 §5) vezes a força restante, somada.
    /// </summary>
    public int Power(IEnumerable<UnitState> units) =>
        units.Sum(unit => Rules.Unit(unit.Type).EffectivenessAt(unit.Tier) * unit.Strength / 100);

    /// <summary>Poder de tudo o que é hostil a uma facção e está parado na província.</summary>
    public int HostilePower(FactionId id, int provinceId) =>
        Power(State.StationedIn(provinceId).Where(army => army.Owner != id).SelectMany(army => army.Units));

    /// <summary>Dias de marcha entre duas províncias vizinhas.</summary>
    public int MarchDays(int from, int to)
    {
        int distance = Content.Geography(from).Center.DistanceTo(Content.Geography(to).Center);
        return Math.Max(1, (distance + Rules.Warfare.MarchPerDay - 1) / Rules.Warfare.MarchPerDay);
    }

    private IEnumerable<UnitState> UnitsOf(FactionId id) =>
        State.Armies.Where(army => army.Owner == id).SelectMany(army => army.Units);
}
