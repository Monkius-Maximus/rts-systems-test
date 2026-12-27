using System.Text.Json;
using Lgp.Core.Content;
using Lgp.Core.State;

namespace Lgp.Core.Persistence;

/// <summary>O save: a versão do formato e o estado inteiro, em JSON legível (doc 30 §10.1).</summary>
/// <remarks>
/// Aqui só se converte entre estado e texto. Onde o texto fica guardado é assunto da apresentação.
/// </remarks>
public static class SaveFile
{
    /// <summary>Sobe a cada mudança no formato do estado.</summary>
    public const int CurrentVersion = 1;

    public static string Write(MatchState state) =>
        ContentJson.Serialize(new SaveDocument(CurrentVersion, state));

    /// <exception cref="SaveFormatException">Se o texto não é um save íntegro desta versão.</exception>
    public static MatchState Read(string text, GameContent content)
    {
        try
        {
            // A versão vem antes do resto: um save de outra versão tem outros campos, e o motivo
            // certo é "versão", não "campo desconhecido".
            using (JsonDocument document = JsonDocument.Parse(text))
            {
                int version = document.RootElement.GetProperty("version").GetInt32();
                if (version != CurrentVersion)
                {
                    throw new SaveFormatException(
                        $"The save is version {version}; this build reads version {CurrentVersion}.");
                }
            }

            MatchState state = ContentJson.Deserialize<SaveDocument>(text).State;
            StateValidator.Validate(state, content);
            return state;
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException
            or InvalidOperationException or FormatException)
        {
            throw new SaveFormatException($"The save is corrupted: {error.Message}", error);
        }
    }
}

internal sealed record SaveDocument(int Version, MatchState State);

/// <summary>O arquivo não é um save que esta versão do jogo consiga carregar.</summary>
public sealed class SaveFormatException : Exception
{
    public SaveFormatException(string message)
        : base(message)
    {
    }

    public SaveFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
