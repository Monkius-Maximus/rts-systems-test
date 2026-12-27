using Lgp.Core.Commands;
using Lgp.Core.Content;
using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Tests;

/// <summary>Monta partidas pequenas e controladas para os testes de regra.</summary>
internal static class TestMatch
{
    public static readonly GameContent Content = GameContent.Load();

    /// <summary>
    /// Só <paramref name="player"/> age: as outras facções existem, mas sem exército e sem pool, e a
    /// partida é avançada pelos sistemas, com a IA delas sem nada para fazer.
    /// </summary>
    public static MatchContext Quiet(FactionId player = FactionId.Albion)
    {
        MatchState state = MatchFactory.Create(Content, player);
        state.Armies = [];
        foreach (FactionState faction in state.Factions)
        {
            faction.Pool = new GoodsPool();
            if (faction.Id != player)
            {
                faction.Workforce = new WorkforceCount(0, 0, 0);
            }
        }

        return new MatchContext(Content, state);
    }

    public static ArmyState AddArmy(
        this MatchContext match, FactionId owner, int provinceId, params (UnitType Type, ProductionTier Tier)[] units)
    {
        ArmyState army = new()
        {
            Id = match.State.NextArmyId++,
            Owner = owner,
            ProvinceId = provinceId,
            Units = [.. units.Select(unit => new UnitState
            {
                Type = unit.Type,
                Tier = unit.Tier,
                Strength = UnitState.FullStrength,
            })],
        };
        match.State.Armies = [.. match.State.Armies, army];

        FactionState faction = match.State.Faction(owner);
        faction.Workforce = faction.Workforce with { Soldiers = faction.Workforce.Soldiers + units.Length };
        return army;
    }

    public static void Give(this MatchContext match, FactionId faction, GoodId good, long amount, ProductionTier? tier = null) =>
        match.State.Faction(faction).Pool.Credit(new StockAmount(good, tier, amount).ToKey(), amount);

    public static long Stock(this MatchContext match, FactionId faction, GoodId good, ProductionTier? tier = null) =>
        match.State.Faction(faction).Pool.Balance(new StockAmount(good, tier, 0).ToKey());

    public static void Order(this MatchContext match, FactionId faction, Command command) =>
        CommandProcessor.Execute(match, faction, command);

    public static RejectionReason? Refusal(this MatchContext match, FactionId faction, Command command) =>
        CommandProcessor.Check(match, faction, command);

    public static List<MatchEvent> Advance(this MatchContext match, int days)
    {
        List<MatchEvent> events = [];
        for (int day = 0; day < days; day++)
        {
            events.AddRange(MatchSimulation.AdvanceDay(match));
        }

        return events;
    }
}
