using System;
using Godot;

namespace Lgp.Game.Shell;

/// <summary>Peças de interface repetidas em todas as telas.</summary>
public static class Widgets
{
    public static readonly Color Ink = new("#EDE6D6");
    public static readonly Color MutedInk = new("#A9A294");
    public static readonly Color Accent = new("#E3B857");
    private static readonly Color PanelColor = new("#1B2027F2");
    private static readonly Color ButtonColor = new("#343C47");

    /// <summary>O tema do jogo, até existir arte de interface.</summary>
    public static Theme CreateTheme()
    {
        Theme theme = new() { DefaultFontSize = 18 };
        theme.SetColor("font_color", "Label", Ink);
        theme.SetColor("font_color", "Button", Ink);
        theme.SetColor("font_disabled_color", "Button", new Color(MutedInk, 0.55f));
        theme.SetStylebox("panel", "PanelContainer", Box(PanelColor, 14));
        theme.SetStylebox("normal", "Button", Box(ButtonColor, 6));
        theme.SetStylebox("hover", "Button", Box(ButtonColor.Lightened(0.15f), 6));
        theme.SetStylebox("pressed", "Button", Box(ButtonColor.Darkened(0.25f), 6));
        theme.SetStylebox("disabled", "Button", Box(new Color(ButtonColor, 0.4f), 6));
        theme.SetConstant("separation", "VBoxContainer", 6);
        theme.SetConstant("separation", "HBoxContainer", 6);
        return theme;
    }

    public static Label Text(string text = "", Color? color = null, int? size = null, bool wrap = false)
    {
        Label label = new() { Text = text, VerticalAlignment = VerticalAlignment.Center };
        if (color is Color value)
        {
            label.AddThemeColorOverride("font_color", value);
        }

        if (size is int fontSize)
        {
            label.AddThemeFontSizeOverride("font_size", fontSize);
        }

        if (wrap)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }

        return label;
    }

    public static Label Heading(string text) => Text(text, Accent, 20);

    public static Button Button(string text, Action pressed, string tooltip = "")
    {
        // Sem foco: a barra de espaço é a pausa, e não pode apertar o último botão clicado.
        Button button = new() { Text = text, TooltipText = tooltip, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += pressed;
        return button;
    }

    /// <summary>Um texto que ocupa o espaço livre, seguido de controles à direita.</summary>
    public static HBoxContainer Row(Label label, params Control[] controls)
    {
        HBoxContainer row = new();
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(label);
        foreach (Control control in controls)
        {
            row.AddChild(control);
        }

        return row;
    }

    /// <summary>Um painel no meio da tela, sobre um fundo escurecido que segura os cliques.</summary>
    public static Control Modal(Control content, int width)
    {
        ColorRect shade = new() { Color = new Color(0, 0, 0, 0.55f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        CenterContainer center = new();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(width, 0) };
        panel.AddChild(content);
        center.AddChild(panel);
        shade.AddChild(center);
        return shade;
    }

    private static StyleBoxFlat Box(Color color, int margin)
    {
        StyleBoxFlat box = new() { BgColor = color };
        box.SetCornerRadiusAll(5);
        box.SetContentMarginAll(margin);
        return box;
    }
}
