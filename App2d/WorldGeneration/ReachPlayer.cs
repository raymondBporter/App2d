using App2d.Simulation.Player;

namespace App2d.WorldGeneration;

/// <summary>
/// Stands in for the real player. It repeats, tick by tick, what <see cref="PlayerLocomotion"/> and the physics world do with a
/// body on still ground, but without a world to run, so that a whole zone takes a moment. What it does, the real player must
/// do as well: a test compares them. Where a rounding error would decide, it makes no claim.
/// </summary>
internal sealed class ReachPlayer(ReachTerrain terrain, Traversal traversal)
{
    private const float Seconds = World.TickSeconds;
    /// <summary>Longer than a fall through the highest map.</summary>
    private const int LongestFlight = 1_200;
    /// <summary>Longer than it takes to creep off a tile.</summary>
    private const int LongestWalk = 120;
    private const int PositionIterations = 2;
    /// <summary>A body that bobs is back where it was after this many ticks.</summary>
    private const int BobTicks = 4;
    private const float PlankSlop = 2f;
    /// <summary>Lengths this close to each other may compare either way in the real world, at the far end of a long map.</summary>
    private const float Doubt = 0.05f;
    /// <summary>The part of a tile that its spikes leave free at either side and above.</summary>
    private const float SpikeInset = 0.1f;

    private readonly float _tile = terrain.TileSize;
    private readonly float _halfWidth = traversal.PlayerColliderSize.X / 2f;
    private readonly float _halfHeight = traversal.PlayerColliderSize.Y / 2f;
    private readonly float _runSpeed = traversal.RunSpeed;
    private readonly float _groundStep = traversal.GroundAcceleration * Seconds;
    private readonly float _airStep = traversal.AirAcceleration * Seconds;
    private readonly float _gravity = traversal.Gravity;
    private readonly float _apexGravity = traversal.Gravity * traversal.ApexGravityScale;
    private readonly float _apexSpeed = traversal.ApexVelocityThreshold;
    private readonly float _dragSpeed = traversal.MaximumFallSpeed * traversal.FallDragStartFraction;
    /// <summary>How far around its body the player feels for floors and walls.</summary>
    private readonly float _feel = MathF.Max(traversal.LandingSnapDistance, traversal.WallGripProbeDistance);

    private readonly (int Box, Side Side, float Depth, bool IsClose)[] _hits = new (int, Side, float, bool)[32];
    private readonly (int Box, Side Side)[] _contacts = new (int, Side)[32];
    private int _contactCount;
    // The middle of the body, and its speed.
    private float _x, _y, _speedX, _speedY;
    private bool _grounded;
    /// <summary>The box under a body on the ground.</summary>
    private int _support;
    /// <summary>The height of the planks being dropped through, or NaN.</summary>
    private float _ignored;
    /// <summary>How long a press of jump still turns into a jump off a wall with handholds.</summary>
    private float _wallJumpSeconds;
    /// <summary>The body left the grid, met spikes, gripped a wall or hung on a rounding error: whatever follows proves nothing.</summary>
    private bool _lost;

    /// <summary>The way a box pushes the body out of itself.</summary>
    private enum Side { Up, Down, Left, Right }

    /// <summary>
    /// Where the player comes down after a jump, a fall or a drop, or null when that is nowhere to stand. A jump ends where the
    /// feet first touch something.
    /// </summary>
    public Vector2i? Land(ReachMoveKind kind, Vector2i from, int direction, JumpScript script)
    {
        var start = script.RunUp ? new Vector2i(from.X - direction, from.Y) : from;
        if (!Bobs(start))
        {
            return Land(kind, start, from, direction, script, 0);
        }

        var place = Land(kind, start, from, direction, script, 1);
        for (var ticks = 2; ticks <= BobTicks && place is not null; ticks++)
        {
            place = Land(kind, start, from, direction, script, ticks) == place ? place : null;
        }

        return place;
    }

    /// <summary>
    /// Whether two boxes carry a place. Both push the body up, so it never comes to rest there. It bobs a little, and a move is
    /// only good if it works at every point of the bobbing.
    /// </summary>
    private bool Bobs(Vector2i place) => terrain.CanStand(place.X, place.Y) && terrain.BoxesAt(place.X, place.Y - 1).Length > 1;

