using Lgp.Core.Commands;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Tests.Simulation;

public sealed class VictoryTests
{
    private const FactionId Player = FactionId.Albion;

    [Fact]
    public void HoldingTheThreshold_ForTheWholePeriod_Wins()
    {
        MatchContext match = TestMatch.Quiet();
        GiveProvinces(match, Player, 22);

        match.Advance(29);
        Assert.Null(match.State.Winner);
        List<MatchEvent> events = match.Advance(1);

        Assert.Equal(Player, match.State.Winner);
        Assert.Contains(new MatchWon(Player), events);
        Assert.Throws<InvalidOperationException>(() => match.Advance(1));
        Assert.Equal(RejectionReason.FactionOutOfMatch, match.Refusal(Player, new AdvanceLadder(GoodId.Steel)));
    }

    [Fact]
    public void DroppingBelowTheThreshold_RestartsTheCount()
    {
        MatchContext match = TestMatch.Quiet();
        GiveProvinces(match, Player, 22);
        match.Advance(20);

        ProvinceState lost = match.State.Provinces.First(province => province.Owner == Player);
        lost.Owner = null;
        match.Advance(1);
        Assert.Null(match.State.Dominance);

        lost.Owner = Player;
        match.Advance(29);
        Assert.Null(match.State.Winner);
    }

    [Fact]
    public void AFactionWithoutProvinces_IsEliminated_AndItsArmiesLeave()
    {
        MatchContext match = TestMatch.Quiet();
        match.AddArmy(FactionId.Galia, 24, (Lgp.Core.Military.UnitType.Shock, Lgp.Core.Production.ProductionTier.Tier1));
        foreach (ProvinceState province in match.State.Provinces.Where(province => province.Owner == FactionId.Galia))
        {
            province.Owner = null;
        }

        List<MatchEvent> events = match.Advance(1);

        Assert.Contains(new FactionEliminated(FactionId.Galia), events);
        Assert.Empty(match.State.Armies);
        Assert.False(match.State.IsOver);
    }

    [Fact]
    public void ThePlayerLosingEverything_EndsTheMatch()
    {
        MatchContext match = TestMatch.Quiet();
        foreach (ProvinceState province in match.State.Provinces.Where(province => province.Owner == Player))
        {
            province.Owner = FactionId.Norden;
        }

        match.Advance(1);

        Assert.True(match.State.IsOver);
        Assert.Null(match.State.Winner);
    }

    private static void GiveProvinces(MatchContext match, FactionId faction, int count)
    {
        foreach (ProvinceState province in match.State.Provinces
            .Where(province => province.Owner is null)
            .Take(count - match.State.ProvinceCount(faction)))
        {
            province.Owner = faction;
        }
    }
}
