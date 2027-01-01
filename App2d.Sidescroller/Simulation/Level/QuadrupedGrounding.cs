using App2d.Animation;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Simulation.Level;

/// <summary>Fits the shared four-legged rig to the ground. The owner still controls motion, gait and actions.</summary>
internal sealed class QuadrupedGrounding
{
    /// <summary>Maximum slope pitch (45°, matching a 1:1 tile slope).</summary>
    private const float MaxPitch = MathF.PI / 4f;
    private const float PitchSmoothRate = 18f;
    private const float GroundOffsetSmoothRate = 24f;
    private const float PostureSmoothRate = 10f;
    private const float AirPitchSmoothRate = 6f;
    private const float GroundProbeUpUnits = 1.25f;
    private const float GroundProbeDownUnits = 1.6f;
    private const float MaxFootConformUnits = 0.35f;

    private readonly CharacterAnimator _animator;
    private readonly TerrainSampler _terrain;
    private readonly float _scale;
    private readonly float _hindLocalX;
    private readonly float _frontLocalX;
    private readonly float _originChordT;
    private readonly bool _isQuadruped;
    private bool _hasGroundPitch;
    private float _pitch;
    private float _postureSlope;
    private float _groundOffsetY;

    public float Pitch => _pitch;
    public float Uphill => Math.Clamp(_postureSlope / MaxPitch, 0f, 1f);
    public float Downhill => Math.Clamp(-_postureSlope / MaxPitch, 0f, 1f);

    public QuadrupedGrounding(CharacterAnimator animator, TerrainSampler terrain, float scale)
    {
        _animator = animator;
        _terrain = terrain;
        _scale = scale;
        var skeleton = animator.Character.Skeleton;
        _isQuadruped = Supports(skeleton);
        if (_isQuadruped)
        {
            _hindLocalX = (skeleton.RestWorld[(int)QuadrupedSkeleton.FarHindFoot].Translation.X +
                skeleton.RestWorld[(int)QuadrupedSkeleton.NearHindFoot].Translation.X) * 0.5f;
            _frontLocalX = (skeleton.RestWorld[(int)QuadrupedSkeleton.FarFrontFoot].Translation.X +
                skeleton.RestWorld[(int)QuadrupedSkeleton.NearFrontFoot].Translation.X) * 0.5f;
            _originChordT = -_hindLocalX / (_frontLocalX - _hindLocalX);
        }
        else
        {
            _hindLocalX = -0.5f;
            _frontLocalX = 0.5f;
            _originChordT = 0.5f;
        }
    }

    // The limb order and the body, head and tail indices belong to QuadrupedSkeleton.
    // Grafted rigs (e.g. centaurs) can have remapped joints and must not be adjusted by index.
    public static bool Supports(Skeleton2D skeleton) =>
        skeleton.Limbs.Length == 4 &&
        skeleton.Limbs[0].End == QuadrupedSkeleton.FarHindFoot &&
        skeleton.Limbs[1].End == QuadrupedSkeleton.FarFrontFoot &&
        skeleton.Limbs[2].End == QuadrupedSkeleton.NearHindFoot &&
        skeleton.Limbs[3].End == QuadrupedSkeleton.NearFrontFoot;

    public void Reset()
    {
        _hasGroundPitch = false;
        _pitch = _postureSlope = _groundOffsetY = 0f;
    }

    public Vector2f Orient(float dt, int facing, Vector2f feet, bool supported, float terrainY, float terrainPitch, float velocityY)
    {
        UpdateOrientation(dt, facing, feet, supported, terrainY, terrainPitch, velocityY);
        return new(feet.X, feet.Y + _groundOffsetY);
    }

