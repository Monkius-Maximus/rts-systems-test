using Lgp.Core.Economy;
using Lgp.Core.Goods;

namespace Lgp.Core.Production;

/// <summary>
/// Como um lote escolhe seus insumos e que tier sai dele (doc 10 §7 #9): armamento segue o aço,
/// artilharia segue a pólvora, e armas de fogo seguem o menor dos dois.
/// </summary>
/// <remarks>É regra, não parâmetro: fica em C#, não em arquivo de dados (principios-de-producao §3).</remarks>
public static class TierInheritance
{
    private static readonly ProductionTier[] BestFirst =
        [.. Enum.GetValues<ProductionTier>().OrderDescending()];

    /// <summary>Se o tier deste insumo limita o tier do produto.</summary>
    public static bool Determines(GoodId output, GoodId input) => output switch
    {
        GoodId.Armaments => input == GoodId.Steel,
        GoodId.Artillery => input == GoodId.Gunpowder,
        GoodId.Firearms => input is GoodId.Steel or GoodId.Gunpowder,
        _ => false,
    };

    /// <summary>
    /// Planeja um lote com o que há no pool, ou devolve nulo se falta insumo.
    /// </summary>
    /// <remarks>
    /// Um bem final sai no melhor tier possível, e gasta sempre o pior insumo que ainda sustenta
    /// esse tier. Sem a segunda parte, a artilharia queimaria aço T3 à toa.
    /// </remarks>
    public static BatchPlan? Plan(ProductionMethod method, GoodsPool pool)
    {
        if (method.Tier is ProductionTier tier)
        {
            return PlanAtTier(method, pool, StockKey.Tiered(method.Output, tier), ProductionTier.Tier1);
        }

        foreach (ProductionTier outputTier in BestFirst)
        {
            StockKey output = StockKey.Tiered(method.Output, outputTier);
            if (PlanAtTier(method, pool, output, outputTier) is BatchPlan plan)
            {
                return plan;
            }
        }

        return null;
    }

    private static BatchPlan? PlanAtTier(
        ProductionMethod method, GoodsPool pool, StockKey output, ProductionTier requiredTier)
    {
        List<KeyValuePair<StockKey, long>> inputs = [];
        foreach (GoodAmount input in method.Inputs)
        {
            ProductionTier minimum = Determines(method.Output, input.Good) ? requiredTier : ProductionTier.Tier1;
            StockKey? bucket = StockKey.All
                .Where(key => key.Good == input.Good
                    && (key.Tier is null || key.Tier >= minimum)
                    && pool.Balance(key) >= input.Amount)
                .Select(key => (StockKey?)key)
                .FirstOrDefault();
            if (bucket is null)
            {
                return null;
            }

            inputs.Add(new(bucket.Value, input.Amount));
        }

        return new BatchPlan(output, inputs);
    }
}

/// <summary>Um lote pronto para começar: o que debitar agora e o que creditar no fim.</summary>
public sealed record BatchPlan(StockKey Output, IReadOnlyList<KeyValuePair<StockKey, long>> Inputs);
