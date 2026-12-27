using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Map;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.Workforce;

namespace Lgp.Core.Content;

/// <summary>
/// Confere o conteúdo ao carregar, para um erro de digitação num arquivo de dados aparecer com o
/// nome do problema na abertura do jogo, e não como uma exceção estranha no dia 300.
/// </summary>
internal static class ContentValidator
{
    private static readonly GoodId[] Raws =
        [.. Enum.GetValues<GoodId>().Where(good => GoodCatalog.RoleOf(good) == GoodRole.RawMaterial)];

    private static readonly GoodId[] Laddered =
        [.. Enum.GetValues<GoodId>().Where(GoodCatalog.HasLadder)];

    public static void Validate(GameContent content)
    {
        ValidateRules(content.Rules);
        ValidateFactions(content.Factions);
        ValidateMap(content.Map);
        ValidateScenario(content);
    }

    private static void ValidateRules(GameRules rules)
    {
        RequireExactly("methods", rules.Methods.Select(method => method.Id), Enum.GetValues<ProductionMethodId>());
        RequireExactly("units", rules.Units.Select(unit => unit.Type), Enum.GetValues<UnitType>());
        RequireExactly("conversions", rules.Conversions.Select(entry => entry.To), Enum.GetValues<WorkforceType>());
        RequireExactly(
            "ladderSteps",
            rules.LadderSteps.Select(step => (step.Good, step.Tier)),
            Laddered.SelectMany(good => new[] { (good, ProductionTier.Tier2), (good, ProductionTier.Tier3) }));
        RequireExactly(
            "laddered methods",
            rules.Methods.Where(method => method.Tier is not null).Select(method => (method.Output, method.Tier!.Value)),
            Laddered.SelectMany(good => Enum.GetValues<ProductionTier>().Select(tier => (good, tier))));

        foreach (ProductionMethod method in rules.Methods)
        {
            Require(method.CrewSize > 0 && method.BatchDays > 0 && method.OutputAmount > 0,
                $"Method {method.Id} needs a crew, a duration and an output.");
            Require((method.Tier is null) == (GoodCatalog.RoleOf(method.Output) == GoodRole.MilitaryFinal),
                $"Method {method.Id} must declare a tier only when its output has a ladder.");
        }

        foreach (UnitDefinition unit in rules.Units)
        {
            Require(GoodCatalog.RoleOf(unit.Good) == GoodRole.MilitaryFinal, $"Unit {unit.Type} must use a military final.");
        }

        Require(
            rules.Extraction is { Crew: > 0, MilliPerDay: > 0 }
            && rules.Population.GrowthDays > 0
            && rules.Warfare is { MarchPerDay: > 0, CaptureDays: > 0, DamagePerEffectiveness: > 0, RecoveryPerDay: > 0 }
            && rules.Victory is { ProvincePercent: > 50 and <= 100, HoldDays: > 0 },
            "Every rate must be positive, and victory must need more than half of the map.");
    }

    private static void ValidateFactions(IReadOnlyList<FactionDefinition> factions)
    {
        RequireExactly("factions", factions.Select(faction => faction.Id), Enum.GetValues<FactionId>());
        foreach (FactionDefinition faction in factions)
        {
            RequireExactly($"{faction.Id} ladders", faction.Ladders.Select(ladder => ladder.Good), Laddered);
            RequireExactly($"{faction.Id} extraction", faction.Extraction.Select(entry => entry.Good), Raws);

            // Doc 40 §3: nenhuma nação começa maximizada em tudo.
            Require(faction.Ladders.Any(ladder => ladder.StartingTier == ProductionTier.Tier1),
                $"{faction.Id} must start with at least one ladder at Tier1.");
            Require(faction.StartingUnits.Sum(units => units.Count) <= faction.MaxUnits,
                $"{faction.Id} starts above its unit limit.");
        }
    }

    private static void ValidateMap(MapDefinition map)
    {
        for (int index = 0; index < map.Provinces.Count; index++)
        {
            ProvinceGeography province = map.Provinces[index];
            Require(province.Id == index + 1, $"Map province at position {index} must have id {index + 1}.");
            Require(province.Outline.Count >= 3, $"Province {province.Id} has no outline.");
            Require(province.Neighbors.Count > 0, $"Province {province.Id} has no neighbors.");
            foreach (int neighbor in province.Neighbors)
            {
                Require(
                    neighbor >= 1 && neighbor <= map.Provinces.Count
                    && map.Provinces[neighbor - 1].Neighbors.Contains(province.Id),
                    $"Provinces {province.Id} and {neighbor} must list each other as neighbors.");
            }
        }

        // Um mapa partido em dois deixaria exércitos sem caminho.
        HashSet<int> reached = [1];
        Queue<int> pending = new([1]);
        while (pending.TryDequeue(out int id))
        {
            foreach (int neighbor in map.Provinces[id - 1].Neighbors.Where(reached.Add))
            {
                pending.Enqueue(neighbor);
            }
        }

        Require(reached.Count == map.Provinces.Count, "Every province must be reachable by land.");
    }

    private static void ValidateScenario(GameContent content)
    {
        ScenarioDefinition scenario = content.Scenario;
        RequireExactly("homes", scenario.Homes.Select(home => home.Faction), Enum.GetValues<FactionId>());
        Require(
            scenario.Provinces.Select(province => province.Id).SequenceEqual(content.Map.Provinces.Select(province => province.Id)),
            "The scenario must list every map province once, in id order.");

        int[] owned = [.. scenario.Homes.SelectMany(home => home.Provinces)];
        Require(owned.Distinct().Count() == owned.Length, "Two factions start with the same province.");
        foreach (FactionHome home in scenario.Homes)
        {
            Require(home.Provinces.Contains(home.Capital), $"The capital of {home.Faction} must be one of its provinces.");
            Require(home.Provinces.All(id => id >= 1 && id <= content.Map.Provinces.Count),
                $"{home.Faction} starts with a province that is not on the map.");
        }

        foreach (ProvinceSetup province in scenario.Provinces)
        {
            Require(province.Buildings.Count <= province.Slots, $"Province {province.Id} has more buildings than slots.");
            Require(province.Deposits.All(Raws.Contains), $"Province {province.Id} has a deposit that is not a raw material.");
        }
    }

    private static void RequireExactly<T>(string what, IEnumerable<T> actual, IEnumerable<T> expected)
        where T : notnull
    {
        T[] actualOrdered = [.. actual.Order()];
        T[] expectedOrdered = [.. expected.Order()];
        Require(
            actualOrdered.SequenceEqual(expectedOrdered),
            $"{what}: expected [{string.Join(", ", expectedOrdered)}], found [{string.Join(", ", actualOrdered)}].");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }
}
