using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Production;
using Lgp.Core.State;
using Lgp.Core.Workforce;

namespace Lgp.Core.Simulation;

/// <summary>Depósitos com equipe rendem bens brutos (doc 10 §4-A.1).</summary>
internal static class ExtractionSystem
{
    public static void Run(MatchContext context)
    {
        foreach (ProvinceState province in context.State.Provinces)
        {
            if (province.Owner is not FactionId owner)
            {
                continue;
            }

            foreach (DepositState deposit in province.Deposits)
            {
                deposit.ProgressMilli += context.ExtractionPerDayMilli(owner, deposit);
                int whole = deposit.ProgressMilli / 1000;
                if (whole > 0)
                {
                    context.State.Faction(owner).Pool.Credit(StockKey.Untiered(deposit.Good), whole);
                    deposit.ProgressMilli -= whole * 1000;
                }
            }
        }
    }
}

/// <summary>Edifícios transformam insumos em bens, por lote (doc 10 §4-A.2).</summary>
internal static class ProcessingSystem
{
    public static void Run(MatchContext context)
    {
        foreach (ProvinceState province in context.State.Provinces)
        {
            if (province.Owner is not FactionId owner)
            {
                continue;
            }

            GoodsPool pool = context.State.Faction(owner).Pool;
            foreach (BuildingState building in province.Buildings)
            {
                if (building is { Method: ProductionMethodId methodId, Construction: null })
                {
                    Work(building, context.Rules.Method(methodId), pool);
                }
            }
        }
    }

    private static void Work(BuildingState building, ProductionMethod method, GoodsPool pool)
    {
        int crew = building.Workers + building.Specialists;
        if (crew == 0)
        {
            return;
        }

        if (building.Batch is null)
        {
            if (TierInheritance.Plan(method, pool) is not BatchPlan plan)
            {
                return;
            }

            foreach ((StockKey key, long amount) in plan.Inputs)
            {
                pool.Debit(key, amount);
            }

            building.Batch = new BatchState { Good = plan.Output.Good, Tier = plan.Output.Tier!.Value };
        }

        // Equipe incompleta rende menos, não zero (doc 10 §4-A.3).
        building.Batch.ProgressMilli += 1000 * crew / method.CrewSize;
        if (building.Batch.ProgressMilli >= 1000 * method.BatchDays)
        {
            pool.Credit(building.Batch.Output, method.OutputAmount);
            building.Batch = null;
        }
    }
}

/// <summary>Obras avançam e viram edifícios.</summary>
internal static class ConstructionSystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        foreach (ProvinceState province in context.State.Provinces)
        {
            if (province.Owner is not FactionId owner)
            {
                continue;
            }

            foreach (BuildingState building in province.Buildings)
            {
                if (building.Construction is not ConstructionState construction || --construction.DaysLeft > 0)
                {
                    continue;
                }

                building.Method = construction.Method;
                building.Construction = null;
                events.Add(new BuildingCompleted(owner, province.Id, construction.Method));
            }
        }
    }
}

/// <summary>Degraus do ladder em andamento.</summary>
internal static class LadderSystem
{
    public static void Run(MatchContext context, List<MatchEvent> events)
    {
        foreach (FactionState faction in context.State.Factions)
        {
            foreach (LadderState ladder in faction.Ladders)
            {
                if (ladder.AdvanceDaysLeft is not int daysLeft)
                {
                    continue;
                }

                if (daysLeft > 1)
                {
                    ladder.AdvanceDaysLeft = daysLeft - 1;
                    continue;
                }

                ladder.Tier = ladder.NextTier
                    ?? throw new InvalidOperationException($"{faction.Id} is climbing past the top of {ladder.Good}.");
                ladder.AdvanceDaysLeft = null;
                events.Add(new LadderAdvanced(faction.Id, ladder.Good, ladder.Tier));
            }
        }
    }
}

/// <summary>Conversões terminam e a população cresce até o que as províncias sustentam.</summary>
internal static class WorkforceSystem
{
    public static void Run(MatchContext context)
    {
        foreach (FactionState faction in context.State.Factions.Where(faction => !faction.IsEliminated))
        {
            foreach (ConversionState conversion in faction.Conversions)
            {
                conversion.DaysLeft--;
                if (conversion.DaysLeft == 0)
                {
                    faction.Workforce = faction.Workforce.Plus(conversion.To, 1);
                }
            }

            faction.Conversions = [.. faction.Conversions.Where(conversion => conversion.DaysLeft > 0)];
            Grow(context, faction);
        }
    }

    private static void Grow(MatchContext context, FactionState faction)
    {
        if (faction.TotalPopulation >= context.PopulationCap(faction.Id))
        {
            faction.GrowthDays = 0;
            return;
        }

        faction.GrowthDays++;
        if (faction.GrowthDays == context.Rules.Population.GrowthDays)
        {
            faction.GrowthDays = 0;
            faction.Workforce = faction.Workforce.Plus(WorkforceType.Worker, 1);
        }
    }
}
