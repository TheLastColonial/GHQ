using GHQ.Core.Game;

namespace GHQ.Core.Tests;

public class GameSessionTests
{
    [Fact]
    public void MoveUnit_updates_position()
    {
        var game = DemoScenario.Create("g1");
        var to = new GeoPosition(50.0, 9.0);

        var moved = game.MoveUnit("blue-1", to);

        Assert.NotNull(moved);
        Assert.Equal(to, moved.Position);
        Assert.Equal(to, game.Units.Single(u => u.Id == "blue-1").Position);
    }

    [Fact]
    public void MoveUnit_returns_null_for_unknown_unit()
    {
        var game = DemoScenario.Create("g1");
        Assert.Null(game.MoveUnit("nope", new GeoPosition(0, 0)));
    }

    [Fact]
    public void Constructor_rejects_duplicate_unit_ids()
    {
        var u = new Unit("a", "A", Side.Blue, new GeoPosition(0, 0));
        Assert.Throws<ArgumentException>(() => new GameSession("g", [u, u]));
    }

    [Fact]
    public void Registry_returns_same_game_for_same_id()
    {
        var registry = new GameRegistry(DemoScenario.Create);
        Assert.Same(registry.GetOrCreate("x"), registry.GetOrCreate("x"));
        Assert.Null(registry.Find("y"));
    }
}
