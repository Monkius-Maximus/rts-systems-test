using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lgp.Core.Commands;
using Lgp.Core.Factions;
using Lgp.Core.Simulation;
using Lgp.Core.State;
using Lgp.Game.Match.Ui;
using Lgp.Game.Shell;

namespace Lgp.Game.Match;

/// <summary>
/// A cena da partida: liga relógio, simulação, mapa e interface. Não contém regra de jogo; toda
/// mudança no estado passa por <see cref="Issue"/> ou pelo tick do núcleo.
/// </summary>
public partial class MatchRoot(App app, MatchContext context, bool showHelp) : Node
{
    private MapView _map = null!;
    private ArmyLayer _armies = null!;
    private Hud _hud = null!;

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public MatchRoot()
        : this(null!, null!, false)
    {
    }

    /// <summary>Algo mudou: um dia passou, uma ordem foi dada ou a seleção trocou.</summary>
    public event Action? Changed;

    public MatchContext Context => context;

    public MatchState State => context.State;

    public FactionId Player { get; } = context?.State.PlayerFaction ?? default;

    public MatchClock Clock { get; } = new();

    public Selection Selection { get; } = new();

    public override void _Ready()
    {
        _map = new MapView(this) { Name = "Map" };
        AddChild(_map);
        _armies = new ArmyLayer(this) { Name = "Armies" };
        AddChild(_armies);
        AddChild(new CameraController(context.Content, context.Content.Home(Player).Capital) { Name = "Camera" });
        _hud = new Hud(this) { Name = "Hud" };
        AddChild(_hud);

        NotifyChanged();
        if (State.IsOver)
        {
            _hud.ShowEnd();
        }
        else if (showHelp)
        {
            _hud.ShowHelp();
        }
    }

