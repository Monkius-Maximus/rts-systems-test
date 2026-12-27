using System.Text.Json.Serialization;
using Lgp.Core.Factions;
using Lgp.Core.Military;
using Lgp.Core.Production;

namespace Lgp.Core.State;

/// <summary>Um blob de exército (doc 20 §2).</summary>
public sealed class ArmyState
{
    [JsonInclude]
    public int Id { get; internal set; }

    [JsonInclude]
    public FactionId Owner { get; internal set; }

    /// <summary>Onde está. Em marcha, é a província de onde saiu.</summary>
    [JsonInclude]
    public int ProvinceId { get; internal set; }

    [JsonInclude]
    public IReadOnlyList<UnitState> Units { get; internal set; } = [];

    /// <summary>As províncias que ainda faltam atravessar. Vazio se está parado.</summary>
    [JsonInclude]
    public IReadOnlyList<int> Path { get; internal set; } = [];

    /// <summary>Dias já marchados no trecho atual.</summary>
    [JsonInclude]
    public int MarchDays { get; internal set; }

    /// <summary>Duração do trecho atual. Zero se está parado.</summary>
    [JsonInclude]
    public int MarchDaysTotal { get; internal set; }

    public bool IsMarching => Path.Count > 0;
}

/// <summary>Uma unidade dentro de um exército.</summary>
public sealed class UnitState
{
    /// <summary>Força de uma unidade intacta.</summary>
    public const int FullStrength = 1000;

    [JsonInclude]
    public UnitType Type { get; internal set; }

    /// <summary>Tier dos bens que a equiparam.</summary>
    [JsonInclude]
    public ProductionTier Tier { get; internal set; }

    /// <summary>De 1 a <see cref="FullStrength"/>. Em zero, a unidade deixa de existir.</summary>
    [JsonInclude]
    public int Strength { get; internal set; }
}
