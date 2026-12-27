using Lgp.Core.Commands;
using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Production;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Ai;

/// <summary>
/// Distribui Trabalhadores e Especialistas pelos sítios de uma facção. É o que a IA usa, e o que o
/// botão "Distribuir equipes" oferece ao jogador.
/// </summary>
public static class CrewPlanner
{
    /// <summary>Estoque de um bruto a partir do qual extrair mais dele deixa de ser prioridade.</summary>
    private const long PlentyOfRaw = 150;

    /// <summary>As ordens para chegar à distribuição planejada, na ordem em que devem ser executadas.</summary>
    /// <param name="reservedWorkers">Trabalhadores a deixar livres, para conversão.</param>
    /// <param name="pauseFinals">Não operar as fábricas de bens finais, para juntar aço.</param>
    public static IReadOnlyList<Command> Plan(
        MatchContext context, FactionId faction, int reservedWorkers = 0, bool pauseFinals = false)
    {
        ProvinceState[] provinces = [.. context.State.Provinces.Where(province => province.Owner == faction)];
        GoodsPool pool = context.State.Faction(faction).Pool;
        WorkforceCount free = context.FreeWorkforce(faction);
        List<DepositSite> deposits = [.. provinces.SelectMany(province => province.Deposits
            .Select((deposit, index) => new DepositSite(province.Id, index, deposit)))];
        List<BuildingSite> buildings = [.. provinces.SelectMany(province => province.Buildings
            .Select((building, index) => new BuildingSite(province.Id, index, building))
            .Where(site => site.Building is { Method: not null, Construction: null }))];

        int workers = free.Workers + deposits.Sum(site => site.Deposit.Crew)
            + buildings.Sum(site => site.Building.Workers) - reservedWorkers;
        int specialists = free.Specialists + buildings.Sum(site => site.Building.Specialists);

        // Um depósito de cada bruto escasso; depois as fábricas que têm insumo; depois o resto.
        DepositSite[] byScarcity = [.. deposits
            .OrderBy(site => pool.Balance(StockKey.Untiered(site.Deposit.Good)))
            .ThenBy(site => site.ProvinceId)];
        DepositSite[] essential = [.. byScarcity
            .Where(site => pool.Balance(StockKey.Untiered(site.Deposit.Good)) < PlentyOfRaw)
            .DistinctBy(site => site.Deposit.Good)];
        foreach (DepositSite site in essential)
        {
            site.Assign(context, ref workers);
        }

        foreach (BuildingSite site in buildings
            .Where(site => site.CanWork(context, pool, pauseFinals))
            .OrderByDescending(site => GoodCatalog.RoleOf(site.Method(context).Output))
            .ThenByDescending(site => site.Method(context).Tier ?? ProductionTier.Tier1)
            .ThenBy(site => site.ProvinceId))
        {
            site.Assign(context, ref workers, ref specialists);
        }

        foreach (DepositSite site in byScarcity.Except(essential))
        {
            site.Assign(context, ref workers);
        }

        // Primeiro quem libera gente, depois quem recebe: assim nenhuma ordem falta com pessoal.
        return
        [
            .. deposits.Where(site => site.Crew < site.Deposit.Crew).Select(site => site.ToCommand()),
            .. buildings.Where(site => site.IsRelease).Select(site => site.ToRelease()),
            .. deposits.Where(site => site.Crew > site.Deposit.Crew).Select(site => site.ToCommand()),
            .. buildings.Where(site => site.IsIncrease).Select(site => site.ToCommand()),
        ];
    }

    private sealed class DepositSite(int provinceId, int index, DepositState deposit)
    {
        public int ProvinceId { get; } = provinceId;

        public DepositState Deposit { get; } = deposit;

        public int Crew { get; private set; }

        public void Assign(MatchContext context, ref int workers)
        {
            Crew = Math.Clamp(workers, 0, context.Rules.Extraction.Crew);
            workers -= Crew;
        }

        public Command ToCommand() => new SetDepositCrew(ProvinceId, index, Crew);
    }

    private sealed class BuildingSite(int provinceId, int index, BuildingState building)
    {
        private int _workers;
        private int _specialists;

        public int ProvinceId { get; } = provinceId;

        public BuildingState Building { get; } = building;

        public bool IsRelease => _workers < Building.Workers || _specialists < Building.Specialists;

        public bool IsIncrease => _workers > Building.Workers || _specialists > Building.Specialists;

        public ProductionMethod Method(MatchContext context) => context.Rules.Method(Building.Method!.Value);

        public bool CanWork(MatchContext context, GoodsPool pool, bool pauseFinals)
        {
            ProductionMethod method = Method(context);
            return !(pauseFinals && method.Tier is null)
                && (Building.Batch is not null || TierInheritance.Plan(method, pool) is not null);
        }

        public void Assign(MatchContext context, ref int workers, ref int specialists)
        {
            ProductionMethod method = Method(context);
            _workers = Math.Clamp(workers, 0, method.Workers);
            _specialists = Math.Clamp(specialists, 0, method.Specialists);
            workers -= _workers;
            specialists -= _specialists;
        }

        /// <summary>Só a parte que libera gente; a que recebe vai em <see cref="ToCommand"/>.</summary>
        public Command ToRelease() => new SetBuildingCrew(
            ProvinceId,
            index,
            Math.Min(_workers, Building.Workers),
            Math.Min(_specialists, Building.Specialists));

        public Command ToCommand() => new SetBuildingCrew(ProvinceId, index, _workers, _specialists);
    }
}
