using Lgp.Core.State;

namespace Lgp.Game.Match;

/// <summary>O que o jogador tem selecionado: uma província, um exército ou nada.</summary>
public sealed class Selection
{
    public int? ProvinceId { get; private set; }

    public int? ArmyId { get; private set; }

    public void SelectProvince(int id) => (ProvinceId, ArmyId) = (id, null);

    public void SelectArmy(int id) => (ProvinceId, ArmyId) = (null, id);

    public void Clear() => (ProvinceId, ArmyId) = (null, null);

    /// <summary>Solta um exército que foi destruído ou incorporado.</summary>
    public void DropMissing(MatchState state)
    {
        if (ArmyId is int id && state.FindArmy(id) is null)
        {
            Clear();
        }
    }
}
