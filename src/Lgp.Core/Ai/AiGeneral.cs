using Lgp.Core.Commands;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Ai;

/// <summary>Movimento de exércitos da IA: expandir, defender, atacar em vantagem e recuar em desvantagem.</summary>
internal static class AiGeneral
{
    public static void Act(MatchContext context, FactionState faction)
    {
        bool freeLand = context.State.Provinces.Any(province => province.Owner is null);
        foreach (int armyId in ArmyIds(context, faction))
        {
            // Pode ter sido incorporado por uma ordem anterior deste mesmo laço.
            if (context.State.FindArmy(armyId) is { IsMarching: false } army)
            {
                Command(context, faction, army, freeLand);
            }
        }
    }

    private static void Command(MatchContext context, FactionState faction, ArmyState army, bool freeLand)
    {
        int hostile = context.HostilePower(faction.Id, army.ProvinceId);
        if (hostile > 0)
        {
            int friendly = context.Power(context.State.StationedIn(army.ProvinceId)
                .Where(other => other.Owner == faction.Id)
                .SelectMany(other => other.Units));
            if (friendly * 10 < hostile * 7)
            {
                Retreat(context, faction, army);
            }

            return;
        }

        if (context.State.Province(army.ProvinceId).Owner != faction.Id)
        {
            return;
        }

        // Enquanto há terra livre, espalhar; depois, concentrar.
        AiPlayer.Try(context, faction, freeLand ? new SplitArmy(army.Id) : new MergeArmies(army.Id));

        int power = context.Power(army.Units);
        int total = context.Power(context.State.Armies
            .Where(other => other.Owner == faction.Id)
            .SelectMany(other => other.Units));
        bool strongEnough = freeLand || power * 3 >= total;
        if (strongEnough && ChooseTarget(context, faction, army, power) is int target)
        {
            AiPlayer.Try(context, faction, new MoveArmy(army.Id, target));
            return;
        }

        Regroup(context, faction, army);
    }

    /// <summary>A província mais vantajosa que o exército consegue tomar ou socorrer, ou nulo.</summary>
    private static int? ChooseTarget(MatchContext context, FactionState faction, ArmyState army, int power)
    {
        IReadOnlyList<int> days = Pathfinder.DaysFrom(context, army.ProvinceId);
        HashSet<int> claimed = [.. context.State.Armies
            .Where(other => other.Owner == faction.Id && other != army)
            .Select(other => other.IsMarching ? other.Path[^1] : other.ProvinceId)];

        return context.State.Provinces
            .Select(province => (Province: province, Hostile: context.HostilePower(faction.Id, province.Id)))
            .Where(option => (option.Province.Owner != faction.Id || option.Hostile > 0)
                && !claimed.Contains(option.Province.Id)
                && option.Hostile * 12 <= power * 10)
            .OrderBy(option => days[option.Province.Id] + Reluctance(context, faction, option.Province))
            .ThenBy(option => option.Province.Id)
            .Select(option => (int?)option.Province.Id)
            .FirstOrDefault();
    }

    /// <summary>Dias de marcha que um alvo "custa" a mais ou a menos, conforme o que ele oferece.</summary>
    private static int Reluctance(MatchContext context, FactionState faction, ProvinceState province)
    {
        if (province.Owner == faction.Id)
        {
            return -10;
        }

        bool bringsNewGood = province.Deposits.Any(deposit => !context.State.Provinces.Any(other =>
            other.Owner == faction.Id && other.Deposits.Any(owned => owned.Good == deposit.Good)));
        return (province.Owner is null ? 0 : 5) - (bringsNewGood ? 6 : 0) - (province.Buildings.Count * 2);
    }

    private static void Retreat(MatchContext context, FactionState faction, ArmyState army)
    {
        int? refuge = context.Content.Geography(army.ProvinceId).Neighbors
            .Where(id => context.State.Province(id).Owner == faction.Id && context.HostilePower(faction.Id, id) == 0)
            .Select(id => (int?)id)
            .FirstOrDefault();
        if (refuge is int destination)
        {
            AiPlayer.Try(context, faction, new MoveArmy(army.Id, destination));
        }
    }

    private static void Regroup(MatchContext context, FactionState faction, ArmyState army)
    {
        ArmyState strongest = context.State.Armies
            .Where(other => other.Owner == faction.Id)
            .OrderByDescending(other => context.Power(other.Units))
            .ThenBy(other => other.Id)
            .First();
        if (strongest != army && context.State.Province(strongest.ProvinceId).Owner == faction.Id)
        {
            AiPlayer.Try(context, faction, new MoveArmy(army.Id, strongest.ProvinceId));
        }
    }

    private static int[] ArmyIds(MatchContext context, FactionState faction) =>
        [.. context.State.Armies.Where(army => army.Owner == faction.Id).Select(army => army.Id)];
}
