using System.Diagnostics.CodeAnalysis;
using Lgp.Core.Content;
using Lgp.Core.Factions;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Persistence;

/// <summary>
/// Confere se um estado carregado é possível. O JSON garante os campos; isto garante que eles
/// combinam entre si e com o mapa, para um save adulterado ser recusado na hora de abrir.
/// </summary>
internal static class StateValidator
{
    public static void Validate(MatchState state, GameContent content)
    {
        RequireNoNulls(state);
        Require(state.Day >= 0, "The day is negative.");
        Require(
            state.Factions.Select(faction => faction.Id).SequenceEqual(Enum.GetValues<FactionId>()),
            "The factions do not match this game.");
        Require(
            state.Provinces.Select(province => province.Id).SequenceEqual(content.Map.Provinces.Select(province => province.Id)),
            "The provinces do not match the map.");

        MatchContext context = new(content, state);
        foreach (ProvinceState province in state.Provinces)
        {
            ValidateProvince(province, content);
        }

        ValidateArmies(state, content);
        foreach (FactionState faction in state.Factions)
        {
            ValidateFaction(context, faction);
        }
    }

    private static void ValidateProvince(ProvinceState province, GameContent content)
    {
        ProvinceSetup setup = content.Setup(province.Id);
        Require(
            province.Deposits.Select(deposit => deposit.Good).SequenceEqual(setup.Deposits),
            $"The deposits of province {province.Id} do not match the map.");
        Require(
            province.Deposits.All(deposit =>
                deposit.Crew >= 0 && deposit.Crew <= content.Rules.Extraction.Crew
                && deposit.ProgressMilli is >= 0 and < 1000),
            $"Province {province.Id} has an impossible deposit.");
        Require(province.Buildings.Count <= setup.Slots, $"Province {province.Id} has more buildings than slots.");
        Require(province.Owner is not null || province.Training.Count == 0, $"Province {province.Id} trains for nobody.");
        Require(
            province.Training.All(training => training.DaysLeft > 0),
            $"Province {province.Id} has a finished unit still in training.");
        Require(
            province.Capture is null
            || (province.Capture.By != province.Owner
                && province.Capture.Days > 0 && province.Capture.Days < content.Rules.Warfare.CaptureDays),
            $"Province {province.Id} has an impossible occupation.");

        foreach (BuildingState building in province.Buildings)
        {
            Require(building.Method is not null || building.Construction is not null, "A building has no method.");
            Require(building.Construction is null || building.Construction.DaysLeft > 0, "A finished construction is still open.");
            bool idle = building.Construction is not null;
            ProductionMethod method = content.Rules.Method(building.Method ?? building.Construction!.Method);
            Require(
                building.Workers >= 0 && building.Workers <= (idle ? 0 : method.Workers)
                && building.Specialists >= 0 && building.Specialists <= (idle ? 0 : method.Specialists),
                $"A building in province {province.Id} has an impossible crew.");
            Require(
                building.Batch is null
                || (building.Batch.Good == method.Output
                    && building.Batch.ProgressMilli >= 0
                    && building.Batch.ProgressMilli < 1000 * method.BatchDays),
                $"A building in province {province.Id} has an impossible batch.");
        }
    }

    private static void ValidateArmies(MatchState state, GameContent content)
    {
        int[] ids = [.. state.Armies.Select(army => army.Id)];
        Require(ids.SequenceEqual(ids.Distinct().Order()), "Army ids must be unique and in order.");
        Require(ids.All(id => id > 0 && id < state.NextArmyId), "An army id is out of range.");

        foreach (ArmyState army in state.Armies)
        {
            Require(IsProvince(army.ProvinceId, content), $"Army {army.Id} is off the map.");
            Require(army.Units.Count > 0, $"Army {army.Id} has no units.");
            Require(
                army.Units.All(unit => unit.Strength is > 0 and <= UnitState.FullStrength),
                $"Army {army.Id} has a unit with an impossible strength.");

            int from = army.ProvinceId;
            foreach (int step in army.Path)
            {
                Require(
                    IsProvince(step, content) && content.Geography(from).Neighbors.Contains(step),
                    $"Army {army.Id} marches between provinces that do not touch.");
                from = step;
            }

            Require(
                army.IsMarching
                    ? army.MarchDays >= 0 && army.MarchDays < army.MarchDaysTotal
                    : army.MarchDays == 0 && army.MarchDaysTotal == 0,
                $"Army {army.Id} has an impossible march.");
        }
    }

    private static void ValidateFaction(MatchContext context, FactionState faction)
    {
        Require(
            faction.Ladders.Select(ladder => ladder.Good)
                .SequenceEqual(context.Content.Faction(faction.Id).Ladders.Select(ladder => ladder.Good)),
            $"The ladders of {faction.Id} do not match this game.");
        Require(
            faction.Ladders.All(ladder => ladder.AdvanceDaysLeft is null
                || (ladder.AdvanceDaysLeft > 0 && ladder.NextTier is not null)),
            $"{faction.Id} is climbing an impossible ladder.");
        Require(faction.Conversions.All(conversion => conversion.DaysLeft > 0), $"{faction.Id} has a finished conversion.");
        Require(
            faction.GrowthDays >= 0 && faction.GrowthDays < context.Rules.Population.GrowthDays,
            $"{faction.Id} has an impossible population growth.");

        WorkforceCount free = context.FreeWorkforce(faction.Id);
        Require(
            free is { Workers: >= 0, Specialists: >= 0, Soldiers: >= 0 },
            $"{faction.Id} has more people at work than it has people.");
    }

    /// <summary>
    /// O JSON aceita <c>null</c> onde o C# diz que não pode haver; aqui essa promessa é cobrada.
    /// </summary>
    private static void RequireNoNulls(MatchState state) =>
        Require(
            state is { Factions: not null, Provinces: not null, Armies: not null }
            && state.Factions.All(faction =>
                faction is { Pool: not null, Workforce: not null, Ladders: not null, Conversions: not null }
                && faction.Ladders.All(ladder => ladder is not null)
                && faction.Conversions.All(conversion => conversion is not null))
            && state.Provinces.All(province =>
                province is { Deposits: not null, Buildings: not null, Training: not null }
                && province.Deposits.All(deposit => deposit is not null)
                && province.Buildings.All(building => building is not null)
                && province.Training.All(training => training is not null))
            && state.Armies.All(army =>
                army is { Units: not null, Path: not null } && army.Units.All(unit => unit is not null)),
            "A required value is null.");

    private static bool IsProvince(int id, GameContent content) => id >= 1 && id <= content.Map.Provinces.Count;

    private static void Require([DoesNotReturnIf(false)] bool condition, string message)
    {
        if (!condition)
        {
            throw new SaveFormatException(message);
        }
    }
}
