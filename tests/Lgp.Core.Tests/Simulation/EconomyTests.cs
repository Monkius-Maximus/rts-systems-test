using Lgp.Core.Ai;
using Lgp.Core.Commands;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;
using Lgp.Core.Workforce;

namespace Lgp.Core.Tests.Simulation;

public sealed class EconomyTests
{
    // Albion no cenário: 8 é a capital (madeira, pudlagem e oficina), 14 tem carvão.
    private const int Capital = 8;
    private const int CoalProvince = 14;
    private const FactionId Player = FactionId.Albion;

    [Fact]
    public void ADepositWithoutCrew_StaysDormant()
    {
        MatchContext match = TestMatch.Quiet();

        match.Advance(10);

        Assert.Equal(0, match.Stock(Player, GoodId.Coal));
    }

    [Fact]
    public void ACrewedDeposit_YieldsAtTheFactionRate()
    {
        MatchContext match = TestMatch.Quiet();
        match.Order(Player, new SetDepositCrew(CoalProvince, 0, 2));

        match.Advance(10);

        // Albion extrai carvão a 70%.
        Assert.Equal(7, match.Stock(Player, GoodId.Coal));
    }

    [Fact]
    public void AFullCrew_TurnsInputsIntoSteelAtTheMethodTier()
    {
        MatchContext match = WithSteelInputs();
        match.Order(Player, new SetBuildingCrew(Capital, 0, Workers: 2, Specialists: 1));

        match.Advance(4);

        Assert.Equal(3, match.Stock(Player, GoodId.Steel, ProductionTier.Tier2));
        Assert.Equal(4, match.Stock(Player, GoodId.IronOre));
    }

    [Fact]
    public void AnIncompleteCrew_ProducesSlower_ButStillProduces()
    {
        MatchContext match = WithSteelInputs();
        match.Order(Player, new SetBuildingCrew(Capital, 0, Workers: 2, Specialists: 0));

        match.Advance(4);
        Assert.Equal(0, match.Stock(Player, GoodId.Steel, ProductionTier.Tier2));

        match.Advance(3);
        Assert.Equal(3, match.Stock(Player, GoodId.Steel, ProductionTier.Tier2));
    }

    [Fact]
    public void Construction_TakesTheSlot_ThenOperates()
    {
        MatchContext match = TestMatch.Quiet();
        match.Give(Player, GoodId.Timber, 100);
        match.Order(Player, new ConstructBuilding(CoalProvince, ProductionMethodId.GunpowderArtisanal));

        Assert.Equal(
            RejectionReason.NoFreeSlot,
            match.Refusal(Player, new ConstructBuilding(CoalProvince, ProductionMethodId.SteelBloomery)));
        Assert.Equal(
            RejectionReason.UnderConstruction,
            match.Refusal(Player, new SetBuildingCrew(CoalProvince, 0, 1, 0)));

        List<MatchEvent> events = match.Advance(15);

        Assert.Contains(
            new BuildingCompleted(Player, CoalProvince, ProductionMethodId.GunpowderArtisanal), events);
        Assert.Null(match.Refusal(Player, new SetBuildingCrew(CoalProvince, 0, 1, 0)));
    }

    [Fact]
    public void ClimbingTheLadder_UnlocksTheNextMethod_WithTheFactionDiscount()
    {
        MatchContext match = TestMatch.Quiet();
        match.Give(Player, GoodId.Timber, 200);
        match.Give(Player, GoodId.Steel, 200, ProductionTier.Tier2);
        UpgradeBuilding upgrade = new(Capital, 0, ProductionMethodId.SteelBessemer);
        Assert.Equal(RejectionReason.TierNotUnlocked, match.Refusal(Player, upgrade));

        match.Order(Player, new AdvanceLadder(GoodId.Steel));
        Assert.Equal(200 - 56, match.Stock(Player, GoodId.Timber));
        Assert.Equal(
            RejectionReason.LadderAlreadyAdvancing, match.Refusal(Player, new AdvanceLadder(GoodId.Steel)));

        match.Advance(150);

        Assert.Equal(ProductionTier.Tier3, match.State.Faction(Player).Ladder(GoodId.Steel).Tier);
        Assert.Null(match.Refusal(Player, upgrade));
        Assert.Equal(RejectionReason.LadderComplete, match.Refusal(Player, new AdvanceLadder(GoodId.Steel)));
    }

