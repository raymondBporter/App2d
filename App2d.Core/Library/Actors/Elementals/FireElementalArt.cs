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
/// Dynamic, incandescent flame artwork for the Fire Elemental: a scorched ember bed with licking
/// ground flames, a roaring multi-layered plasma torso with flickering side flame-tongues,
/// rising glowing sparks and curling smoke wisps, a wild flaming-crown head with blazing eyes,
/// and roaring fireball arms and fists. Zero per-frame heap allocations.
/// </summary>
internal static class FireElementalArt
{
    private static readonly Color4b Smoke = new(54, 24, 34, 72);
    private static readonly Color4b HeatHalo = new(132, 22, 34, 175);
    private static readonly Color4b Coal = new(118, 20, 36, 232);
    private static readonly Color4b Crimson = new(236, 44, 22, 228);
    private static readonly Color4b Orange = new(255, 132, 18, 225);
    private static readonly Color4b Gold = new(255, 214, 48, 235);
    private static readonly Color4b WhiteHot = new(255, 250, 198, 248);
    private static readonly Color4b EyeRecess = new(72, 12, 26, 238);
    private static readonly Color4b EyeGlow = new(255, 252, 218, 255);

    // (RootX tucked inside torso, RootY, Width, Height, LeanX outward, Speed, Phase)
    private static readonly (float X, float Y, float W, float H, float Lean, float Speed, float Phase)[] BodyTongues =
    [
        (-0.30f, -0.76f, 0.14f, 0.56f, -0.26f, 10.5f, 0.2f),
        ( 0.30f, -0.76f, 0.14f, 0.54f,  0.26f, 11.2f, 1.9f),
        (-0.22f, -0.28f, 0.16f, 0.70f, -0.28f,  9.8f, 3.4f),
        ( 0.22f, -0.24f, 0.16f, 0.66f,  0.28f, 10.8f, 5.1f),
        (-0.20f,  0.24f, 0.16f, 0.72f, -0.25f, 11.6f, 0.9f),
        ( 0.20f,  0.26f, 0.16f, 0.70f,  0.24f, 10.2f, 2.7f),
        (-0.14f,  0.48f, 0.14f, 0.56f, -0.10f, 12.4f, 4.3f),
        ( 0.14f,  0.48f, 0.14f, 0.54f,  0.10f, 11.8f, 5.8f),
    ];

    // Rooted deep inside the upper curve of the head orb so flames erupt organically with no flat brim
    private static readonly (float X, float Y, float W, float H, float Lean, float Speed, float Phase)[] HeadTongues =
    [
        (-0.16f,  0.04f, 0.14f, 0.56f, -0.26f, 12.2f, 0.4f),
        (-0.10f,  0.10f, 0.17f, 0.76f, -0.16f, 11.0f, 1.8f),
        ( 0.00f,  0.12f, 0.18f, 0.86f, -0.06f, 13.0f, 3.1f),
        ( 0.10f,  0.10f, 0.16f, 0.72f,  0.08f, 11.8f, 4.5f),
        ( 0.15f,  0.03f, 0.13f, 0.54f,  0.20f, 12.8f, 5.7f),
    ];

    // (Speed, Phase, StartX, StartY, DriftX, RiseY, Size)
    private static readonly (float Speed, float Phase, float X, float Y, float Drift, float Rise, float Size)[] Sparks =
    [
        (0.92f, 0.05f, -0.44f, -0.62f, -0.18f, 1.45f, 0.036f),
        (1.14f, 0.16f,  0.42f, -0.58f,  0.20f, 1.50f, 0.032f),
        (0.84f, 0.28f, -0.28f,  0.18f, -0.22f, 1.15f, 0.038f),
        (1.06f, 0.39f,  0.30f,  0.22f,  0.22f, 1.18f, 0.034f),
        (1.25f, 0.51f, -0.12f, -0.20f, -0.10f, 1.40f, 0.028f),
        (0.98f, 0.62f,  0.14f, -0.25f,  0.12f, 1.42f, 0.030f),
        (1.18f, 0.74f, -0.38f,  0.44f, -0.26f, 0.95f, 0.032f),
        (1.02f, 0.85f,  0.36f,  0.48f,  0.24f, 0.92f, 0.030f),
        (1.32f, 0.94f,  0.00f,  0.38f,  0.08f, 1.05f, 0.026f),
        (0.88f, 0.45f, -0.22f, -0.66f, -0.12f, 1.32f, 0.034f),
    ];

