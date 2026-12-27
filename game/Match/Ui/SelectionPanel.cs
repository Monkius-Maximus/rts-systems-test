using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lgp.Core.Commands;
using Lgp.Core.Content;
using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Goods;
using Lgp.Core.Military;
using Lgp.Core.Production;
using Lgp.Core.State;
using Lgp.Game.Shell;

namespace Lgp.Game.Match.Ui;

/// <summary>O que está selecionado: uma província, com produção e treinamento, ou um exército.</summary>
public partial class SelectionPanel(MatchRoot match) : LivePanel(match)
{
    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public SelectionPanel()
        : this(null!)
    {
    }

    /// <summary>O que existe na seleção; números que só variam ficam fora.</summary>
    protected override string StructureKey()
    {
        if (Match.Selection.ArmyId is int armyId)
        {
            ArmyState army = Match.State.FindArmy(armyId)!;
            return $"army {armyId} {string.Join(',', Groups(army).Select(group => group.Key))}";
        }

        if (Match.Selection.ProvinceId is int provinceId)
        {
            ProvinceState province = Match.State.Province(provinceId);
            string buildings = string.Join(',', province.Buildings.Select(
                building => $"{building.Method}/{building.Construction?.Method}"));
            string ladders = string.Join(',', Match.State.Faction(Match.Player).Ladders.Select(ladder => ladder.Tier));
            string armies = string.Join(',', Match.State.StationedIn(provinceId).Select(army => army.Id));
            return $"province {provinceId} {province.Owner} [{buildings}] [{ladders}] [{armies}]";
        }

        return "none";
    }

    protected override void Build()
    {
        if (Match.Selection.ArmyId is int armyId)
        {
            BuildArmy(armyId);
        }
        else if (Match.Selection.ProvinceId is int provinceId)
        {
            BuildProvince(Match.State.Province(provinceId));
        }
        else
        {
            AddChild(Hint("Clique numa província ou num exército."));
        }
    }

    private void BuildProvince(ProvinceState province)
    {
        ProvinceSetup setup = Match.Context.Content.Setup(province.Id);
        bool mine = province.Owner == Match.Player;
        AddChild(Widgets.Heading(Match.ProvinceName(province.Id)));
        string owner = province.Owner is FactionId id ? Match.FactionName(id) : "sem dono";
        AddChild(Widgets.Text(
            $"{Texts.Of(Match.Context.Content.Geography(province.Id).Terrain)} · {owner} · sustenta {setup.Population} pessoas",
            Widgets.MutedInk));

        AddChild(new HSeparator());
        AddChild(Widgets.Heading("Depósitos"));
        if (province.Deposits.Count == 0)
        {
            AddChild(Hint("Nenhum bem bruto aqui."));
        }

        for (int index = 0; index < province.Deposits.Count; index++)
        {
            AddDeposit(province, index, mine);
        }

        AddChild(new HSeparator());
        AddChild(Widgets.Heading($"Edifícios ({province.Buildings.Count} de {setup.Slots} slots)"));
        for (int index = 0; index < province.Buildings.Count; index++)
        {
            AddBuilding(province, index, mine);
        }

        if (mine)
        {
            if (province.Buildings.Count < setup.Slots)
            {
                AddConstruction(province);
            }

            AddTraining(province);
        }
        else
        {
            AddChild(Hint("Leve um exército até aqui e espere a ocupação terminar para tomar a província."));
        }

        AddArmies(province);
    }

    private void AddDeposit(ProvinceState province, int index, bool mine)
    {
        DepositState deposit = province.Deposits[index];
        int fullCrew = Match.Context.Rules.Extraction.Crew;
        if (!mine)
        {
            AddChild(Widgets.Text(Texts.Of(deposit.Good)));
            return;
        }

        Label status = LiveText(() =>
            $"{Texts.Of(deposit.Good)}: {Match.Context.ExtractionPerDayMilli(Match.Player, deposit) / 1000f:0.0}/dia");
        AddChild(Widgets.Row(status, Stepper(
            () => deposit.Crew, fullCrew, crew => new SetDepositCrew(province.Id, index, crew), "Trabalhadores")));
    }

