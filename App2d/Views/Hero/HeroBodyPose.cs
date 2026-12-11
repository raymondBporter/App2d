using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Kinematics;

namespace App2d.Views.Hero;

/// <summary>Samples the live skeleton, including foot planting and transitions, for a selected hero frame.</summary>
internal sealed class HeroBodyPose(Skeleton2D skeleton)
{
    private readonly PlantedLimbs _planted = new();
    private readonly PoseTransition _transition = new(skeleton);
    private string _key = "";
    private SkeletonClip2D? _overlay;
    private SkeletonClip2D? _stance;
    private double _lastTime = double.NaN;

    public CharacterPose Pose { get; } = CharacterPose.Rest(skeleton);
    public HeroFrame Frame { get; private set; }

    public void ShiftGround(Vector2f distance) => _planted.Shift(distance);

    public void Clear()
    {
        _planted.Clear();
        _transition.Clear();
        _key = "";
        _overlay = null;
        _stance = null;
        _lastTime = double.NaN;
    }

    public void Sample(HeroFrame frame, Vector2f feet, float facing, double time, bool blend = true, PoseOverlay? stance = null)
    {
        var changed = frame.Key != _key;
        if (blend)
        {
            if (_key.Length != 0 && (changed || frame.Overlay?.Clip != _overlay || stance?.Clip != _stance))
                _transition.Begin(frame.PropClip.Duration <= .3f ? .04f : .085f);
            var elapsed = double.IsNaN(_lastTime) ? 0f : (float)Math.Max(0, time - _lastTime);
            _lastTime = double.IsNaN(_lastTime) ? time : Math.Max(_lastTime, time);
            _transition.Advance(elapsed);
        }
        if (changed) _planted.Clear();
        _key = frame.Key;
        _overlay = frame.Overlay?.Clip;
        _stance = stance?.Clip;
        Frame = frame;
        _planted.Sample(Pose, frame.Clip, Math.Max(0, frame.Seconds), frame.Repeat, feet, facing < 0 ? -1 : 1,
            frame.Overlay, hold: frame.Planted, transition: blend ? _transition : null, secondOverlay: stance);
    }
}