    private Vector2i? Land(ReachMoveKind kind, Vector2i start, Vector2i from, int direction, JumpScript script, int waitTicks)
    {
        var jumps = kind == ReachMoveKind.Jump;
        if (!terrain.CanStand(from.X, from.Y))
        {
            Hang(from);
            _speedX = jumps && script.Steers(0f) ? direction * _runSpeed : 0f;
        }
        else
        {
            Place(MiddleOf(start.X), start.Y * _tile, grounded: true);
            for (var tick = 0; tick < waitTicks; tick++)
            {
                Step(0);
            }

            if (_lost)
            {
                return null;
            }

            if (kind == ReachMoveKind.Drop)
            {
                _grounded = false;
                _ignored = from.Y * _tile;
                _speedY = -traversal.OneWayDropSpeed;
            }
            else if (script.RunUp)
            {
                RunUp(MiddleOf(from.X), direction);
            }
            else if (!jumps)
            {
                WalkOff(direction, creeps: !script.Steers(0f));
            }
        }

        return _lost ? null : Fly(direction, script, jumps);
    }

    /// <summary>Runs until the middle of the body is past a mark.</summary>
    private void RunUp(float mark, int direction)
    {
        for (var walked = 0; !_lost && (_x - mark) * direction <= 0f; walked++)
        {
            Step(direction);
            _lost |= !_grounded || walked == LongestWalk;
        }
    }

    /// <summary>Walks off the edge of a floor. A player that creeps goes one tick on and one tick off, and so falls right beside the edge.</summary>
    private void WalkOff(int direction, bool creeps)
    {
        for (var walked = 0; !_lost && _grounded; walked++)
        {
            Step(creeps && walked % 2 == 1 ? 0 : direction);
            _lost |= walked == LongestWalk;
        }
    }

    /// <summary>Hangs with the feet at the bottom of a cell, or as near as the ladder's end lets the player climb.</summary>
    private void Hang(Vector2i cell)
    {
        Place(MiddleOf(cell.X), MathF.Min(cell.Y * _tile, (terrain.LadderTop(cell.X, cell.Y) * _tile) - _halfHeight), grounded: false);
        // The tip of a branch beside the ladder can hold a foot, and then the player no longer hangs.
        _lost = !terrain.BoxesAt(cell.X, cell.Y - 1).IsEmpty;
    }

    private void Place(float x, float feet, bool grounded)
    {
        (_x, _y, _speedX, _speedY) = (x, feet + _halfHeight, 0f, 0f);
        (_grounded, _ignored, _wallJumpSeconds, _lost) = (grounded, float.NaN, 0f, false);
    }

    private Vector2i? Fly(int direction, JumpScript script, bool jumps)
    {
        for (var tick = 0; tick < LongestFlight; tick++)
        {
            Step(script.Steers(tick * Seconds) ? direction : 0, jumps && tick == 0, jumps);
            if (_lost)
            {
                return null;
            }

            // The end of a box in a sheer wall holds the player for a moment too, but that is no place to stand. A jump that
            // was caught there is over. A fall goes on.
            if (_grounded)
            {
                var floor = FindFloor();
                if (floor is not null || jumps)
                {
                    return floor;
                }
            }
        }

        return null;
    }

    /// <summary>The place to stand under the body, or right beside it when it stands on the last bit of a floor.</summary>
    private Vector2i? FindFloor()
    {
        var row = (int)MathF.Round(terrain.Box(_support).Top / _tile);
        var middle = CellOf(_x);
        if (terrain.CanStand(middle, row))
        {
            return new(middle, row);
        }

        for (var x = middle - 1; x <= middle + 1; x += 2)
        {
            if (terrain.CanStand(x, row) && terrain.BoxesAt(x, row - 1).Contains(_support))
            {
                return new(x, row);
            }
        }

        return null;
    }

    private float MiddleOf(int column) => (column + 0.5f) * _tile;

    private int CellOf(float position) => (int)MathF.Floor(position / _tile);

    /// <summary>One tick of the game, in the order in which the player and the physics world take it.</summary>
    private void Step(int steer, bool jump = false, bool jumpHeld = false)
    {
        _wallJumpSeconds = jump ? traversal.JumpBufferDuration : _wallJumpSeconds - Seconds;
        if (CatchesGrip(steer))
        {
            _lost = true;
            return;
        }

        _speedX = Realf.MoveTowards(_speedX, steer * _runSpeed, _grounded ? _groundStep : _airStep);
        if (jump)
        {
            _speedY = traversal.JumpSpeed;
            _grounded = false;
        }

        var gravity = jumpHeld && !_grounded && MathF.Abs(_speedY) < _apexSpeed ? _apexGravity : _gravity;
        var (startX, startY, startSpeed) = (_x, _y, _speedY);
        _speedY = _speedY - (gravity * Seconds) >= -_dragSpeed ? _speedY - (gravity * Seconds) : traversal.AdvanceVerticalSpeed(_speedY, gravity, Seconds);
        _x += _speedX * Seconds;
        _y += _speedY * Seconds;
        _grounded = false;

        _lost = LeavesGrid();
        if (_lost || IsClear())
        {
            return;
        }

        Collide(startY);
        if (startSpeed > 0f && Touches(Side.Down))
        {
            SlipPastCorner(startX, startY, startSpeed - (gravity * Seconds), steer);
        }

        // A body can be wedged into a gap that is a little too low for it. That is no way to go.
        _lost |= LeavesGrid() || TouchesSpikes() || (Touches(Side.Up) && Touches(Side.Down));
        if (!_lost)
        {
            FindSupport();
            _lost |= CatchesGrip(steer);
        }
    }

