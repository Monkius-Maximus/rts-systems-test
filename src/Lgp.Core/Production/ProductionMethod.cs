using Lgp.Core.Economy;
using Lgp.Core.Goods;

namespace Lgp.Core.Production;

/// <summary>Os parâmetros de um método de produção. Vêm de <c>Data/rules.json</c>.</summary>
/// <param name="Output">O bem produzido.</param>
/// <param name="Tier">O degrau do método. Nulo nos bens finais, que herdam o tier dos insumos.</param>
/// <param name="OutputAmount">Quanto sai por lote.</param>
/// <param name="BatchDays">Dias por lote com a equipe completa.</param>
/// <param name="Inputs">O que cada lote consome, debitado quando o lote começa.</param>
/// <param name="Workers">Trabalhadores da equipe completa.</param>
/// <param name="Specialists">Especialistas da equipe completa.</param>
/// <param name="Cost">Quanto custa construir, ou converter um edifício para este método.</param>
public sealed record ProductionMethod(
    ProductionMethodId Id,
    GoodId Output,
    ProductionTier? Tier,
    int OutputAmount,
    int BatchDays,
    IReadOnlyList<GoodAmount> Inputs,
    int Workers,
    int Specialists,
    Cost Cost)
{
    /// <summary>Tamanho da equipe completa.</summary>
    public int CrewSize => Workers + Specialists;
}
