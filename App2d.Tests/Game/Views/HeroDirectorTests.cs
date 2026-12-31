using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Views;

public sealed class PersonAnimationDirectorTests
{
    private static readonly HeroMoves Moves = new(Roster.Hero);
    private static readonly PlayerState Standing = new() { HitPoints = 5, MaximumHitPoints = 5, IsGrounded = true, Facing = 1, Weapons = WeaponLoadout.Starting };
    private static readonly PlayerState StandingWithBow = Standing with { Weapons = new(WeaponId.Sword, WeaponId.Bow) };

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void DrawingBetweenTicksDoesNotChangeGait(int fps)
    {
        var baseline = Walk(0);
        Assert.True(baseline > 0);
        Assert.Equal(baseline, Walk(fps), 9);

        static double Walk(int rate)
        {
            var director = new HeroDirector(Moves, 1);
            var state = Standing with { LinearVelocity = new(director.RunThreshold + 1, 0) };
            double seconds = 0;
            for (var tick = 0; tick <= 120; tick++)
            {
                director.ApplyState(state, new(tick * .05f, 0), tick / 120d);
                seconds = director.Frame().Seconds;
                for (var f = tick * rate / 120; f < (tick + 1) * rate / 120; f++)
                    director.Advance(1f / rate);
            }
            return seconds;
        }
    }

    [Theory]
    [InlineData("sword", "attack", PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand)]
    [InlineData("spear", HeroCombat.SpearThrust, PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip)]
    [InlineData("falchion", "attack", PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand)]
    [InlineData("short-spear", HeroCombat.SpearThrust, PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip)]
    [InlineData("axe", HeroCombat.Overhead, PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand)]
    [InlineData("hammer", HeroCombat.Overhead, PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand)]
    [InlineData("wooden-club", HeroCombat.Overhead, PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand)]
    [InlineData("round-shield", HeroCombat.ShieldBash, PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip)]
    [InlineData("bow", "shoot", PersonSkeleton.BowHand, PersonSkeleton.LeftWeaponHand)]
    [InlineData("rock-bag", HeroCombat.Throw, PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip)]
    [InlineData("throwing-spears", HeroCombat.Throw, PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip)]
    public void EitherHandCarriesTheWeaponThroughItsAuthoredStrike(string weaponKey, string action, MountId rightGrip, MountId leftGrip)
    {
        WeaponId weapon = weaponKey;
        var clip = Moves.Action(action).Clip;
        var kind = weapon == WeaponId.Bow ? AttackKind.Shot : action == HeroCombat.Throw ? AttackKind.Throw : AttackKind.Melee;
        var elapsed = clip.Duration * .55f;
        var state = Standing with { Action = new(kind, elapsed, clip.Duration, action, weapon) };
        var right = new Driver().Step(state with { Weapons = new(WeaponId.None, weapon) });
        var left = new Driver().Step(state with { Weapons = new(weapon, WeaponId.None) });
        Assert.Equal(right.Gear, left.Gear);
        Assert.Equal(weapon, left.Gear);
        var point = WeaponCatalog.Get(weapon).Tip;
        var rightPose = CharacterPose.Sample(Moves.Skeleton, right.Clip, right.Seconds, overlays: [right.Overlay]);
        var leftPose = CharacterPose.Sample(Moves.Skeleton, left.Clip, left.Seconds, overlays: [left.Overlay]);
        Assert.InRange((rightPose.MountPoint(rightGrip, point) - leftPose.MountPoint(leftGrip, point)).Length(), 0, .0001f);
        Assert.NotEqual(leftPose.World[(int)PersonSkeleton.LeftHand], leftPose.World[(int)PersonSkeleton.RightHand]);
    }

    [Fact]
    public void SpellsTemporarilyShowBowOrHealingPose()
    {
        var d = new Driver();
        var state = StandingWithBow with
        {
            IsDrawingBow = true,
            DrawingWeapon = WeaponId.Bow,
            DrawProgress = .6f,
            Spells = new(90, 90)
        };
        var charging = d.Step(state);
        Assert.Equal(WeaponId.Bow, charging.Gear);
        Assert.Equal(Moves[HeroMoves.BowDraw].Name, charging.Overlay!.Value.Clip.Name);
        Assert.Equal(.6 * Moves[HeroMoves.BowDraw].Duration, charging.Overlay!.Value.Seconds, 5);
        var firing = d.Step(StandingWithBow with
        {
            Action = new(AttackKind.Shot, .03f, .2f, null, WeaponId.Bow)
        });
        Assert.Equal(WeaponId.Bow, firing.Gear);
        Assert.Equal(Moves[HeroMoves.BowShot].Name, firing.Overlay!.Value.Clip.Name);
        var healing = d.Step(Standing with
        {
            Spells = state.Spells with
            {
                ActiveSpell = SpellId.GreaterHeal,
                IsCasting = true,
                CastProgress = .7f
            }
        });
        Assert.Equal(HeroMoves.HealGather, healing.Key);
        Assert.Equal(WeaponId.Sword, healing.Gear);
        Assert.Equal(.7, healing.Seconds, 5);
        var blast = d.Step(Standing with { Spells = state.Spells with { ActiveSpell = SpellId.EnergyBolt, IsCasting = true, CastProgress = .5f } });
        Assert.Equal(HeroCombat.EnergyBlast, blast.Key);
        Assert.Equal(WeaponId.None, blast.Gear);
        Assert.Equal(blast.Clip.Duration / 2, blast.Seconds, 5);
        Assert.Equal(HeroMoves.Idle, d.Step(Standing).Key);
    }

