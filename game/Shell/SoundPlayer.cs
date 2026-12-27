using System;
using System.Collections.Generic;
using Godot;

namespace Lgp.Game.Shell;

public enum Sound
{
    Click = 1,
    Order,
    Refused,
    Battle,
    Captured,
    Lost,
    Completed,
    Victory,
    Defeat,
}

/// <summary>Toca efeitos no bus SFX. O arquivo sai do nome do enum: <c>sfx_captured.wav</c>.</summary>
public partial class SoundPlayer : Node
{
    private readonly Dictionary<Sound, AudioStreamPlayer> _players = [];

    public override void _Ready()
    {
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            string path = $"res://assets/audio/sfx/sfx_{sound.ToString().ToLowerInvariant()}.wav";
            AudioStreamPlayer player = new()
            {
                Name = sound.ToString(),
                Bus = "SFX",
                Stream = GD.Load<AudioStream>(path)
                    ?? throw new InvalidOperationException($"Sound '{path}' could not be loaded."),
            };
            _players[sound] = player;
            AddChild(player);
        }
    }

    public void Play(Sound sound) => _players[sound].Play();
}
