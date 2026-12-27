using System;
using System.Collections.Generic;
using Godot;

namespace Lgp.Game.Shell;

/// <summary>Som e tela, guardados em <c>user://settings.cfg</c>.</summary>
public sealed class GameSettings
{
    private const string FilePath = "user://settings.cfg";

    public static readonly IReadOnlyList<Vector2I> Resolutions =
        [new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440)];

    /// <summary>De 0 a 100.</summary>
    public int MasterVolume { get; set; } = 80;

    /// <summary>De 0 a 100.</summary>
    public int SfxVolume { get; set; } = 80;

    public bool Fullscreen { get; set; }

    /// <summary>Tamanho da janela, quando não está em tela cheia.</summary>
    public Vector2I Resolution { get; set; } = Resolutions[1];

    /// <summary>Lê as configurações. Na primeira execução o arquivo não existe, e valem os padrões.</summary>
    /// <exception cref="SettingsException">Se o arquivo existe mas não é válido.</exception>
    public static GameSettings Load()
    {
        if (!FileAccess.FileExists(FilePath))
        {
            return new GameSettings();
        }

        ConfigFile file = new();
        Error error = file.Load(FilePath);
        if (error != Error.Ok)
        {
            throw new SettingsException($"não foi possível ler o arquivo ({error}).");
        }

        GameSettings settings = new()
        {
            MasterVolume = Volume(file, "master"),
            SfxVolume = Volume(file, "sfx"),
            Fullscreen = Read(file, "video", "fullscreen", Variant.Type.Bool).AsBool(),
            Resolution = Read(file, "video", "resolution", Variant.Type.Vector2I).AsVector2I(),
        };
        if (!((IList<Vector2I>)Resolutions).Contains(settings.Resolution))
        {
            throw new SettingsException($"a resolução {settings.Resolution} não é suportada.");
        }

        return settings;
    }

    /// <exception cref="SettingsException">Se o arquivo não pôde ser gravado.</exception>
    public void Save()
    {
        ConfigFile file = new();
        file.SetValue("audio", "master", MasterVolume);
        file.SetValue("audio", "sfx", SfxVolume);
        file.SetValue("video", "fullscreen", Fullscreen);
        file.SetValue("video", "resolution", Resolution);
        Error error = file.Save(FilePath);
        if (error != Error.Ok)
        {
            throw new SettingsException($"não foi possível gravar as configurações ({error}).");
        }
    }

    public void ApplyAudio()
    {
        SetVolume("Master", MasterVolume);
        SetVolume("SFX", SfxVolume);
    }

    public void ApplyVideo(Window window)
    {
        window.Mode = Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        if (!Fullscreen)
        {
            window.Size = Resolution;
            window.MoveToCenter();
        }
    }

    private static void SetVolume(string bus, int volume)
    {
        int index = AudioServer.GetBusIndex(bus);
        if (index < 0)
        {
            throw new InvalidOperationException($"Audio bus '{bus}' is missing from default_bus_layout.tres.");
        }

        AudioServer.SetBusVolumeLinear(index, volume / 100f);
    }

    private static int Volume(ConfigFile file, string key)
    {
        int volume = Read(file, "audio", key, Variant.Type.Int).AsInt32();
        return volume is >= 0 and <= 100
            ? volume
            : throw new SettingsException($"o volume '{key}' está fora de 0 a 100.");
    }

    private static Variant Read(ConfigFile file, string section, string key, Variant.Type type)
    {
        Variant value = file.HasSectionKey(section, key) ? file.GetValue(section, key) : default;
        return value.VariantType == type
            ? value
            : throw new SettingsException($"o valor '{section}/{key}' falta ou é inválido.");
    }
}

/// <summary>As configurações não puderam ser lidas ou gravadas. A mensagem é para o jogador.</summary>
public sealed class SettingsException(string message) : Exception(message);
