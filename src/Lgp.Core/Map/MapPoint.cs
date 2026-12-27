namespace Lgp.Core.Map;

/// <summary>Um ponto no plano do mapa, em unidades do export (inteiras).</summary>
public readonly record struct MapPoint(int X, int Y)
{
    /// <summary>Distância em linha reta, arredondada para baixo.</summary>
    /// <remarks>
    /// Raiz inteira: o tempo de marcha sai daqui, e um arredondamento de ponto flutuante diferente
    /// entre máquinas viraria uma partida diferente.
    /// </remarks>
    public int DistanceTo(MapPoint other)
    {
        long dx = X - other.X;
        long dy = Y - other.Y;
        long squared = (dx * dx) + (dy * dy);

        long root = 0;
        for (long bit = 1L << 31; bit > 0; bit >>= 1)
        {
            long candidate = root | bit;
            if (candidate * candidate <= squared)
            {
                root = candidate;
            }
        }

        return (int)root;
    }
}
