using System.Collections.Generic;
using Godot;
using Lgp.Core.State;
using Lgp.Game.Shell;

namespace Lgp.Game.Match.Ui;

/// <summary>Dia, velocidade, placar de províncias e menu.</summary>
public partial class TopBar(MatchRoot match, System.Action openMenu, System.Action openHelp) : HBoxContainer
{
    private readonly List<Button> _speeds = [];
    private readonly Dictionary<FactionState, Label> _scores = [];
    private readonly Label _day = Widgets.Text(size: 22);
    private Button _pause = null!;

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public TopBar()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 10);
        _day.CustomMinimumSize = new Vector2(110, 0);
        AddChild(_day);
        _pause = Widgets.Button("", match.TogglePause, "Espaço");
        _pause.CustomMinimumSize = new Vector2(110, 0);
        AddChild(_pause);
        for (int index = 0; index < MatchClock.Speeds.Count; index++)
        {
            int speed = index;
            Button button = Widgets.Button($"{index + 1}×", () => match.Run(speed), $"Tecla {index + 1}");
            _speeds.Add(button);
            AddChild(button);
        }

        AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foreach (FactionState faction in match.State.Factions)
        {
            AddChild(new ColorRect
            {
                Color = match.FactionColor(faction.Id),
                CustomMinimumSize = new Vector2(18, 18),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            });
            Label score = Widgets.Text();
            _scores[faction] = score;
            AddChild(score);
        }

        AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        AddChild(Widgets.Button("Ajuda", openHelp, "F1"));
        AddChild(Widgets.Button("Menu", openMenu, "Esc"));
        match.Changed += Refresh;
    }

    private void Refresh()
    {
        MatchState state = match.State;
        _day.Text = $"Dia {state.Day}";
        _pause.Text = match.Clock.IsPaused ? "Continuar" : "Pausar";
        for (int index = 0; index < _speeds.Count; index++)
        {
            bool active = !match.Clock.IsPaused && match.Clock.SpeedIndex == index;
            _speeds[index].Modulate = active ? Widgets.Accent : Colors.White;
        }

        foreach ((FactionState faction, Label label) in _scores)
        {
            label.Text = Score(state, faction);
        }
    }

    private string Score(MatchState state, FactionState faction)
    {
        string name = match.FactionName(faction.Id);
        if (faction.IsEliminated)
        {
            return $"{name}: eliminada";
        }

        // Arredonda para cima: é a menor quantidade que alcança o percentual.
        int needed = ((match.Context.Rules.Victory.ProvincePercent * state.Provinces.Count) + 99) / 100;
        string score = $"{name}: {state.ProvinceCount(faction.Id)} de {needed}";
        return state.Dominance is DominanceState dominance && dominance.Faction == faction.Id
            ? $"{score} (vence em {Texts.Days(match.Context.Rules.Victory.HoldDays - dominance.Days)})"
            : score;
    }
}