    [Fact]
    public void Conversion_RemovesThePersonNow_AndReturnsThemLater()
    {
        MatchContext match = TestMatch.Quiet();
        match.Give(Player, GoodId.Timber, 3);

        match.Order(Player, new ConvertWorkforce(WorkforceType.Worker, WorkforceType.Soldier));
        Assert.Equal(new WorkforceCount(11, 7, 3), match.State.Faction(Player).Workforce);

        // Albion forma soldados a 130% do tempo: 13 dias, não 10.
        match.Advance(12);
        Assert.Equal(3, match.State.Faction(Player).Workforce.Soldiers);
        match.Advance(1);
        Assert.Equal(4, match.State.Faction(Player).Workforce.Soldiers);
    }

    [Fact]
    public void Population_GrowsOnlyWhileTheProvincesHaveRoom()
    {
        MatchContext match = TestMatch.Quiet();
        FactionState albion = match.State.Faction(Player);
        Assert.Equal(match.PopulationCap(Player), albion.TotalPopulation);

        albion.Workforce = albion.Workforce with { Workers = albion.Workforce.Workers - 1 };
        match.Advance(100);

        Assert.Equal(match.PopulationCap(Player), albion.TotalPopulation);
    }

    [Fact]
    public void CrewOrders_AreRefused_BeyondTheSiteOrTheFreePeople()
    {
        MatchContext match = TestMatch.Quiet();
        Assert.Equal(RejectionReason.InvalidCrew, match.Refusal(Player, new SetDepositCrew(CoalProvince, 0, 3)));
        Assert.Equal(RejectionReason.InvalidCrew, match.Refusal(Player, new SetDepositCrew(CoalProvince, 0, -1)));
        Assert.Equal(RejectionReason.UnknownTarget, match.Refusal(Player, new SetDepositCrew(CoalProvince, 5, 1)));
        Assert.Equal(RejectionReason.NotYourProvince, match.Refusal(Player, new SetDepositCrew(1, 0, 1)));

        match.State.Faction(Player).Workforce = new WorkforceCount(1, 0, 0);
        Assert.Equal(
            RejectionReason.NotEnoughWorkforce, match.Refusal(Player, new SetDepositCrew(CoalProvince, 0, 2)));
    }

    [Fact]
    public void ARefusedOrder_ThrowsAndChangesNothing()
    {
        MatchContext match = TestMatch.Quiet();

        Assert.Throws<InvalidOperationException>(
            () => match.Order(Player, new ConstructBuilding(CoalProvince, ProductionMethodId.SteelBloomery)));
        Assert.Empty(match.State.Province(CoalProvince).Buildings);
    }

    [Fact]
    public void TheCrewPlanner_OnlyIssuesValidOrders_AndUsesFreePeople()
    {
        MatchContext match = WithSteelInputs();

        foreach (Command command in CrewPlanner.Plan(match, Player))
        {
            match.Order(Player, command);
        }

        Assert.Equal(2, match.State.Province(CoalProvince).Deposits[0].Crew);
        Assert.Equal(1, match.State.Province(Capital).Buildings[0].Specialists);
        Assert.Empty(CrewPlanner.Plan(match, Player));
    }

    private static MatchContext WithSteelInputs()
    {
        MatchContext match = TestMatch.Quiet();
        match.Give(Player, GoodId.IronOre, 8);
        match.Give(Player, GoodId.Coal, 8);
        return match;
    }
}
