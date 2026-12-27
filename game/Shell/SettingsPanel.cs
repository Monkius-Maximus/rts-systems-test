using System;
using System.Linq;
using Godot;

namespace Lgp.Game.Shell;

/// <summary>Som e tela. Cada mudança vale na hora; o arquivo é gravado ao fechar.</summary>
public partial class SettingsPanel(App app, Action closed) : PanelContainer
{
    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public SettingsPanel()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(560, 0);
        GameSettings settings = app.Settings;
        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 14);
        AddChild(column);

        column.AddChild(Widgets.Text("Configurações", Widgets.Accent, 28));
        column.AddChild(VolumeRow("Volume geral", settings.MasterVolume, volume => settings.MasterVolume = volume));
        column.AddChild(VolumeRow("Efeitos sonoros", settings.SfxVolume, volume => settings.SfxVolume = volume));

        OptionButton resolution = new() { FocusMode = FocusModeEnum.None, Disabled = settings.Fullscreen };
        foreach (Vector2I size in GameSettings.Resolutions)
        {
            resolution.AddItem($"{size.X} × {size.Y}");
        }

        resolution.Selected = GameSettings.Resolutions.ToList().IndexOf(settings.Resolution);
        resolution.ItemSelected += index =>
        {
            settings.Resolution = GameSettings.Resolutions[(int)index];
            settings.ApplyVideo(GetWindow());
        };
        column.AddChild(Widgets.Row(Widgets.Text("Resolução da janela"), resolution));

        CheckButton fullscreen = new() { ButtonPressed = settings.Fullscreen, FocusMode = FocusModeEnum.None };
        fullscreen.Toggled += enabled =>
        {
            settings.Fullscreen = enabled;
            resolution.Disabled = enabled;
            settings.ApplyVideo(GetWindow());
        };
        column.AddChild(Widgets.Row(Widgets.Text("Tela cheia"), fullscreen));
        column.AddChild(Widgets.Button("Voltar", Close));
    }

    private HBoxContainer VolumeRow(string name, int value, Action<int> changed)
    {
        Label number = Widgets.Text($"{value}");
        number.CustomMinimumSize = new Vector2(44, 0);
        HSlider slider = new()
        {
            MinValue = 0,
            MaxValue = 100,
            Step = 5,
            Value = value,
            CustomMinimumSize = new Vector2(220, 28),
            FocusMode = FocusModeEnum.None,
        };
        slider.ValueChanged += volume =>
        {
            number.Text = $"{(int)volume}";
            changed((int)volume);
            app.Settings.ApplyAudio();
            app.Sounds.Play(Sound.Click);
        };
        return Widgets.Row(Widgets.Text(name), slider, number);
    }

    private void Close()
    {
        try
        {
            app.Settings.Save();
        }
        catch (SettingsException error)
        {
            app.ShowError(error.Message);
        }

        closed();
    }
}
