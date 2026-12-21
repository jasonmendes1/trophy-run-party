using Sandbox.UI;
using System;

namespace Sandbox;

public sealed class VolumeSlider : Panel
{
    internal CoveAudio.Channel Channel { get; set; }

    internal void UpdateLevel(float screenX)
    {
        var rect = Box.Rect;
        if (rect.Width > 0 && Channel != null)
            Channel.Percent = (int)MathF.Round(100f * (screenX - rect.Left) / rect.Width);
    }

    protected override void OnMouseDown(MousePanelEvent e)
    {
        SetMouseCapture(true);
        UpdateLevel(Mouse.Position.x);
        e.StopPropagation();
    }

    protected override void OnMouseMove(MousePanelEvent e)
    {
        if (HasMouseCapture) UpdateLevel(Mouse.Position.x);
    }

    protected override void OnMouseUp(MousePanelEvent e)
    {
        if (!HasMouseCapture) return;
        UpdateLevel(Mouse.Position.x);
        SetMouseCapture(false);
        e.StopPropagation();
    }
}
