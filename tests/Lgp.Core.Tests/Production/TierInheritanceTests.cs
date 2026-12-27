using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Production;

namespace Lgp.Core.Tests.Production;

/// <summary>Armamento segue o aço, artilharia a pólvora, armas de fogo o menor dos dois.</summary>
public sealed class TierInheritanceTests
{
    [Theory]
    [InlineData(ProductionMethodId.ArmamentsWorkshop, 3, 1, 3)]
    [InlineData(ProductionMethodId.ArtilleryFoundry, 1, 3, 3)]
    [InlineData(ProductionMethodId.ArtilleryFoundry, 3, 1, 1)]
    [InlineData(ProductionMethodId.FirearmsFactory, 3, 1, 1)]
    [InlineData(ProductionMethodId.FirearmsFactory, 2, 3, 2)]
    public void AFinalGood_InheritsTheTierOfItsDeterminingInput(
        ProductionMethodId methodId, int steelTier, int gunpowderTier, int expectedTier)
    {
        GoodsPool pool = new();
        pool.Credit(StockKey.Tiered(GoodId.Steel, (ProductionTier)steelTier), 10);
        pool.Credit(StockKey.Tiered(GoodId.Gunpowder, (ProductionTier)gunpowderTier), 10);
        pool.Credit(StockKey.Untiered(GoodId.Copper), 10);

        BatchPlan plan = TierInheritance.Plan(TestMatch.Content.Rules.Method(methodId), pool)!;

        Assert.Equal((ProductionTier)expectedTier, plan.Output.Tier);
    }

    [Fact]
    public void Artillery_SpendsTheWorstSteel_BecauseSteelDoesNotDecideItsTier()
    {
        GoodsPool pool = new();
        pool.Credit(StockKey.Tiered(GoodId.Steel, ProductionTier.Tier1), 10);
        pool.Credit(StockKey.Tiered(GoodId.Steel, ProductionTier.Tier3), 10);
        pool.Credit(StockKey.Tiered(GoodId.Gunpowder, ProductionTier.Tier3), 10);

        BatchPlan plan = TierInheritance.Plan(
            TestMatch.Content.Rules.Method(ProductionMethodId.ArtilleryFoundry), pool)!;

        Assert.Contains(plan.Inputs, input => input.Key == StockKey.Tiered(GoodId.Steel, ProductionTier.Tier1));
    }

    [Fact]
    public void WithoutInputs_ThereIsNoPlan()
    {
        Assert.Null(TierInheritance.Plan(
            TestMatch.Content.Rules.Method(ProductionMethodId.SteelBloomery), new GoodsPool()));
    }
}
