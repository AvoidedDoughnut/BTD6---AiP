using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AiP;

// What an option does to a structured board before the round starts. Applying one never changes the original.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Place), "place")]
[JsonDerivedType(typeof(Upgrade), "upgrade")]
[JsonDerivedType(typeof(Wait), "wait")]
public abstract record Effect
{
    public abstract Board Apply(Board board);

    protected static ImmutableArray<Tower> TowersOn(Board board) => board.LegacyDescription is null ? board.Towers :
        throw new InvalidDataException("needs a structured board");

    protected static Tower? Find(ImmutableArray<Tower> towers, string slot) =>
        towers.FirstOrDefault(t => t.Slot.Equals(slot, StringComparison.OrdinalIgnoreCase));
}

public sealed record Place(string Slot, string Kind) : Effect
{
    // Compare as towers so that effects and boards share one definition of identity.
    private Tower Placed => new(Slot, Kind, []);

    public override Board Apply(Board board)
    {
        var towers = TowersOn(board);
        if (Find(towers, Slot) is not null) throw new InvalidDataException($"slot '{Slot}' is occupied");
        return new Board(towers.Add(Placed));
    }

    public bool Equals(Place? other) => other is not null && Placed == other.Placed;
    public override int GetHashCode() => Placed.GetHashCode();
}

// Upgrades lists every resulting level, not the change.
public sealed record Upgrade(string Slot, ImmutableArray<int> Upgrades) : Effect
{
    private Tower Target => new(Slot, "", Upgrades);

    public override Board Apply(Board board)
    {
        var towers = TowersOn(board);
        var tower = Find(towers, Slot) ?? throw new InvalidDataException($"no tower in slot '{Slot}'");
        if (Upgrades.IsDefault) throw new InvalidDataException("no upgrade levels supplied");
        var next = tower with { Upgrades = Upgrades };
        if (next == tower || tower.Upgrades.Where((level, path) => level > Upgrades.ElementAtOrDefault(path)).Any())
            throw new InvalidDataException($"levels for '{Slot}' must rise without lowering a path");
        return new Board(towers.Replace(tower, next));
    }

    public bool Equals(Upgrade? other) => other is not null && Target == other.Target;
    public override int GetHashCode() => Target.GetHashCode();
}

public sealed record Wait : Effect
{
    public override Board Apply(Board board) => board;
}
