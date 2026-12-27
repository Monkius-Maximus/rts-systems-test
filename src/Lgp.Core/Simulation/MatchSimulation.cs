using Lgp.Core.Ai;
using Lgp.Core.State;

namespace Lgp.Core.Simulation;

/// <summary>O tick: um dia de partida por chamada.</summary>
/// <remarks>
/// O núcleo não sabe de relógio. Quem decide quantos dias passam por segundo, e se está pausado, é a
/// apresentação (CLAUDE.md, determinismo #4).
/// </remarks>
public static class MatchSimulation
{
    /// <summary>Simula um dia e devolve o que aconteceu, em ordem.</summary>
    /// <exception cref="InvalidOperationException">Se a partida já acabou.</exception>
    public static IReadOnlyList<MatchEvent> AdvanceDay(MatchContext context)
    {
        if (context.State.IsOver)
        {
            throw new InvalidOperationException("The match is over; it cannot advance another day.");
        }

        List<MatchEvent> events = [];
        foreach (FactionState faction in context.State.Factions)
        {
            if (faction.Id != context.State.PlayerFaction && !faction.IsEliminated)
            {
                AiPlayer.Act(context, faction);
            }
        }

        context.State.Day++;
        ExtractionSystem.Run(context);
        ProcessingSystem.Run(context);
        ConstructionSystem.Run(context, events);
        LadderSystem.Run(context, events);
        WorkforceSystem.Run(context);
        TrainingSystem.Run(context, events);
        MovementSystem.Run(context, events);
        CombatSystem.Run(context, events);
        CaptureSystem.Run(context, events);
        VictorySystem.Run(context, events);
        return events;
    }
}
