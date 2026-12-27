using System.Text.Json.Serialization;
using Lgp.Core.Factions;

namespace Lgp.Core.State;

/// <summary>
/// O estado inteiro de uma partida. É só dado: as regras ficam em <c>Simulation/</c> e
/// <c>Commands/</c>, e é exatamente isto que o save grava (doc 30 §10.1).
/// </summary>
/// <remarks>
/// Os setters são internos: a apresentação lê tudo e não altera nada. Para mudar a partida, ela
/// envia um comando.
/// </remarks>
public sealed class MatchState
{
    /// <summary>Dias já simulados.</summary>
    [JsonInclude]
    public int Day { get; internal set; }

    /// <summary>A facção do jogador, ou nulo quando as três são da IA.</summary>
    [JsonInclude]
    public FactionId? PlayerFaction { get; internal set; }

    [JsonInclude]
    public IReadOnlyList<FactionState> Factions { get; internal set; } = [];

    /// <summary>Na ordem dos ids do mapa.</summary>
    [JsonInclude]
    public IReadOnlyList<ProvinceState> Provinces { get; internal set; } = [];

    /// <summary>Em ordem crescente de id.</summary>
    [JsonInclude]
    public IReadOnlyList<ArmyState> Armies { get; internal set; } = [];

    [JsonInclude]
    public int NextArmyId { get; internal set; } = 1;

    /// <summary>Quem está acima do limiar de vitória, e há quantos dias.</summary>
    [JsonInclude]
    public DominanceState? Dominance { get; internal set; }

    /// <summary>Quem venceu. Nulo enquanto a partida corre.</summary>
    [JsonInclude]
    public FactionId? Winner { get; internal set; }

    /// <summary>A partida acabou: alguém venceu, ou a facção do jogador caiu.</summary>
    public bool IsOver => Winner is not null || (PlayerFaction is FactionId player && Faction(player).IsEliminated);

    public FactionState Faction(FactionId id) => Factions.Single(faction => faction.Id == id);

    public ProvinceState Province(int id) => Provinces[id - 1];

    /// <summary>O exército, ou nulo se ele não existe mais.</summary>
    public ArmyState? FindArmy(int id) => Armies.FirstOrDefault(army => army.Id == id);

    public int ProvinceCount(FactionId faction) => Provinces.Count(province => province.Owner == faction);

    /// <summary>Exércitos parados na província: os que lutam, capturam e recebem reforço.</summary>
    public IEnumerable<ArmyState> StationedIn(int provinceId) =>
        Armies.Where(army => army.ProvinceId == provinceId && !army.IsMarching);

    /// <summary>Se há exércitos de mais de uma facção parados na província.</summary>
    public bool IsBattle(int provinceId) =>
        StationedIn(provinceId).Select(army => army.Owner).Distinct().Count() > 1;
}

public sealed class DominanceState
{
    [JsonInclude]
    public FactionId Faction { get; internal set; }

    [JsonInclude]
    public int Days { get; internal set; }
}
