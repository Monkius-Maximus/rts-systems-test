using System;
using Godot;
using Lgp.Core.Content;
using Lgp.Core.Persistence;
using Lgp.Core.State;

namespace Lgp.Game.Shell;

/// <summary>Onde o save mora no disco: um arquivo só, <c>user://partida.json</c>.</summary>
public static class SaveStorage
{
    private const string FilePath = "user://partida.json";

    public static bool Exists => FileAccess.FileExists(FilePath);

    /// <exception cref="SaveStorageException">Se o arquivo não pôde ser gravado.</exception>
    public static void Save(MatchState state)
    {
        using FileAccess file = Open(FileAccess.ModeFlags.Write);
        if (!file.StoreString(SaveFile.Write(state)))
        {
            throw new SaveStorageException($"Não foi possível gravar a partida ({file.GetError()}).");
        }
    }

    /// <exception cref="SaveStorageException">Se o arquivo não existe ou não é um save válido.</exception>
    public static MatchState Load(GameContent content)
    {
        using FileAccess file = Open(FileAccess.ModeFlags.Read);
        try
        {
            return SaveFile.Read(file.GetAsText(), content);
        }
        catch (SaveFormatException error)
        {
            GD.PushWarning(error.Message);
            throw new SaveStorageException(
                "A partida salva está corrompida ou é de outra versão do jogo, e não pode ser carregada.", error);
        }
    }

    private static FileAccess Open(FileAccess.ModeFlags mode) =>
        FileAccess.Open(FilePath, mode)
        ?? throw new SaveStorageException($"Não foi possível abrir a partida salva ({FileAccess.GetOpenError()}).");
}

/// <summary>Salvar ou carregar falhou. A mensagem é para o jogador.</summary>
public sealed class SaveStorageException(string message, Exception? innerException = null)
    : Exception(message, innerException);