    private void UpdateOrientation(float dt, int facing, Vector2f feet, bool supported, float terrainY, float terrainPitch, float velocityY)
    {
        if (supported)
        {
            var desiredOffsetY = terrainY - feet.Y;
            var desiredPostureSlope = terrainPitch * facing;
            if (!_hasGroundPitch || dt <= 0f)
            {
                _pitch = terrainPitch;
                _groundOffsetY = desiredOffsetY;
                _postureSlope = desiredPostureSlope;
                _hasGroundPitch = true;
                return;
            }

            _pitch += Angles.WrapSigned(terrainPitch - _pitch) * (1f - MathF.Exp(-PitchSmoothRate * dt));
            _groundOffsetY += (desiredOffsetY - _groundOffsetY) * (1f - MathF.Exp(-GroundOffsetSmoothRate * dt));
            _postureSlope += (_pitch * facing - _postureSlope) * (1f - MathF.Exp(-PostureSmoothRate * dt));
            return;
        }

        // Gentle pitch following the jump/fall arc in midair.
        var airPitch = Math.Clamp(velocityY / 900f, -0.22f, 0.28f) * facing;
        if (dt <= 0f)
        {
            _pitch = airPitch;
            _groundOffsetY = 0f;
            _postureSlope = 0f;
            return;
        }

        _pitch += Angles.WrapSigned(airPitch - _pitch) * (1f - MathF.Exp(-AirPitchSmoothRate * dt));
        _groundOffsetY *= MathF.Exp(-14f * dt);
        _postureSlope *= MathF.Exp(-8f * dt);
    }

