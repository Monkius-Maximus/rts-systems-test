using Lgp.Core.Commands;
using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;
using Lgp.Core.Workforce;

namespace Lgp.Core.Ai;

/// <summary>Produção, ladder, workforce e treinamento da IA.</summary>
internal static class AiEconomy
{
    /// <summary>Abaixo disto a IA não tira mais ninguém dos campos e minas.</summary>
    private const int MinimumWorkers = 8;

    public static void Act(MatchContext context, FactionState faction)
    {
        Train(context, faction);
        Climb(context, faction);
        Build(context, faction);
        Staff(context, faction);
    }

    /// <summary>Treina o que der, da combinação mais efetiva para a menos.</summary>
    private static void Train(MatchContext context, FactionState faction)
    {
        ProvinceState? camp = context.State.Provinces
            .Where(province => province.Owner == faction.Id && context.HostilePower(faction.Id, province.Id) == 0)
            .OrderByDescending(province => context.Power(context.State.StationedIn(province.Id)
                .Where(army => army.Owner == faction.Id)
                .SelectMany(army => army.Units)))
            .FirstOrDefault();
        if (camp is null)
        {
            return;
        }

        foreach ((UnitDefinition unit, ProductionTier tier) in context.Rules.Units
            .SelectMany(unit => Enum.GetValues<ProductionTier>().Select(tier => (unit, tier)))
            .OrderByDescending(option => option.unit.EffectivenessAt(option.tier)))
        {
            while (AiPlayer.Try(context, faction, new TrainUnit(camp.Id, unit.Type, tier)))
            {
            }
        }
    }

    private static void Climb(MatchContext context, FactionState faction)
    {
        if (faction.Ladders.Any(ladder => ladder.AdvanceDaysLeft is not null))
        {
            return;
        }

        if (NextLadder(context, faction) is LadderState ladder)
        {
            AiPlayer.Try(context, faction, new AdvanceLadder(ladder.Good));
        }
    }

    /// <summary>O ladder mais barato de subir, entre os que a facção já produz.</summary>
    private static LadderState? NextLadder(MatchContext context, FactionState faction) =>
        faction.Ladders
            .Where(ladder => ladder.NextTier is not null && CountOf(context, faction, ladder.Good) > 0)
            .OrderBy(ladder => ladder.NextTier)
            .ThenBy(ladder => context.Content.Faction(faction.Id).LadderOf(ladder.Good).CostPercent)
            .FirstOrDefault();

    private static void Build(MatchContext context, FactionState faction)
    {
        ProvinceState[] provinces = [.. context.State.Provinces.Where(province =>
            province.Owner == faction.Id && context.HostilePower(faction.Id, province.Id) == 0)];

        // Uma obra por vez: em paralelo, a madeira acaba antes de qualquer uma terminar.
        if (provinces.SelectMany(province => province.Buildings).Any(building => building.Construction is not null))
        {
            return;
        }

        if (MissingOutput(context, faction, provinces.Length) is GoodId output)
        {
            ProductionMethod method = BestMethod(context, faction, output);
            foreach (ProvinceState province in provinces)
            {
                if (AiPlayer.Try(context, faction, new ConstructBuilding(province.Id, method.Id)))
                {
                    return;
                }
            }
        }

        foreach (ProvinceState province in provinces)
        {
            for (int index = 0; index < province.Buildings.Count; index++)
            {
                if (province.Buildings[index].Method is ProductionMethodId current
                    && AiPlayer.Try(context, faction, new UpgradeBuilding(
                        province.Id, index, BestMethod(context, faction, context.Rules.Method(current).Output).Id)))
                {
                    return;
                }
            }
        }
    }

    /// <summary>O primeiro bem, em ordem de necessidade, com menos fábricas do que o território pede.</summary>
    private static GoodId? MissingOutput(MatchContext context, FactionState faction, int provinceCount)
    {
        bool saltpeter = HasAccessTo(context, faction, GoodId.Saltpeter);
        bool copper = HasAccessTo(context, faction, GoodId.Copper);
        (GoodId Good, int Target)[] plan =
        [
            (GoodId.Steel, 1 + (provinceCount / 6)),
            (GoodId.Armaments, 1),
            (GoodId.Gunpowder, saltpeter ? 1 + (provinceCount / 12) : 0),
            (GoodId.Artillery, saltpeter ? 1 : 0),
            (GoodId.Firearms, saltpeter && copper ? 1 : 0),
            (GoodId.Armaments, 1 + (provinceCount / 10)),
        ];
        return plan
            .Where(entry => CountOf(context, faction, entry.Good) < entry.Target)
            .Select(entry => (GoodId?)entry.Good)
            .FirstOrDefault();
    }

    private static void Staff(MatchContext context, FactionState faction)
    {
        int specialistsNeeded = context.State.Provinces
            .Where(province => province.Owner == faction.Id)
            .SelectMany(province => province.Buildings)
            .Sum(building => context.Rules.Method(building.Construction?.Method ?? building.Method!.Value).Specialists);
        bool wantsSpecialist =
            specialistsNeeded > faction.Workforce.Specialists + Converting(faction, WorkforceType.Specialist);

        int unitsAllowed = context.Content.Faction(faction.Id).MaxUnits - context.UnitCount(faction.Id);
        int soldiersReady = context.FreeWorkforce(faction.Id).Soldiers + Converting(faction, WorkforceType.Soldier);
        bool wantsSoldier = soldiersReady < Math.Min(unitsAllowed, 2);

        int spare = Math.Max(0, faction.Workforce.Workers - MinimumWorkers);
        int reserve = Math.Min(spare, (wantsSpecialist ? 1 : 0) + (wantsSoldier ? 1 : 0));

        // Com meio exército de pé, vale parar as fábricas de armas para o aço render um degrau.
        bool saving = NextLadder(context, faction) is not null
            && faction.Ladders.All(ladder => ladder.AdvanceDaysLeft is null)
            && context.UnitCount(faction.Id) * 2 >= context.Content.Faction(faction.Id).MaxUnits;
        foreach (Command command in CrewPlanner.Plan(context, faction.Id, reserve, saving))
        {
            CommandProcessor.Execute(context, faction.Id, command);
        }

        if (reserve > 0 && wantsSoldier)
        {
            AiPlayer.Try(context, faction, new ConvertWorkforce(WorkforceType.Worker, WorkforceType.Soldier));
        }

        if (reserve > 0 && wantsSpecialist)
        {
            AiPlayer.Try(context, faction, new ConvertWorkforce(WorkforceType.Worker, WorkforceType.Specialist));
        }
    }

    private static int Converting(FactionState faction, WorkforceType type) =>
        faction.Conversions.Count(conversion => conversion.To == type);

    private static int CountOf(MatchContext context, FactionState faction, GoodId output) =>
        context.State.Provinces
            .Where(province => province.Owner == faction.Id)
            .SelectMany(province => province.Buildings)
            .Count(building =>
                context.Rules.Method(building.Construction?.Method ?? building.Method!.Value).Output == output);

    private static ProductionMethod BestMethod(MatchContext context, FactionState faction, GoodId output) =>
        context.Rules.Methods
            .Where(method => method.Output == output
                && (method.Tier is null || method.Tier <= faction.Ladder(output).Tier))
            .MaxBy(method => method.Tier)!;

    private static bool HasAccessTo(MatchContext context, FactionState faction, GoodId raw) =>
        context.State.Provinces.Any(province =>
            province.Owner == faction.Id && province.Deposits.Any(deposit => deposit.Good == raw));
}
