using System;
using System.Collections.Generic;

namespace Lgp.Game.Match;

/// <summary>Traduz tempo real em dias de partida. O núcleo só conhece dias.</summary>
public sealed class MatchClock
{
    /// <summary>Dias por segundo em cada velocidade.</summary>
    public static readonly IReadOnlyList<double> Speeds = [0.5, 1.5, 5];

    private double _elapsedDays;

    public bool IsPaused { get; private set; } = true;

    /// <summary>Posição em <see cref="Speeds"/>.</summary>
    public int SpeedIndex { get; private set; }

    /// <summary>Quanto do dia atual já passou, de 0 a 1. Só serve para animar.</summary>
    public float DayFraction => (float)_elapsedDays;

    public void TogglePause() => IsPaused = !IsPaused;

    public void Pause() => IsPaused = true;

    public void Run(int speedIndex)
    {
        if (speedIndex < 0 || speedIndex >= Speeds.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(speedIndex), speedIndex, "Unknown speed.");
        }

        SpeedIndex = speedIndex;
        IsPaused = false;
    }

    /// <summary>Avança o relógio e diz se um dia se completou. No máximo um por quadro.</summary>
    /// <remarks>
    /// O limite é proposital: se um quadro demorar, a partida atrasa em vez de simular vários dias de
    /// uma vez, que é como se entra em espiral de travamento.
    /// </remarks>
    public bool Tick(double seconds)
    {
        if (IsPaused)
        {
            return false;
        }

        _elapsedDays += seconds * Speeds[SpeedIndex];
        if (_elapsedDays < 1)
        {
            return false;
        }

        _elapsedDays = 0;
        return true;
    }
}
