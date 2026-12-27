using System.Text.Json.Nodes;
using Lgp.Core.Factions;
using Lgp.Core.Persistence;
using Lgp.Core.State;

namespace Lgp.Core.Tests.Persistence;

/// <summary>Um save estragado é recusado inteiro, com um único tipo de exceção.</summary>
public sealed class SaveFileTests
{
    private static readonly string ValidSave =
        SaveFile.Write(MatchFactory.Create(TestMatch.Content, FactionId.Norden));

    [Fact]
    public void ASave_ReadsBackIdentical()
    {
        MatchState loaded = SaveFile.Read(ValidSave, TestMatch.Content);

        Assert.Equal(FactionId.Norden, loaded.PlayerFaction);
        Assert.Equal(ValidSave, SaveFile.Write(loaded));
    }

    [Theory]
    [InlineData("")]
    [InlineData("isto não é um save")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "version": 1 }""")]
    [InlineData("""{ "version": 1.5, "state": null }""")]
    [InlineData("""{ "version": 1, "state": null }""")]
    public void TextThatIsNotASave_IsRejected(string text) => AssertRejected(text);

    [Fact]
    public void ATruncatedSave_IsRejected() => AssertRejected(ValidSave[..(ValidSave.Length / 2)]);

    [Fact]
    public void AnotherVersion_IsRejected_NamingTheVersion()
    {
        string text = Edit(save => save["version"] = 99);

        Assert.Contains("99", AssertRejected(text).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ImpossibleStates_AreRejected()
    {
        AssertRejected(Edit(save => save["state"]!["day"] = -1));
        AssertRejected(Edit(save => save["state"]!["armies"] = null));
        AssertRejected(Edit(save => save["state"]!["armies"]![0]!["provinceId"] = 99));
        AssertRejected(Edit(save => save["state"]!["armies"]![0]!["units"]![0]!["strength"] = 0));
        AssertRejected(Edit(save => save["state"]!["factions"]![0]!["workforce"]!["soldiers"] = 0));
        AssertRejected(Edit(save => save["state"]!["factions"]![0]!["pool"]![0]!["amount"] = -5));
        AssertRejected(Edit(save => save["state"]!["factions"]![0]!["pool"]![0]!["tier"] = "Tier1"));
        AssertRejected(Edit(save => save["state"]!["provinces"]![0]!["deposits"]![0]!["crew"] = 50));
        AssertRejected(Edit(save => save["state"]!["provinces"]!.AsArray().RemoveAt(0)));
    }

    private static SaveFormatException AssertRejected(string text) =>
        Assert.Throws<SaveFormatException>(() => SaveFile.Read(text, TestMatch.Content));

    private static string Edit(Action<JsonNode> change)
    {
        JsonNode save = JsonNode.Parse(ValidSave)!;
        change(save);
        return save.ToJsonString();
    }
}
