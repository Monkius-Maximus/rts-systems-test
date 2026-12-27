using Lgp.Core.Economy;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Commands;

/// <summary>Treina uma unidade, equipada com bens do tier pedido.</summary>
public sealed record TrainUnit(int ProvinceId, UnitType Type, ProductionTier Tier) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwned(context, faction, ProvinceId) is RejectionReason reason)
        {
            return reason;
        }

        if (context.State.StationedIn(ProvinceId).Any(army => army.Owner != faction.Id))
        {
            return RejectionReason.ProvinceContested;
        }

        if (context.UnitCount(faction.Id) >= context.Content.Faction(faction.Id).MaxUnits)
        {
            return RejectionReason.UnitLimitReached;
        }

        UnitDefinition unit = context.Rules.Unit(Type);
        if (context.FreeWorkforce(faction.Id).Soldiers < unit.Soldiers)
        {
            return RejectionReason.NotEnoughWorkforce;
        }

        return faction.Pool.Balance(StockKey.Tiered(unit.Good, Tier)) < unit.GoodAmount
            ? RejectionReason.NotEnoughGoods
            : null;
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        UnitDefinition unit = context.Rules.Unit(Type);
        faction.Pool.Debit(StockKey.Tiered(unit.Good, Tier), unit.GoodAmount);
        ProvinceState province = context.State.Province(ProvinceId);
        province.Training =
            [.. province.Training, new TrainingState { Type = Type, Tier = Tier, DaysLeft = unit.TrainingDays }];
    }
}

/// <summary>
/// Marcha até uma província, pelo caminho mais rápido. Também é como se recua: sair de uma batalha
/// é livre (doc 20 §9 #5).
/// </summary>
public sealed record MoveArmy(int ArmyId, int Destination) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwnedArmy(context, faction, ArmyId) is RejectionReason reason)
        {
            return reason;
        }

        if (Destination < 1 || Destination > context.State.Provinces.Count)
        {
            return RejectionReason.UnknownTarget;
        }

        ArmyState army = context.State.FindArmy(ArmyId)!;
        return army.ProvinceId == Destination && !army.IsMarching ? RejectionReason.AlreadyThere : null;
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        ArmyState army = context.State.FindArmy(ArmyId)!;
        if (army.ProvinceId == Destination)
        {
            MovementSystem.Halt(army);
            return;
        }

        IReadOnlyList<int> path = Pathfinder.Find(context, army.ProvinceId, Destination);
        if (army.IsMarching && army.Path[0] == path[0])
        {
            // Mesmo trecho: mudar só o destino não faz o exército voltar ao começo da estrada.
            army.Path = path;
            return;
        }

        MovementSystem.SetPath(context, army, path);
    }
}

/// <summary>Junta a este exército todos os outros da facção parados na mesma província.</summary>
public sealed record MergeArmies(int ArmyId) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwnedArmy(context, faction, ArmyId) is RejectionReason reason)
        {
            return reason;
        }

        ArmyState army = context.State.FindArmy(ArmyId)!;
        if (army.IsMarching)
        {
            return RejectionReason.ArmyMarching;
        }

        return Companions(context, army).Length == 0 ? RejectionReason.NothingToMerge : null;
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        ArmyState army = context.State.FindArmy(ArmyId)!;
        ArmyState[] companions = Companions(context, army);
        army.Units = [.. army.Units, .. companions.SelectMany(other => other.Units)];
        context.State.Armies = [.. context.State.Armies.Where(other => !companions.Contains(other))];
    }

    private static ArmyState[] Companions(MatchContext context, ArmyState army) =>
        [.. context.State.StationedIn(army.ProvinceId).Where(other => other.Owner == army.Owner && other != army)];
}

/// <summary>Separa metade das unidades num exército novo, na mesma província.</summary>
public sealed record SplitArmy(int ArmyId) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwnedArmy(context, faction, ArmyId) is RejectionReason reason)
        {
            return reason;
        }

        ArmyState army = context.State.FindArmy(ArmyId)!;
        if (army.IsMarching)
        {
            return RejectionReason.ArmyMarching;
        }

        return army.Units.Count < 2 ? RejectionReason.CannotSplit : null;
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        // Uma sim, uma não: as duas metades ficam com composição parecida.
        ArmyState army = context.State.FindArmy(ArmyId)!;
        UnitState[] ordered = [.. army.Units.OrderBy(unit => unit.Type).ThenBy(unit => unit.Tier)];
        army.Units = [.. ordered.Where((_, index) => index % 2 == 0)];
        context.State.Armies = [.. context.State.Armies, new ArmyState
        {
            Id = context.State.NextArmyId++,
            Owner = faction.Id,
            ProvinceId = army.ProvinceId,
            Units = [.. ordered.Where((_, index) => index % 2 == 1)],
        }];
    }
}
