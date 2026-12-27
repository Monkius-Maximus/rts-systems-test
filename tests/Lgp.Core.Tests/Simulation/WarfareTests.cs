using Lgp.Core.Commands;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Tests.Simulation;

public sealed class WarfareTests
{
    private const FactionId Player = FactionId.Albion;
    private const FactionId Enemy = FactionId.Galia;

    // 20 é neutra e vizinha de 14, que é de Albion.
    private const int Home = 14;
    private const int Neutral = 20;

    private static readonly (UnitType, ProductionTier) ShockTier1 = (UnitType.Shock, ProductionTier.Tier1);
    private static readonly (UnitType, ProductionTier) ShockTier3 = (UnitType.Shock, ProductionTier.Tier3);

    [Fact]
    public void AnArmy_MarchesAlongNeighbors_AndArrives()
    {
        MatchContext match = TestMatch.Quiet();
        ArmyState army = match.AddArmy(Player, Home, ShockTier1);

        match.Order(Player, new MoveArmy(army.Id, 10));
        int[] route = [Home, .. army.Path];
        int days = route.Zip(route.Skip(1), match.MarchDays).Sum();

        match.Advance(days - 1);
        Assert.True(army.IsMarching);
        match.Advance(1);
        Assert.False(army.IsMarching);
        Assert.Equal(10, army.ProvinceId);
    }

    [Fact]
    public void OccupyingAProvince_CapturesItWithItsBuildings()
    {
        MatchContext match = TestMatch.Quiet();
        match.State.Province(Neutral).Buildings =
            [new BuildingState { Method = ProductionMethodId.SteelBessemer }];
        match.AddArmy(Player, Neutral, ShockTier1);

        match.Advance(11);
        Assert.Null(match.State.Province(Neutral).Owner);
        List<MatchEvent> events = match.Advance(1);

        Assert.Equal(Player, match.State.Province(Neutral).Owner);
        Assert.Contains(new ProvinceCaptured(Neutral, null, Player), events);
        Assert.Equal(
            ProductionMethodId.SteelBessemer, Assert.Single(match.State.Province(Neutral).Buildings).Method);
    }

    [Fact]
    public void LeavingAProvince_LosesTheOccupation()
    {
        MatchContext match = TestMatch.Quiet();
        ArmyState army = match.AddArmy(Player, Neutral, ShockTier1);
        match.Advance(5);

        match.Order(Player, new MoveArmy(army.Id, Home));
        match.Advance(1);

        Assert.Null(match.State.Province(Neutral).Capture);
    }

    [Fact]
    public void WithEqualNumbers_TheBetterProductionTierWins()
    {
        MatchContext match = TestMatch.Quiet();
        ArmyState better = match.AddArmy(Player, Neutral, ShockTier3);
        ArmyState worse = match.AddArmy(Enemy, Neutral, ShockTier1);

        // A IA de Galia recuaria; aqui interessa a fórmula, então só o combate roda.
        List<MatchEvent> events = [];
        while (match.State.IsBattle(Neutral))
        {
            CombatSystem.Run(match, events);
        }

        Assert.Equal([better], match.State.Armies);
        Assert.Contains(new ArmyDestroyed(Enemy, Neutral), events);
        Assert.Null(match.State.FindArmy(worse.Id));
        Assert.Equal(0, match.State.Faction(Enemy).Workforce.Soldiers);
    }

    [Fact]
    public void EqualArmies_DestroyEachOther_WithNoFirstStrikeAdvantage()
    {
        MatchContext match = TestMatch.Quiet();
        match.AddArmy(Player, Neutral, ShockTier1);
        match.AddArmy(Enemy, Neutral, ShockTier1);

        while (match.State.IsBattle(Neutral))
        {
            CombatSystem.Run(match, []);
        }

        Assert.Empty(match.State.Armies);
    }

    [Fact]
    public void HostileArmiesOnTheSameRoad_DoNotPassThroughEachOther()
    {
        MatchContext match = TestMatch.Quiet();
        ArmyState mine = match.AddArmy(Player, Home, ShockTier1);
        ArmyState theirs = match.AddArmy(Enemy, Neutral, ShockTier1);
        match.Order(Player, new MoveArmy(mine.Id, Neutral));
        match.Order(Enemy, new MoveArmy(theirs.Id, Home));
        List<MatchEvent> events = [];

        for (int day = 0; day < match.MarchDays(Home, Neutral); day++)
        {
            MovementSystem.Run(match, events);
        }

        Assert.Equal(mine.ProvinceId, theirs.ProvinceId);
        Assert.Contains(events, happened => happened is BattleStarted);
    }

    [Fact]
    public void Training_SpendsTheTierAsked_AndDeploysThatTier()
    {
        MatchContext match = TestMatch.Quiet();
        match.Give(Player, GoodId.Armaments, 10, ProductionTier.Tier1);
        match.Give(Player, GoodId.Armaments, 10, ProductionTier.Tier2);

        match.Order(Player, new TrainUnit(Home, UnitType.Shock, ProductionTier.Tier2));
        match.Advance(10);

        Assert.Equal(10, match.Stock(Player, GoodId.Armaments, ProductionTier.Tier1));
        Assert.Equal(0, match.Stock(Player, GoodId.Armaments, ProductionTier.Tier2));
        UnitState unit = Assert.Single(Assert.Single(match.State.Armies).Units);
        Assert.Equal(ProductionTier.Tier2, unit.Tier);
    }

    [Fact]
    public void Training_StopsAtTheFactionUnitLimit()
    {
        MatchContext match = TestMatch.Quiet();
        int limit = match.Content.Faction(Player).MaxUnits;
        match.AddArmy(Player, Home, [.. Enumerable.Repeat(ShockTier1, limit)]);
        match.Give(Player, GoodId.Armaments, 10, ProductionTier.Tier1);

        Assert.Equal(
            RejectionReason.UnitLimitReached,
            match.Refusal(Player, new TrainUnit(Home, UnitType.Shock, ProductionTier.Tier1)));
    }

    [Fact]
    public void SplitAndMerge_KeepEveryUnit()
    {
        MatchContext match = TestMatch.Quiet();
        ArmyState army = match.AddArmy(Player, Home, ShockTier1, ShockTier1, ShockTier3);

        match.Order(Player, new SplitArmy(army.Id));
        Assert.Equal([2, 1], match.State.Armies.Select(entry => entry.Units.Count));

        match.Order(Player, new MergeArmies(army.Id));
        Assert.Equal(3, Assert.Single(match.State.Armies).Units.Count);
        Assert.Equal(RejectionReason.NothingToMerge, match.Refusal(Player, new MergeArmies(army.Id)));
    }

    [Fact]
    public void AnotherFactionsArmy_CannotBeOrdered()
    {
        MatchContext match = TestMatch.Quiet();
        ArmyState theirs = match.AddArmy(Enemy, Neutral, ShockTier1);

        Assert.Equal(RejectionReason.NotYourArmy, match.Refusal(Player, new MoveArmy(theirs.Id, Home)));
    }
}
