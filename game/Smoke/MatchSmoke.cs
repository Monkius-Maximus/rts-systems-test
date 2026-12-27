using System;
using Godot;
using Lgp.Core.Factions;
using Lgp.Core.Persistence;
using Lgp.Core.State;
using Lgp.Game.Match;
using Lgp.Game.Shell;

namespace Lgp.Game.Smoke;

/// <summary>
/// Smoke do jogo: abre o app de verdade, começa uma partida, percorre seleções com a interface viva e
/// deixa 200 dias correrem.
/// </summary>
/// <remarks>
/// <para>
/// Cobre o que <c>dotnet test</c> não alcança: cena, sons e painéis que compilam mas quebram ao rodar.
/// As regras são testadas na suíte do núcleo.
/// </para>
/// <para>
/// Contrato com a CI (.github/workflows/ci.yml, job <c>smoke</c>): imprimir exatamente a linha
/// <c>SMOKE match 200 days = ok</c>, sem nenhum ERROR no log. Não grava save, para não apagar a
/// partida de quem o rodar na própria máquina.
/// </para>
/// </remarks>
public partial class MatchSmoke : Node
{
    private const int Days = 200;

    private MatchRoot _match = null!;
    private App _app = null!;

    public override void _Ready()
    {
        _app = GD.Load<PackedScene>("res://Shell/App.tscn").Instantiate<App>();
        AddChild(_app);
        _match = _app.StartNewMatch(FactionId.Norden);
        _match.Run(MatchClock.Speeds.Count - 1);
        Engine.TimeScale = 20;
    }

    public override void _Process(double delta)
    {
        MatchState state = _match.State;

        // Uma seleção diferente por quadro: monta o painel de cada província e de cada exército.
        if (Engine.GetProcessFrames() % 2 == 0)
        {
            _match.SelectProvince(1 + (state.Day % state.Provinces.Count));
        }
        else if (state.Armies.Count > 0)
        {
            _match.SelectArmy(state.Armies[state.Day % state.Armies.Count].Id);
        }

        if (state.IsOver)
        {
            throw new InvalidOperationException($"The smoke match ended too early, on day {state.Day}.");
        }

        if (state.Day < Days)
        {
            return;
        }

        SaveFile.Read(SaveFile.Write(state), _app.Content);
        SetProcess(false);
        Finish(state.Day);
    }

    /// <summary>Fecha o app antes de sair: um som ainda tocando apareceria como recurso vazado.</summary>
    private async void Finish(int days)
    {
        Engine.TimeScale = 1;
        _app.QueueFree();
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        GD.Print($"SMOKE match {days} days = ok");
        GetTree().Quit();
    }
}
