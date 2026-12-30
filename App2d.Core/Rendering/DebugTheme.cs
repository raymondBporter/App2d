namespace App2d.Core.Rendering;

/// <summary>Shared world diagnostics and screen labels. Colors use straight alpha; edit and rebuild to change the palette.</summary>
public static class DebugTheme
{
    public static readonly Color4b Background = new(24, 27, 36);
    public static readonly Color4b LabelBackground = new(20, 28, 43, 220);
    public static readonly Color4b LabelText = Color4b.White;

    public static readonly Color4b GridAxis = new(255, 255, 255, 85);
    public static readonly Color4b GridMajor = new(255, 255, 255, 35);
    public static readonly Color4b GridMinor = new(255, 255, 255, 18);
    public static readonly Color4b ColliderFill = new(70, 245, 190, 55);
    public static readonly Color4b ColliderOutline = new(70, 245, 190, 235);
    public static readonly Color4b SensorFill = new(255, 205, 80, 45);
    public static readonly Color4b SensorOutline = new(255, 205, 80, 220);
    public static readonly Color4b SkeletonBone = new(80, 220, 255);
    public static readonly Color4b SkeletonJoint = new(255, 215, 100);
}
