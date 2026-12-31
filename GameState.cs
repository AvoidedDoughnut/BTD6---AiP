using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiP;

// Only decision-relevant values participate in history matching.
public sealed record State(string Map, string Mode, int Round, decimal Cash, decimal Lives, Board Board)
{
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Map) || string.IsNullOrWhiteSpace(Mode) || Board is null)
            throw new InvalidDataException("Supply a map, mode and board.");
        if (Map != Map.Trim() || Mode != Mode.Trim())
            throw new InvalidDataException("Remove surrounding spaces from the map and mode.");
        if (Round < 1 || Cash < 0 || Lives <= 0)
            throw new InvalidDataException("Round and lives must be positive. Cash cannot be negative.");
    }
}

// Names ignore case and trailing zero levels carry no meaning, so neither can split a history.
public sealed record Tower(string Slot, string Kind, ImmutableArray<int> Upgrades)
{
    public bool Equals(Tower? other) => other is not null &&
        StringComparer.OrdinalIgnoreCase.Equals(Slot, other.Slot) &&
        StringComparer.OrdinalIgnoreCase.Equals(Kind, other.Kind) &&
        Bought(Upgrades).SequenceEqual(Bought(other.Upgrades));

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Slot, StringComparer.OrdinalIgnoreCase);
        hash.Add(Kind, StringComparer.OrdinalIgnoreCase);
        foreach (var level in Bought(Upgrades)) hash.Add(level);
        return hash.ToHashCode();
    }

    private static ReadOnlySpan<int> Bought(ImmutableArray<int> levels) => levels.AsSpan().TrimEnd(0);
}

// Slot names are stable within a map. Neither insertion order nor runtime IDs identify a board.
[JsonConverter(typeof(Board.Converter))]
public sealed class Board : IEquatable<Board>
{
    public ImmutableArray<Tower> Towers { get; }
    public string? LegacyDescription { get; }

    public Board(IEnumerable<Tower> towers)
    {
        ArgumentNullException.ThrowIfNull(towers);
        var slots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entries = towers.ToArray();
        foreach (var tower in entries)
        {
            if (tower is null || string.IsNullOrWhiteSpace(tower.Slot) || string.IsNullOrWhiteSpace(tower.Kind)
                || tower.Slot != tower.Slot.Trim() || tower.Kind != tower.Kind.Trim())
                throw new InvalidDataException("Each tower needs a slot and kind without surrounding spaces.");
            if (!slots.Add(tower.Slot))
                throw new InvalidDataException($"Duplicate tower slot '{tower.Slot}'.");
            if (tower.Upgrades.IsDefault || tower.Upgrades.Any(level => level < 0))
                throw new InvalidDataException($"Supply nonnegative upgrade levels for '{tower.Slot}'.");
        }
        Towers = [.. entries.OrderBy(t => t.Slot, StringComparer.OrdinalIgnoreCase)];
    }

    private Board(string label)
    {
        if (string.IsNullOrWhiteSpace(label)) throw new InvalidDataException("Empty board label.");
        LegacyDescription = label;
        Towers = [];
    }

    public bool Equals(Board? other) => other is not null && LegacyDescription == other.LegacyDescription &&
        Towers.AsSpan().SequenceEqual(other.Towers.AsSpan());

    public override bool Equals(object? obj) => obj is Board other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(LegacyDescription);
        foreach (var tower in Towers) hash.Add(tower);
        return hash.ToHashCode();
    }

    public override string ToString() => LegacyDescription ?? (Towers.IsEmpty ? "empty" :
        string.Join(", ", Towers.Select(t => $"{t.Slot}={t.Kind}[{string.Join(',', t.Upgrades)}]")));

    // Preserve old string labels verbatim. Inferring a layout could merge unrelated trials.
    public sealed class Converter : JsonConverter<Board>
    {
        private sealed record Layout(int Version, ImmutableArray<Tower> Towers);

        public override Board Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String) return new Board(reader.GetString()!);
            var layout = JsonSerializer.Deserialize<Layout>(ref reader, options);
            if (layout is not { Version: 1 } || layout.Towers.IsDefault)
                throw new JsonException("Expected board version 1 and a towers array.");
            return new Board(layout.Towers);
        }

        public override void Write(Utf8JsonWriter writer, Board value, JsonSerializerOptions options)
        {
            if (value.LegacyDescription is string label) writer.WriteStringValue(label);
            else JsonSerializer.Serialize(writer, new Layout(1, value.Towers), options);
        }
    }
}
