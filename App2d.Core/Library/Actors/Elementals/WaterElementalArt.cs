using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Core.Library.Actors.Elementals;

/// <summary>
/// Dynamic, translucent fluid artwork for the Water Elemental: a rippling base pool with expanding rings
/// and curling splash wavelets, a swirling waterspout torso with broad surging shoulders, rising internal
/// air bubbles, refracted caustic streams, a curling breaking-wave head with organic seafoam and spray,
/// flowing liquid arms with splashing wave-fists, and a surging hydro-bolt projectile.
/// </summary>
internal static class WaterElementalArt
{
    private static readonly Color4b Abyss = new(11, 56, 134, 212);
    private static readonly Color4b Deep = new(14, 102, 192, 192);
    private static readonly Color4b Ocean = new(24, 174, 238, 176);
    private static readonly Color4b Lagoon = new(96, 232, 255, 138);
    private static readonly Color4b Caustic = new(186, 250, 255, 132);
    private static readonly Color4b Sheen = new(235, 253, 255, 175);
    private static readonly Color4b Foam = new(232, 253, 255, 224);
    private static readonly Color4b Glint = new(255, 255, 255, 235);
    private static readonly Color4b EyeRecess = new(8, 38, 96, 210);
    private static readonly Color4b EyeGlow = new(228, 255, 255, 245);

    private static readonly (float Speed, float Phase, float XBias, float Size)[] Bubbles =
    [
        (0.56f, 0.04f, -0.35f, 0.036f),
        (0.74f, 0.19f,  0.28f, 0.028f),
        (0.48f, 0.36f,  0.04f, 0.044f),
        (0.86f, 0.51f, -0.22f, 0.024f),
        (0.62f, 0.67f,  0.40f, 0.032f),
        (0.54f, 0.80f, -0.44f, 0.030f),
        (0.78f, 0.92f,  0.16f, 0.025f),
        (0.66f, 0.43f, -0.10f, 0.037f),
    ];

    private static readonly (float Speed, float Phase, float StartX, float StartY, float Vx, float Vy, float Radius)[] BodyDrops =
    [
        (0.95f, 0.08f, -0.36f, -0.70f, -0.48f,  0.92f, 0.035f),
        (1.06f, 0.34f,  0.38f, -0.70f,  0.50f,  0.96f, 0.033f),
        (0.82f, 0.61f, -0.38f,  0.50f, -0.34f,  0.44f, 0.031f),
        (0.88f, 0.19f,  0.38f,  0.46f,  0.32f,  0.40f, 0.029f),
        (1.14f, 0.77f, -0.18f, -0.68f, -0.32f,  0.76f, 0.027f),
        (1.02f, 0.50f,  0.22f, -0.68f,  0.36f,  0.72f, 0.026f),
    ];

    // Smooth closed breaking-wave head silhouette (CCW): rounded brow/face on +X,
    // sweeping up and back into a sleek hooked ocean-wave crest on upper-left (-X, +Y).
    private static readonly (float X, float Y, float Rx, float Ry)[] WaveCrestPuffs =
    [
        ( 0.04f, 0.39f, 0.068f, 0.040f),
        (-0.06f, 0.43f, 0.092f, 0.054f),
        (-0.18f, 0.45f, 0.098f, 0.056f),
        (-0.30f, 0.43f, 0.088f, 0.050f),
        (-0.40f, 0.39f, 0.074f, 0.044f),
        (-0.48f, 0.33f, 0.062f, 0.038f),
        (-0.54f, 0.26f, 0.048f, 0.032f),
    ];

    private static readonly Vector2f[] WaveHeadRest =
    [
        new( 0.08f, -0.34f), // chin / neck front
        new( 0.21f, -0.24f), // lower cheek
        new( 0.29f, -0.06f), // cheek
        new( 0.30f,  0.12f), // brow front
        new( 0.22f,  0.28f), // forehead
        new( 0.07f,  0.40f), // crown front
        new(-0.12f,  0.46f), // wave peak
        new(-0.32f,  0.45f), // wave arch top
        new(-0.49f,  0.36f), // curling crest outer
        new(-0.58f,  0.20f), // curling wave tip!
        new(-0.46f,  0.24f), // curl inner hook
        new(-0.32f,  0.27f), // under-wave hollow
        new(-0.24f,  0.16f), // back of skull
        new(-0.27f, -0.04f), // nape
        new(-0.20f, -0.24f), // back of neck
        new(-0.08f, -0.35f), // neck base
    ];

