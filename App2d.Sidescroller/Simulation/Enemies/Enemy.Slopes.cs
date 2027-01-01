using App2d.Animation;
using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Snakes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Physics.Queries;
using App2d.Simulation.Level;

namespace App2d.Simulation.Enemies;

public sealed partial class Enemy
{
    private readonly RaycastHit2D<RigidBody2D>[] _slopeHits = new RaycastHit2D<RigidBody2D>[8];
    private float _snakeHeadPitch;

    /// <summary>
    /// Guides a grounded enemy's body along sloped tiles (matching <c>PlayerLocomotion.FollowSlope</c>), preventing
    /// stationary enemies from sliding downhill and keeping walking enemies smoothly attached to ascents and descents.
    /// </summary>
    private void FollowSlope(float dt)
    {
        var grounded = _followingSlope || GroundSupport.Velocity(_physics.LastContacts, Body, _canStandOn) is not null;
        _followingSlope = false;
        Body.GravityScale = 1f;
        if (!grounded || dt <= 0f || Body.LinearVelocity.Y > 1f)
        {
            return;
        }

        var feet = Body.WorldBounds;
        var dx = Body.LinearVelocity.X * dt;
        var next = feet.TranslatedBy(new(dx, 0f));
        var reach = MathF.Abs(dx) * 1.15f + 8f;
        var query = Rect2f.Create(
            new(Math.Min(feet.Left, next.Left), feet.Bottom - reach),
            new(Math.Max(feet.Right, next.Right), feet.Bottom + reach));
        _collision.QueryBounds(query, _queryColliders, _worldLayer, includeSensors: false, excluded: Body.Collider);

        var floor = float.NegativeInfinity;
        var end = float.NegativeInfinity;
        foreach (var collider in _queryColliders)
        {
            if (collider.UserData is not RigidBody2D other || !CanStandOn(other) ||
                _platformRules.Surface(other).Slope is not { } slope)
            {
                continue;
            }

            var bounds = other.WorldBounds;
            var height = slope.FloorY(bounds, next);
            if (MathF.Abs(height - feet.Bottom) > reach)
            {
                continue;
            }

            if (next.Left < bounds.Right && next.Right > bounds.Left)
            {
                floor = Math.Max(floor, height);
            }
            else
            {
                end = Math.Max(end, height);
            }
        }

        if (!float.IsFinite(floor)) floor = end;
        if (!float.IsFinite(floor)) return;

        _followingSlope = true;
        Body.GravityScale = 0f;
        Body.LinearVelocity = new(Body.LinearVelocity.X, (floor - feet.Bottom) / dt);
    }

    private bool CanAdvanceOnSlope(float aheadX, Rect2f bounds)
    {
        var probeUp = 1.25f * Scale;
        var probeDown = _movement.Width * Scale * 1.2f + 24f;
        if (!TryProbeGround(Body.Position.X, bounds.Min.Y, probeUp, probeDown, out var here))
        {
            return false;
        }

        if (!TryProbeGround(aheadX, here.Point.Y, probeUp, probeDown, out var ahead))
        {
            return false;
        }

        var hereIsSlope = _platformRules.Surface(here.Item).Slope is not null;
        var aheadIsSlope = _platformRules.Surface(ahead.Item).Slope is not null;
        if (!hereIsSlope && !aheadIsSlope)
        {
            return false;
        }

        var dx = MathF.Abs(aheadX - Body.Position.X);
        var dy = MathF.Abs(ahead.Point.Y - here.Point.Y);
        if (dy > dx * 1.15f + 8f)
        {
            return false;
        }

        // Verify there is no solid wall sticking up right above the slope at the leading edge.
        return _collision.Overlap(GroundProbe, Similarity2D.FromTranslation(new(aheadX, ahead.Point.Y + 12f)),
            _overlaps, _worldLayer, includeSensors: false) == 0;
    }

