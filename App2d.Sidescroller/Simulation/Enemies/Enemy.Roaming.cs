using App2d.Simulation.Level;

namespace App2d.Simulation.Enemies;

public sealed partial class Enemy
{
    private readonly float _homeX;
    private float _rest, _travel;
    private bool _provoked;
    private int _walks;
    private RoamingMotion _motion;

    // Stay close to the placement. No target position or attack action is used until the first hit.
    private void Roam(float dt, EnemyControl control)
    {
        var grounded = _followingSlope || GroundSupport.Velocity(_physics.LastContacts, Body, _canStandOn) is not null;
        if (_travel <= 0)
        {
            Body.LinearVelocity = new(0, Body.LinearVelocity.Y);
            FollowSlope(dt);
            if (!grounded || (_rest -= dt) > 0) return;

            _facing = Body.Position.X > _homeX ? -1 : 1;
            if (!CanAdvance(dt, _facing)) _facing = -_facing;
            _rest = 1.1f;
            if (!CanAdvance(dt, _facing) || MathF.Abs(Body.Position.X - _homeX) > 2 * Scale &&
                (Body.Position.X - _homeX) * _facing > 0) return;

            _motion = control.Roaming;
            if (_motion == RoamingMotion.OccasionalHop)
                _motion = ++_walks % 3 == 0 ? RoamingMotion.Hop : RoamingMotion.Walk;
            _travel = _motion switch
            {
                RoamingMotion.Flit => 1.25f,
                RoamingMotion.Hop => 2 * MathF.Sqrt(2 * .94f * Scale / -_physics.Gravity.Y),
                _ => 1.5f,
            };
            if (_motion == RoamingMotion.Hop)
                Body.LinearVelocity = new(0, -.5f * _physics.Gravity.Y * _travel);
        }

        var vx = _facing * control.WalkSpeed * Scale;
        switch (_motion)
        {
            case RoamingMotion.Flit:
                // A quick rise, two wing-assisted dips, then let gravity finish the landing.
                _followingSlope = false;
                Body.GravityScale = 0;
                var phase = (1 - _travel / 1.25f) * MathF.PI;
                Body.LinearVelocity = new(vx, (3.6f * MathF.Cos(phase) + 1.3f * MathF.Sin(phase * 6)) * Scale);
                break;
            case RoamingMotion.Hop:
                _followingSlope = false;
                Body.GravityScale = 1;
                Body.LinearVelocity = new(vx, Body.LinearVelocity.Y);
                break;
            default:
                if (!CanAdvance(dt, _facing))
                {
                    vx = 0;
                    _travel = 0;
                }
                Body.LinearVelocity = new(vx, Body.LinearVelocity.Y);
                FollowSlope(dt);
                break;
        }
        _travel -= dt;
    }
}