    [Fact]
    public void DeepLandingCrouchIsReservedForHardImpacts()
    {
        var director = new HeroDirector(Moves) { HardLandingSpeed = 1045 };
        director.ApplyState(Standing with
        {
            LandingSpeedThisFrame = 760
        }, Vector2f.Zero, 1);
        Assert.Equal(HeroMoves.Idle, director.Frame().Key);
        director.ApplyState(Standing with
        {
            LandingSpeedThisFrame = 1060
        }, Vector2f.Zero, 2);
        Assert.Equal(HeroMoves.Land, director.Frame().Key);
        director.ApplyState(Standing, Vector2f.Zero, 2.5);
        Assert.Equal(HeroMoves.Idle, director.Frame().Key);
    }

    /// <summary>Feeds states at 120 Hz with a frame per tick, the way the client does; returns the last frame.</summary>
    private sealed class Driver
    {
        public HeroDirector Director { get; } = new(Moves);
        private long _tick;
        public Vector2f Feet;
        public CharacterFrame Step(PlayerState state, int ticks = 1)
        {
            CharacterFrame frame = default;
            for (var i = 0; i < ticks; i++)
            {
                _tick++;
                Feet += state.LinearVelocity / 120f;
                Director.ApplyState(state with
                {
                    Position = Feet
                }, Feet, _tick / 120.0);
                frame = Director.Frame();
            }
            return frame;
        }
    }

    [Fact]
    public void GroundMovementPicksIdleWalkAndRunAndAdvancesByDistance()
    {
        var d = new Driver();
        Assert.Equal(HeroMoves.Idle, d.Step(Standing, 10).Key);
        var walk = d.Step(Standing with
        {
            LinearVelocity = new(.3f, 0)
        }, 60);
        Assert.Equal(HeroMoves.Walk, walk.Key);
        var stride = Moves[HeroMoves.Walk].Stride(Moves.Skeleton).X;
        // Compare error directly: the shorter stride puts this value on a decimal rounding boundary.
        var expected = 59 * .3 / 120 / stride * Moves[HeroMoves.Walk].Duration;
        Assert.InRange(Math.Abs(expected - walk.Seconds), 0, 1e-6); // phase follows ground covered since the walk began
        Assert.True(walk.Planted);
        var run = d.Step(Standing with
        {
            LinearVelocity = new(d.Director.RunThreshold + .5f, 0)
        }, 30);
        Assert.Equal(HeroMoves.Run, run.Key);
        Assert.True(run.Planted);
        // At the game's full speed the run cannot keep pace: the cycle is capped and the feet stop pinning to the ground.
        var outrun = d.Step(Standing with
        {
            LinearVelocity = new(13, 0)
        }, 60);
        Assert.Equal(HeroMoves.Run, outrun.Key);
        Assert.False(outrun.Planted);
        Assert.InRange(outrun.Seconds - run.Seconds, 0, 60 / 120.0 * d.Director.MaxCadence + 1e-6);
        var stopped = d.Step(Standing, 1);
        Assert.Equal(HeroMoves.Idle, stopped.Key);
    }

    [Fact]
    public void AirLadderAndWallStatesPickTheirClips()
    {
        var d = new Driver();
        d.Step(Standing, 5);
        Assert.Equal(HeroMoves.Jump, d.Step(Standing with
        {
            IsGrounded = false,
            LinearVelocity = new(0, 5)
        }).Key);
        Assert.Equal(HeroMoves.Fall, d.Step(Standing with
        {
            IsGrounded = false,
            LinearVelocity = new(0, -5)
        }).Key);
        Assert.Equal(HeroMoves.Land, d.Step(Standing with
        {
            LandingSpeedThisFrame = 8
        }).Key);
        Assert.Equal(HeroMoves.WallGrip, d.Step(Standing with
        {
            IsGrounded = false,
            IsWallGripping = true
        }).Key);

        var climbing = Standing with
        {
            IsGrounded = false,
            IsClimbingLadder = true,
            LinearVelocity = new(0, 1.1f)
        };
        Assert.Equal(HeroMoves.ClimbOn, d.Step(climbing).Key);
        var climb = d.Step(climbing, 60);
        Assert.Equal(HeroMoves.Climb, climb.Key);
        Assert.InRange(climb.Seconds, .1, .4); // phase from height climbed, not the clock
        Assert.Equal(HeroMoves.Climb, d.Step(climbing with
        {
            LinearVelocity = Vector2f.Zero
        }, 30).Key);
        Assert.Equal(HeroMoves.ClimbOff, d.Step(Standing).Key);
        Assert.Equal(HeroMoves.Idle, d.Step(Standing, 40).Key);
    }

