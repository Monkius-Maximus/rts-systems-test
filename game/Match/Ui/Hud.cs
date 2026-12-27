using System;
using Godot;
using Lgp.Core.Content;
using Lgp.Game.Shell;

namespace Lgp.Game.Match.Ui;

/// <summary>Toda a interface da partida: barra, painéis, avisos e janelas.</summary>
public partial class Hud(MatchRoot match) : CanvasLayer
{
    private const int MaxLogLines = 9;
    private const int SideWidth = 400;

    private readonly VBoxContainer _log = new()
    {
        Alignment = BoxContainer.AlignmentMode.End,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };
    private Control _root = null!;
    private Control? _modal;

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public Hud()
        : this(null!)
    {
    }

    public override void _Ready()
    {
        _root = new Control { Theme = Widgets.CreateTheme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        VBoxContainer rows = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(rows);
        rows.AddChild(Panel(new TopBar(match, ShowPauseMenu, ShowHelp)));

        HBoxContainer body = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        rows.AddChild(body);
        body.AddChild(Side(new NationPanel(match)));
        _log.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        body.AddChild(_log);
        body.AddChild(Side(new SelectionPanel(match)));
    }

    /// <summary>Acrescenta um aviso e descarta o mais antigo.</summary>
    public void Log(string text, Color? color = null)
    {
        Label line = Widgets.Text($"Dia {match.State.Day}: {text}", color?.Lightened(0.45f));
        line.AddThemeColorOverride("font_outline_color", Colors.Black);
        line.AddThemeConstantOverride("outline_size", 6);
        _log.AddChild(line);
        if (_log.GetChildCount() > MaxLogLines)
        {
            Node oldest = _log.GetChild(0);
            _log.RemoveChild(oldest);
            oldest.QueueFree();
        }
    }

    public void ShowHelp()
    {
        GameRules rules = match.Context.Rules;
        VBoxContainer column = new();
        column.AddChild(Widgets.Heading("Como jogar"));
        foreach (string line in new[]
        {
            $"Objetivo: controlar {rules.Victory.ProvincePercent}% das províncias por {Texts.Days(rules.Victory.HoldDays)} seguidos.",
            "1. Clique em \"Distribuir equipes\" para pôr a população para trabalhar. Repita sempre que tomar uma província.",
            "2. Selecione o seu exército na capital e clique com o botão direito numa província sem dono. Ela é sua depois da ocupação.",
            "3. Procure o que falta em casa: aço pede ferro e carvão, pólvora pede salitre.",
            "4. Construa nos slots livres, treine unidades e suba o ladder: o tier dos bens multiplica a força da tropa.",
            "Teclas: espaço pausa, 1 a 3 mudam a velocidade, WASD ou setas movem o mapa, a roda dá zoom, F5 salva, F1 abre esta ajuda.",
        })
        {
            column.AddChild(Widgets.Text(line, wrap: true));
        }

        column.AddChild(Widgets.Button("Fechar", CloseModal));
        ShowModal(column, 760);
    }

    public void ShowPauseMenu()
    {
        VBoxContainer column = new();
        column.AddChild(Widgets.Heading("Partida pausada"));
        column.AddChild(Widgets.Button("Voltar ao jogo", CloseModal));
        column.AddChild(Widgets.Button("Salvar", Closing(match.Save), "F5"));
        column.AddChild(Widgets.Button("Sair para o menu", match.Leave, "O que não foi salvo se perde."));
        ShowModal(column, 360);
    }

    public void ShowEnd()
    {
        bool won = match.State.Winner == match.Player;
        string outcome = won
            ? $"{match.FactionName(match.Player)} venceu em {Texts.Days(match.State.Day)}."
            : match.State.Winner is { } winner
                ? $"{match.FactionName(winner)} venceu no dia {match.State.Day}."
                : $"{match.FactionName(match.Player)} perdeu a última província no dia {match.State.Day}.";

        VBoxContainer column = new();
        column.AddChild(Widgets.Text(won ? "Vitória!" : "Derrota", Widgets.Accent, 40));
        column.AddChild(Widgets.Text(outcome, wrap: true));
        column.AddChild(Widgets.Button("Voltar ao menu", match.Leave));
        ShowModal(column, 460);
    }

    private void ShowModal(Control content, int width)
    {
        CloseModal();
        match.PauseClock();
        _modal = Widgets.Modal(content, width);
        _root.AddChild(_modal);
    }

    private void CloseModal()
    {
        _modal?.QueueFree();
        _modal = null;
    }

    private Action Closing(Action action) => () =>
    {
        CloseModal();
        action();
    };

    private static PanelContainer Panel(Control content)
    {
        PanelContainer panel = new();
        panel.AddChild(content);
        return panel;
    }

    /// <summary>Uma coluna lateral que rola quando o conteúdo não cabe.</summary>
    private static PanelContainer Side(Control content)
    {
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(content);
        PanelContainer panel = Panel(scroll);
        panel.CustomMinimumSize = new Vector2(SideWidth, 0);
        return panel;
    }
}
