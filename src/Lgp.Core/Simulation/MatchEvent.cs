using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;

namespace Lgp.Core.Simulation;

/// <summary>Algo que aconteceu num dia e que a apresentação pode querer mostrar ou tocar.</summary>
/// <remarks>É aviso, não estado: a partida não depende de ninguém ler os eventos.</remarks>
public abstract record MatchEvent;

public sealed record BuildingCompleted(FactionId Faction, int ProvinceId, ProductionMethodId Method) : MatchEvent;

public sealed record LadderAdvanced(FactionId Faction, GoodId Good, ProductionTier Tier) : MatchEvent;

public sealed record UnitTrained(FactionId Faction, int ProvinceId, UnitType Type, ProductionTier Tier) : MatchEvent;

public sealed record BattleStarted(int ProvinceId, IReadOnlyList<FactionId> Factions) : MatchEvent;

public sealed record ArmyDestroyed(FactionId Faction, int ProvinceId) : MatchEvent;

/// <param name="From">Nulo se a província não tinha dono.</param>
public sealed record ProvinceCaptured(int ProvinceId, FactionId? From, FactionId To) : MatchEvent;

public sealed record FactionEliminated(FactionId Faction) : MatchEvent;

/// <summary>Uma facção passou do limiar de vitória e a contagem começou.</summary>
public sealed record DominanceStarted(FactionId Faction, int DaysToWin) : MatchEvent;

public sealed record MatchWon(FactionId Faction) : MatchEvent;