    public void ApplyPosture(bool supported, Vector2f feet, float centerTerrainY, float moving)
    {
        if (!_isQuadruped || (MathF.Abs(_postureSlope) <= 1e-4f && MathF.Abs(_pitch) <= 1e-4f && MathF.Abs(_groundOffsetY) <= .01f)) return;
        var clip = _animator.Character.Clip(_animator.Role);
        var phase = clip is { Duration: > 1e-4f } ? (float)(_animator.RoleTime / clip.Duration % 1.0) : 0f;
        var state = new SlopePostureState(this, supported, feet.X, centerTerrainY, _postureSlope, Uphill, Downhill, Math.Clamp(moving, 0f, 1f), phase);
        _animator.Pose.Adjust(ref state, static (ref SlopePostureState s, scoped Span<RigidTransform2D> local, scoped Span<LimbGoal2D> goals) =>
        {
            var grounding = s.Grounding;
            var skeleton = grounding._animator.Character.Skeleton;
            var pose = grounding._animator.Pose;

            var cycleWave = MathF.Sin(s.Phase * MathF.PI * 4f);
            var cycleCos = MathF.Cos(s.Phase * MathF.PI * 4f);

            // 1. Torso: lean forward and heave uphill; sit back and settle slightly onto haunches downhill.
            var size = skeleton.TravelScale;
            var body = local[(int)QuadrupedSkeleton.Body];
            var bodyMove = new Vector2f(
                0.04f * s.Uphill - 0.05f * s.Downhill,
                -0.03f * s.Uphill - 0.045f * s.Downhill + 0.024f * s.Uphill * s.Moving * cycleWave);
            var bodyTurn = 0.045f * s.Uphill * s.Moving * cycleCos + 0.05f * s.Downhill;
            local[(int)QuadrupedSkeleton.Body] = new(body.Translation + bodyMove * size, body.Rotation + bodyTurn);

            // 2. Head & neck: tuck slightly inward so the neck seam stays hidden while counter-rotating naturally.
            var head = local[(int)QuadrupedSkeleton.Head];
            var headMove = new Vector2f(
                -0.045f * s.Uphill - 0.04f * s.Downhill,
                -0.015f * s.Uphill + 0.03f * s.Downhill);
            var headTurn = s.SignedSlope >= 0f
                ? -0.36f * s.SignedSlope - 0.08f * s.Uphill * s.Moving - 0.07f * s.Uphill * s.Moving * cycleWave
                : -0.58f * s.SignedSlope + 0.06f * s.Downhill * s.Moving;
            local[(int)QuadrupedSkeleton.Head] = new(head.Translation + headMove * size, head.Rotation + headTurn);

            // 3. Lift long tails clear of the uphill ground behind an animal descending the ramp.
            var tail = local[(int)QuadrupedSkeleton.Tail];
            var tailTurn = -0.45f * MathF.Max(0f, s.SignedSlope) - 0.12f * s.Downhill - 0.06f * s.Uphill * s.Moving * cycleWave;
            local[(int)QuadrupedSkeleton.Tail] = tail with { Rotation = tail.Rotation + tailTurn };

            // 4. Per-foot slope gait adjustments and individual terrain ground contact.
            for (var i = 0; i < goals.Length; i++)
            {
                var limb = skeleton.Limbs[i];
                var restY = skeleton.RestWorld[(int)limb.End].Translation.Y;
                var target = goals[i].Target.Translation;
                // Pitch changes at a crest can put a held foot above its rest point in local space.
                // Only a swinging foot should add lift on top of the measured ground.
                var clipLift = grounding._animator.IsPlanted((LimbId)i) ? 0f : MathF.Max(0f, target.Y - restY);
                var swingFactor = Math.Clamp(clipLift / (0.12f * size), 0f, 1f);
                var isFront = i == (int)QuadrupedSkeleton.FarFront || i == (int)QuadrupedSkeleton.NearFront;

                float adjustX;
                float adjustLift;
                if (isFront)
                {
                    // Uphill: reach up-slope with higher knee action. Downhill: reach forward to brake with lower steps.
                    adjustX = 0.03f * s.Uphill + 0.05f * s.Downhill;
                    adjustLift = 0.13f * s.Uphill * swingFactor - 0.04f * s.Downhill * swingFactor;
                }
                else
                {
                    // Uphill: push cleanly from athletic hind legs. Downhill: tuck hindquarters underneath to brake.
                    adjustX = 0.02f * s.Uphill + 0.08f * s.Downhill;
                    adjustLift = 0.04f * s.Uphill * swingFactor;
                }

                var newX = target.X + adjustX * size;
                var finalLift = MathF.Max(0f, clipLift + adjustLift * size);
                var newY = restY + finalLift;

                if (s.ConformToTerrain)
                {
                    var soleWorld = pose.Place(new Vector2f(newX, 0f)) * grounding._scale;
                    if (grounding.TryProbeFootGround(soleWorld.X, soleWorld.Y, s.CenterX, s.CenterTerrainY, out var footTerrainY))
                    {
                        var groundLocal = pose.ToLocal(new Vector2f(soleWorld.X, footTerrainY) / grounding._scale);
                        var clampedY = Math.Clamp(groundLocal.Y, -MaxFootConformUnits, MaxFootConformUnits);
                        var scale = MathF.Abs(groundLocal.Y) > 1e-5f ? clampedY / groundLocal.Y : 1f;
                        newX = float.Lerp(newX, groundLocal.X, scale);
                        newY = clampedY + restY + finalLift;
                    }
                }

                goals[i] = goals[i] with { Target = goals[i].Target with { Translation = new(newX, newY) } };
            }
        });
    }

    private readonly struct SlopePostureState(
        QuadrupedGrounding grounding, bool conformToTerrain, float centerX, float centerTerrainY,
        float signedSlope, float uphill, float downhill, float moving, float phase)
    {
        public readonly QuadrupedGrounding Grounding = grounding;
        public readonly bool ConformToTerrain = conformToTerrain;
        public readonly float CenterX = centerX;
        public readonly float CenterTerrainY = centerTerrainY;
        public readonly float SignedSlope = signedSlope;
        public readonly float Uphill = uphill;
        public readonly float Downhill = downhill;
        public readonly float Moving = moving;
        public readonly float Phase = phase;
    }

