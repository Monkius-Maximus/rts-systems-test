using System.Reflection;
using Lgp.Core.Factions;
using Lgp.Core.Map;

namespace Lgp.Core.Content;

/// <summary>Todo o conteúdo autorado de uma partida, já validado. Não muda durante o jogo.</summary>
public sealed class GameContent
{
    public GameContent(
        GameRules rules, IReadOnlyList<FactionDefinition> factions, MapDefinition map, ScenarioDefinition scenario)
    {
        Rules = rules;
        Factions = factions;
        Map = map;
        Scenario = scenario;
        ContentValidator.Validate(this);
    }

    public GameRules Rules { get; }

    public IReadOnlyList<FactionDefinition> Factions { get; }

    public MapDefinition Map { get; }

    public ScenarioDefinition Scenario { get; }

    /// <summary>Lê os arquivos de <c>Data/</c>, que viajam dentro do próprio assembly.</summary>
    /// <remarks>Embutidos para existir um caminho só: teste, editor e jogo exportado leem o mesmo.</remarks>
    public static GameContent Load() => new(
        Read<GameRules>("rules.json"),
        Read<FactionDefinition[]>("factions.json"),
        Read<MapDefinition>("map.json"),
        Read<ScenarioDefinition>("scenario.json"));

    public FactionDefinition Faction(FactionId id) => Factions.Single(faction => faction.Id == id);

    public FactionHome Home(FactionId id) => Scenario.Homes.Single(home => home.Faction == id);

    public ProvinceGeography Geography(int provinceId) => Map.Provinces[provinceId - 1];

    public ProvinceSetup Setup(int provinceId) => Scenario.Provinces[provinceId - 1];

    private static T Read<T>(string fileName)
    {
        Assembly assembly = typeof(GameContent).Assembly;
        using Stream stream = assembly.GetManifestResourceStream($"Lgp.Core.Data.{fileName}")
            ?? throw new InvalidOperationException($"Embedded data file '{fileName}' is missing.");
        using StreamReader reader = new(stream);
        return ContentJson.Deserialize<T>(reader.ReadToEnd());
    }
}