    private bool LeavesGrid() => _y < _halfHeight || CellOf(_x - _halfWidth - _feel) < terrain.Left || CellOf(_x + _halfWidth + _feel) >= terrain.Right;

    /// <summary>Whether there is nothing to touch or feel, as in most of a flight.</summary>
    private bool IsClear()
    {
        var (last, bottom, top) = (CellOf(_x + _halfWidth + _feel), Math.Max(0, CellOf(_y - _halfHeight - _feel)), CellOf(_y + _halfHeight));
        for (var column = CellOf(_x - _halfWidth - _feel); column <= last; column++)
        {
            if (!terrain.IsClear(column, bottom, top))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Pushes the body out of the boxes it is in, each by its shortest way, and stops it against them.</summary>
    private void Collide(float startY)
    {
        _contactCount = 0;
        for (var iteration = 0; iteration < PositionIterations; iteration++)
        {
            var (hits, pushed, lifts, planks) = (FindHits(_x, _y), false, 0, 0);
            var isFalling = _speedY <= 0f && _y <= startY;
            for (var index = 0; index < hits; index++)
            {
                var (box, side, depth, isClose) = _hits[index];
                var isPlank = terrain.Box(box).IsPlank;
                if (depth <= 0f || (isPlank && !(isFalling && CanLandOn(box, isClose ? Side.Up : side, startY))))
                {
                    continue;
                }

                lifts += side == Side.Up ? 1 : 0;
                planks += isPlank ? 1 : 0;
                if (isPlank && _y > startY)
                {
                    // The other boxes have already pushed the body up, and a plank lets go of what rises.
                    continue;
                }

                pushed = true;
                _lost |= isClose;
                AddContact(box, side);
                (_x, _y) = side switch
                {
                    Side.Up => (_x, _y + depth),
                    Side.Down => (_x, _y - depth),
                    Side.Left => (_x - depth, _y),
                    _ => (_x + depth, _y),
                };
            }

            // Any two of three boxes push the body up so far that a plank among them counts only if its turn came before that.
            // The order in which the physics world takes them is not known here.
            _lost |= planks > 0 && lifts > 2;
            if (!pushed)
            {
                break;
            }
        }

        for (var index = 0; index < _contactCount; index++)
        {
            switch (_contacts[index].Side)
            {
                case Side.Up: _speedY = MathF.Max(0f, _speedY); break;
                case Side.Down: _speedY = MathF.Min(0f, _speedY); break;
                case Side.Left: _speedX = MathF.Min(0f, _speedX); break;
                default: _speedX = MathF.Max(0f, _speedX); break;
            }
        }
    }

    /// <summary>Whether a plank stops a falling body: only one that comes from above it.</summary>
    private bool CanLandOn(int plank, Side side, float startY) =>
        side == Side.Up && !IsIgnored(terrain.Box(plank)) && startY - _halfHeight >= terrain.Box(plank).Top - PlankSlop;

    private bool IsIgnored(in ReachBox box) => box.IsPlank && box.Top == _ignored;

    private void AddContact(int box, Side side)
    {
        for (var index = 0; index < _contactCount; index++)
        {
            if (_contacts[index].Box == box)
            {
                _contacts[index].Side = side;
                return;
            }
        }

        _contacts[_contactCount++] = (box, side);
    }

    private bool Touches(Side side)
    {
        for (var index = 0; index < _contactCount; index++)
        {
            if (_contacts[index].Side == side)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Lists the boxes that a body with its middle at a place would be in or right against, with the shortest way out of each and
    /// whether another way is as short.
    /// </summary>
    private int FindHits(float x, float y)
    {
        var (bodyLeft, bodyRight, bodyBottom, bodyTop) = (x - _halfWidth, x + _halfWidth, y - _halfHeight, y + _halfHeight);
        var (lastColumn, lastRow) = (Math.Min(terrain.Right - 1, CellOf(bodyRight + Doubt)), CellOf(bodyTop + Doubt));
        var count = 0;
        for (var column = Math.Max(terrain.Left, CellOf(bodyLeft - Doubt)); column <= lastColumn; column++)
        {
            for (var row = Math.Max(0, CellOf(bodyBottom - Doubt)); row <= lastRow; row++)
            {
                foreach (var number in terrain.BoxesAt(column, row))
                {
                    ref readonly var box = ref terrain.Box(number);
                    var (up, down, left, right) = (box.Top - bodyBottom, bodyTop - box.Bottom, bodyRight - box.Left, box.Right - bodyLeft);
                    var (high, wide) = (MathF.Min(up, down), MathF.Min(left, right));
                    var depth = MathF.Min(high, wide);
                    if (depth > -Doubt && !IsListed(number, count))
                    {
                        var side = depth == up ? Side.Up : depth == down ? Side.Down : depth == left ? Side.Left : Side.Right;
                        _hits[count++] = (number, side, depth, depth > Doubt && MathF.Abs(high - wide) < Doubt);
                    }
                }
            }
        }

        return count;
    }

    private bool IsListed(int box, int count)
    {
        for (var index = 0; index < count; index++)
        {
            if (_hits[index].Box == box)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A head that only just meets the corner of a ceiling slips past it and goes on rising.</summary>
    private void SlipPastCorner(float startX, float startY, float speedY, int steer)
    {
        if (speedY <= 0f)
        {
            return;
        }

        var first = steer != 0 ? steer : _speedX < 0f ? -1 : 1;
        var y = startY + (speedY * Seconds);
        for (var distance = 1; distance <= traversal.UpwardCornerCorrection; distance++)
        {
            var x = IsFree(startX + (first * distance), y) ? startX + (first * distance) : startX - (first * distance);
            if (IsFree(x, y))
            {
                (_x, _y, _speedY) = (x, y, speedY);
                return;
            }
        }
    }

    private bool IsFree(float x, float y)
    {
        for (var index = FindHits(x, y) - 1; index >= 0; index--)
        {
            if (!terrain.Box(_hits[index].Box).IsPlank)
            {
                _lost |= _hits[index].Depth < Doubt;
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether the body stands on something, or is close enough above it to be set down on it.</summary>
    private void FindSupport()
    {
        for (var index = 0; index < _contactCount; index++)
        {
            if (_contacts[index].Side == Side.Up)
            {
                _grounded = true;
                _support = _contacts[index].Box;
                return;
            }
        }

        // The top of every box is the top of a row of cells, so only one row can end within reach under the feet.
        var feet = _y - _halfHeight;
        var row = CellOf(feet - traversal.LandingSnapDistance);
        var floor = (row + 1) * _tile;
        if (_speedY > 0f || row < 0 || feet < floor - 0.01f)
        {
            return;
        }

        var brushes = false;
        for (var column = CellOf(_x - _halfWidth - Doubt); column <= CellOf(_x + _halfWidth + Doubt); column++)
        {
            foreach (var number in terrain.BoxesAt(column, row))
            {
                ref readonly var box = ref terrain.Box(number);
                if (box.Top != floor || IsIgnored(box))
                {
                    continue;
                }

                if (box.Left < _x + _halfWidth - Doubt && box.Right > _x - _halfWidth + Doubt)
                {
                    _grounded = true;
                    _support = number;
                    if (feet - floor > traversal.GroundProbeDistance)
                    {
                        _y = floor + _halfHeight;
                        _speedY = 0f;
                    }

                    return;
                }

                brushes |= box.Left <= _x + _halfWidth + Doubt && box.Right >= _x - _halfWidth - Doubt;
            }
        }

        _lost |= brushes;
    }

    /// <summary>
    /// Whether the player would hold on to a wall with handholds, or jump off it. Those are ways of their own, and no move here
    /// may need one.
    /// </summary>
    private bool CatchesGrip(int steer)
    {
        if (!terrain.HasGrips || steer == 0 || _grounded || (_speedY > 0f && _wallJumpSeconds <= 0f))
        {
            return false;
        }

        var side = _x + (steer * _halfWidth);
        var column = CellOf(side + (steer * traversal.WallGripProbeDistance));
        if (column < terrain.Left || column >= terrain.Right)
        {
            return false;
        }

        for (var row = Math.Max(0, CellOf(_y - _halfHeight)); row <= CellOf(_y + _halfHeight); row++)
        {
            foreach (var number in terrain.BoxesAt(column, row))
            {
                ref readonly var box = ref terrain.Box(number);
                if (box.IsGrip && MathF.Min(_y + _halfHeight, box.Top) - MathF.Max(_y - _halfHeight, box.Bottom) >= traversal.WallGripMinimumOverlap)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool TouchesSpikes()
    {
        var inset = _tile * SpikeInset;
        for (var column = CellOf(_x - _halfWidth); column <= CellOf(_x + _halfWidth); column++)
        {
            for (var row = CellOf(_y - _halfHeight); row <= CellOf(_y + _halfHeight); row++)
            {
                if (terrain.HasSpikes(column, row) &&
                    _x + _halfWidth >= (column * _tile) + inset - Doubt && _x - _halfWidth <= ((column + 1) * _tile) - inset + Doubt &&
                    _y - _halfHeight <= ((row + 1) * _tile) - inset + Doubt)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