    private void AddBuilding(ProvinceState province, int index, bool mine)
    {
        BuildingState building = province.Buildings[index];
        AddChild(Widgets.Text(Texts.Of(building.Method ?? building.Construction!.Method)));
        AddChild(LiveText(() => StatusOf(building), Widgets.MutedInk));
        if (!mine || building.Method is not ProductionMethodId methodId || building.Construction is not null)
        {
            return;
        }

        ProductionMethod method = Match.Context.Rules.Method(methodId);
        HBoxContainer crew = new();
        if (method.Workers > 0)
        {
            crew.AddChild(Widgets.Text("Trab."));
            crew.AddChild(Stepper(
                () => building.Workers,
                method.Workers,
                count => new SetBuildingCrew(province.Id, index, count, building.Specialists),
                "Trabalhadores"));
        }

        if (method.Specialists > 0)
        {
            crew.AddChild(Widgets.Text("Espec."));
            crew.AddChild(Stepper(
                () => building.Specialists,
                method.Specialists,
                count => new SetBuildingCrew(province.Id, index, building.Workers, count),
                "Especialistas"));
        }

        AddChild(crew);

        HBoxContainer actions = new();
        foreach (ProductionMethod upgrade in Match.Context.Rules.Methods.Where(option =>
            option.Output == method.Output && option.Tier > method.Tier && IsUnlocked(option)))
        {
            actions.AddChild(CommandButton(
                $"Converter para {Texts.Of(upgrade.Tier!.Value)}",
                () => new UpgradeBuilding(province.Id, index, upgrade.Id),
                $"{Texts.Of(upgrade.Id)}: {Texts.Of(upgrade.Cost)}."));
        }

        actions.AddChild(CommandButton(
            "Demolir", () => new DemolishBuilding(province.Id, index), "Libera o slot. O custo não volta."));
        AddChild(actions);
    }

    private string StatusOf(BuildingState building)
    {
        if (building.Construction is ConstructionState construction)
        {
            return $"Em obra: {Texts.Days(construction.DaysLeft)}";
        }

        ProductionMethod method = Match.Context.Rules.Method(building.Method!.Value);
        if (building.Batch is BatchState batch)
        {
            int percent = batch.ProgressMilli / (10 * method.BatchDays);
            return building.Workers + building.Specialists == 0
                ? $"Parado sem equipe ({percent}%)"
                : $"Produzindo {Texts.Of(batch.Good).ToLowerInvariant()} {Texts.Of(batch.Tier)}: {percent}%";
        }

        return building.Workers + building.Specialists == 0
            ? "Parado sem equipe"
            : $"Esperando insumos: {string.Join(", ", method.Inputs.Select(input => $"{input.Amount} {Texts.Of(input.Good).ToLowerInvariant()}"))}";
    }

    private void AddConstruction(ProvinceState province)
    {
        AddChild(Widgets.Text("Construir no slot livre:", Widgets.MutedInk));
        foreach (ProductionMethod method in Match.Context.Rules.Methods.Where(IsUnlocked))
        {
            string inputs = string.Join(" + ", method.Inputs.Select(
                input => $"{input.Amount} {Texts.Of(input.Good).ToLowerInvariant()}"));
            Button button = CommandButton(
                Texts.Of(method.Id),
                () => new ConstructBuilding(province.Id, method.Id),
                $"Custo: {Texts.Of(method.Cost)}.\n{inputs} viram {method.OutputAmount} a cada {Texts.Days(method.BatchDays)}.\n"
                + $"Equipe: {method.Workers} Trabalhadores e {method.Specialists} Especialistas.");
            button.Alignment = HorizontalAlignment.Left;
            AddChild(button);
        }
    }

    private void AddTraining(ProvinceState province)
    {
        AddChild(new HSeparator());
        AddChild(Widgets.Heading("Treinar unidade"));
        foreach (UnitDefinition unit in Match.Context.Rules.Units)
        {
            Button[] tiers = [.. Enum.GetValues<ProductionTier>().Select(tier => CommandButton(
                Texts.Of(tier),
                () => new TrainUnit(province.Id, unit.Type, tier),
                $"{unit.GoodAmount} {Texts.Of(unit.Good).ToLowerInvariant()} {Texts.Of(tier)}, {unit.Soldiers} soldado, {Texts.Days(unit.TrainingDays)}.\n"
                + $"Efetividade: {unit.EffectivenessAt(tier)}."))];
            AddChild(Widgets.Row(Widgets.Text(Texts.Of(unit.Type)), tiers));
        }

        AddChild(LiveText(
            () => province.Training.Count == 0
                ? "Nada em treinamento"
                : $"Em treinamento: {province.Training.Count} (próxima em {Texts.Days(province.Training.Min(entry => entry.DaysLeft))})",
            Widgets.MutedInk));
    }

