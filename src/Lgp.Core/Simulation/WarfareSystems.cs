using Lgp.Core.Content;
using Lgp.Core.Factions;
using Lgp.Core.Military;
using Lgp.Core.State;
using Lgp.Core.Workforce;

namespace Lgp.Core.Simulation;

/// <summary>Unidades treinadas entram em campo na própria província (doc 20 §9 #6).</summary>
internal static class TrainingSystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        foreach (ProvinceState province in context.State.Provinces.Where(province => province.Training.Count > 0))
        {
            FactionId owner = province.Owner
                ?? throw new InvalidOperationException($"Province {province.Id} trains units but has no owner.");

            foreach (TrainingState training in province.Training)
            {
                training.DaysLeft--;
                if (training.DaysLeft == 0)
                {
                    Deploy(context.State, owner, province.Id, training);
                    events.Add(new UnitTrained(owner, province.Id, training.Type, training.Tier));
                }
            }

            province.Training = [.. province.Training.Where(training => training.DaysLeft > 0)];
        }
    }

    private static void Deploy(MatchState state, FactionId owner, int provinceId, TrainingState training)
    {
        UnitState unit = new() { Type = training.Type, Tier = training.Tier, Strength = UnitState.FullStrength };
        ArmyState? garrison = state.StationedIn(provinceId).FirstOrDefault(army => army.Owner == owner);
        if (garrison is not null)
        {
            garrison.Units = [.. garrison.Units, unit];
            return;
        }

        state.Armies = [.. state.Armies, new ArmyState
        {
            Id = state.NextArmyId++,
            Owner = owner,
            ProvinceId = provinceId,
            Units = [unit],
        }];
    }
}

/// <summary>Exércitos marcham de província em província (doc 20 §9 #3).</summary>
internal static class MovementSystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        StopHeadOnMarches(context.State);

        foreach (ArmyState army in context.State.Armies.Where(army => army.IsMarching).ToArray())
        {
            army.MarchDays++;
            if (army.MarchDays == army.MarchDaysTotal)
            {
                Arrive(context, army, events);
            }
        }
    }

    /// <summary>
    /// Dois exércitos hostis na mesma estrada, em sentidos opostos, não se atravessam: quem andou
    /// menos espera onde estava e a batalha acontece ali.
    /// </summary>
    private static void StopHeadOnMarches(MatchState state)
    {
        foreach (ArmyState army in state.Armies)
        {
            if (!army.IsMarching)
            {
                continue;
            }

            ArmyState? oncoming = state.Armies.FirstOrDefault(other =>
                other.IsMarching
                && other.Owner != army.Owner
                && other.ProvinceId == army.Path[0]
                && other.Path[0] == army.ProvinceId);
            if (oncoming is not null)
            {
                Halt(oncoming.MarchDays <= army.MarchDays ? oncoming : army);
            }
        }
    }

    private static void Arrive(MatchContext context, ArmyState army, List<MatchEvent> events)
    {
        army.ProvinceId = army.Path[0];
        bool wasBattle = context.State.IsBattle(army.ProvinceId);
        bool meetsEnemy = context.State.StationedIn(army.ProvinceId).Any(other => other.Owner != army.Owner);

        if (army.Path.Count > 1 && !meetsEnemy)
        {
            SetPath(context, army, [.. army.Path.Skip(1)]);
            return;
        }

        Halt(army);
        if (meetsEnemy && !wasBattle)
        {
            events.Add(new BattleStarted(
                army.ProvinceId,
                [.. context.State.StationedIn(army.ProvinceId).Select(other => other.Owner).Distinct().Order()]));
        }
    }

    internal static void SetPath(MatchContext context, ArmyState army, IReadOnlyList<int> path)
    {
        army.Path = path;
        army.MarchDays = 0;
        army.MarchDaysTotal = context.MarchDays(army.ProvinceId, path[0]);
    }

    internal static void Halt(ArmyState army)
    {
        army.Path = [];
        army.MarchDays = 0;
        army.MarchDaysTotal = 0;
    }
}

