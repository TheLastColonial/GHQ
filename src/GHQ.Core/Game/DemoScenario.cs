namespace GHQ.Core.Game;

/// <summary>A throwaway starting position so the scaffold has something to show: the Fulda Gap.</summary>
public static class DemoScenario
{
    public static GameSession Create(string gameId) => new(gameId,
    [
        new Unit("blue-1", "1st Bn (Blue)", Side.Blue, new GeoPosition(50.55, 9.68)),
        new Unit("blue-2", "2nd Bn (Blue)", Side.Blue, new GeoPosition(50.50, 9.60)),
        new Unit("red-1", "1st Bn (Red)", Side.Red, new GeoPosition(50.62, 9.95)),
        new Unit("red-2", "2nd Bn (Red)", Side.Red, new GeoPosition(50.70, 9.90)),
    ]);
}
