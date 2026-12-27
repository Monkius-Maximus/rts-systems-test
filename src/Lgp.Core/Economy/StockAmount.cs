using Lgp.Core.Goods;
using Lgp.Core.Production;

namespace Lgp.Core.Economy;

/// <summary>Um bucket do pool e seu saldo, na forma em que aparece nos arquivos JSON.</summary>
/// <param name="Tier">Nulo nos bens que não carregam tier.</param>
public sealed record StockAmount(GoodId Good, ProductionTier? Tier, long Amount)
{
    /// <exception cref="ArgumentException">Se o par de bem e tier não existe.</exception>
    public StockKey ToKey() => Tier is ProductionTier tier ? StockKey.Tiered(Good, tier) : StockKey.Untiered(Good);
}
