using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Production;

namespace Lgp.Core.Tests.Economy;

public sealed class PaymentTests
{
    private static readonly StockKey SteelTier1 = StockKey.Tiered(GoodId.Steel, ProductionTier.Tier1);
    private static readonly StockKey SteelTier3 = StockKey.Tiered(GoodId.Steel, ProductionTier.Tier3);

    [Fact]
    public void Pay_SpendsTheWorstTierFirst()
    {
        GoodsPool pool = new();
        pool.Credit(SteelTier1, 5);
        pool.Credit(SteelTier3, 5);

        Payment.Pay(pool, new Cost([new GoodAmount(GoodId.Steel, 7)], Days: 1));

        Assert.Equal(0, pool.Balance(SteelTier1));
        Assert.Equal(3, pool.Balance(SteelTier3));
    }

    [Fact]
    public void Pay_WhenOneGoodIsMissing_ThrowsAndSpendsNothing()
    {
        GoodsPool pool = new();
        pool.Credit(SteelTier1, 5);
        Cost cost = new([new GoodAmount(GoodId.Steel, 5), new GoodAmount(GoodId.Timber, 1)], Days: 1);

        Assert.Throws<InvalidOperationException>(() => Payment.Pay(pool, cost));
        Assert.Equal(5, pool.Balance(SteelTier1));
    }

    [Fact]
    public void Discount_RoundsThePriceUp()
    {
        Cost cost = new Cost([new GoodAmount(GoodId.Steel, 5)], Days: 1).WithGoodsAtPercent(70);

        Assert.Equal(4, cost.Goods[0].Amount);
    }
}
