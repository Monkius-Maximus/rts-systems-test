using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Workforce;

namespace Lgp.Core.Content;

/// <summary>
/// Os números de balanceamento, em <c>Data/rules.json</c>. As regras que os usam ficam em C#.
/// </summary>
public sealed record GameRules(
    ExtractionRules Extraction,
    IReadOnlyList<ProductionMethod> Methods,
    IReadOnlyList<LadderStep> LadderSteps,
    IReadOnlyList<WorkforceConversion> Conversions,
    IReadOnlyList<UnitDefinition> Units,
    PopulationRules Population,
    WarfareRules Warfare,
    VictoryRules Victory)
{
    public ProductionMethod Method(ProductionMethodId id) => Methods.Single(method => method.Id == id);

    public UnitDefinition Unit(UnitType type) => Units.Single(unit => unit.Type == type);

    public LadderStep LadderStepTo(GoodId good, ProductionTier tier) =>
        LadderSteps.Single(step => step.Good == good && step.Tier == tier);

    public WorkforceConversion ConversionTo(WorkforceType type) =>
        Conversions.Single(conversion => conversion.To == type);
}

/// <param name="Crew">Trabalhadores da equipe completa de um depósito.</param>
/// <param name="MilliPerDay">Milésimos de unidade por dia, com equipe completa e facção a 100%.</param>
public sealed record ExtractionRules(int Crew, int MilliPerDay);

/// <summary>O preço de alcançar um degrau do ladder.</summary>
public sealed record LadderStep(GoodId Good, ProductionTier Tier, Cost Cost);

/// <summary>O preço de converter uma pessoa livre para outro tipo de workforce.</summary>
public sealed record WorkforceConversion(WorkforceType To, Cost Cost);

/// <param name="GrowthDays">Dias para nascer um Trabalhador, enquanto houver vaga nas províncias.</param>
public sealed record PopulationRules(int GrowthDays);

/// <param name="MarchPerDay">Distância do mapa percorrida por dia.</param>
/// <param name="CaptureDays">Dias de ocupação sem oposição até a província trocar de dono.</param>
/// <param name="DamagePerEffectiveness">Força tirada por dia, por ponto de efetividade.</param>
/// <param name="RecoveryPerDay">Força recuperada por dia, parado em território próprio.</param>
public sealed record WarfareRules(int MarchPerDay, int CaptureDays, int DamagePerEffectiveness, int RecoveryPerDay);

/// <param name="ProvincePercent">Percentual de províncias que dá a vitória.</param>
/// <param name="HoldDays">Dias seguidos que é preciso mantê-lo.</param>
public sealed record VictoryRules(int ProvincePercent, int HoldDays);