    [Fact]
    public void RecoveryStartsOnTheTickEvenWhenNobodyReadsTheSwing()
    {
        var director = new HeroDirector(Moves);
        var cut = Moves.Action(null);
        director.ApplyState(Standing with { Action = new(AttackKind.Melee, .1f, cut.Clip.Duration, cut.Name, WeaponId.Sword) }, default, 1);
        director.ApplyState(Standing, default, 1.1);
        director.ApplyState(Standing, default, 1.2);
        var frame = director.Frame();
        Assert.Equal(cut.Recovery!.Name, frame.Key);
        Assert.Equal(.1, frame.Seconds, 6);
        Assert.Equal(frame, director.Frame());
    }

    [Fact]
    public void ResetForgetsThePreviousLadderAndDash()
    {
        var director = new HeroDirector(Moves);
        var climbing = Standing with { IsClimbingLadder = true, IsGrounded = false };
        director.ApplyState(climbing, default, 1);
        director.Reset();
        director.ApplyState(Standing, default, 2);
        Assert.Equal(HeroMoves.Idle, director.Frame().Key);
        var dashing = Standing with { IsDashing = true };
        director.ApplyState(dashing, default, 3);
        director.Reset();
        director.ApplyState(dashing, default, 4);
        Assert.Equal(0, director.Frame().Seconds);
    }

    [Fact]
    public void DownwardSwingReturnsToTheSheatheRole()
    {
        var driver = new Driver();
        var frame = driver.Step(Standing with { Action = new(AttackKind.Downward, .1f, .25f, null, WeaponId.Sword) });
        Assert.Equal(HeroMoves.DownAttack, frame.Key);
        Assert.Equal(HeroMoves.Sheathe, driver.Step(Standing).Key);
    }

    [Fact]
    public void SwordSwingsPlayTheHeroActionGameplayNamesThenItsRecovery()
    {
        var d = new Driver();
        d.Step(Standing, 5);
        var cut = Moves.Action(null);
        var backhand = Moves.Action(cut.Next);
        var forehand = Moves.Action(backhand.Next);
        static PlayerState Swinging(CharacterAction action, float elapsed = 0) => Standing with
        {
            Action = new(AttackKind.Melee, elapsed, action.Clip.Duration, action.Name, WeaponId.Sword)
        };
        Assert.Equal(cut.Clip.Name, d.Step(Swinging(cut)).Key);
        var mid = d.Step(Swinging(cut, cut.Clip.Duration / 2));
        Assert.Equal(cut.Clip.Duration / 2, mid.Seconds, 3); // the controller's timing maps onto the clip
        Assert.True(mid.Gear == WeaponId.Sword && mid.Clip.SwordInHand((float)mid.Seconds));
        // A chained swing starts on the same tick the last one ends: the action changes while melee stays active.
        Assert.Equal(backhand.Clip.Name, d.Step(Swinging(backhand)).Key);
        Assert.Equal(forehand.Clip.Name, d.Step(Swinging(forehand)).Key);
        Assert.Equal(0, d.Step(Swinging(forehand)).Seconds, 3);
        d.Step(Standing);
        Assert.Equal(forehand.Recovery!.Name, d.Director.Key); // the forehand's own put-away
        Assert.Equal(HeroMoves.Idle, d.Step(Standing, 80).Key);
        Assert.Equal(cut.Clip.Name, d.Step(Swinging(cut)).Key);
    }

    [Fact]
    public void SwordRecoveryIsNotInterruptedByAnEarlierLanding()
    {
        var d = new Driver();
        d.Step(Standing with
        {
            LandingSpeedThisFrame = 8
        });
        var cut = Moves.Action(null);
        d.Step(Standing with
        {
            Action = new(AttackKind.Melee, .1f, cut.Clip.Duration, cut.Name, WeaponId.Sword)
        });
        for (var i = 0; i < 45; i++)
        {
            var frame = d.Step(Standing);
            Assert.Equal(cut.Recovery!.Name, frame.Key);
            Assert.True(frame.PropClip.SwordInHand((float)frame.PropSeconds));
            Assert.Equal(i / 120.0, frame.PropSeconds, 5);
        }
    }

