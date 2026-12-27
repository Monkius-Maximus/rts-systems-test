using System.Text.Json.Serialization;
using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Production;
using Lgp.Core.Workforce;

namespace Lgp.Core.State;

/// <summary>Uma facção durante a partida.</summary>
public sealed class FactionState
{
    [JsonInclude]
    public FactionId Id { get; internal set; }

    [JsonInclude]
    public GoodsPool Pool { get; internal set; } = new();

    /// <summary>Totais por tipo, contando quem está ocupado. Quem está em conversão fica fora.</summary>
    [JsonInclude]
    public WorkforceCount Workforce { get; internal set; } = new(0, 0, 0);

    [JsonInclude]
    public IReadOnlyList<LadderState> Ladders { get; internal set; } = [];

    [JsonInclude]
    public IReadOnlyList<ConversionState> Conversions { get; internal set; } = [];

    /// <summary>Dias acumulados até o próximo Trabalhador nascer.</summary>
    [JsonInclude]
    public int GrowthDays { get; internal set; }

    /// <summary>Perdeu a última província e saiu da partida.</summary>
    [JsonInclude]
    public bool IsEliminated { get; internal set; }

    /// <summary>Todas as pessoas da facção, inclusive em conversão.</summary>
    public int TotalPopulation => Workforce.Total + Conversions.Count;

    public LadderState Ladder(GoodId good) => Ladders.Single(ladder => ladder.Good == good);
}

/// <summary>Uma contagem por tipo de workforce.</summary>
public sealed record WorkforceCount(int Workers, int Specialists, int Soldiers)
{
    public int Total => Workers + Specialists + Soldiers;

    public int Of(WorkforceType type) => type switch
    {
        WorkforceType.Worker => Workers,
        WorkforceType.Specialist => Specialists,
        WorkforceType.Soldier => Soldiers,
    };

    internal WorkforceCount Plus(WorkforceType type, int amount) => type switch
    {
        WorkforceType.Worker => this with { Workers = Workers + amount },
        WorkforceType.Specialist => this with { Specialists = Specialists + amount },
        WorkforceType.Soldier => this with { Soldiers = Soldiers + amount },
    };
}

/// <summary>Até onde a facção já subiu num ladder.</summary>
public sealed class LadderState
{
    [JsonInclude]
    public GoodId Good { get; internal set; }

    [JsonInclude]
    public ProductionTier Tier { get; internal set; }

    /// <summary>Dias até alcançar o próximo degrau. Nulo se não está subindo.</summary>
    [JsonInclude]
    public int? AdvanceDaysLeft { get; internal set; }

    /// <summary>O próximo degrau, ou nulo no topo.</summary>
    public ProductionTier? NextTier => Tier switch
    {
        ProductionTier.Tier1 => ProductionTier.Tier2,
        ProductionTier.Tier2 => ProductionTier.Tier3,
        ProductionTier.Tier3 => null,
    };
}

/// <summary>Uma pessoa mudando de tipo de workforce.</summary>
public sealed class ConversionState
{
    [JsonInclude]
    public WorkforceType To { get; internal set; }

    [JsonInclude]
    public int DaysLeft { get; internal set; }
}
