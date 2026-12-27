using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Production;

namespace Lgp.Core.Content;

/// <summary>
/// O que a geografia não diz: quem começa onde, o que há no subsolo e quantos slots cada província
/// tem. Autorado à mão em <c>Data/scenario.json</c>, sobre os ids de <c>Data/map.json</c>.
/// </summary>
public sealed record ScenarioDefinition(
    IReadOnlyList<FactionHome> Homes,
    IReadOnlyList<ProvinceSetup> Provinces);

/// <param name="Capital">Onde começam o exército e a câmera.</param>
/// <param name="Provinces">Todas as províncias iniciais, com a capital.</param>
public sealed record FactionHome(FactionId Faction, int Capital, IReadOnlyList<int> Provinces);

/// <param name="Deposits">Um depósito por bem bruto listado.</param>
/// <param name="Slots">Quantos edifícios cabem.</param>
/// <param name="Population">Quanta workforce a província sustenta.</param>
/// <param name="Buildings">Edifícios já prontos no primeiro dia.</param>
public sealed record ProvinceSetup(
    int Id,
    IReadOnlyList<GoodId> Deposits,
    int Slots,
    int Population,
    IReadOnlyList<ProductionMethodId> Buildings);
