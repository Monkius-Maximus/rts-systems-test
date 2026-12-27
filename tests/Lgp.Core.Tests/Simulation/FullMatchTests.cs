using Lgp.Core.Persistence;
using Lgp.Core.Simulation;
using Lgp.Core.State;

namespace Lgp.Core.Tests.Simulation;

/// <summary>Partidas inteiras, com a IA nas três facções.</summary>
public sealed class FullMatchTests
{
    /// <summary>
    /// O loop fecha: produzir, formar exército, capturar e vencer. A cada 25 dias o estado passa
    /// pelo validador do save, que pega qualquer regra que tenha deixado a partida impossível.
    /// </summary>
    [Fact]
    public void AnAiMatch_ReachesAWinner_AndStaysValidAllAlong()
    {
        MatchContext match = NewAiMatch();

        while (!match.State.IsOver)
        {
            Assert.True(match.State.Day < 3000, "A partida entre IAs não terminou em 3000 dias.");
            match.Advance(1);
            if (match.State.Day % 25 == 0)
            {
                SaveFile.Read(SaveFile.Write(match.State), TestMatch.Content);
            }
        }

        Assert.NotNull(match.State.Winner);
    }

    [Fact]
    public void TheSameStart_AlwaysPlaysTheSameMatch()
    {
        MatchContext first = NewAiMatch();
        MatchContext second = NewAiMatch();

        first.Advance(250);
        second.Advance(250);

        Assert.Equal(SaveFile.Write(first.State), SaveFile.Write(second.State));
    }

    [Fact]
    public void ALoadedMatch_ContinuesExactlyLikeTheOriginal()
    {
        MatchContext original = NewAiMatch();
        original.Advance(120);
        MatchContext loaded = new(
            TestMatch.Content, SaveFile.Read(SaveFile.Write(original.State), TestMatch.Content));

        original.Advance(130);
        loaded.Advance(130);

        Assert.Equal(SaveFile.Write(original.State), SaveFile.Write(loaded.State));
    }

    private static MatchContext NewAiMatch() =>
        new(TestMatch.Content, MatchFactory.Create(TestMatch.Content, playerFaction: null));
}
