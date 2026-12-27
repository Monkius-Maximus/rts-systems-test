using Godot;
using Lgp.Core.Content;
using Lgp.Core.Factions;
using Lgp.Core.Simulation;
using Lgp.Core.State;
using Lgp.Game.Match;

namespace Lgp.Game.Shell;

/// <summary>
/// A raiz do jogo: troca entre o menu e a partida, e é quem mostra erros ao jogador.
/// </summary>
public partial class App : Node
{
    private Node _screen = null!;

    public GameContent Content { get; private set; } = null!;

    public GameSettings Settings { get; private set; } = null!;

    public SoundPlayer Sounds { get; private set; } = null!;

    public override void _Ready()
    {
        Content = GameContent.Load();
        Sounds = new SoundPlayer { Name = "Sounds" };
        AddChild(Sounds);

        ShowMenu();
        try
        {
            Settings = GameSettings.Load();
        }
        catch (SettingsException error)
        {
            Settings = new GameSettings();
            ShowError($"As configurações foram redefinidas: {error.Message}");
        }

        Settings.ApplyAudio();
        Settings.ApplyVideo(GetWindow());
    }

    public void ShowMenu() => Show(new MainMenu(this) { Name = "MainMenu" });

    public MatchRoot StartNewMatch(FactionId player) => StartMatch(MatchFactory.Create(Content, player), showHelp: true);

    /// <summary>Continua o save, ou diz por que não dá.</summary>
    public void ContinueMatch()
    {
        try
        {
            StartMatch(SaveStorage.Load(Content), showHelp: false);
        }
        catch (SaveStorageException error)
        {
            ShowError(error.Message);
        }
    }

    public void ShowError(string message)
    {
        AcceptDialog dialog = new()
        {
            Title = "Atenção",
            DialogText = message,
            DialogAutowrap = true,
            MinSize = new Vector2I(560, 160),
        };
        dialog.VisibilityChanged += () =>
        {
            if (!dialog.Visible)
            {
                dialog.QueueFree();
            }
        };
        AddChild(dialog);
        dialog.PopupCentered();
    }

    private MatchRoot StartMatch(MatchState state, bool showHelp)
    {
        MatchRoot match = new(this, new MatchContext(Content, state), showHelp) { Name = "Match" };
        Show(match);
        return match;
    }

    private void Show(Node screen)
    {
        _screen?.QueueFree();
        _screen = screen;
        AddChild(screen);
    }
}
