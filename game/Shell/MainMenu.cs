using Godot;
using Lgp.Core.Factions;

namespace Lgp.Game.Shell;

/// <summary>Menu principal: nova partida, continuar, configurações e sair.</summary>
public partial class MainMenu(App app) : Control
{
    private readonly CenterContainer _center = new();

    /// <summary>Exigido pelo Godot; o jogo sempre usa o construtor com a <see cref="App"/>.</summary>
    public MainMenu()
        : this(null!)
    {
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Widgets.CreateTheme();
        ColorRect background = new() { Color = new Color("#22303F") };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);
        _center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_center);
        ShowHome();
    }

    private void ShowHome()
    {
        VBoxContainer column = new() { CustomMinimumSize = new Vector2(420, 0) };
        Label title = Widgets.Text("Le Grand Polemarkos", Widgets.Accent, 48);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        Label subtitle = Widgets.Text("Produza, arme, conquiste.", Widgets.MutedInk);
        subtitle.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(subtitle);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });

        Button resume = MenuButton("Continuar", app.ContinueMatch);
        resume.Disabled = !SaveStorage.Exists;
        column.AddChild(resume);
        column.AddChild(MenuButton("Nova partida", ShowFactions));
        column.AddChild(MenuButton("Configurações", ShowSettings));
        column.AddChild(MenuButton("Sair", () => GetTree().Quit()));
        Swap(column);
    }

    private void ShowFactions()
    {
        VBoxContainer column = new();
        Label title = Widgets.Text("Escolha a sua facção", Widgets.Accent, 32);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);

        HBoxContainer cards = new();
        cards.AddThemeConstantOverride("separation", 20);
        foreach (FactionDefinition faction in app.Content.Factions)
        {
            cards.AddChild(FactionCard(faction));
        }

        column.AddChild(cards);
        column.AddChild(MenuButton("Voltar", ShowHome));
        Swap(column);
    }

    private PanelContainer FactionCard(FactionDefinition faction)
    {
        VBoxContainer content = new();
        content.AddChild(new ColorRect { Color = new Color(faction.Color), CustomMinimumSize = new Vector2(0, 10) });
        content.AddChild(Widgets.Text(faction.Name, size: 28));
        Label summary = Widgets.Text(faction.Summary, wrap: true);
        summary.CustomMinimumSize = new Vector2(0, 110);
        summary.VerticalAlignment = VerticalAlignment.Top;
        content.AddChild(summary);
        foreach (FactionLadder ladder in faction.Ladders)
        {
            content.AddChild(Widgets.Text($"{Texts.Of(ladder.Good)}: começa em {Texts.Of(ladder.StartingTier)}", Widgets.MutedInk));
        }

        content.AddChild(Widgets.Text($"Limite de unidades: {faction.MaxUnits}", Widgets.MutedInk));
        content.AddChild(MenuButton($"Jogar com {faction.Name}", () => app.StartNewMatch(faction.Id)));

        PanelContainer card = new() { CustomMinimumSize = new Vector2(340, 0) };
        card.AddChild(content);
        return card;
    }

    private void ShowSettings() => Swap(new SettingsPanel(app, ShowHome));

    private Button MenuButton(string text, System.Action pressed)
    {
        Button button = Widgets.Button(text, () =>
        {
            app.Sounds.Play(Sound.Click);
            pressed();
        });
        button.CustomMinimumSize = new Vector2(0, 48);
        return button;
    }

    private void Swap(Control content)
    {
        foreach (Node child in _center.GetChildren())
        {
            child.QueueFree();
        }

        _center.AddChild(content);
    }
}
