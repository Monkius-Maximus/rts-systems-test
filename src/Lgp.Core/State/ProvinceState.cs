using System.Text.Json.Serialization;
using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;

namespace Lgp.Core.State;

/// <summary>Uma província durante a partida: o que é local é a capacidade de produzir (doc 10 §4-A).</summary>
public sealed class ProvinceState
{
    [JsonInclude]
    public int Id { get; internal set; }

    /// <summary>Nulo se nenhuma facção a controla.</summary>
    [JsonInclude]
    public FactionId? Owner { get; internal set; }

    [JsonInclude]
    public IReadOnlyList<DepositState> Deposits { get; internal set; } = [];

    [JsonInclude]
    public IReadOnlyList<BuildingState> Buildings { get; internal set; } = [];

    [JsonInclude]
    public IReadOnlyList<TrainingState> Training { get; internal set; } = [];

    /// <summary>Ocupação em andamento. Nulo se ninguém a está tomando.</summary>
    [JsonInclude]
    public CaptureState? Capture { get; internal set; }
}

/// <summary>Um depósito de bem bruto. Sem Trabalhadores, fica dormente.</summary>
public sealed class DepositState
{
    [JsonInclude]
    public GoodId Good { get; internal set; }

    [JsonInclude]
    public int Crew { get; internal set; }

    /// <summary>Fração já extraída da próxima unidade, em milésimos.</summary>
    [JsonInclude]
    public int ProgressMilli { get; internal set; }
}

/// <summary>Um edifício de processamento, ocupando um slot.</summary>
public sealed class BuildingState
{
    /// <summary>O método em operação. Nulo enquanto o edifício ainda está sendo erguido.</summary>
    [JsonInclude]
    public ProductionMethodId? Method { get; internal set; }

    /// <summary>Obra em andamento, nova ou de conversão. Durante a obra não se produz.</summary>
    [JsonInclude]
    public ConstructionState? Construction { get; internal set; }

    [JsonInclude]
    public int Workers { get; internal set; }

    [JsonInclude]
    public int Specialists { get; internal set; }

    /// <summary>O lote em produção, com os insumos já gastos.</summary>
    [JsonInclude]
    public BatchState? Batch { get; internal set; }
}

public sealed class ConstructionState
{
    [JsonInclude]
    public ProductionMethodId Method { get; internal set; }

    [JsonInclude]
    public int DaysLeft { get; internal set; }
}

/// <summary>O que vai sair do lote, e quanto já andou.</summary>
public sealed class BatchState
{
    [JsonInclude]
    public GoodId Good { get; internal set; }

    [JsonInclude]
    public ProductionTier Tier { get; internal set; }

    /// <summary>Milésimos de dia de equipe completa já trabalhados.</summary>
    [JsonInclude]
    public int ProgressMilli { get; internal set; }

    public StockKey Output => StockKey.Tiered(Good, Tier);
}

/// <summary>Uma unidade em treinamento na província.</summary>
public sealed class TrainingState
{
    [JsonInclude]
    public UnitType Type { get; internal set; }

    [JsonInclude]
    public ProductionTier Tier { get; internal set; }

    [JsonInclude]
    public int DaysLeft { get; internal set; }
}

public sealed class CaptureState
{
    [JsonInclude]
    public FactionId By { get; internal set; }

    [JsonInclude]
    public int Days { get; internal set; }
}
