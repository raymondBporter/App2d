using App2d.Core.Validation;
using App2d.Simulation.Level;

namespace App2d.Views.Audio;

/// <summary>Picks the music for the zone the player is in, after a short dwell so a border does not make it chatter.</summary>
public sealed class MusicDirector(Soundtrack soundtrack, Action<string, string> select)
{
    public const float ZoneDwellSeconds = .75f;
    private MusicSelection? _candidate;
    private float _candidateSeconds;
    private string _pieceOverride = "auto", _moodOverride = "auto";
    public Zone? CurrentZone { get; private set; }
    public MusicSelection? CurrentSelection { get; private set; }

    public string PieceOverride
    {
        get => _pieceOverride;
        set
        {
            if (value != "auto" && !soundtrack.Cues.ContainsKey(value))
            {
                throw new ArgumentException("Use auto, or a cue ID from music_status.");
            }

            if (value != "auto" && _moodOverride != "auto")
            {
                soundtrack.Validate(new(value, _moodOverride));
            }

            _pieceOverride = value;
        }
    }
    public string MoodOverride
    {
        get => _moodOverride;
        set
        {
            if (value != "auto" && soundtrack.Cues.Values.Any(c => !c.Moods.ContainsKey(value)))
            {
                throw new ArgumentException("Use auto, explore, drive or combat.");
            }

            _moodOverride = value;
        }
    }

    public void Update(ReadOnlySpan<Zone> zones, Vector2f playerPosition, float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        CurrentZone = Zone.FindAt(zones, playerPosition);
        var authored = soundtrack.ForZone(CurrentZone);
        var desired = new MusicSelection(
            _pieceOverride == "auto" ? authored.Piece : _pieceOverride,
            _moodOverride == "auto" ? authored.Mood : _moodOverride);
        if (desired != _candidate)
        {
            _candidate = desired;
            _candidateSeconds = 0;
        }
        else
        {
            _candidateSeconds += deltaSeconds;
        }
        if (desired == CurrentSelection || (CurrentSelection is not null && _candidateSeconds < ZoneDwellSeconds))
        {
            return;
        }

        soundtrack.Validate(desired);
        select(desired.Piece, desired.Mood);
        CurrentSelection = desired;
    }
}
