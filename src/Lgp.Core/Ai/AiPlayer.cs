using Lgp.Core.Commands;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Ai;

/// <summary>
/// Joga por uma facção. Só lê o que está no mapa e só age por <see cref="Command"/>, com as mesmas
/// regras e custos do jogador (doc 20 §4).
/// </summary>
internal static class AiPlayer
{
    /// <summary>Dias entre duas decisões da mesma facção.</summary>
    private const int DecisionInterval = 3;

    public static void Act(MatchContext context, FactionState faction)
    {
        // Cada facção decide num dia diferente: distribui o custo e evita a vantagem de agir junto.
        if ((context.State.Day + (int)faction.Id) % DecisionInterval != 0)
        {
            return;
        }

        AiEconomy.Act(context, faction);
        AiGeneral.Act(context, faction);
    }

    /// <summary>Executa a ordem se ela é possível agora.</summary>
    internal static bool Try(MatchContext context, FactionState faction, Command command)
    {
        if (CommandProcessor.Check(context, faction.Id, command) is not null)
        {
            return false;
        }

        CommandProcessor.Execute(context, faction.Id, command);
        return true;
    }
}