/// <summary>
/// Combate automático e determinístico: a mesma fórmula para o jogador e para a IA, sem sorte
/// (doc 20 §4). Fora de combate, unidades em território próprio se recuperam.
/// </summary>
internal static class CombatSystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        foreach (ProvinceState province in context.State.Provinces)
        {
            if (context.State.IsBattle(province.Id))
            {
                Fight(context, province.Id, events);
            }
            else
            {
                Recover(context, province);
            }
        }
    }

    private static void Fight(MatchContext context, int provinceId, List<MatchEvent> events)
    {
        ArmyState[] armies = [.. context.State.StationedIn(provinceId)];

        // O dano de todos é calculado antes de alguém sofrer: não existe vantagem de quem bate primeiro.
        Dictionary<ArmyState, int> damagePerUnit = [];
        foreach (ArmyState army in armies)
        {
            int damage = 0;
            foreach (FactionId attacker in armies.Select(other => other.Owner).Distinct().Where(id => id != army.Owner))
            {
                int targets = armies.Where(other => other.Owner != attacker).Sum(other => other.Units.Count);
                damage += Damage(context, armies.Where(other => other.Owner == attacker)) / targets;
            }

            // Ao menos 1, para uma batalha entre restos de exército sempre terminar.
            damagePerUnit[army] = Math.Max(1, damage);
        }

        foreach (ArmyState army in armies)
        {
            foreach (UnitState unit in army.Units)
            {
                unit.Strength -= damagePerUnit[army];
            }

            Bury(context, army);
            if (army.Units.Count == 0)
            {
                context.State.Armies = [.. context.State.Armies.Where(other => other != army)];
                events.Add(new ArmyDestroyed(army.Owner, provinceId));
            }
        }
    }

    private static int Damage(MatchContext context, IEnumerable<ArmyState> armies) =>
        armies.SelectMany(army => army.Units).Sum(unit =>
            context.Rules.Unit(unit.Type).EffectivenessAt(unit.Tier)
            * context.Rules.Warfare.DamagePerEffectiveness
            * unit.Strength
            / UnitState.FullStrength);

    /// <summary>Os soldados morrem com a unidade (doc 20 §7).</summary>
    private static void Bury(MatchContext context, ArmyState army)
    {
        int lost = army.Units
            .Where(unit => unit.Strength <= 0)
            .Sum(unit => context.Rules.Unit(unit.Type).Soldiers);
        FactionState owner = context.State.Faction(army.Owner);
        owner.Workforce = owner.Workforce.Plus(WorkforceType.Soldier, -lost);
        army.Units = [.. army.Units.Where(unit => unit.Strength > 0)];
    }

    private static void Recover(MatchContext context, ProvinceState province)
    {
        foreach (UnitState unit in context.State.StationedIn(province.Id)
            .Where(army => army.Owner == province.Owner)
            .SelectMany(army => army.Units))
        {
            unit.Strength = Math.Min(UnitState.FullStrength, unit.Strength + context.Rules.Warfare.RecoveryPerDay);
        }
    }
}

/// <summary>Ocupar uma província sem oposição a conquista, com os edifícios (doc 10 §4-A.3).</summary>
internal static class CaptureSystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        foreach (ProvinceState province in context.State.Provinces)
        {
            if (context.State.IsBattle(province.Id))
            {
                continue;
            }

            FactionId? occupier = context.State.StationedIn(province.Id)
                .Select(army => (FactionId?)army.Owner)
                .FirstOrDefault();
            if (occupier is not FactionId by || by == province.Owner)
            {
                province.Capture = null;
                continue;
            }

            if (province.Capture?.By != by)
            {
                province.Capture = new CaptureState { By = by };
            }

            province.Capture.Days++;
            if (province.Capture.Days == context.Rules.Warfare.CaptureDays)
            {
                events.Add(new ProvinceCaptured(province.Id, province.Owner, by));
                Transfer(province, by);
            }
        }
    }

    /// <summary>Os edifícios ficam, com tier e lote. As equipes e os recrutas voltam para o antigo dono.</summary>
    private static void Transfer(ProvinceState province, FactionId newOwner)
    {
        province.Owner = newOwner;
        province.Capture = null;
        province.Training = [];
        foreach (DepositState deposit in province.Deposits)
        {
            deposit.Crew = 0;
        }

        foreach (BuildingState building in province.Buildings)
        {
            building.Workers = 0;
            building.Specialists = 0;
        }
    }
}

/// <summary>Eliminação e vitória territorial (doc 00 §9 #1).</summary>
internal static class VictorySystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        MatchState state = context.State;
        foreach (FactionState faction in state.Factions)
        {
            if (!faction.IsEliminated && state.ProvinceCount(faction.Id) == 0)
            {
                faction.IsEliminated = true;
                faction.Conversions = [];
                state.Armies = [.. state.Armies.Where(army => army.Owner != faction.Id)];
                events.Add(new FactionEliminated(faction.Id));
            }
        }

        UpdateDominance(context, events);

        FactionState[] alive = [.. state.Factions.Where(faction => !faction.IsEliminated)];
        FactionId? winner = alive.Length == 1
            ? alive[0].Id
            : state.Dominance is DominanceState dominance && dominance.Days >= context.Rules.Victory.HoldDays
                ? dominance.Faction
                : null;
        if (winner is FactionId id)
        {
            state.Winner = id;
            events.Add(new MatchWon(id));
        }
    }

    private static void UpdateDominance(MatchContext context, List<MatchEvent> events)
    {
        MatchState state = context.State;
        VictoryRules rules = context.Rules.Victory;
        FactionId? leader = state.Factions
            .Where(faction => state.ProvinceCount(faction.Id) * 100 >= rules.ProvincePercent * state.Provinces.Count)
            .Select(faction => (FactionId?)faction.Id)
            .FirstOrDefault();

        if (leader is not FactionId id)
        {
            state.Dominance = null;
            return;
        }

        if (state.Dominance?.Faction != id)
        {
            state.Dominance = new DominanceState { Faction = id };
            events.Add(new DominanceStarted(id, rules.HoldDays));
        }

        state.Dominance.Days++;
    }
}
