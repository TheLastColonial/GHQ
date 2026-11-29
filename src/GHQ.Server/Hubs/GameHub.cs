using GHQ.Core.Game;
using Microsoft.AspNetCore.SignalR;

namespace GHQ.Server.Hubs;

public sealed record UnitDto(string Id, string Name, string Side, double Lat, double Lng)
{
    public static UnitDto From(Unit u) => new(u.Id, u.Name, u.Side.ToString(), u.Position.Latitude, u.Position.Longitude);
}

/// <summary>Strongly typed client callbacks.</summary>
public interface IGameClient
{
    Task UnitMoved(UnitDto unit);
}

/// <summary>
/// Live game traffic. For now every player in a game sees every unit; per-side
/// views (fog of war) come later and will be filtered here.
/// </summary>
public sealed class GameHub(GameRegistry games, ILogger<GameHub> logger) : Hub<IGameClient>
{
    public async Task<IReadOnlyList<UnitDto>> JoinGame(string gameId)
    {
        ValidateGameId(gameId);
        var game = games.GetOrCreate(gameId);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(gameId));
        logger.LogInformation("Connection {ConnectionId} joined game {GameId}", Context.ConnectionId, gameId);
        return game.Units.Select(UnitDto.From).ToList();
    }

    public async Task MoveUnit(string gameId, string unitId, double lat, double lng)
    {
        ValidateGameId(gameId);
        var game = games.Find(gameId) ?? throw new HubException($"Unknown game '{gameId}'.");

        GeoPosition to;
        try
        {
            to = new GeoPosition(lat, lng);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new HubException(ex.Message);
        }

        var moved = game.MoveUnit(unitId, to) ?? throw new HubException($"Unknown unit '{unitId}'.");
        await Clients.Group(GroupName(gameId)).UnitMoved(UnitDto.From(moved));
    }

    private static string GroupName(string gameId) => $"game:{gameId}";

    private static void ValidateGameId(string gameId)
    {
        if (string.IsNullOrWhiteSpace(gameId) || gameId.Length > 64)
            throw new HubException("Game id must be 1 to 64 characters.");
    }
}
