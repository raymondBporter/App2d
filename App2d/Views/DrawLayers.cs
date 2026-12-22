namespace App2d.Views;

/// <summary>
/// The order the world is drawn in, back to front. This list is the whole of it: every view puts what it draws on one of
/// these layers, and nothing else decides what covers what. Things on the same layer are drawn in the order they were made.
/// How the parts of one thing overlap each other is that thing's own business and does not appear here.
/// </summary>
public static class DrawLayers
{
    public const int Trees = 0;
    /// <summary>The walls of caves and rooms, which hide the trees behind them, and the goal's flag in front of those.</summary>
    public const int BackWalls = 1;
    public const int Terrain = 2;
    public const int BackGrass = 3;
    /// <summary>Placed objects and save points.</summary>
    public const int Props = 4;
    /// <summary>A rider's far leg, which hangs behind the mount.</summary>
    public const int RiderFarSide = 5;
    /// <summary>Animals the player rides: in front of the rider's far leg and behind the rest of the rider.</summary>
    public const int Mounts = 6;
    public const int Hero = 7;
    public const int Enemies = 8;
    /// <summary>Arrows, rocks and spears in flight.</summary>
    public const int Shots = 9;
    /// <summary>Hit sparks and the puff of an air jump.</summary>
    public const int Effects = 10;
    public const int FrontGrass = 11;
    public const int Spells = 12;
    /// <summary>The ring that confirms a save.</summary>
    public const int Feedback = 13;
}