    public static ImmutableArray<Attachment> Build(PersonContacts contacts)
    {
        // Ordered strictly back-to-front (far right arm -> torso waterspout -> wave head -> near left arm)
        // so translucent liquid layers alpha-blend cleanly over one another.
        var parts = ImmutableArray.CreateBuilder<Attachment>(8);
        AddArm(parts, "right", RightUpperArmArt, RightForearmArt, RightHandArt, contacts.RightHand, far: true);
        parts.Add(Attachment.Graphic("current", HipsArt, BodyColumn(),
            colliders: PartCollider.Optional("body", contacts.Torso, Capsule2.Create(new(0, -0.56f), new(0, 0.54f), 0.25f))));
        parts.Add(Attachment.Graphic("crest", HeadArt, WaveHead(), -0.115f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(0.29f, 0.31f)))));
        AddArm(parts, "left", LeftUpperArmArt, LeftForearmArt, LeftHandArt, contacts.LeftHand, far: false);
        return parts.ToImmutable();
    }

    private static void AddArm(
        ImmutableArray<Attachment>.Builder parts,
        string side,
        MountId arm,
        MountId forearm,
        MountId hand,
        CollisionMask handContact,
        bool far)
    {
        var phaseOffset = far ? 1.8f : 0f;
        parts.Add(Attachment.Graphic($"{side}-arm", arm, LiquidLimb(0.42f, 0.145f, 0.105f, phaseOffset, far)));
        parts.Add(Attachment.Graphic($"{side}-forearm", forearm, LiquidLimb(0.44f, 0.118f, 0.088f, phaseOffset + 1.1f, far)));
        parts.Add(Attachment.Graphic($"{side}-hand", hand, SwirlingFist(phaseOffset, far), -0.04f,
            colliders: PartCollider.Optional($"{side}-hand", handContact, Ellipse2D.Create(new(0.17f, 0.18f)))));
    }

    // --- Surging Waterspout Torso + Rippling Pool + Swirling Currents + Bubbles ---

    private static RenderGraphic BodyColumn() => RenderGraphic.Dynamic(
        Rect2f.Create(new(-1.05f, -1.02f), new(1.05f, 1.05f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var previous = mesh.Layer;

            // 1. Wide rippling pool underneath
            EmitPool(mesh, frame, layer + 0.014f, time);

            // 2. Smooth 30-slice waterspout torso: wide splash base -> pinched swirling waist -> broad surging chest
            EmitLiquidColumn(mesh, frame, layer, time, scaleX: 1.00f, shiftX: 0f, phaseLag: 0f, Abyss);
            EmitLiquidColumn(mesh, frame, layer - 0.008f, time, scaleX: 0.87f, shiftX: 0.016f, phaseLag: 0.35f, Ocean);
            EmitLiquidColumn(mesh, frame, layer - 0.016f, time, scaleX: 0.60f, shiftX: 0.045f, phaseLag: 0.72f, Lagoon);

            // 3. Diagonal swirling vortex currents wrapping around the pinched waist & chest
            EmitSwirlBands(mesh, frame, layer - 0.022f, time);

            // 4. Shimmering vertical caustic streams snaking up inside the water
            EmitCausticRibbon(mesh, frame, layer - 0.026f, time, phase: 0.2f, bias: -0.15f, width: 0.042f, Caustic);
            EmitCausticRibbon(mesh, frame, layer - 0.027f, time, phase: 2.5f, bias: 0.22f, width: 0.036f, Caustic);

            // 5. Soft wet glassy highlight along the front curve
            EmitFrontHighlight(mesh, frame, layer - 0.030f, time);

            // 6. Rising internal air bubbles
            EmitInternalBubbles(mesh, frame, layer - 0.034f, time);

            // 7. Expanding concentric surface ripples + curling splash wavelets at the pool collar
            EmitPoolForeground(mesh, frame, layer - 0.038f, time);

            // 8. Ballistic splash droplets leaping off the pool and shoulders
            EmitBodyDroplets(mesh, frame, layer - 0.044f, time);

            mesh.Layer = previous;
        });

    private static (float Cx, float Rx) ColumnProfile(float t, float time, float phaseLag)
    {
        // Classic heroic water-elemental waterspout silhouette:
        // flared splash base (t near 0) -> pinched swirling waist (t ~ 0.30) -> broad surging chest/shoulders (t ~ 0.74) -> neck (t = 1).
        var splashBase = 0.44f * MathF.Pow(1f - t, 5.2f);
        var spout = 0.145f + 0.06f * (1f - t);
        var chest = 0.265f * MathF.Exp(-MathF.Pow((t - 0.72f) / 0.23f, 2f));
        var neckTaper = t > 0.86f ? 1f - 0.50f * ((t - 0.86f) / 0.14f) : 1f;

        // Animated travelling surface swells riding upward along the spout
        var swell = 0.044f * MathF.Sin(t * 10.5f - time * 5.6f + phaseLag)
                  + 0.022f * MathF.Sin(t * 18.0f - time * 8.2f + phaseLag * 1.5f);
        var rx = MathF.Max(0.065f, (splashBase + spout + chest + swell * (0.35f + 0.65f * t)) * neckTaper);

        // Sinuous liquid S-sway rising from pool to chest
        var sway = 0.068f * MathF.Sin(t * 5.2f - time * 3.4f + phaseLag * 0.45f) * (0.14f + 0.86f * t)
                 + 0.024f * MathF.Sin(t * 10.4f - time * 6.0f + 0.9f) * t;
        return (sway, rx);
    }

    private static void EmitLiquidColumn(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float scaleX, float shiftX, float phaseLag, Color4b color)
    {
        const int slices = 30;
        const float yMin = -0.80f, yMax = 0.86f;
        mesh.Layer = z;

        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= slices; i++)
        {
            var t = i / (float)slices;
            var y = float.Lerp(yMin, yMax, t);
            var (cx, rx) = ColumnProfile(t, time, phaseLag);
            var half = rx * scaleX;
            var left = frame.TransformPoint(new(cx + shiftX - half, y, 0f));
            var right = frame.TransformPoint(new(cx + shiftX + half, y, 0f));
            if (i > 0)
            {
                mesh.Triangle(prevL, prevR, right, color);
                mesh.Triangle(prevL, right, left, color);
            }
            (prevL, prevR) = (left, right);
        }
    }

    private static void EmitSwirlBands(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        // Three translucent helical water-current ribbons sweeping upward & around the spout
        const int steps = 16;
        for (var b = 0; b < 3; b++)
        {
            var p = Frac(time * 0.58f + b / 3f);
            var tBase = 0.08f + 0.62f * p;
            var env = MathF.Sin(p * MathF.PI);
            if (env < 0.08f) continue;

            var bandColor = new Color4b(190, 250, 255, (int)(155 * env));
            var foamEdge = new Color4b(245, 255, 255, (int)(205 * env));
            Vector3f prevLow = default, prevHigh = default;
            mesh.Layer = z - 0.001f * b;

            for (var i = 0; i <= steps; i++)
            {
                var u = i / (float)steps; // 0..1 across front of spout
                var s = u * 2f - 1f;      // -1..+1
                var t = Math.Clamp(tBase + 0.14f * u, 0.03f, 0.94f);
                var y = float.Lerp(-0.80f, 0.86f, t);
                var (cx, rx) = ColumnProfile(t, time, 0.25f);
                var span = 1f - s * s;
                var x = cx + rx * (s * 0.94f);
                var dip = -0.055f * span;
                var thick = (0.042f + 0.024f * span) * env;

                var low = frame.TransformPoint(new(x, y + dip - thick * 0.5f, 0f));
                var high = frame.TransformPoint(new(x, y + dip + thick * 0.5f, 0f));
                if (i > 0)
                {
                    mesh.Triangle(prevLow, low, high, bandColor);
                    mesh.Triangle(prevLow, high, prevHigh, bandColor);
                    if (span > 0.25f)
                    {
                        var crestA = frame.TransformPoint(new(x, y + dip + thick * 0.58f, 0f));
                        mesh.Triangle(prevHigh, high, crestA, foamEdge);
                    }
                }
                (prevLow, prevHigh) = (low, high);
            }
        }
    }

    private static void EmitCausticRibbon(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float phase, float bias, float width, Color4b color)
    {
        const int slices = 22;
        mesh.Layer = z;
        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= slices; i++)
        {
            var t = 0.08f + 0.84f * (i / (float)slices);
            var y = float.Lerp(-0.80f, 0.86f, t);
            var (cx, rx) = ColumnProfile(t, time, 0.25f);
            var wave = MathF.Sin(t * 7.8f - time * 4.4f + phase);
            var x = cx + rx * (bias + 0.38f * wave);
            var env = MathF.Sin((i / (float)slices) * MathF.PI);
            var half = width * (0.22f + 0.78f * env);
            var left = frame.TransformPoint(new(x - half, y, 0f));
            var right = frame.TransformPoint(new(x + half, y, 0f));
            if (i > 0)
            {
                mesh.Triangle(prevL, prevR, right, color);
                mesh.Triangle(prevL, right, left, color);
            }
            (prevL, prevR) = (left, right);
        }
    }

    private static void EmitFrontHighlight(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        const int slices = 18;
        mesh.Layer = z;
        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= slices; i++)
        {
            var u = i / (float)slices;
            var t = 0.22f + 0.64f * u;
            var y = float.Lerp(-0.80f, 0.86f, t);
            var (cx, rx) = ColumnProfile(t, time, 0.35f);
            var x = cx + rx * 0.64f;
            var taper = MathF.Sin(u * MathF.PI);
            var half = 0.018f * taper * (0.85f + 0.25f * MathF.Sin(u * 8f - time * 6f));
            var left = frame.TransformPoint(new(x - half, y, 0f));
            var right = frame.TransformPoint(new(x + half, y, 0f));
            if (i > 0)
            {
                mesh.Triangle(prevL, prevR, right, Sheen);
                mesh.Triangle(prevL, right, left, Sheen);
            }
            (prevL, prevR) = (left, right);
        }
    }

    private static void EmitPool(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        var breathe = 1f + 0.055f * MathF.Sin(time * 3.4f);
        var slosh = 0.03f * MathF.Sin(time * 2.6f);
        RenderGraphic.PaintEllipse(mesh, new(slosh, -0.80f), new(0.76f * breathe, 0.145f), frame, Abyss, z);
        RenderGraphic.PaintEllipse(mesh, new(slosh * 0.6f, -0.785f), new(0.67f * breathe, 0.115f), frame, Deep, z - 0.002f);
        RenderGraphic.PaintEllipse(mesh, new(slosh * 0.4f, -0.775f), new(0.56f * breathe, 0.088f), frame, Ocean, z - 0.004f);
    }

    private static void EmitPoolForeground(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        // 3 concentric expanding water ripple rings across the pool surface
        Span<Vector3f> ring = stackalloc Vector3f[24];
        for (var r = 0; r < 3; r++)
        {
            var p = Frac(time * 0.72f + r / 3f);
            var alpha = (int)(210f * MathF.Sin(p * MathF.PI));
            if (alpha < 12) continue;
            var rx = float.Lerp(0.22f, 0.85f, p);
            var ry = float.Lerp(0.038f, 0.142f, p);
            var ringColor = new Color4b(226, 252, 255, alpha);
            for (var i = 0; i < ring.Length; i++)
            {
                var a = i * MathF.Tau / ring.Length;
                ring[i] = frame.TransformPoint(new(rx * MathF.Cos(a), -0.785f + ry * MathF.Sin(a), 0f));
            }
            mesh.Layer = z - 0.001f * r;
            mesh.Polyline(ring, 0.016f * (1.15f - 0.45f * p), ringColor, closed: true);
        }

        // Smooth curved splash wavelets arching up & outward from where the waterspout meets the pool
        for (var side = -1; side <= 1; side += 2)
        {
            var phase = time * 4.8f + (side > 0 ? 1.7f : 0f);
            var lift = 0.04f * MathF.Sin(phase);
            Vector3f prevA = default, prevB = default;
            mesh.Layer = z - 0.004f;
            for (var s = 0; s <= 6; s++)
            {
                var u = s / 6f;
                var x = side * (0.28f + 0.34f * u + 0.05f * u * u);
                var y = -0.77f + (0.20f + lift) * MathF.Sin(u * 2.15f);
                var thick = 0.068f * MathF.Pow(1f - u, 1.15f);
                var a = frame.TransformPoint(new(x, y - thick * 0.45f, 0f));
                var b = frame.TransformPoint(new(x - side * thick * 0.25f, y + thick * 0.55f, 0f));
                if (s > 0)
                {
                    var c = s >= 4 ? Foam : Ocean;
                    mesh.Triangle(prevA, a, b, c);
                    mesh.Triangle(prevA, b, prevB, c);
                }
                (prevA, prevB) = (a, b);
            }
        }

        // Frothy collar foam around the spout base
        for (var i = 0; i < 4; i++)
        {
            var phase = time * 4.4f + i * 1.6f;
            var side = i % 2 == 0 ? -1f : 1f;
            var x = side * (0.16f + 0.14f * (i / 2) + 0.04f * MathF.Sin(phase));
            var y = -0.755f + 0.03f * MathF.Sin(phase * 1.3f);
            var rx = 0.10f + 0.022f * MathF.Cos(phase);
            var ry = 0.034f + 0.012f * MathF.Sin(phase);
            RenderGraphic.PaintEllipse(mesh, new(x, y), new(rx, ry), frame, Foam, z - 0.007f);
            RenderGraphic.PaintEllipse(mesh, new(x + side * 0.02f, y + 0.010f), new(rx * 0.52f, ry * 0.42f), frame, Glint, z - 0.008f);
        }
    }

    private static void EmitInternalBubbles(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        for (var i = 0; i < Bubbles.Length; i++)
        {
            var (speed, phase, bias, baseRadius) = Bubbles[i];
            var u = Frac(time * speed + phase);
            var env = MathF.Sin(u * MathF.PI);
            if (env < 0.08f) continue;

            var t = 0.06f + 0.80f * u;
            var y = float.Lerp(-0.80f, 0.86f, t);
            var (cx, rx) = ColumnProfile(t, time, 0.25f);
            var wobble = MathF.Sin(u * 11f + phase * 12f) * 0.18f;
            var x = cx + rx * (bias * 0.65f + wobble * 0.42f);
            var r = baseRadius * (0.55f + 0.65f * MathF.Pow(env, 0.45f));

            var rimAlpha = (int)(155 * env);
            var fillAlpha = (int)(135 * env);
            var dotAlpha = (int)(240 * env);
            RenderGraphic.PaintEllipse(mesh, new(x, y), new(r, r), frame, new Color4b(16, 110, 198, rimAlpha), z);
            RenderGraphic.PaintEllipse(mesh, new(x, y), new(r * 0.78f, r * 0.78f), frame, new Color4b(158, 245, 255, fillAlpha), z - 0.001f);
            RenderGraphic.PaintEllipse(mesh, new(x - r * 0.30f, y + r * 0.30f), new(r * 0.28f, r * 0.28f), frame, new Color4b(255, 255, 255, dotAlpha), z - 0.002f);
        }
    }

    private static void EmitBodyDroplets(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        for (var i = 0; i < BodyDrops.Length; i++)
        {
            var (speed, phase, sx, sy, vx, vy, r) = BodyDrops[i];
            var u = Frac(time * speed + phase);
            var env = MathF.Sin(u * MathF.PI);
            if (env < 0.08f) continue;

            const float g = 2.0f;
            var x = sx + vx * u;
            var y = sy + vy * u - 0.5f * g * u * u;
            var curVy = vy - g * u;
            EmitDroplet(mesh, frame, z, new(x, y), new(vx, curVy), r * (0.5f + 0.6f * env), env);
        }
    }

    // --- Curling Breaking-Wave Head ---

    private static RenderGraphic WaveHead() => RenderGraphic.Dynamic(
        Rect2f.Create(new(-0.82f, -0.44f), new(0.46f, 0.64f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var previous = mesh.Layer;

            // Smooth subdivided breaking-wave silhouette (3 nested translucent liquid depth layers)
            EmitWaveHeadLayer(mesh, frame, layer, time, scale: 1.00f, shift: default, phaseLag: 0f, Abyss);
            EmitWaveHeadLayer(mesh, frame, layer - 0.008f, time, scale: 0.88f, shift: new(0.015f, 0.008f), phaseLag: 0.35f, Ocean);
            EmitWaveHeadLayer(mesh, frame, layer - 0.016f, time, scale: 0.66f, shift: new(0.045f, 0.032f), phaseLag: 0.72f, Lagoon);

            // Soft glassy highlight crescent along the arching forehead and wave peak
            RenderGraphic.PaintEllipse(mesh, new(0.11f, 0.25f), new(0.085f, 0.045f), frame, Sheen, layer - 0.022f);
            RenderGraphic.PaintEllipse(mesh, new(-0.14f, 0.38f), new(0.125f, 0.042f), frame, Sheen, layer - 0.022f);

            // Continuous frothy seafoam ribbon hugging the breaking wave crest into the curling tip
            for (var i = 0; i < WaveCrestPuffs.Length; i++)
            {
                var (px, py, rx, ry) = WaveCrestPuffs[i];
                var roll = MathF.Sin(time * 5.0f - i * 0.85f);
                var x = px + 0.014f * roll;
                var y = py + 0.012f * MathF.Cos(time * 4.6f - i * 0.8f);
                var s = 0.90f + 0.14f * roll;
                RenderGraphic.PaintEllipse(mesh, new(x, y), new(rx * s, ry * s), frame, Foam, layer - 0.026f);
                RenderGraphic.PaintEllipse(mesh, new(x + 0.010f, y + 0.010f), new(rx * 0.56f * s, ry * 0.46f * s), frame, Glint, layer - 0.028f);
            }

            // Animated spray droplets flinging off the curling wave tip
            for (var i = 0; i < 3; i++)
            {
                var u = Frac(time * (0.98f + 0.18f * i) + i * 0.33f);
                var env = MathF.Sin(u * MathF.PI);
                if (env < 0.08f) continue;
                var vx = -0.34f - 0.16f * i;
                var vy = 0.20f + 0.14f * (i % 2);
                var dx = -0.56f + vx * u;
                var dy = 0.22f + vy * u - 0.90f * u * u;
                EmitDroplet(mesh, frame, layer - 0.032f, new(dx, dy), new(vx, vy - 1.8f * u), 0.030f * env, env);
            }

            // Submerged luminous aqua eyes glowing from within the translucent head
            EmitSubmergedEyes(mesh, frame, layer - 0.036f, time);

            mesh.Layer = previous;
        });

    private static void EmitWaveHeadLayer(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float scale, Vector2f shift, float phaseLag, Color4b color)
    {
        // Catmull-Rom-like smooth Chaikin subdivision (1 pass -> 32 smooth vertices) + travelling wave ripple!
        var n = WaveHeadRest.Length;
        Span<Vector2f> anim = stackalloc Vector2f[n];
        for (var i = 0; i < n; i++)
        {
            var p = WaveHeadRest[i];
            // Stronger liquid surge on the curling wave crest (upper-left)
            var crestWeight = p.X < -0.15f && p.Y > 0.05f ? 1.8f : 0.7f;
            var dx = 0.024f * crestWeight * MathF.Sin(p.Y * 7.5f - time * 5.2f + phaseLag);
            var dy = 0.018f * crestWeight * MathF.Cos(p.X * 6.5f - time * 4.6f + phaseLag);
            anim[i] = new(shift.X + (p.X + dx) * scale, shift.Y + (p.Y + dy) * scale);
        }

        // One Chaikin corner-cutting smoothing pass for silky liquid curves
        Span<Vector2f> smooth = stackalloc Vector2f[n * 2];
        for (var i = 0; i < n; i++)
        {
            var a = anim[i];
            var b = anim[(i + 1) % n];
            smooth[i * 2] = a * 0.75f + b * 0.25f;
            smooth[i * 2 + 1] = a * 0.25f + b * 0.75f;
        }

        // Triangulate from an interior anchor inside the head mass (0.00, 0.08) so even the concave curl fills cleanly
        var fanOrigin = frame.TransformPoint(new(shift.X - 0.02f * scale, shift.Y + 0.14f * scale, 0f));
        mesh.Layer = z;
        var count = smooth.Length;
        var first = frame.TransformPoint(new(smooth[0], 0f));
        var prev = first;
        for (var i = 1; i <= count; i++)
        {
            var cur = i == count ? first : frame.TransformPoint(new(smooth[i], 0f));
            mesh.Triangle(fanOrigin, prev, cur, color);
            prev = cur;
        }
    }

    private static void EmitSubmergedEyes(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        var pulse = 0.92f + 0.10f * MathF.Sin(time * 4.5f);
        // Sculpted deep-sea eye shadows (two angled watery sockets instead of a flat visor bar)
        EmitPoly(mesh, frame, z, EyeRecess,
            new(-0.075f, 0.068f), new(0.118f, 0.008f), new(0.045f, -0.076f), new(-0.048f, -0.036f));
        EmitPoly(mesh, frame, z, EyeRecess,
            new(0.140f, 0.004f), new(0.246f, 0.066f), new(0.222f, -0.056f), new(0.158f, -0.062f));
        // Luminous glowing aqua eyes submerged inside
        EmitPoly(mesh, frame, z - 0.004f, EyeGlow,
            new(-0.042f, 0.032f * pulse), new(0.098f, -0.006f), new(0.034f, -0.048f * pulse), new(-0.018f, -0.024f));
        EmitPoly(mesh, frame, z - 0.004f, EyeGlow,
            new(0.158f, -0.006f), new(0.228f, 0.034f * pulse), new(0.200f, -0.034f * pulse), new(0.172f, -0.038f));
    }

    // --- Fluid Liquid Arms & Splashing Wave-Fists ---

    private static RenderGraphic LiquidLimb(float length, float r0, float r1, float phaseOffset, bool far) =>
        RenderGraphic.Dynamic(Rect2f.Create(new(-0.24f, -0.08f), new(0.24f, length + 0.08f)),
            (mesh, frame, layer, in context) =>
            {
                var time = context.Time;
                var previous = mesh.Layer;
                var outer = far ? new Color4b(11, 52, 128, 195) : Abyss;
                var mid = far ? Deep : Ocean;
                var core = far ? Ocean : Lagoon;

                EmitStream(mesh, frame, layer, time, length, r0, r1, phaseOffset, 1.00f, 0f, outer);
                EmitStream(mesh, frame, layer - 0.006f, time, length, r0, r1, phaseOffset + 0.4f, 0.78f, 0.012f, mid);
                EmitStream(mesh, frame, layer - 0.012f, time, length, r0, r1, phaseOffset + 0.8f, 0.44f, 0.024f, core);

                // Subtle translucent liquid caustic gleam (no harsh opaque stripe)
                Span<Vector3f> streak = stackalloc Vector3f[10];
                for (var i = 0; i < streak.Length; i++)
                {
                    var u = 0.16f + 0.68f * (i / (float)(streak.Length - 1));
                    var y = u * length;
                    var x = 0.034f + 0.022f * MathF.Sin(u * 8f - time * 6.2f + phaseOffset);
                    streak[i] = frame.TransformPoint(new(x, y, 0f));
                }
                mesh.Layer = layer - 0.016f;
                mesh.Polyline(streak, 0.013f, far ? Caustic : Sheen);
                mesh.Layer = previous;
            });

    private static void EmitStream(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float length, float r0, float r1, float phase, float scale, float shiftX, Color4b color)
    {
        const int slices = 14;
        mesh.Layer = z;
        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= slices; i++)
        {
            var t = i / (float)slices;
            var y = -0.02f + (length + 0.04f) * t;
            var taper = MathF.Sin(t * MathF.PI);
            var w = (float.Lerp(r0, r1, t) + 0.020f * MathF.Sin(t * 9f - time * 6.4f + phase)) * (0.74f + 0.26f * taper) * scale;
            var cx = shiftX + 0.026f * MathF.Sin(t * 6.5f - time * 5.2f + phase) * taper;
            var left = frame.TransformPoint(new(cx - w, y, 0f));
            var right = frame.TransformPoint(new(cx + w, y, 0f));
            if (i > 0)
            {
                mesh.Triangle(prevL, prevR, right, color);
                mesh.Triangle(prevL, right, left, color);
            }
            (prevL, prevR) = (left, right);
        }
    }

    private static RenderGraphic SwirlingFist(float phaseOffset, bool far) =>
        RenderGraphic.Dynamic(Rect2f.Create(new(-0.36f, -0.36f), new(0.36f, 0.36f)),
            (mesh, frame, layer, in context) =>
            {
                var time = context.Time;
                var previous = mesh.Layer;
                var outer = far ? new Color4b(11, 52, 128, 195) : Abyss;
                var mid = far ? Deep : Ocean;
                var core = far ? Ocean : Lagoon;

                // Surface-tension wobbling water-orb fist
                EmitWobbleOrb(mesh, frame, layer, time, 0.165f, phaseOffset, outer);
                EmitWobbleOrb(mesh, frame, layer - 0.006f, time, 0.135f, phaseOffset + 0.45f, mid);
                EmitWobbleOrb(mesh, frame, layer - 0.012f, time, 0.092f, phaseOffset + 0.90f, core);

                // Swirling translucent foam arc rotating inside the fist
                Span<Vector3f> swirl = stackalloc Vector3f[9];
                var baseAngle = time * 4.5f + phaseOffset;
                for (var i = 0; i < swirl.Length; i++)
                {
                    var u = i / (float)(swirl.Length - 1);
                    var a = baseAngle + u * 2.1f;
                    var rad = float.Lerp(0.052f, 0.108f, u);
                    swirl[i] = frame.TransformPoint(new(rad * MathF.Cos(a), rad * MathF.Sin(a), 0f));
                }
                mesh.Layer = layer - 0.016f;
                mesh.Polyline(swirl, 0.016f, Sheen);

                // Soft wet highlight crescent
                RenderGraphic.PaintEllipse(mesh, new(-0.042f, 0.064f), new(0.042f, 0.022f), frame, Glint, layer - 0.020f);

                // Two orbiting splash droplets trailing off the fist
                for (var d = 0; d < 2; d++)
                {
                    var a = time * 3.8f + phaseOffset + d * MathF.PI;
                    var orbitR = 0.21f + 0.035f * MathF.Sin(time * 5f + d * 2.1f);
                    var pos = new Vector2f(orbitR * MathF.Cos(a), orbitR * MathF.Sin(a));
                    var vel = new Vector2f(-MathF.Sin(a), MathF.Cos(a));
                    EmitDroplet(mesh, frame, layer - 0.024f, pos, vel, 0.028f - 0.004f * d, 0.92f);
                }

                mesh.Layer = previous;
            });

    private static void EmitWobbleOrb(LayeredMesh mesh, Frame3D frame, float z, float time, float radius, float phase, Color4b color)
    {
        const int count = 22;
        var center = frame.TransformPoint(Vector3f.Zero);
        mesh.Layer = z;
        Vector3f first = default, prev = default;
        for (var i = 0; i <= count; i++)
        {
            var a = (i % count) * MathF.Tau / count;
            var r = radius * (1f + 0.10f * MathF.Sin(2f * a - time * 5.6f + phase)
                                 + 0.06f * MathF.Cos(3f * a + time * 4.1f - phase));
            var pt = frame.TransformPoint(new(r * MathF.Cos(a), r * MathF.Sin(a), 0f));
            if (i == 0) first = pt;
            else mesh.Triangle(center, prev, i == count ? first : pt, color);
            prev = pt;
        }
    }

    // --- Dynamic Surging Hydro-Bolt Projectile (rounded wave nose at +X, rippling wake tail at -X) ---

    public static RenderGraphic WaterShot() => RenderGraphic.Dynamic(
        Rect2f.Create(new(-0.68f, -0.26f), new(0.36f, 0.26f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var previous = mesh.Layer;

            EmitHydroBolt(mesh, frame, layer, time, 1.00f, Abyss);
            EmitHydroBolt(mesh, frame, layer - 0.008f, time, 0.80f, Ocean);
            EmitHydroBolt(mesh, frame, layer - 0.016f, time, 0.52f, Lagoon);

            // Glossy whitewater crest on the surging nose (+X)
            RenderGraphic.PaintEllipse(mesh, new(0.11f, 0.068f), new(0.088f, 0.032f), frame, Glint, layer - 0.022f);
            RenderGraphic.PaintEllipse(mesh, new(-0.02f, 0.048f), new(0.048f, 0.022f), frame, Foam, layer - 0.022f);

            // Animated trailing spray droplets shedding behind the tail (-X)
            for (var i = 0; i < 3; i++)
            {
                var u = Frac(time * 2.4f + i / 3f);
                var env = 1f - u;
                var x = -0.32f - 0.34f * u;
                var y = (i - 1) * 0.085f + 0.035f * MathF.Sin(time * 14f + i * 2.1f);
                EmitDroplet(mesh, frame, layer - 0.024f, new(x, y), new(-1f, 0f), 0.034f * env, env);
            }

            mesh.Layer = previous;
        });

    private static void EmitHydroBolt(LayeredMesh mesh, Frame3D frame, float z, float time, float scale, Color4b color)
    {
        const int slices = 18;
        mesh.Layer = z;
        Vector3f prevT = default, prevB = default;
        for (var i = 0; i <= slices; i++)
        {
            var u = i / (float)slices; // 0 = streaming tail (-0.50), 1 = rounded surging wave nose (+0.26)
            var x = float.Lerp(-0.50f, 0.26f, u);
            // Teardrop envelope: slender rippling tail at u=0, full rounded wave-head near u=0.78, smooth round tip at u=1
            var env = MathF.Sin(MathF.Pow(u, 1.45f) * MathF.PI);
            var ripple = 0.024f * MathF.Sin(u * 12f - time * 14f) * (1f - u * 0.7f);
            var halfY = MathF.Max(0.004f, (0.195f * env + ripple * MathF.Sqrt(u)) * scale);
            var cy = 0.032f * MathF.Sin(u * 8.5f - time * 12f) * (1f - u);
            var top = frame.TransformPoint(new(x, cy + halfY, 0f));
            var bot = frame.TransformPoint(new(x, cy - halfY, 0f));
            if (i > 0)
            {
                mesh.Triangle(prevB, prevT, top, color);
                mesh.Triangle(prevB, top, bot, color);
            }
            (prevT, prevB) = (top, bot);
        }
    }

    // --- Shared Geometry Primitives ---

    private static void EmitDroplet(
        LayeredMesh mesh, Frame3D frame, float z, Vector2f pos, Vector2f vel, float radius, float alphaScale)
    {
        if (radius < 0.004f || alphaScale < 0.05f) return;
        var dir = vel.LengthSquared() > 1e-4f ? Vector2f.Normalize(vel) : Vector2f.UnitY;
        var perp = new Vector2f(-dir.Y, dir.X);
        var tip = pos - dir * (radius * 2.1f);
        var front = pos + dir * (radius * 1.15f);
        var left = pos + perp * radius;
        var right = pos - perp * radius;

        var rim = new Color4b(14, 86, 178, (int)(195 * alphaScale));
        var fill = new Color4b(115, 238, 255, (int)(215 * alphaScale));
        var glint = new Color4b(255, 255, 255, (int)(240 * alphaScale));

        mesh.Layer = z;
        var pTip = frame.TransformPoint(new(tip, 0f));
        var pFront = frame.TransformPoint(new(front, 0f));
        var pLeft = frame.TransformPoint(new(left, 0f));
        var pRight = frame.TransformPoint(new(right, 0f));
        mesh.Triangle(pTip, pLeft, pFront, rim);
        mesh.Triangle(pTip, pFront, pRight, rim);

        RenderGraphic.PaintEllipse(mesh, pos, new(radius * 0.78f, radius * 0.78f), frame, fill, z - 0.001f);
        RenderGraphic.PaintEllipse(mesh, pos + new Vector2f(-radius * 0.25f, radius * 0.25f),
            new(radius * 0.30f, radius * 0.30f), frame, glint, z - 0.002f);
    }

    private static void EmitPoly(LayeredMesh mesh, Frame3D frame, float z, Color4b color, params ReadOnlySpan<Vector2f> points)
    {
        mesh.Layer = z;
        var p0 = frame.TransformPoint(new(points[0], 0f));
        for (var i = 1; i + 1 < points.Length; i++)
        {
            mesh.Triangle(p0, frame.TransformPoint(new(points[i], 0f)), frame.TransformPoint(new(points[i + 1], 0f)), color);
        }
    }

    private static float Frac(float x) => x - MathF.Floor(x);
}