    public bool SampleTerrain(Vector2f feet, int facing, out float groundY, out float slopeAngle, out Vector2f supportVelocity)
    {
        var cos = MathF.Cos(_pitch);
        var centerX = feet.X;
        var hindX = feet.X + facing * _hindLocalX * cos * _scale;
        var frontX = feet.X + facing * _frontLocalX * cos * _scale;
        var probeUp = GroundProbeUpUnits * _scale;
        // A wide, upright movement box rests on its uphill corner. The downhill feet can be
        // more than a full leg below its base on a 45-degree ramp.
        var probeDown = MathF.Max(GroundProbeDownUnits * _scale, MathF.Abs(frontX - hindX) + _scale);

        var hasCenter = _terrain.TryProbeGround(centerX, feet.Y, probeUp, probeDown, out var centerHit);
        var hasHind = _terrain.TryProbeGround(hindX, feet.Y, probeUp, probeDown, out var hindHit);
        var hasFront = _terrain.TryProbeGround(frontX, feet.Y, probeUp, probeDown, out var frontHit);

        if (hasCenter)
        {
            if (hasHind && !TerrainSampler.IsPlausibleGround(hindHit, hindX, centerHit, centerX)) hasHind = false;
            if (hasFront && !TerrainSampler.IsPlausibleGround(frontHit, frontX, centerHit, centerX)) hasFront = false;
        }

        if (hasHind && hasFront)
        {
            var (leftX, leftY, rightX, rightY) = hindX < frontX
                ? (hindX, hindHit.Point.Y, frontX, frontHit.Point.Y)
                : (frontX, frontHit.Point.Y, hindX, hindHit.Point.Y);
            slopeAngle = Math.Clamp(MathF.Atan2(rightY - leftY, rightX - leftX), -MaxPitch, MaxPitch);
            groundY = float.Lerp(hindHit.Point.Y, frontHit.Point.Y, _originChordT);
            supportVelocity = hasCenter ? centerHit.Item.LinearVelocity
                : hindHit.Item.LinearVelocity.Y >= frontHit.Item.LinearVelocity.Y ? hindHit.Item.LinearVelocity : frontHit.Item.LinearVelocity;
            return true;
        }

        if (hasCenter && (hasHind || hasFront))
        {
            var (endX, endHit) = hasFront ? (frontX, frontHit) : (hindX, hindHit);
            var (leftX, leftY, rightX, rightY) = centerX < endX
                ? (centerX, centerHit.Point.Y, endX, endHit.Point.Y)
                : (endX, endHit.Point.Y, centerX, centerHit.Point.Y);
            slopeAngle = Math.Clamp(MathF.Atan2(rightY - leftY, rightX - leftX), -MaxPitch, MaxPitch);
            groundY = centerHit.Point.Y;
            supportVelocity = centerHit.Item.LinearVelocity;
            return true;
        }

        if (hasCenter)
        {
            slopeAngle = Math.Clamp(MathF.Atan2(-centerHit.Normal.X, centerHit.Normal.Y), -MaxPitch, MaxPitch);
            groundY = centerHit.Point.Y;
            supportVelocity = centerHit.Item.LinearVelocity;
            return true;
        }

        if (hasFront || hasHind)
        {
            var fallback = hasFront ? frontHit : hindHit;
            if (MathF.Abs(fallback.Point.Y - feet.Y) <= 24f)
            {
                slopeAngle = Math.Clamp(MathF.Atan2(-fallback.Normal.X, fallback.Normal.Y), -MaxPitch, MaxPitch);
                groundY = fallback.Point.Y;
                supportVelocity = fallback.Item.LinearVelocity;
                return true;
            }
        }

        groundY = feet.Y;
        slopeAngle = 0f;
        supportVelocity = Vector2f.Zero;
        return false;
    }

    private bool TryProbeFootGround(float footX, float soleWorldY, float centerX, float centerTerrainY, out float groundY)
    {
        var probe = 0.7f * _scale;
        if (!_terrain.TryProbeGround(footX, soleWorldY, probe, probe, out var hit))
        {
            groundY = soleWorldY;
            return false;
        }

        var dx = MathF.Abs(footX - centerX);
        var dy = MathF.Abs(hit.Point.Y - centerTerrainY);
        if (dy > dx * 1.15f + 8f)
        {
            groundY = soleWorldY;
            return false;
        }

        groundY = hit.Point.Y;
        return true;
    }
}
