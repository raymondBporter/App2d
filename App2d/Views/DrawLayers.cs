namespace App2d.Views;

/// <summary>
/// The order the world is drawn in, back to front. This list is the whole of it: every view puts what it draws on one of
/// these layers, and nothing else decides what covers what. Things on the same layer are drawn in the order they were made.
/// How the parts of one thing overlap each other is that thing's own business and does not appear here.
/// </summary>
public static class DrawLayers
{
    public const int Trees = 0;
    /// <summary>What stands behind the ground: the goal's flag.</summary>
    public const int Scenery = 1;
    public const int Terrain = 2;
    public const int BackGrass = 3;
    /// <summary>Placed objects and save points.</summary>
    public const int Props = 4;
    public const int Hero = 5;
    public const int Enemies = 6;
    /// <summary>Arrows, bolts and thrown rocks in flight.</summary>
    public const int Shots = 7;
    /// <summary>Hit sparks and the puff of an air jump.</summary>
    public const int Effects = 8;
    public const int FrontGrass = 9;
    public const int Spells = 10;
    /// <summary>The ring that confirms a save.</summary>
    public const int Feedback = 11;
}
