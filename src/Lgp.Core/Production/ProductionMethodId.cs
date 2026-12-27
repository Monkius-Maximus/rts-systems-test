namespace Lgp.Core.Production;

/// <summary>
/// Os métodos de produção do protótipo (doc 10 §3.4 e §7 #10): três degraus de aço, três de pólvora
/// e um por bem final.
/// </summary>
/// <remarks>A extração não é método: é binária, sem ladder (doc 10 §4-A.1).</remarks>
public enum ProductionMethodId
{
    /// <summary>Forja bloomery: aço T1.</summary>
    SteelBloomery = 1,

    /// <summary>Alto-forno e pudlagem: aço T2.</summary>
    SteelPuddling = 2,

    /// <summary>Conversor Bessemer: aço T3.</summary>
    SteelBessemer = 3,

    /// <summary>Pólvora artesanal: T1.</summary>
    GunpowderArtisanal = 4,

    /// <summary>Moinho de pólvora: T2.</summary>
    GunpowderMill = 5,

    /// <summary>Pólvora industrial: T3.</summary>
    GunpowderIndustrial = 6,

    /// <summary>Oficina de armamento.</summary>
    ArmamentsWorkshop = 7,

    /// <summary>Fábrica de armas de fogo e munição.</summary>
    FirearmsFactory = 8,

    /// <summary>Fundição de artilharia.</summary>
    ArtilleryFoundry = 9,
}