    /// <summary>
    /// Drapes each segment of <see cref="SnakeSkeleton"/> along the actual terrain contour underneath it, preserving bone
    /// lengths across slopes, hill crests, and valleys while keeping raised strike coils and head aim natural.
    /// </summary>
    private void ConformSnakeSpine(float dt)
    {
        if (!ReferenceEquals(Character.Skeleton, SnakeSkeleton.Skeleton))
        {
            return;
        }

        // Segment 9 is the last ground-planted segment during SnakeClips.Bite and sits cleanly inside the body footprint.
        const int anchor = 9;
        const int count = SnakeSkeleton.Segments + 1; // spine-0..spine-17 + Head (18)

        var pose = Pose;
        var world = pose.World;
        var anchorWorldX = pose.Place(world[anchor].Translation).X * Scale;
        var rootY = Root.Y;
        var anchorProbeUp = 1.25f * Scale;
        var anchorProbeDown = 2.4f * Scale;
        if (!TryProbeGround(anchorWorldX, rootY, anchorProbeUp, anchorProbeDown, out var anchorHit) &&
            !TryProbeGround(Body.Position.X, rootY, anchorProbeUp, anchorProbeDown, out anchorHit))
        {
            return;
        }

        Span<Vector2f> worldPos = stackalloc Vector2f[count];
        Span<float> groundAt = stackalloc float[count];
        Span<float> slopeCos = stackalloc float[count];

        groundAt[anchor] = anchorHit.Point.Y;
        slopeCos[anchor] = Math.Clamp(anchorHit.Normal.Y, 0.707f, 1f);
        worldPos[anchor] = PlaceSegment(anchorWorldX, groundAt[anchor], slopeCos[anchor], world[anchor].Translation.Y, anchor);

        // March tail-ward from the anchor, preserving segment length along the terrain surface.
        for (var i = anchor - 1; i >= 0; i--)
        {
            var prev = i + 1;
            var clipStep = world[i].Translation - world[prev].Translation;
            MarchAlongTerrain(i, prev, clipStep, world[i].Translation.Y, worldPos, groundAt, slopeCos);
        }

        // March head-ward from the anchor. During a bite coil/strike, segments 10..18 rise off the ground and aim along the slope.
        var biting = _animator.Action?.Name == CharacterAnimator.Attack;
        if (biting)
        {
            var tailDx = MathF.Abs(worldPos[anchor].X - worldPos[anchor - 3].X);
            var baseSlope = tailDx > 1e-3f
                ? Math.Clamp(MathF.Atan2(groundAt[anchor] - groundAt[anchor - 3], tailDx), -MathF.PI / 4f, MathF.PI / 4f)
                : 0f;
            var strikePitch = baseSlope * 0.55f;
            var cosPitch = MathF.Cos(strikePitch);
            var sinPitch = MathF.Sin(strikePitch);

            for (var i = anchor + 1; i < count; i++)
            {
                var prev = i - 1;
                var clipStep = world[i].Translation - world[prev].Translation;
                // Rotate the strike/coil offset softly toward the slope direction so uphill/downhill bites track the hill.
                var rotated = new Vector2f(
                    clipStep.X * cosPitch - clipStep.Y * sinPitch,
                    clipStep.X * sinPitch + clipStep.Y * cosPitch);
                var pos = worldPos[prev] + new Vector2f(_facing * rotated.X, rotated.Y) * Scale;

                // Keep the striking neck and head from dipping below an uphill slope.
                var r = SnakeSkeleton.Radius(Math.Min(i, SnakeSkeleton.Segments - 1));
                if (TryProbeGround(pos.X, groundAt[prev], 1.2f * Scale, 1.2f * Scale, out var hit) &&
                    MathF.Abs(hit.Point.Y - groundAt[prev]) <= MathF.Abs(pos.X - worldPos[prev].X) * 1.25f + 12f)
                {
                    groundAt[i] = hit.Point.Y;
                    slopeCos[i] = Math.Clamp(hit.Normal.Y, 0.707f, 1f);
                    var minY = hit.Point.Y + r / slopeCos[i] * Scale;
                    if (pos.Y < minY) pos = new(pos.X, minY);
                }
                else
                {
                    groundAt[i] = groundAt[prev];
                    slopeCos[i] = slopeCos[prev];
                }

                worldPos[i] = pos;
            }
        }
        else
        {
            for (var i = anchor + 1; i < count; i++)
            {
                var prev = i - 1;
                var clipStep = world[i].Translation - world[prev].Translation;
                MarchAlongTerrain(i, prev, clipStep, world[i].Translation.Y, worldPos, groundAt, slopeCos);
            }
        }

        // Aim the head naturally with the local slope under the front body.
        var frontDx = MathF.Abs(worldPos[16].X - worldPos[12].X);
        var targetHeadPitch = frontDx > 1e-3f
            ? Math.Clamp(MathF.Atan2(groundAt[16] - groundAt[12], frontDx), -MathF.PI / 4f, MathF.PI / 4f) * (biting ? 0.55f : 0.65f)
            : 0f;
        _snakeHeadPitch = dt > 0f
            ? _snakeHeadPitch + (targetHeadPitch - _snakeHeadPitch) * (1f - MathF.Exp(-14f * dt))
            : targetHeadPitch;

        Span<Vector2f> localPos = stackalloc Vector2f[count];
        for (var i = 0; i < count; i++)
        {
            localPos[i] = pose.ToLocal(worldPos[i] / Scale);
        }

        var state = new SnakeSpineState(localPos, _snakeHeadPitch);
        pose.Adjust(ref state, static (ref SnakeSpineState s, scoped Span<RigidTransform2D> local, scoped Span<LimbGoal2D> _) =>
        {
            local[0] = new(s.LocalPositions[0], 0f);
            for (var i = 1; i < SnakeSkeleton.Segments; i++)
            {
                local[i] = new(s.LocalPositions[i] - s.LocalPositions[i - 1], 0f);
            }

            var head = (int)SnakeSkeleton.Head;
            local[head] = new(s.LocalPositions[head] - s.LocalPositions[head - 1], local[head].Rotation + s.HeadPitch);
        });
    }