    public static ImmutableArray<Attachment> Build(PersonContacts contacts)
    {
        // Ordered strictly back-to-front so incandescent flame layers blend cleanly.
        var parts = ImmutableArray.CreateBuilder<Attachment>(8);
        AddArm(parts, "right", RightUpperArmArt, RightForearmArt, RightHandArt, contacts.RightHand, far: true);
        parts.Add(Attachment.Graphic("current", HipsArt, BodyPyre(),
            colliders: PartCollider.Optional("body", contacts.Torso, Capsule2.Create(new(0, -0.56f), new(0, 0.54f), 0.25f))));
        parts.Add(Attachment.Graphic("crest", HeadArt, FlameHead(), -0.115f,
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
        var phase = far ? 2.1f : 0f;
        parts.Add(Attachment.Graphic($"{side}-arm", arm, FireLimb(0.42f, 0.148f, 0.112f, phase, far)));
        parts.Add(Attachment.Graphic($"{side}-forearm", forearm, FireLimb(0.44f, 0.125f, 0.095f, phase + 1.3f, far)));
        parts.Add(Attachment.Graphic($"{side}-hand", hand, FireFist(phase, far), -0.04f,
            colliders: PartCollider.Optional($"{side}-hand", handContact, Ellipse2D.Create(new(0.17f, 0.18f)))));
    }

    // --- Roaring Living Inferno Body ---

    private static RenderGraphic BodyPyre() => RenderGraphic.Dynamic(
        Rect2f.Create(new(-1.05f, -1.00f), new(1.05f, 1.35f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var previous = mesh.Layer;

            // 1. Subtle curling dark smoke wisps drifting high above the shoulders
            EmitSmokeWisps(mesh, frame, layer + 0.018f, time);

            // 2. Scorched ember bed & molten glow beneath the body
            EmitEmberBed(mesh, frame, layer + 0.012f, time);

            // 3. Roaring licking outer flame tongues peeling off flanks & shoulders
            for (var i = 0; i < BodyTongues.Length; i++)
            {
                var t = BodyTongues[i];
                EmitFlameTongue(mesh, frame, layer + 0.004f, time, t.X, t.Y, t.W * 1.18f, t.H * 1.08f, t.Lean, t.Speed, t.Phase, Coal);
                EmitFlameTongue(mesh, frame, layer - 0.002f, time, t.X, t.Y, t.W, t.H, t.Lean, t.Speed, t.Phase + 0.25f, Crimson);
                EmitFlameTongue(mesh, frame, layer - 0.008f, time, t.X * 0.94f, t.Y + 0.02f, t.W * 0.66f, t.H * 0.78f, t.Lean * 0.85f, t.Speed, t.Phase + 0.55f, Orange);
            }

            // 4. Nested incandescent torso column (Coal -> Crimson -> Orange -> Gold -> WhiteHot furnace heart)
            EmitFlameColumn(mesh, frame, layer, time, scaleX: 1.02f, yTop: 0.88f, phaseLag: 0f, Coal);
            EmitFlameColumn(mesh, frame, layer - 0.006f, time, scaleX: 0.90f, yTop: 0.86f, phaseLag: 0.35f, Crimson);
            EmitFlameColumn(mesh, frame, layer - 0.014f, time, scaleX: 0.72f, yTop: 0.80f, phaseLag: 0.75f, Orange);
            EmitFlameColumn(mesh, frame, layer - 0.022f, time, scaleX: 0.46f, yTop: 0.66f, phaseLag: 1.15f, Gold);
            EmitFlameColumn(mesh, frame, layer - 0.028f, time, scaleX: 0.22f, yTop: 0.42f, phaseLag: 1.55f, WhiteHot);

            // 5. Internal dancing flame streaks licking up the front of the chest
            EmitFlameTongue(mesh, frame, layer - 0.030f, time, -0.10f, -0.42f, 0.12f, 0.72f, 0.08f, 13.0f, 1.1f, Gold);
            EmitFlameTongue(mesh, frame, layer - 0.031f, time,  0.12f, -0.26f, 0.11f, 0.68f, -0.08f, 12.2f, 3.6f, Gold);
            EmitFlameTongue(mesh, frame, layer - 0.033f, time,  0.00f, -0.52f, 0.09f, 0.58f, 0.04f, 14.2f, 2.2f, WhiteHot);

            // 6. Flickering front ground flames around the scorched bed
            for (var i = 0; i < 4; i++)
            {
                var x = -0.34f + i * 0.227f;
                var h = 0.24f + 0.07f * (i % 2);
                EmitFlameTongue(mesh, frame, layer - 0.036f, time, x, -0.78f, 0.085f, h, x * 0.25f, 13.5f + i, i * 1.6f, Orange);
                EmitFlameTongue(mesh, frame, layer - 0.038f, time, x, -0.78f, 0.048f, h * 0.65f, x * 0.18f, 13.5f + i, i * 1.6f + 0.3f, Gold);
            }

            // 7. Rising glowing sparks & embers spiraling up from the fire
            EmitSparks(mesh, frame, layer - 0.044f, time);

            mesh.Layer = previous;
        });

    private static (float Cx, float Rx) FireColumnProfile(float t, float time, float phaseLag)
    {
        // Burning wide ember base -> narrow roaring vortex waist -> broad fiery chest & smooth tapered flame neck
        var baseFlare = 0.36f * MathF.Pow(1f - t, 3.6f);
        var core = 0.16f + 0.05f * (1f - t);
        var chest = 0.26f * MathF.Exp(-MathF.Pow((t - 0.65f) / 0.24f, 2f));
        var topTaper = t > 0.78f ? MathF.Cos(((t - 0.78f) / 0.22f) * (MathF.PI * 0.44f)) : 1f;

        // Fast turbulent convection ripples racing upward
        var flicker = 0.058f * MathF.Sin(t * 12.5f - time * 11.5f + phaseLag)
                    + 0.030f * MathF.Sin(t * 21.0f - time * 16.5f + phaseLag * 1.7f);
        var rx = MathF.Max(0.035f, (baseFlare + core + chest + flicker * (0.35f + 0.65f * t)) * topTaper);

        var dance = 0.065f * MathF.Sin(t * 6.5f - time * 8.2f + phaseLag * 0.6f) * (0.15f + 0.85f * t)
                  + 0.028f * MathF.Sin(t * 13.5f - time * 13.4f + 1.2f) * t;
        return (dance, rx);
    }

    private static void EmitFlameColumn(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float scaleX, float yTop, float phaseLag, Color4b color)
    {
        const int slices = 26;
        const float yMin = -0.80f;
        mesh.Layer = z;

        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= slices; i++)
        {
            var t = i / (float)slices;
            var y = float.Lerp(yMin, yTop, t);
            var (cx, rx) = FireColumnProfile(t, time, phaseLag);
            var half = rx * scaleX;
            var left = frame.TransformPoint(new(cx - half, y, 0f));
            var right = frame.TransformPoint(new(cx + half, y, 0f));
            if (i > 0)
            {
                mesh.Triangle(prevL, prevR, right, color);
                mesh.Triangle(prevL, right, left, color);
            }
            (prevL, prevR) = (left, right);
        }
    }

    private static void EmitEmberBed(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        var pulse = 1f + 0.08f * MathF.Sin(time * 8.5f);
        RenderGraphic.PaintEllipse(mesh, new(0f, -0.80f), new(0.66f * pulse, 0.125f), frame, HeatHalo, z);
        RenderGraphic.PaintEllipse(mesh, new(0f, -0.79f), new(0.54f * pulse, 0.095f), frame, Crimson, z - 0.002f);
        RenderGraphic.PaintEllipse(mesh, new(0f, -0.78f), new(0.40f * pulse, 0.068f), frame, Orange, z - 0.004f);
        RenderGraphic.PaintEllipse(mesh, new(0f, -0.775f), new(0.24f * pulse, 0.042f), frame, Gold, z - 0.006f);
    }

    private static void EmitSmokeWisps(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        for (var i = 0; i < 3; i++)
        {
            var u = Frac(time * 0.48f + i / 3f);
            var env = MathF.Sin(u * MathF.PI);
            if (env < 0.08f) continue;
            var side = i == 1 ? 0f : (i == 0 ? -1f : 1f);
            var x = side * (0.22f + 0.18f * u) + 0.06f * MathF.Sin(u * 7f + i * 2f);
            var y = 0.88f + 0.56f * u;
            var r = (0.045f + 0.055f * u) * env;
            var c = new Color4b(Smoke.R, Smoke.G, Smoke.B, (int)(Smoke.A * env));
            RenderGraphic.PaintEllipse(mesh, new(x, y), new(r * 0.9f, r * 1.25f), frame, c, z);
            RenderGraphic.PaintEllipse(mesh, new(x + 0.03f * side, y + r * 0.65f), new(r * 0.65f, r * 0.95f), frame, c, z);
        }
    }

    private static void EmitSparks(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        mesh.Layer = z;
        for (var i = 0; i < Sparks.Length; i++)
        {
            var (speed, phase, sx, sy, drift, rise, size) = Sparks[i];
            var u = Frac(time * speed + phase);
            var env = MathF.Sin(MathF.Pow(u, 0.65f) * MathF.PI);
            if (env < 0.08f) continue;

            var x = sx + drift * u + 0.08f * MathF.Sin(u * 10f + phase * 14f);
            var y = sy + rise * u;
            var r = size * (0.4f + 0.75f * (1f - u));
            var color = u < 0.38f ? WhiteHot : (u < 0.74f ? Gold : Orange);
            var faded = new Color4b(color.R, color.G, color.B, (int)(color.A * env));

            // Sharp rising spark diamond stretched vertically along its upward streak
            var top = frame.TransformPoint(new(x, y + r * 1.7f, 0f));
            var bot = frame.TransformPoint(new(x, y - r * 1.2f, 0f));
            var left = frame.TransformPoint(new(x - r * 0.72f, y, 0f));
            var right = frame.TransformPoint(new(x + r * 0.72f, y, 0f));
            mesh.Triangle(top, left, bot, faded);
            mesh.Triangle(top, bot, right, faded);
        }
    }

    // --- Blazing Crowned Flame Head ---

    private static RenderGraphic FlameHead() => RenderGraphic.Dynamic(
        Rect2f.Create(new(-0.72f, -0.42f), new(0.60f, 1.15f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var previous = mesh.Layer;

            // 1. Wildly roaring crown of 5 tall licking flames shooting up off the head
            for (var i = 0; i < HeadTongues.Length; i++)
            {
                var t = HeadTongues[i];
                EmitFlameTongue(mesh, frame, layer + 0.006f, time, t.X, t.Y, t.W * 1.18f, t.H * 1.10f, t.Lean, t.Speed, t.Phase, Coal);
                EmitFlameTongue(mesh, frame, layer, time, t.X, t.Y, t.W, t.H, t.Lean, t.Speed, t.Phase + 0.25f, Crimson);
                EmitFlameTongue(mesh, frame, layer - 0.008f, time, t.X * 0.92f, t.Y, t.W * 0.65f, t.H * 0.78f, t.Lean * 0.85f, t.Speed, t.Phase + 0.55f, Orange);
                EmitFlameTongue(mesh, frame, layer - 0.014f, time, t.X * 0.82f, t.Y, t.W * 0.36f, t.H * 0.48f, t.Lean * 0.70f, t.Speed, t.Phase + 0.85f, Gold);
            }

            // 2. Molten pulsing head core (Coal -> Crimson -> Orange -> Gold -> warm WhiteHot inner glow behind eyes)
            EmitWobbleFlameOrb(mesh, frame, layer + 0.002f, time, 0.31f, 0.33f, 0f, Coal);
            EmitWobbleFlameOrb(mesh, frame, layer - 0.006f, time, 0.265f, 0.285f, 0.4f, Crimson);
            EmitWobbleFlameOrb(mesh, frame, layer - 0.014f, time, 0.215f, 0.235f, 0.8f, Orange);
            EmitWobbleFlameOrb(mesh, frame, layer - 0.020f, time, 0.155f, 0.175f, 1.2f, Gold);
            EmitWobbleFlameOrb(mesh, frame, layer - 0.024f, time, 0.095f, 0.110f, 1.7f, new(255, 244, 165, 210));

            // 3. Sculpted charred crimson eye recesses with incandescent white-gold eyes
            EmitBlazingEyes(mesh, frame, layer - 0.030f, time);

            // 4. Tiny bright sparks lifting off the blazing flame crown
            for (var i = 0; i < 4; i++)
            {
                var u = Frac(time * (1.15f + 0.15f * i) + i * 0.25f);
                var env = MathF.Sin(u * MathF.PI);
                if (env < 0.08f) continue;
                var sx = -0.26f + i * 0.16f + 0.07f * MathF.Sin(u * 9f + i * 2f);
                var sy = 0.56f + 0.52f * u;
                var r = 0.030f * (1f - 0.5f * u) * env;
                var c = new Color4b(255, 240, 140, (int)(245 * env));
                RenderGraphic.PaintEllipse(mesh, new(sx, sy), new(r * 0.7f, r * 1.4f), frame, c, layer - 0.034f);
            }

            mesh.Layer = previous;
        });

    private static void EmitBlazingEyes(LayeredMesh mesh, Frame3D frame, float z, float time)
    {
        var flare = 0.94f + 0.12f * MathF.Sin(time * 11.5f);
        // Sculpted fierce dark-char brow sockets
        EmitPoly(mesh, frame, z, EyeRecess,
            new(-0.085f, 0.074f), new(0.118f, 0.008f), new(0.044f, -0.078f), new(-0.056f, -0.038f));
        EmitPoly(mesh, frame, z, EyeRecess,
            new(0.140f, 0.004f), new(0.252f, 0.070f), new(0.226f, -0.058f), new(0.158f, -0.064f));
        // Blazing white-hot eyes
        EmitPoly(mesh, frame, z - 0.004f, EyeGlow,
            new(-0.046f, 0.034f * flare), new(0.100f, -0.006f), new(0.034f, -0.050f * flare), new(-0.020f, -0.024f));
        EmitPoly(mesh, frame, z - 0.004f, EyeGlow,
            new(0.158f, -0.006f), new(0.232f, 0.036f * flare), new(0.202f, -0.036f * flare), new(0.172f, -0.040f));
    }

    // --- Crackling Flame Arms & Roaring Fireball Fists ---

    private static RenderGraphic FireLimb(float length, float r0, float r1, float phase, bool far) =>
        RenderGraphic.Dynamic(Rect2f.Create(new(-0.28f, -0.10f), new(0.28f, length + 0.14f)),
            (mesh, frame, layer, in context) =>
            {
                var time = context.Time;
                var previous = mesh.Layer;
                var outer = far ? Coal : Coal;
                var mid = far ? Crimson : Orange;
                var core = far ? Orange : Gold;

                EmitFireStream(mesh, frame, layer, time, length, r0, r1, phase, 1.00f, outer);
                EmitFireStream(mesh, frame, layer - 0.006f, time, length, r0, r1, phase + 0.4f, 0.80f, Crimson);
                EmitFireStream(mesh, frame, layer - 0.012f, time, length, r0, r1, phase + 0.8f, 0.56f, mid);
                EmitFireStream(mesh, frame, layer - 0.018f, time, length, r0, r1, phase + 1.2f, 0.28f, core);

                // Small flickering flame wisp licking off the elbow/outer edge
                EmitFlameTongue(mesh, frame, layer - 0.004f, time, -r0 * 0.65f, length * 0.45f, 0.075f, 0.24f, -0.08f, 13f, phase + 1.5f, Orange);
                mesh.Layer = previous;
            });

    private static void EmitFireStream(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float length, float r0, float r1, float phase, float scale, Color4b color)
    {
        const int slices = 14;
        mesh.Layer = z;
        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= slices; i++)
        {
            var t = i / (float)slices;
            var y = -0.02f + (length + 0.04f) * t;
            var taper = MathF.Max(0f, MathF.Sin(t * MathF.PI));
            var w = (float.Lerp(r0, r1, t) + 0.026f * MathF.Sin(t * 11f - time * 12.5f + phase)) * (0.38f + 0.62f * MathF.Sqrt(taper)) * scale;
            var cx = 0.028f * MathF.Sin(t * 8f - time * 10.5f + phase) * taper;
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

    private static RenderGraphic FireFist(float phase, bool far) =>
        RenderGraphic.Dynamic(Rect2f.Create(new(-0.38f, -0.32f), new(0.38f, 0.56f)),
            (mesh, frame, layer, in context) =>
            {
                var time = context.Time;
                var previous = mesh.Layer;

                // 3 licking flame tongues shooting up off the roaring fireball fist
                EmitFlameTongue(mesh, frame, layer + 0.004f, time, -0.08f, 0.04f, 0.11f, 0.36f, -0.10f, 13.5f, phase + 0.2f, Crimson);
                EmitFlameTongue(mesh, frame, layer + 0.002f, time,  0.00f, 0.06f, 0.12f, 0.42f,  0.02f, 14.2f, phase + 1.6f, Orange);
                EmitFlameTongue(mesh, frame, layer + 0.004f, time,  0.09f, 0.04f, 0.10f, 0.32f,  0.10f, 12.8f, phase + 3.1f, Crimson);

                // Blazing incandescent fireball core
                EmitWobbleFlameOrb(mesh, frame, layer, time, 0.175f, 0.180f, phase, Coal);
                EmitWobbleFlameOrb(mesh, frame, layer - 0.006f, time, 0.148f, 0.152f, phase + 0.4f, Crimson);
                EmitWobbleFlameOrb(mesh, frame, layer - 0.012f, time, 0.118f, 0.120f, phase + 0.8f, Orange);
                EmitWobbleFlameOrb(mesh, frame, layer - 0.018f, time, 0.082f, 0.084f, phase + 1.2f, far ? Orange : Gold);
                RenderGraphic.PaintEllipse(mesh, new(0f, 0.01f), new(0.046f, 0.046f), frame, WhiteHot, layer - 0.022f);

                // 2 rising embers popping off the fireball fist
                for (var s = 0; s < 2; s++)
                {
                    var u = Frac(time * 1.4f + phase * 0.2f + s * 0.5f);
                    var env = MathF.Sin(u * MathF.PI);
                    if (env < 0.08f) continue;
                    var sx = (s == 0 ? -0.14f : 0.14f) + 0.06f * MathF.Sin(u * 9f + phase);
                    var sy = 0.06f + 0.42f * u;
                    var r = 0.026f * (1f - 0.45f * u) * env;
                    RenderGraphic.PaintEllipse(mesh, new(sx, sy), new(r * 0.75f, r * 1.35f), frame,
                        new Color4b(255, 224, 96, (int)(240 * env)), layer - 0.026f);
                }

                mesh.Layer = previous;
            });

    // --- Flame Primitives ---

    /// <summary>A sharp, flickering, teardrop-rooted flame tongue whipping upward from (bx, by) to a dancing pointed tip.</summary>
    private static void EmitFlameTongue(
        LayeredMesh mesh, Frame3D frame, float z, float time,
        float bx, float by, float baseWidth, float height, float leanX, float speed, float phase, Color4b color)
    {
        const int segs = 10;
        var hMod = height * (0.86f + 0.20f * MathF.Sin(time * speed + phase));
        mesh.Layer = z;

        Vector3f prevL = default, prevR = default;
        for (var i = 0; i <= segs; i++)
        {
            var u = i / (float)segs;
            var y = by + hMod * u;
            // Curves smoothly outward from its tucked root, then whips upward/inward like a rising flame tongue
            var whip = MathF.Sin(u * 4.8f - time * speed + phase) * (0.045f + 0.065f * u) * u;
            var cx = bx + leanX * MathF.Pow(MathF.Sin(u * 2.05f), 1.1f) + whip;
            // Teardrop width envelope: smoothly pinches into a rounded root at u=0 (no flat shelf) and tapers to a sharp tip at u=1
            var rootBulge = u < 0.22f ? MathF.Sin((u / 0.22f) * (MathF.PI * 0.5f)) : 1f;
            var tipTaper = MathF.Pow(1f - u, 1.32f);
            var halfW = baseWidth * rootBulge * tipTaper * (1f + 0.16f * MathF.Sin(u * 6f - time * speed * 0.8f));
            var left = frame.TransformPoint(new(cx - halfW, y, 0f));
            var right = frame.TransformPoint(new(cx + halfW, y, 0f));
            if (i > 0)
            {
                if (i == 1)
                {
                    mesh.Triangle(prevL, right, left, color);
                }
                else if (i == segs)
                {
                    var tip = frame.TransformPoint(new(cx, y, 0f));
                    mesh.Triangle(prevL, prevR, tip, color);
                }
                else
                {
                    mesh.Triangle(prevL, prevR, right, color);
                    mesh.Triangle(prevL, right, left, color);
                }
            }
            (prevL, prevR) = (left, right);
        }
    }

    private static void EmitWobbleFlameOrb(
        LayeredMesh mesh, Frame3D frame, float z, float time, float rx, float ry, float phase, Color4b color)
    {
        const int count = 20;
        var center = frame.TransformPoint(Vector3f.Zero);
        mesh.Layer = z;
        Vector3f first = default, prev = default;
        for (var i = 0; i <= count; i++)
        {
            var a = (i % count) * MathF.Tau / count;
            var flutter = 1f + 0.09f * MathF.Sin(3f * a - time * 11.5f + phase)
                             + 0.055f * MathF.Cos(5f * a + time * 14.0f - phase);
            var pt = frame.TransformPoint(new(rx * flutter * MathF.Cos(a), ry * flutter * MathF.Sin(a), 0f));
            if (i == 0) first = pt;
            else mesh.Triangle(center, prev, i == count ? first : pt, color);
            prev = pt;
        }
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
