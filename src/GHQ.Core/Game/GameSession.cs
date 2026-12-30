using System.Collections.Concurrent;

namespace GHQ.Core.Game;

/// <summary>
/// The authoritative state of one game. The server owns this; clients only ever
/// receive views of it.
/// </summary>
public sealed class GameSession
{
    private readonly ConcurrentDictionary<string, Unit> _units = new();

    public GameSession(string id, IEnumerable<Unit>? units = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        foreach (var unit in units ?? [])
        {
            if (!_units.TryAdd(unit.Id, unit))
                throw new ArgumentException($"Duplicate unit id '{unit.Id}'.", nameof(units));
        }
    }

    public string Id { get; }

    public IReadOnlyCollection<Unit> Units => _units.Values.ToArray();

    /// <summary>Moves a unit. Returns the updated unit, or null if the unit does not exist.</summary>
    public Unit? MoveUnit(string unitId, GeoPosition to)
    {
        while (_units.TryGetValue(unitId, out var current))
        {
            var moved = current with { Position = to };
            if (_units.TryUpdate(unitId, moved, current))
                return moved;
        }

        return null;
    }
}
