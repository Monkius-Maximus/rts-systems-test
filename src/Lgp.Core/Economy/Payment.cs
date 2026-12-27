using Lgp.Core.Goods;

namespace Lgp.Core.Economy;

/// <summary>
/// Paga custos que não exigem tier. Gasta do pior tier para o melhor: aço Bessemer não vira viga
/// enquanto houver aço de bloomery.
/// </summary>
public static class Payment
{
    /// <summary>Total de um bem no pool, somando todos os tiers.</summary>
    public static long Total(GoodsPool pool, GoodId good) =>
        StockKey.All.Where(key => key.Good == good).Sum(pool.Balance);

    public static bool CanAfford(GoodsPool pool, Cost cost) =>
        cost.Goods.All(price => Total(pool, price.Good) >= price.Amount);

    /// <exception cref="InvalidOperationException">Se falta algum bem. Nesse caso nada é debitado.</exception>
    public static void Pay(GoodsPool pool, Cost cost)
    {
        if (!CanAfford(pool, cost))
        {
            throw new InvalidOperationException("Insufficient goods to pay the cost.");
        }

        foreach (GoodAmount price in cost.Goods)
        {
            long remaining = price.Amount;
            foreach (StockKey key in StockKey.All.Where(key => key.Good == price.Good))
            {
                long taken = Math.Min(remaining, pool.Balance(key));
                if (taken > 0)
                {
                    pool.Debit(key, taken);
                    remaining -= taken;
                }
            }
        }
    }
}
