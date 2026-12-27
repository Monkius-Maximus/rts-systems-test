using Godot;
using Lgp.Core.Content;

namespace Lgp.Game.Match;

/// <summary>Câmera: WASD ou setas movem, a roda dá zoom no cursor, o botão do meio arrasta.</summary>
public partial class CameraController(GameContent content, int startProvince) : Camera2D
{
    private const float PanSpeed = 700;
    private const float ZoomStep = 1.15f;
    private const float MinZoom = 0.7f;
    private const float MaxZoom = 3.5f;

    /// <summary>Exigido pelo Godot; o jogo sempre usa o outro construtor.</summary>
    public CameraController()
        : this(null!, 0)
    {
    }

    public override void _Ready()
    {
        Zoom = new Vector2(1.5f, 1.5f);
        Position = MapView.ToVector(content.Geography(startProvince).Center);
        MakeCurrent();
    }

    public override void _Process(double delta)
    {
        Vector2 direction = Input.GetVector(
            InputActions.CameraLeft, InputActions.CameraRight, InputActions.CameraUp, InputActions.CameraDown);
        if (direction != Vector2.Zero)
        {
            MoveTo(Position + (direction * PanSpeed * (float)delta / Zoom.X));
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }:
                ZoomBy(ZoomStep);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }:
                ZoomBy(1 / ZoomStep);
                break;
            case InputEventMouseMotion motion when motion.ButtonMask.HasFlag(MouseButtonMask.Middle):
                MoveTo(Position - (motion.Relative / Zoom.X));
                break;
        }
    }

    /// <summary>O ponto do mapa sob o cursor continua sob o cursor.</summary>
    private void ZoomBy(float factor)
    {
        Vector2 cursor = GetGlobalMousePosition();
        float zoom = Mathf.Clamp(Zoom.X * factor, MinZoom, MaxZoom);
        MoveTo(cursor + ((Position - cursor) * Zoom.X / zoom));
        Zoom = new Vector2(zoom, zoom);
    }

    private void MoveTo(Vector2 position) =>
        Position = position.Clamp(Vector2.Zero, new Vector2(content.Map.Width, content.Map.Height));
}
