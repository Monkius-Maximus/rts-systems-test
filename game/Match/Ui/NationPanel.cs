using System;
using System.Linq;
using Godot;
using Lgp.Core.Ai;
using Lgp.Core.Commands;
using Lgp.Core.Economy;
using Lgp.Core.Goods;
using Lgp.Core.Production;
using Lgp.Core.State;
using Lgp.Core.Workforce;
using Lgp.Game.Shell;

namespace Lgp.Game.Match.Ui;

/// <summary>A facção do jogador: estoque, workforce e ladders.</summary>
public partial class NationPanel(MatchRoot match) : LivePanel(match)
{
    /// <summary>Quantos Trabalhadores o botão de distribuir deixa livres, para dar para converter.</summary>
    private const int WorkersLeftFree = 2;

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public NationPanel()
        : this(null!)
    {
    }

    private FactionState Faction => Match.State.Faction(Match.Player);

    protected override string StructureKey() => "fixed";

    protected override void Build()
    {
        BuildStock();
        BuildWorkforce();
        BuildLadders();
        Label units = LiveText(() =>
            $"Unidades: {Match.Context.UnitCount(Match.Player)} de {Match.Context.Content.Faction(Match.Player).MaxUnits}");
        AddChild(units);
    }

    private void BuildStock()
    {
        GridContainer grid = new() { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 2);
        Label heading = Widgets.Heading("Estoque");
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        grid.AddChild(heading);
        foreach (ProductionTier tier in Enum.GetValues<ProductionTier>())
        {
            grid.AddChild(Number(Widgets.Text(Texts.Of(tier), Widgets.MutedInk)));
        }

        foreach (GoodId good in Enum.GetValues<GoodId>())
        {
            grid.AddChild(Widgets.Text(Texts.Of(good)));
            if (!GoodCatalog.CarriesTier(good))
            {
                grid.AddChild(Number(LiveText(() => $"{Faction.Pool.Balance(StockKey.Untiered(good))}")));
                grid.AddChild(new Control());
                grid.AddChild(new Control());
                continue;
            }

            foreach (ProductionTier tier in Enum.GetValues<ProductionTier>())
            {
                grid.AddChild(Number(LiveText(() => $"{Faction.Pool.Balance(StockKey.Tiered(good, tier))}")));
            }
        }

        AddChild(grid);
    }

    private void BuildWorkforce()
    {
        AddChild(new HSeparator());
        Label heading = Widgets.Heading("Workforce");
        AddChild(heading);
        AddChild(LiveText(
            () => $"População: {Faction.TotalPopulation} de {Match.Context.PopulationCap(Match.Player)}",
            Widgets.MutedInk));
        foreach (WorkforceType type in Enum.GetValues<WorkforceType>())
        {
            Label count = LiveText(() =>
                $"{Texts.Of(type)}: {Faction.Workforce.Of(type)} (livres: {Match.Context.FreeWorkforce(Match.Player).Of(type)})");
            AddChild(type == WorkforceType.Worker
                ? count
                : Widgets.Row(count, CommandButton(
                    "Formar",
                    () => new ConvertWorkforce(WorkforceType.Worker, type),
                    $"Converte um Trabalhador livre: {Texts.Of(Match.Context.ConversionCost(Match.Player, type))}.")));
        }

        AddChild(LiveText(
            () => Faction.Conversions.Count == 0
                ? "Ninguém em formação"
                : $"Em formação: {Faction.Conversions.Count} (próximo em {Texts.Days(Faction.Conversions.Min(entry => entry.DaysLeft))})",
            Widgets.MutedInk));
        AddChild(Widgets.Button(
            "Distribuir equipes",
            DistributeCrews,
            $"Coloca as pessoas livres onde rendem mais, e deixa {WorkersLeftFree} Trabalhadores livres para formar."));
    }

    private void BuildLadders()
    {
        AddChild(new HSeparator());
        AddChild(Widgets.Heading("Ladder de produção"));
        foreach (LadderState ladder in Faction.Ladders)
        {
            Label status = LiveText(() => ladder.AdvanceDaysLeft is int days
                ? $"{Texts.Of(ladder.Good)}: {Texts.Of(ladder.Tier)}, sobe em {Texts.Days(days)}"
                : $"{Texts.Of(ladder.Good)}: {Texts.Of(ladder.Tier)}");
            Button advance = CommandButton("Subir", () => new AdvanceLadder(ladder.Good));
            Bind(() =>
            {
                if (ladder.NextTier is not null)
                {
                    advance.TooltipText =
                        $"{Texts.Of(Match.Context.LadderCost(Match.Player, ladder))}.\n{advance.TooltipText}".Trim();
                }
            });
            AddChild(Widgets.Row(status, advance));
        }
    }

    private void DistributeCrews()
    {
        foreach (Command command in CrewPlanner.Plan(Match.Context, Match.Player, WorkersLeftFree))
        {
            Match.Issue(command);
        }
    }

    private static Label Number(Label label)
    {
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.CustomMinimumSize = new Vector2(38, 0);
        return label;
    }
}