    [Fact]
    public void SwordRecoveryKeepsItsClockAndAttachmentThroughMovementAndLanding()
    {
        var d = new Driver();
        var cut = Moves.Action(null);
        d.Step(Standing with
        {
            Action = new(AttackKind.Melee, .1f, cut.Clip.Duration, cut.Name, WeaponId.Sword)
        });
        var recovery = cut.Recovery!;
        var home = recovery.Marker(WeaponMarkers.Sheathe)!.Value;
        for (var i = 0; i < 60; i++)
        {
            var state = i < 15 ? Standing with
            {
                LinearVelocity = new(4, 0)
            }
                : i < 30 ? Standing with
                {
                    IsGrounded = false,
                    LinearVelocity = new(-4, -2),
                    Facing = -1
                }
                : Standing;
            var frame = d.Step(state);
            if (i / 120.0 >= recovery.Duration)
            {
                Assert.Equal(HeroMoves.Idle, frame.Key);
                continue;
            }
            Assert.Equal(recovery.Name, frame.PropClip.Name);
            Assert.Equal(i / 120.0, frame.PropSeconds, 5);
            Assert.Equal(i / 120.0 < home, frame.PropClip.SwordInHand((float)frame.PropSeconds));
            if (i < 30)
            {
                Assert.NotEqual(recovery.Name, frame.Key);
                Assert.Contains(PersonSkeleton.SwordHand, frame.Overlay!.Value.Mask.Mounts);
                Assert.DoesNotContain(PersonSkeleton.Hips, frame.Overlay!.Value.Mask.Joints);
            }
        }
    }

    [Fact]
    public void SwordSwingsLayerOverTheLegsOnceTheBodyMoves()
    {
        var d = new Driver();
        var cut = Moves.Action(null);
        PlayerState Swinging(PlayerState state, float elapsed) => state with
        {
            Action = new(AttackKind.Melee, elapsed, cut.Clip.Duration, cut.Name, WeaponId.Sword)
        };
        var standing = d.Step(Swinging(Standing, 0));
        Assert.Equal(cut.Clip.Name, standing.Key);
        Assert.Null(standing.Overlay);
        var running = d.Step(Swinging(Standing with
        {
            LinearVelocity = new(4, 0)
        }, .05f));
        Assert.Equal(HeroMoves.Run, running.Key);
        Assert.Equal(cut.Clip.Name, running.PropClip.Name);
        Assert.Same(PersonSkeleton.UpperBody, running.Overlay!.Value.Mask);
        // Stopping mid-swing keeps the legs' own pose rather than snapping back to the swing's planted stance.
        Assert.Equal(HeroMoves.Idle, d.Step(Swinging(Standing, .1f)).Key);
        var airborne = d.Step(Swinging(Standing with
        {
            IsGrounded = false,
            LinearVelocity = new(0, 3)
        }, 0));
        Assert.Equal(HeroMoves.Jump, airborne.Key);
        Assert.Equal(cut.Clip.Name, airborne.Overlay!.Value.Clip.Name);
    }

    [Fact]
    public void BowShotsLayerTheArmsOverWhateverTheLegsAreDoing()
    {
        var d = new Driver();
        var shot = new AttackState(AttackKind.Shot, .05f, .2f, null, WeaponId.Bow);
        var walking = d.Step(StandingWithBow with
        {
            LinearVelocity = new(.3f, 0),
            Action = shot
        });
        Assert.Equal(HeroMoves.Walk, walking.Key);
        Assert.Equal(Moves[HeroMoves.BowShot].Name, walking.Overlay!.Value.Clip.Name);
        Assert.Same(PersonSkeleton.UpperBody, walking.Overlay!.Value.Mask);
        var wall = d.Step(StandingWithBow with
        {
            IsGrounded = false,
            IsWallGripping = true,
            Action = shot
        });
        Assert.Equal(HeroMoves.BowWallShot, wall.Key);
    }

    [Fact]
    public void ReactionsWinOverEverythingAndDeathHolds()
    {
        var d = new Driver();
        d.Step(Standing, 5);
        d.Director.PlayHit();
        Assert.Equal(HeroMoves.Hit, d.Step(Standing with
        {
            LinearVelocity = new(.3f, 0)
        }).Key);
        Assert.Equal(HeroMoves.Walk, d.Step(Standing with
        {
            LinearVelocity = new(.3f, 0)
        }, 60).Key);
        d.Director.PlayDeath();
        var dead = Standing with
        {
            HitPoints = 0
        };
        Assert.Equal(HeroMoves.Death, d.Step(dead).Key);
        Assert.True(d.Step(dead, 400).Seconds >= Moves[HeroMoves.Death].Duration);
        d.Director.Reset();
        Assert.Equal(HeroMoves.Idle, d.Step(Standing).Key);
    }
}
