using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;
using Lgp.Core.Workforce;

namespace Lgp.Core.Commands;

/// <summary>Define quantos Trabalhadores operam um depósito.</summary>
public sealed record SetDepositCrew(int ProvinceId, int DepositIndex, int Crew) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwned(context, faction, ProvinceId) is RejectionReason reason)
        {
            return reason;
        }

        IReadOnlyList<DepositState> deposits = context.State.Province(ProvinceId).Deposits;
        if (DepositIndex < 0 || DepositIndex >= deposits.Count)
        {
            return RejectionReason.UnknownTarget;
        }

        if (Crew < 0 || Crew > context.Rules.Extraction.Crew)
        {
            return RejectionReason.InvalidCrew;
        }

        int extra = Crew - deposits[DepositIndex].Crew;
        return extra > context.FreeWorkforce(faction.Id).Workers && extra > 0
            ? RejectionReason.NotEnoughWorkforce
            : null;
    }

    internal override void Apply(MatchContext context, FactionState faction) =>
        context.State.Province(ProvinceId).Deposits[DepositIndex].Crew = Crew;
}

/// <summary>Define a equipe de um edifício.</summary>
public sealed record SetBuildingCrew(int ProvinceId, int BuildingIndex, int Workers, int Specialists) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwnedBuilding(context, faction, ProvinceId, BuildingIndex) is RejectionReason reason)
        {
            return reason;
        }

        BuildingState building = context.State.Province(ProvinceId).Buildings[BuildingIndex];
        if (building is not { Method: ProductionMethodId methodId, Construction: null })
        {
            return RejectionReason.UnderConstruction;
        }

        ProductionMethod method = context.Rules.Method(methodId);
        if (Workers < 0 || Workers > method.Workers || Specialists < 0 || Specialists > method.Specialists)
        {
            return RejectionReason.InvalidCrew;
        }

        WorkforceCount free = context.FreeWorkforce(faction.Id);
        int extraWorkers = Workers - building.Workers;
        int extraSpecialists = Specialists - building.Specialists;
        return (extraWorkers > 0 && extraWorkers > free.Workers)
            || (extraSpecialists > 0 && extraSpecialists > free.Specialists)
            ? RejectionReason.NotEnoughWorkforce
            : null;
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        BuildingState building = context.State.Province(ProvinceId).Buildings[BuildingIndex];
        building.Workers = Workers;
        building.Specialists = Specialists;
    }
}

/// <summary>Ergue um edifício num slot livre.</summary>
public sealed record ConstructBuilding(int ProvinceId, ProductionMethodId Method) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwned(context, faction, ProvinceId) is RejectionReason reason)
        {
            return reason;
        }

        if (context.State.Province(ProvinceId).Buildings.Count >= context.Content.Setup(ProvinceId).Slots)
        {
            return RejectionReason.NoFreeSlot;
        }

        ProductionMethod method = context.Rules.Method(Method);
        return CheckUnlocked(faction, method) ?? CheckAffordable(faction, method.Cost);
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        ProductionMethod method = context.Rules.Method(Method);
        Payment.Pay(faction.Pool, method.Cost);
        ProvinceState province = context.State.Province(ProvinceId);
        province.Buildings = [.. province.Buildings, new BuildingState
        {
            Construction = new ConstructionState { Method = Method, DaysLeft = method.Cost.Days },
        }];
    }

    internal static RejectionReason? CheckUnlocked(FactionState faction, ProductionMethod method) =>
        method.Tier is ProductionTier tier && tier > faction.Ladder(method.Output).Tier
            ? RejectionReason.TierNotUnlocked
            : null;
}

/// <summary>Converte um edifício para um degrau superior do mesmo bem.</summary>
public sealed record UpgradeBuilding(int ProvinceId, int BuildingIndex, ProductionMethodId Method) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (CheckOwnedBuilding(context, faction, ProvinceId, BuildingIndex) is RejectionReason reason)
        {
            return reason;
        }

        BuildingState building = context.State.Province(ProvinceId).Buildings[BuildingIndex];
        if (building is not { Method: ProductionMethodId currentId, Construction: null })
        {
            return RejectionReason.UnderConstruction;
        }

        ProductionMethod current = context.Rules.Method(currentId);
        ProductionMethod target = context.Rules.Method(Method);
        if (target.Output != current.Output)
        {
            return RejectionReason.IncompatibleMethod;
        }

        if (target.Tier is null || target.Tier <= current.Tier)
        {
            return RejectionReason.AlreadyAtMethod;
        }

        return ConstructBuilding.CheckUnlocked(faction, target) ?? CheckAffordable(faction, target.Cost);
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        ProductionMethod target = context.Rules.Method(Method);
        Payment.Pay(faction.Pool, target.Cost);
        BuildingState building = context.State.Province(ProvinceId).Buildings[BuildingIndex];
        building.Workers = 0;
        building.Specialists = 0;
        building.Construction = new ConstructionState { Method = Method, DaysLeft = target.Cost.Days };
    }
}

/// <summary>Derruba um edifício e libera o slot. O custo não volta.</summary>
public sealed record DemolishBuilding(int ProvinceId, int BuildingIndex) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction) =>
        CheckOwnedBuilding(context, faction, ProvinceId, BuildingIndex);

    internal override void Apply(MatchContext context, FactionState faction)
    {
        ProvinceState province = context.State.Province(ProvinceId);
        province.Buildings = [.. province.Buildings.Where((_, index) => index != BuildingIndex)];
    }
}

/// <summary>Começa a subir um degrau do ladder.</summary>
public sealed record AdvanceLadder(GoodId Good) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        LadderState ladder = faction.Ladder(Good);
        if (ladder.NextTier is null)
        {
            return RejectionReason.LadderComplete;
        }

        return ladder.AdvanceDaysLeft is not null
            ? RejectionReason.LadderAlreadyAdvancing
            : CheckAffordable(faction, context.LadderCost(faction.Id, ladder));
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        LadderState ladder = faction.Ladder(Good);
        Cost cost = context.LadderCost(faction.Id, ladder);
        Payment.Pay(faction.Pool, cost);
        ladder.AdvanceDaysLeft = cost.Days;
    }
}

/// <summary>Converte uma pessoa livre em outro tipo de workforce.</summary>
public sealed record ConvertWorkforce(WorkforceType From, WorkforceType To) : Command
{
    internal override RejectionReason? Check(MatchContext context, FactionState faction)
    {
        if (From == To)
        {
            return RejectionReason.SameWorkforceType;
        }

        return context.FreeWorkforce(faction.Id).Of(From) < 1
            ? RejectionReason.NotEnoughWorkforce
            : CheckAffordable(faction, context.ConversionCost(faction.Id, To));
    }

    internal override void Apply(MatchContext context, FactionState faction)
    {
        Cost cost = context.ConversionCost(faction.Id, To);
        Payment.Pay(faction.Pool, cost);
        faction.Workforce = faction.Workforce.Plus(From, -1);
        faction.Conversions = [.. faction.Conversions, new ConversionState { To = To, DaysLeft = cost.Days }];
    }
}
