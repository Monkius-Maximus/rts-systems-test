using System;
using System.Collections.Generic;
using System.Linq;
using Lgp.Core.Commands;
using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Map;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Workforce;

namespace Lgp.Game;

/// <summary>Os nomes em português dos enums do núcleo. É o único lugar que os traduz.</summary>
public static class Texts
{
    public static string Of(GoodId good) => good switch
    {
        GoodId.IronOre => "Minério de ferro",
        GoodId.Coal => "Carvão",
        GoodId.Timber => "Madeira",
        GoodId.Saltpeter => "Salitre",
        GoodId.Copper => "Cobre",
        GoodId.Steel => "Aço",
        GoodId.Gunpowder => "Pólvora",
        GoodId.Armaments => "Armamento",
        GoodId.Firearms => "Armas de fogo",
        GoodId.Artillery => "Peças de artilharia",
        _ => throw new ArgumentOutOfRangeException(nameof(good), good, null),
    };

    public static string Of(ProductionTier tier) => $"T{(int)tier}";

    public static string Of(ProductionMethodId method) => method switch
    {
        ProductionMethodId.SteelBloomery => "Forja bloomery (aço T1)",
        ProductionMethodId.SteelPuddling => "Pudlagem (aço T2)",
        ProductionMethodId.SteelBessemer => "Conversor Bessemer (aço T3)",
        ProductionMethodId.GunpowderArtisanal => "Pólvora artesanal (T1)",
        ProductionMethodId.GunpowderMill => "Moinho de pólvora (T2)",
        ProductionMethodId.GunpowderIndustrial => "Pólvora industrial (T3)",
        ProductionMethodId.ArmamentsWorkshop => "Oficina de armamento",
        ProductionMethodId.FirearmsFactory => "Fábrica de armas de fogo",
        ProductionMethodId.ArtilleryFoundry => "Fundição de artilharia",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
    };

    public static string Of(WorkforceType type) => type switch
    {
        WorkforceType.Worker => "Trabalhadores",
        WorkforceType.Specialist => "Especialistas",
        WorkforceType.Soldier => "Soldados",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static string Of(UnitType type) => type switch
    {
        UnitType.Shock => "Tropa de choque",
        UnitType.LineInfantry => "Infantaria de linha",
        UnitType.Artillery => "Artilharia",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static string Of(TerrainType terrain) => terrain switch
    {
        TerrainType.Grassland => "Campos",
        TerrainType.Forest => "Floresta",
        TerrainType.Desert => "Deserto",
        TerrainType.Wetland => "Pântano",
        TerrainType.Tundra => "Tundra",
        TerrainType.Highland => "Serra",
        _ => throw new ArgumentOutOfRangeException(nameof(terrain), terrain, null),
    };

    public static string Of(RejectionReason reason) => reason switch
    {
        RejectionReason.FactionOutOfMatch => "A partida acabou.",
        RejectionReason.NotYourProvince => "Esta província não é sua.",
        RejectionReason.NotYourArmy => "Este exército não é seu.",
        RejectionReason.InvalidCrew => "A equipe já está no limite.",
        RejectionReason.NotEnoughWorkforce => "Faltam pessoas livres.",
        RejectionReason.NotEnoughGoods => "Faltam bens no estoque.",
        RejectionReason.NoFreeSlot => "Não há slot livre.",
        RejectionReason.TierNotUnlocked => "Suba o ladder primeiro.",
        RejectionReason.UnderConstruction => "O edifício está em obra.",
        RejectionReason.AlreadyAtMethod => "O edifício já está neste nível.",
        RejectionReason.IncompatibleMethod => "Este edifício produz outro bem.",
        RejectionReason.LadderComplete => "Já está no nível máximo.",
        RejectionReason.LadderAlreadyAdvancing => "Já está subindo.",
        RejectionReason.UnitLimitReached => "Limite de unidades atingido.",
        RejectionReason.ProvinceContested => "Há inimigos na província.",
        RejectionReason.AlreadyThere => "O exército já está lá.",
        RejectionReason.NothingToMerge => "Não há outro exército aqui.",
        RejectionReason.CannotSplit => "O exército só tem uma unidade.",
        RejectionReason.ArmyMarching => "O exército está em marcha.",
        RejectionReason.SameWorkforceType => "A pessoa já é deste tipo.",
        RejectionReason.UnknownTarget => "O alvo não existe mais.",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };

    public static string Of(Cost cost) => $"{Of(cost.Goods)}{Days(cost.Days)}";

    public static string Days(int days) => days == 1 ? "1 dia" : $"{days} dias";

    private static string Of(IReadOnlyList<GoodAmount> goods) =>
        string.Concat(goods.Select(price => $"{price.Amount} {Of(price.Good).ToLowerInvariant()}, "));
}
