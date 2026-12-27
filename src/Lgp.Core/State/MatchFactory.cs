using Lgp.Core.Content;
using Lgp.Core.Economy;
using Lgp.Core.Factions;

namespace Lgp.Core.State;

/// <summary>Monta o primeiro dia de uma partida a partir do conteúdo.</summary>
public static class MatchFactory
{
    /// <param name="playerFaction">A facção do jogador, ou nulo para a IA jogar com as três.</param>
    public static MatchState Create(GameContent content, FactionId? playerFaction)
    {
        MatchState state = new()
        {
            PlayerFaction = playerFaction,
            Factions = [.. content.Factions.OrderBy(faction => faction.Id).Select(CreateFaction)],
            Provinces = [.. content.Scenario.Provinces.Select(setup => CreateProvince(content, setup))],
        };

        foreach (FactionDefinition faction in content.Factions.OrderBy(faction => faction.Id))
        {
            state.Armies = [.. state.Armies, new ArmyState
            {
                Id = state.NextArmyId++,
                Owner = faction.Id,
                ProvinceId = content.Home(faction.Id).Capital,
                Units = [.. faction.StartingUnits.SelectMany(units => Enumerable
                    .Range(0, units.Count)
                    .Select(_ => new UnitState
                    {
                        Type = units.Type,
                        Tier = units.Tier,
                        Strength = UnitState.FullStrength,
                    }))],
            }];
        }

        return state;
    }

    private static FactionState CreateFaction(FactionDefinition definition)
    {
        FactionState faction = new()
        {
            Id = definition.Id,
            Workforce = new WorkforceCount(
                definition.Workforce.Workers, definition.Workforce.Specialists, definition.Workforce.Soldiers),
            Ladders = [.. definition.Ladders.Select(ladder => new LadderState
            {
                Good = ladder.Good,
                Tier = ladder.StartingTier,
            })],
        };

        foreach (StockAmount entry in definition.StartingGoods)
        {
            faction.Pool.Credit(entry.ToKey(), entry.Amount);
        }

        return faction;
    }

    private static ProvinceState CreateProvince(GameContent content, ProvinceSetup setup) => new()
    {
        Id = setup.Id,
        Owner = content.Scenario.Homes
            .Where(home => home.Provinces.Contains(setup.Id))
            .Select(home => (FactionId?)home.Faction)
            .SingleOrDefault(),
        Deposits = [.. setup.Deposits.Select(good => new DepositState { Good = good })],
        Buildings = [.. setup.Buildings.Select(method => new BuildingState { Method = method })],
    };
}
