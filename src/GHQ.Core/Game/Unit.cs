namespace GHQ.Core.Game;

public enum Side
{
    Blue,
    Red,
}

/// <summary>A unit on the map. Placeholder shape until the order of battle model lands.</summary>
public sealed record Unit(string Id, string Name, Side Side, GeoPosition Position);