    public override void _Process(double delta)
    {
        if (!State.IsOver && Clock.Tick(delta))
        {
            AdvanceDay();
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true } click)
        {
            HandleClick(click);
        }
        else if (input.IsActionPressed(InputActions.Pause))
        {
            TogglePause();
        }
        else if (input.IsActionPressed(InputActions.Speed1))
        {
            Run(0);
        }
        else if (input.IsActionPressed(InputActions.Speed2))
        {
            Run(1);
        }
        else if (input.IsActionPressed(InputActions.Speed3))
        {
            Run(2);
        }
        else if (input.IsActionPressed(InputActions.Save))
        {
            Save();
        }
        else if (input.IsActionPressed(InputActions.Help))
        {
            _hud.ShowHelp();
        }
        else if (input.IsActionPressed(InputActions.Menu))
        {
            _hud.ShowPauseMenu();
        }
    }

    /// <summary>Por que a ordem seria recusada agora, ou nulo se seria aceita.</summary>
    public RejectionReason? Refusal(Command command) => CommandProcessor.Check(context, Player, command);

    /// <summary>Dá a ordem do jogador, ou avisa por que ela não é possível.</summary>
    public void Issue(Command command)
    {
        if (Refusal(command) is RejectionReason reason)
        {
            app.Sounds.Play(Sound.Refused);
            _hud.Log(Texts.Of(reason), Widgets.MutedInk);
            return;
        }

        CommandProcessor.Execute(context, Player, command);
        app.Sounds.Play(Sound.Order);
        NotifyChanged();
    }

    public void SelectProvince(int id)
    {
        Selection.SelectProvince(id);
        app.Sounds.Play(Sound.Click);
        NotifyChanged();
    }

    public void SelectArmy(int id)
    {
        Selection.SelectArmy(id);
        app.Sounds.Play(Sound.Click);
        NotifyChanged();
    }

    public void TogglePause()
    {
        Clock.TogglePause();
        NotifyChanged();
    }

    public void Run(int speedIndex)
    {
        Clock.Run(speedIndex);
        NotifyChanged();
    }

    public void PauseClock()
    {
        Clock.Pause();
        NotifyChanged();
    }

    public void Save()
    {
        try
        {
            SaveStorage.Save(State);
            _hud.Log("Partida salva.", Widgets.Accent);
        }
        catch (SaveStorageException error)
        {
            app.ShowError(error.Message);
        }
    }

    public void Leave() => app.ShowMenu();

    public string FactionName(FactionId id) => context.Content.Faction(id).Name;

    public Color FactionColor(FactionId id) => new(context.Content.Faction(id).Color);

    public string ProvinceName(int id) => context.Content.Geography(id).Name;

    private void HandleClick(InputEventMouseButton click)
    {
        Vector2 position = ((InputEventMouseButton)_map.MakeInputLocal(click)).Position;
        switch (click.ButtonIndex)
        {
            case MouseButton.Left when _armies.ArmyAt(position) is int armyId:
                SelectArmy(armyId);
                break;
            case MouseButton.Left when _map.ProvinceAt(position) is int provinceId:
                SelectProvince(provinceId);
                break;
            case MouseButton.Left:
                Selection.Clear();
                NotifyChanged();
                break;
            case MouseButton.Right when Selection.ArmyId is int armyId && _map.ProvinceAt(position) is int destination:
                Issue(new MoveArmy(armyId, destination));
                break;
        }
    }

    private void AdvanceDay()
    {
        IReadOnlyList<MatchEvent> events;
        try
        {
            events = MatchSimulation.AdvanceDay(context);
        }
        catch (Exception error)
        {
            // Fronteira entre núcleo e tela: o núcleo falha alto, e aqui a falha vira um aviso com a
            // partida parada, em vez de um erro repetido a cada dia sem o jogador saber.
            Clock.Pause();
            GD.PushError(error.ToString());
            app.ShowError($"A simulação parou por um erro interno, no dia {State.Day}: {error.Message}");
            return;
        }

        Selection.DropMissing(State);
        foreach (MatchEvent happened in events)
        {
            Announce(happened);
        }

        NotifyChanged();
        if (State.IsOver)
        {
            Clock.Pause();
            app.Sounds.Play(State.Winner == Player ? Sound.Victory : Sound.Defeat);
            _hud.ShowEnd();
        }
    }

    private void Announce(MatchEvent happened)
    {
        switch (happened)
        {
            case BuildingCompleted building when building.Faction == Player:
                _hud.Log($"{Texts.Of(building.Method)} pronta em {ProvinceName(building.ProvinceId)}.");
                app.Sounds.Play(Sound.Completed);
                break;
            case LadderAdvanced ladder:
                _hud.Log(
                    $"{FactionName(ladder.Faction)} alcançou {Texts.Of(ladder.Good).ToLowerInvariant()} {Texts.Of(ladder.Tier)}.",
                    FactionColor(ladder.Faction));
                if (ladder.Faction == Player)
                {
                    app.Sounds.Play(Sound.Completed);
                }

                break;
            case UnitTrained unit when unit.Faction == Player:
                _hud.Log($"{Texts.Of(unit.Type)} {Texts.Of(unit.Tier)} pronta em {ProvinceName(unit.ProvinceId)}.");
                app.Sounds.Play(Sound.Completed);
                break;
            case BattleStarted battle:
                _hud.Log(
                    $"Batalha em {ProvinceName(battle.ProvinceId)}: {string.Join(" × ", battle.Factions.Select(FactionName))}.");
                if (battle.Factions.Contains(Player))
                {
                    app.Sounds.Play(Sound.Battle);
                }

                break;
            case ArmyDestroyed army:
                _hud.Log(
                    $"Um exército de {FactionName(army.Faction)} foi destruído em {ProvinceName(army.ProvinceId)}.",
                    FactionColor(army.Faction));
                break;
            case ProvinceCaptured capture:
                _hud.Log($"{FactionName(capture.To)} tomou {ProvinceName(capture.ProvinceId)}.", FactionColor(capture.To));
                if (capture.To == Player)
                {
                    app.Sounds.Play(Sound.Captured);
                }
                else if (capture.From == Player)
                {
                    app.Sounds.Play(Sound.Lost);
                }

                break;
            case FactionEliminated eliminated:
                _hud.Log($"{FactionName(eliminated.Faction)} foi eliminada.", FactionColor(eliminated.Faction));
                break;
            case DominanceStarted dominance:
                _hud.Log(
                    $"{FactionName(dominance.Faction)} domina o mapa e vence em {Texts.Days(dominance.DaysToWin)} se ninguém reagir!",
                    FactionColor(dominance.Faction));
                app.Sounds.Play(Sound.Battle);
                break;
        }
    }

    private void NotifyChanged() => Changed?.Invoke();
}
