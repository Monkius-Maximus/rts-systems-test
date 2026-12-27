using System.Collections.Generic;
using System.Linq;
using Godot;
using Lgp.Core.Factions;
using Lgp.Core.Map;
using Lgp.Core.State;

namespace Lgp.Game.Match;

/// <summary>Desenha as províncias e diz qual está sob o cursor.</summary>
/// <remarks>
/// Polígonos, não <c>TileMapLayer</c>: com movimento de província em província (doc 20 §9 #3) não
/// existe grade, e o contorno já vem pronto do Azgaar.
/// </remarks>
public partial class MapView(MatchRoot match) : Node2D
{
    private static readonly Color Sea = new("#1D2C3C");
    private static readonly Color Border = new("#12161B");
    private static readonly Color SelectedBorder = new("#FFF3D0");

    private readonly Dictionary<int, Polygon2D> _fills = [];
    private readonly Dictionary<int, Label> _labels = [];
    private readonly Line2D _selection = new()
    {
        Closed = true,
        Width = 4,
        DefaultColor = SelectedBorder,
        JointMode = Line2D.LineJointMode.Round,
    };

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public MapView()
        : this(null!)
    {
    }

    public static Vector2 ToVector(MapPoint point) => new(point.X, point.Y);

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Sea);
        IReadOnlyList<ProvinceGeography> provinces = match.Context.Content.Map.Provinces;
        foreach (ProvinceGeography province in provinces)
        {
            Polygon2D fill = new() { Polygon = Outline(province) };
            _fills[province.Id] = fill;
            AddChild(fill);
        }

        foreach (ProvinceGeography province in provinces)
        {
            AddChild(new Line2D
            {
                Points = Outline(province),
                Closed = true,
                Width = 2,
                DefaultColor = Border,
                JointMode = Line2D.LineJointMode.Round,
            });
        }

        AddChild(_selection);
        foreach (ProvinceGeography province in provinces)
        {
            Label label = CreateLabel(province);
            _labels[province.Id] = label;
            AddChild(label);
        }

        match.Changed += Refresh;
    }

    /// <summary>A província sob um ponto do mapa, ou nulo no mar.</summary>
    public int? ProvinceAt(Vector2 position) =>
        _fills
            .Where(entry => Geometry2D.IsPointInPolygon(position, entry.Value.Polygon))
            .Select(entry => (int?)entry.Key)
            .FirstOrDefault();

    private void Refresh()
    {
        foreach (ProvinceState province in match.State.Provinces)
        {
            Color terrain = TerrainColor(match.Context.Content.Geography(province.Id).Terrain);
            _fills[province.Id].Color = province.Owner is FactionId owner
                ? terrain.Lerp(match.FactionColor(owner), 0.72f)
                : terrain;
            _labels[province.Id].Text = Caption(province);
        }

        _selection.Points = match.Selection.ProvinceId is int selected ? _fills[selected].Polygon : [];
    }

    private string Caption(ProvinceState province)
    {
        string name = match.ProvinceName(province.Id);
        if (province.Capture is not CaptureState capture)
        {
            // Os depósitos ficam no mapa: para onde expandir se decide olhando para ele (doc 10 §4-B).
            string deposits = string.Join(", ", province.Deposits.Select(deposit => Texts.Of(deposit.Good).ToLowerInvariant()));
            return $"{name}\n{deposits}".TrimEnd();
        }

        int percent = 100 * capture.Days / match.Context.Rules.Warfare.CaptureDays;
        return $"{name}\n{match.FactionName(capture.By)} ocupa: {percent}%";
    }

    private static Label CreateLabel(ProvinceGeography province)
    {
        Vector2 size = new(180, 34);
        Label label = new()
        {
            Size = size,
            Position = ToVector(province.Center) - new Vector2(size.X / 2, -14),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", 10);
        label.AddThemeColorOverride("font_color", Colors.White);
        label.AddThemeColorOverride("font_outline_color", Border);
        label.AddThemeConstantOverride("outline_size", 4);
        return label;
    }

    private static Vector2[] Outline(ProvinceGeography province) => [.. province.Outline.Select(ToVector)];

    private static Color TerrainColor(TerrainType terrain) => terrain switch
    {
        TerrainType.Grassland => new Color("#8C9468"),
        TerrainType.Forest => new Color("#5F7A5A"),
        TerrainType.Desert => new Color("#B3A37A"),
        TerrainType.Wetland => new Color("#5E8080"),
        TerrainType.Tundra => new Color("#A9B3BC"),
        TerrainType.Highland => new Color("#84766A"),
        _ => throw new System.ArgumentOutOfRangeException(nameof(terrain), terrain, null),
    };
}
