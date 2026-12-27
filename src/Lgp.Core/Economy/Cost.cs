namespace Lgp.Core.Economy;

/// <summary>
/// O preço de uma ordem: bens do pool e tempo (doc 10 §7 #11). Não existe moeda.
/// </summary>
public sealed record Cost(IReadOnlyList<GoodAmount> Goods, int Days)
{
    /// <summary>O mesmo preço em bens, multiplicado por um percentual e arredondado para cima.</summary>
    public Cost WithGoodsAtPercent(int percent) =>
        this with { Goods = [.. Goods.Select(good => good with { Amount = PercentUp(good.Amount, percent) })] };

    /// <summary>O mesmo preço, com o tempo multiplicado por um percentual e arredondado para cima.</summary>
    public Cost WithDaysAtPercent(int percent) => this with { Days = PercentUp(Days, percent) };

    private static int PercentUp(int value, int percent) => ((value * percent) + 99) / 100;
}
