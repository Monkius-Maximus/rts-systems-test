using Lgp.Core.Economy;
using Lgp.Core.Factions;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Commands;

/// <summary>
/// Uma ordem de uma facção. É a única forma de mexer na partida de fora do tick, e é a mesma para o
/// jogador e para a IA (doc 20 §4).
/// </summary>
public abstract record Command
{
    /// <summary>Por que a ordem não pode ser cumprida, ou nulo se pode. Não altera nada.</summary>
    internal abstract RejectionReason? Check(MatchContext context, FactionState faction);

    /// <summary>Cumpre a ordem. Só se chama depois de <see cref="Check"/> devolver nulo.</summary>
    internal abstract void Apply(MatchContext context, FactionState faction);

    /// <summary>A província, se o id existe e ela é da facção; senão, o motivo.</summary>
    private protected static RejectionReason? CheckOwned(MatchContext context, FactionState faction, int provinceId)
    {
        if (provinceId < 1 || provinceId > context.State.Provinces.Count)
        {
            return RejectionReason.UnknownTarget;
        }

        return context.State.Province(provinceId).Owner == faction.Id ? null : RejectionReason.NotYourProvince;
    }

    private protected static RejectionReason? CheckOwnedBuilding(
        MatchContext context, FactionState faction, int provinceId, int buildingIndex)
    {
        if (CheckOwned(context, faction, provinceId) is RejectionReason reason)
        {
            return reason;
        }

        int count = context.State.Province(provinceId).Buildings.Count;
        return buildingIndex >= 0 && buildingIndex < count ? null : RejectionReason.UnknownTarget;
    }

    private protected static RejectionReason? CheckOwnedArmy(MatchContext context, FactionState faction, int armyId) =>
        context.State.FindArmy(armyId)?.Owner == faction.Id ? null : RejectionReason.NotYourArmy;

    private protected static RejectionReason? CheckAffordable(FactionState faction, Cost cost) =>
        Payment.CanAfford(faction.Pool, cost) ? null : RejectionReason.NotEnoughGoods;
}

/// <summary>Valida e executa ordens.</summary>
public static class CommandProcessor
{
    /// <summary>Por que a ordem seria recusada agora, ou nulo se seria aceita.</summary>
    public static RejectionReason? Check(MatchContext context, FactionId faction, Command command)
    {
        FactionState state = context.State.Faction(faction);
        return context.State.IsOver || state.IsEliminated
            ? RejectionReason.FactionOutOfMatch
            : command.Check(context, state);
    }

    /// <exception cref="InvalidOperationException">Se a ordem não é válida. Nesse caso nada muda.</exception>
    public static void Execute(MatchContext context, FactionId faction, Command command)
    {
        if (Check(context, faction, command) is RejectionReason reason)
        {
            throw new InvalidOperationException($"{faction} cannot execute {command}: {reason}.");
        }

        command.Apply(context, context.State.Faction(faction));
    }
}