    private void AddArmies(ProvinceState province)
    {
        ArmyState[] armies = [.. Match.State.StationedIn(province.Id)];
        if (armies.Length == 0)
        {
            return;
        }

        AddChild(new HSeparator());
        AddChild(Widgets.Heading("Exércitos aqui"));
        foreach (ArmyState army in armies)
        {
            Button button = Widgets.Button("", () => Match.SelectArmy(army.Id));
            Bind(() => button.Text =
                $"{Match.FactionName(army.Owner)}: {UnitCount(army)}, poder {Match.Context.Power(army.Units)}");
            AddChild(button);
        }
    }

    private void BuildArmy(int armyId)
    {
        ArmyState army = Match.State.FindArmy(armyId)!;
        AddChild(Widgets.Heading($"Exército de {Match.FactionName(army.Owner)}"));
        AddChild(LiveText(() => $"{UnitCount(army)}, poder {Match.Context.Power(army.Units)}"));
        AddChild(LiveText(() => WhereIs(army), Widgets.MutedInk));
        AddChild(new HSeparator());
        foreach (IGrouping<(UnitType Type, ProductionTier Tier), UnitState> group in Groups(army))
        {
            (UnitType Type, ProductionTier Tier) key = group.Key;
            AddChild(LiveText(() =>
            {
                UnitState[] units = [.. army.Units.Where(unit => (unit.Type, unit.Tier) == key)];
                int strength = units.Sum(unit => unit.Strength) / units.Length / 10;
                return $"{units.Length} × {Texts.Of(key.Type)} {Texts.Of(key.Tier)}, força {strength}%";
            }));
        }

        if (army.Owner != Match.Player)
        {
            return;
        }

        AddChild(new HSeparator());
        AddChild(Hint("Clique com o botão direito numa província para marchar. Também serve para recuar."));
        HBoxContainer actions = new();
        actions.AddChild(CommandButton("Dividir", () => new SplitArmy(armyId), "Separa metade das unidades."));
        actions.AddChild(CommandButton("Juntar", () => new MergeArmies(armyId), "Reúne os seus exércitos daqui."));
        actions.AddChild(Widgets.Button("Ver província", () => Match.SelectProvince(army.ProvinceId)));
        AddChild(actions);
    }

    private string WhereIs(ArmyState army)
    {
        if (army.IsMarching)
        {
            return $"Em marcha para {Match.ProvinceName(army.Path[^1])}";
        }

        string place = Match.ProvinceName(army.ProvinceId);
        return Match.State.IsBattle(army.ProvinceId) ? $"Em batalha em {place}" : $"Parado em {place}";
    }

    /// <summary>Botões de menos e mais em volta de uma contagem de equipe.</summary>
    private HBoxContainer Stepper(Func<int> current, int maximum, Func<int, Command> command, string who)
    {
        HBoxContainer row = new();
        row.AddChild(CommandButton("−", () => command(current() - 1), $"Tirar: {who}"));
        row.AddChild(LiveText(() => $"{current()}/{maximum}"));
        row.AddChild(CommandButton("+", () => command(current() + 1), $"Colocar: {who}"));
        return row;
    }

    private bool IsUnlocked(ProductionMethod method) =>
        method.Tier is null || method.Tier <= Match.State.Faction(Match.Player).Ladder(method.Output).Tier;

    private static IEnumerable<IGrouping<(UnitType Type, ProductionTier Tier), UnitState>> Groups(ArmyState army) =>
        army.Units.GroupBy(unit => (unit.Type, unit.Tier)).OrderBy(group => group.Key);

    private static string UnitCount(ArmyState army) =>
        army.Units.Count == 1 ? "1 unidade" : $"{army.Units.Count} unidades";

    private static Label Hint(string text) => Widgets.Text(text, Widgets.MutedInk, wrap: true);
}
