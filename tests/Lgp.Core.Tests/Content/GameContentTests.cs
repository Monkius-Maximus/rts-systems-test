using System.Text.Json;
using Lgp.Core.Content;
using Lgp.Core.Factions;
using Lgp.Core.Goods;

namespace Lgp.Core.Tests.Content;

/// <summary>O conteúdo autorado carrega e respeita as invariantes de escassez (doc 10 §4-B).</summary>
public sealed class GameContentTests
{
    private static readonly GameContent Content = TestMatch.Content;

    [Fact]
    public void TheMap_HasBetween30And50Provinces()
    {
        Assert.InRange(Content.Map.Provinces.Count, 30, 50);
    }

    [Theory]
    [InlineData(FactionId.Albion)]
    [InlineData(FactionId.Galia)]
    [InlineData(FactionId.Norden)]
    public void NoFaction_StartsSelfSufficient(FactionId faction)
    {
        GoodId[] raws = [GoodId.IronOre, GoodId.Coal, GoodId.Timber, GoodId.Saltpeter, GoodId.Copper];
        HashSet<GoodId> home = [.. HomeDeposits(faction)];

        Assert.Contains(raws, raw => !home.Contains(raw));
        Assert.False(
            home.Contains(GoodId.IronOre) && home.Contains(GoodId.Coal),
            $"{faction} começa com ferro e carvão; o coração metalúrgico deve exigir expansão.");
    }

    [Fact]
    public void SaltpeterAndCopper_AreTheScarcestRaws()
    {
        Dictionary<GoodId, int> count = Content.Scenario.Provinces
            .SelectMany(province => province.Deposits)
            .GroupBy(good => good)
            .ToDictionary(group => group.Key, group => group.Count());
        int commonest = Math.Max(count[GoodId.Saltpeter], count[GoodId.Copper]);

        Assert.All(
            new[] { GoodId.IronOre, GoodId.Coal, GoodId.Timber },
            good => Assert.True(count[good] > commonest, $"{good} deveria ser mais comum que salitre e cobre."));
    }

    [Fact]
    public void Galia_StartsWithSaltpeter_AndNordenDoesNot()
    {
        Assert.Contains(GoodId.Saltpeter, HomeDeposits(FactionId.Galia));
        Assert.DoesNotContain(GoodId.Saltpeter, HomeDeposits(FactionId.Norden));
    }

    [Theory]
    [InlineData("""{ "good": "Steel" }""")]
    [InlineData("""{ "good": "Steel", "amount": 1, "extra": 2 }""")]
    [InlineData("""{ "good": "Bronze", "amount": 1 }""")]
    [InlineData("""{ "good": 6, "amount": 1 }""")]
    public void ReadingJson_RejectsMissingUnknownAndInvalidFields(string json)
    {
        Assert.Throws<JsonException>(() => ContentJson.Deserialize<Lgp.Core.Economy.GoodAmount>(json));
    }

    private static IEnumerable<GoodId> HomeDeposits(FactionId faction) =>
        Content.Home(faction).Provinces.SelectMany(id => Content.Setup(id).Deposits);
}