    private void MarchAlongTerrain(
        int i,
        int prev,
        Vector2f clipStep,
        float clipY,
        Span<Vector2f> worldPos,
        Span<float> groundAt,
        Span<float> slopeCos)
    {
        var desiredLength = clipStep.Length() * Scale;
        var stepX = _facing * clipStep.X * slopeCos[prev] * Scale;
        var x = worldPos[prev].X + stepX;
        var probe = 0.85f * Scale;

        if (TryProbeGround(x, groundAt[prev], probe, probe, out var hit) &&
            MathF.Abs(hit.Point.Y - groundAt[prev]) <= MathF.Abs(stepX) * 1.25f + 8f)
        {
            var dy = hit.Point.Y - groundAt[prev];
            var actualLength = MathF.Sqrt(stepX * stepX + dy * dy);
            // Re-project once across slope corners so segment spacing stays uniform without stretching.
            if (actualLength > 1e-3f && MathF.Abs(actualLength - desiredLength) > 0.75f && desiredLength > 1e-3f)
            {
                stepX *= desiredLength / actualLength;
                x = worldPos[prev].X + stepX;
                if (TryProbeGround(x, groundAt[prev], probe, probe, out var refined) &&
                    MathF.Abs(refined.Point.Y - groundAt[prev]) <= MathF.Abs(stepX) * 1.25f + 8f)
                {
                    hit = refined;
                }
            }

            groundAt[i] = hit.Point.Y;
            slopeCos[i] = Math.Clamp(hit.Normal.Y, 0.707f, 1f);
        }
        else
        {
            groundAt[i] = groundAt[prev];
            slopeCos[i] = 1f;
        }

        worldPos[i] = PlaceSegment(x, groundAt[i], slopeCos[i], clipY, i);
    }

    private static Vector2f PlaceSegment(float worldX, float groundY, float cosSlope, float clipY, int index)
    {
        var r = SnakeSkeleton.Radius(Math.Min(index, SnakeSkeleton.Segments - 1));
        var bellyOffset = MathF.Min(clipY, r) / cosSlope + MathF.Max(0f, clipY - r);
        return new(worldX, groundY + bellyOffset * Scale);
    }

    private bool TryProbeGround(float worldX, float referenceY, float probeUp, float probeDown, out RaycastHit2D<RigidBody2D> hit)
    {
        var ray = Ray2D.Create(new(worldX, referenceY + probeUp), -Vector2f.UnitY);
        var count = _physics.RaycastAll(ray, probeUp + probeDown, _slopeHits, _worldLayer, includeSensors: false);
        for (var i = 0; i < count; i++)
        {
            var candidate = _slopeHits[i];
            var other = candidate.Item;
            if (ReferenceEquals(other, Body) || other.IsSensor || other.MotionType == BodyMotionType2D.Dynamic)
            {
                continue;
            }

            if (candidate.Normal.Y < GroundSupport.MinimumNormalY)
            {
                continue;
            }

            if (_platformRules.Surface(other).OneWaySurfaceNormal is not null && candidate.Point.Y > referenceY + 6f)
            {
                continue;
            }

            hit = candidate;
            return true;
        }

        hit = default;
        return false;
    }

    private readonly ref struct SnakeSpineState(ReadOnlySpan<Vector2f> localPositions, float headPitch)
    {
        public readonly ReadOnlySpan<Vector2f> LocalPositions = localPositions;
        public readonly float HeadPitch = headPitch;
    }
}
