using System.Collections.Generic;
using System.Linq;
using Godot;
using Lgp.Core.State;

namespace Lgp.Game.Match;

/// <summary>Desenha os exércitos e diz qual está sob o cursor.</summary>
public partial class ArmyLayer(MatchRoot match) : Node2D
{
    private const float Radius = 13;
    private static readonly Color Outline = new("#12161B");
    private static readonly Color Selected = new("#FFF3D0");

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public ArmyLayer()
        : this(null!)
    {
    }

    /// <summary>O exército do jogador, ou qualquer outro, sob um ponto do mapa.</summary>
    public int? ArmyAt(Vector2 position) =>
        match.State.Armies
            .Where(army => PositionOf(army).DistanceTo(position) <= Radius)
            .OrderByDescending(army => army.Owner == match.Player)
            .Select(army => (int?)army.Id)
            .FirstOrDefault();

    // Redesenha sempre: a marcha é animada entre um dia e outro.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        foreach (ArmyState army in match.State.Armies)
        {
            if (army.Id == match.Selection.ArmyId)
            {
                DrawRoute(army);
            }
        }

        foreach (ArmyState army in match.State.Armies)
        {
            DrawToken(army);
        }

        foreach (ProvinceState province in match.State.Provinces.Where(province => match.State.IsBattle(province.Id)))
        {
            Vector2 center = Center(province.Id) + new Vector2(0, -30);
            DrawLine(center + new Vector2(-7, -7), center + new Vector2(7, 7), Colors.OrangeRed, 3, true);
            DrawLine(center + new Vector2(7, -7), center + new Vector2(-7, 7), Colors.OrangeRed, 3, true);
        }
    }

    private void DrawRoute(ArmyState army)
    {
        if (!army.IsMarching)
        {
            return;
        }

        Vector2[] route = [PositionOf(army), .. army.Path.Select(Center)];
        DrawPolyline(route, Selected, 2, true);
        DrawCircle(route[^1], 5, Selected);
    }

    private void DrawToken(ArmyState army)
    {
        Vector2 position = PositionOf(army);
        bool isSelected = army.Id == match.Selection.ArmyId;
        DrawCircle(position, Radius + 2, isSelected ? Selected : Outline, antialiased: true);
        DrawCircle(position, Radius, match.FactionColor(army.Owner), antialiased: true);

        Font font = ThemeDB.FallbackFont;
        string count = $"{army.Units.Count}";
        Vector2 text = position + new Vector2(-Radius, 5);
        DrawStringOutline(font, text, count, HorizontalAlignment.Center, 2 * Radius, 14, 4, Outline);
        DrawString(font, text, count, HorizontalAlignment.Center, 2 * Radius, 14, Colors.White);

        float strength = army.Units.Sum(unit => unit.Strength) / (float)(army.Units.Count * UnitState.FullStrength);
        Rect2 bar = new(position + new Vector2(-Radius, -Radius - 8), new Vector2(2 * Radius, 4));
        DrawRect(bar, Outline);
        DrawRect(bar with { Size = new Vector2(bar.Size.X * strength, bar.Size.Y) }, Colors.LimeGreen.Lerp(Colors.OrangeRed, 1 - strength));
    }

    /// <summary>Parados ficam lado a lado; em marcha, entre as duas províncias.</summary>
    private Vector2 PositionOf(ArmyState army)
    {
        Vector2 origin = Center(army.ProvinceId);
        if (army.IsMarching)
        {
            float progress = (army.MarchDays + match.Clock.DayFraction) / army.MarchDaysTotal;
            return origin.Lerp(Center(army.Path[0]), Mathf.Min(progress, 1));
        }

        List<ArmyState> together = [.. match.State.StationedIn(army.ProvinceId)];
        float offset = together.IndexOf(army) - ((together.Count - 1) / 2f);
        return origin + new Vector2(offset * ((2 * Radius) + 5), 0);
    }

    private Vector2 Center(int provinceId) => MapView.ToVector(match.Context.Content.Geography(provinceId).Center);
}
