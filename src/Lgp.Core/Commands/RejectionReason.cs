namespace Lgp.Core.Commands;

/// <summary>Por que uma ordem não pode ser cumprida agora. A apresentação traduz para o jogador.</summary>
public enum RejectionReason
{
    /// <summary>A partida acabou ou a facção foi eliminada.</summary>
    FactionOutOfMatch = 1,

    /// <summary>A província não é da facção.</summary>
    NotYourProvince = 2,

    /// <summary>O exército não existe mais ou é de outra facção.</summary>
    NotYourArmy = 3,

    /// <summary>A equipe pedida é negativa ou maior que a do sítio.</summary>
    InvalidCrew = 4,

    /// <summary>Faltam pessoas livres do tipo pedido.</summary>
    NotEnoughWorkforce = 5,

    /// <summary>Faltam bens no pool.</summary>
    NotEnoughGoods = 6,

    /// <summary>Todos os slots da província estão ocupados.</summary>
    NoFreeSlot = 7,

    /// <summary>A facção ainda não alcançou o tier do método.</summary>
    TierNotUnlocked = 8,

    /// <summary>O edifício está em obra.</summary>
    UnderConstruction = 9,

    /// <summary>O edifício já opera nesse método, ou num superior.</summary>
    AlreadyAtMethod = 10,

    /// <summary>O método não serve a este edifício.</summary>
    IncompatibleMethod = 11,

    /// <summary>O ladder já está no topo.</summary>
    LadderComplete = 12,

    /// <summary>O ladder já está subindo.</summary>
    LadderAlreadyAdvancing = 13,

    /// <summary>O limite de unidades da facção foi atingido.</summary>
    UnitLimitReached = 14,

    /// <summary>Há exército inimigo na província.</summary>
    ProvinceContested = 15,

    /// <summary>O exército já está no destino.</summary>
    AlreadyThere = 16,

    /// <summary>Não há outro exército parado para juntar.</summary>
    NothingToMerge = 17,

    /// <summary>O exército só tem uma unidade.</summary>
    CannotSplit = 18,

    /// <summary>O exército está em marcha.</summary>
    ArmyMarching = 19,

    /// <summary>Origem e destino da conversão são o mesmo tipo.</summary>
    SameWorkforceType = 20,

    /// <summary>A província, o edifício ou o depósito não existe.</summary>
    UnknownTarget = 21,
}
