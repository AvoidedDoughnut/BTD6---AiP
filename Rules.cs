namespace AiP;

// Hand-written limits for one synthetic map. They validate boards but never decide what is worth buying.
public sealed record TowerRule(string Kind, int[] MaxLevels);
public sealed record Rules(int Version, string Map, string[] Slots, TowerRule[] Towers)
{
    public void Validate()
    {
        if (Version != 1) throw new InvalidDataException("Expected rules version 1.");
        if (!IsName(Map)) throw new InvalidDataException("Rules need a map name without surrounding spaces.");
        if (Slots is null || !AreNames(Slots))
            throw new InvalidDataException("Rules need unique slot names without surrounding spaces.");
        if (Towers is null || Towers.Any(t => t is null) || !AreNames(Towers.Select(t => t.Kind)))
            throw new InvalidDataException("Rules need unique tower kinds without surrounding spaces.");
        if (Towers.Any(t => t.MaxLevels is null || t.MaxLevels.Any(level => level < 0)))
            throw new InvalidDataException("Rules need nonnegative maximum levels for each tower kind.");
    }

    public void Check(State state)
    {
        if (state.Map != Map) throw new InvalidDataException($"The rules cover map '{Map}', not '{state.Map}'.");
        if (state.Board.LegacyDescription is not null)
            throw new InvalidDataException("Rules need a structured board instead of a text label.");
        foreach (var tower in state.Board.Towers)
        {
            if (!Slots.Contains(tower.Slot, StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException($"Unknown slot '{tower.Slot}'.");
            var rule = Towers.FirstOrDefault(t => t.Kind.Equals(tower.Kind, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException($"Unknown tower kind '{tower.Kind}'.");
            // A trailing zero is the same as leaving the path out, even beyond the listed paths.
            if (tower.Upgrades.Where((level, path) => level > rule.MaxLevels.ElementAtOrDefault(path)).Any())
                throw new InvalidDataException($"Upgrades for '{tower.Slot}' exceed the limits for '{rule.Kind}'.");
        }
    }

    private static bool IsName(string? name) => !string.IsNullOrWhiteSpace(name) && name == name.Trim();

    private static bool AreNames(IEnumerable<string> names)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return names.All(name => IsName(name) && seen.Add(name));
    }
}
