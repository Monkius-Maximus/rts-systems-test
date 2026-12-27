using Lgp.Core.Goods;
using Lgp.Core.Production;

namespace Lgp.Core.Military;

/// <summary>Os parâmetros de um tipo de unidade. Vêm de <c>Data/rules.json</c>.</summary>
/// <param name="Good">O bem final que a equipa. O tier dele vira o tier da unidade.</param>
/// <param name="GoodAmount">Quanto do bem se gasta por unidade.</param>
/// <param name="Soldiers">Soldados que a unidade ocupa, e que morrem com ela.</param>
/// <param name="MilitaryTier">Tier do conceito militar: fixo por unidade.</param>
public sealed record UnitDefinition(
    UnitType Type,
    GoodId Good,
    int GoodAmount,
    int Soldiers,
    int MilitaryTier,
    int TrainingDays)
{
    /// <summary>
    /// O interlock (doc 20 §5): tier do conceito militar vezes tier de produção dos bens.
    /// </summary>
    public int EffectivenessAt(ProductionTier tier) => MilitaryTier * (int)tier;
}
