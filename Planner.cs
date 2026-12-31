using System.Text.Json.Serialization;

namespace AiP;

public sealed record Option(string Id, decimal Cost, bool Verified);
public sealed record Scenario(State State, decimal Reserve, Option[] Options, string? Rules = null)
{
    // Loaded from the file named by Rules.
    [JsonIgnore] public Rules? LoadedRules { get; init; }

    public void Validate()
    {
        if (State is null) throw new InvalidDataException("Supply a state.");
        State.Validate();
        if (Rules is not null && LoadedRules is null)
            throw new InvalidDataException($"Rules '{Rules}' have not been loaded.");
        LoadedRules?.Validate();
        LoadedRules?.Check(State);
        if (Reserve < 0) throw new InvalidDataException("Reserve cannot be negative.");
        if (Options is null || Options.Any(o => o is null || string.IsNullOrWhiteSpace(o.Id) || o.Cost < 0))
            throw new InvalidDataException("Each option needs an ID and a nonnegative cost.");
        if (Options.Select(o => o.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Options.Length)
            throw new InvalidDataException("Use a unique ID for each option.");
    }

    public string? BlockReason(Option option) =>
        !option.Verified ? "unverified" :
        option.Cost > State.Cash ? "insufficient cash" :
        option.Cost > 0 && State.Cash - option.Cost < Reserve ? "would use reserve" : null;

    public Trial Observe(string id, bool clean)
    {
        Validate();
        var option = Options.SingleOrDefault(o => o.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"Unknown option '{id}'.");
        if (BlockReason(option) is string reason)
            throw new InvalidDataException($"Cannot record '{id}' ({reason}).");
        return new Trial(State, option.Id, option.Cost, clean);
    }

    public Evaluation[] Evaluate(IEnumerable<Trial> history)
    {
        Validate();
        var matching = history.Where(t => t.State == State).ToLookup(t => (t.Id, t.Cost));
        return Options.Select(o =>
        {
            var trials = matching[(o.Id, o.Cost)];
            return new Evaluation(o, BlockReason(o), trials.Count(t => t.Clean), trials.Count());
        }).OrderBy(e => e.Blocked is not null)
          .ThenByDescending(e => e.Score)
          .ThenBy(e => e.Option.Cost)
          .ThenBy(e => e.Option.Id, StringComparer.Ordinal)
          .ToArray();
    }
}

public sealed record Trial(State State, string Id, decimal Cost, bool Clean)
{
    public void Validate()
    {
        if (State is null) throw new InvalidDataException("Supply a state.");
        State.Validate();
        if (string.IsNullOrWhiteSpace(Id) || Cost < 0)
            throw new InvalidDataException("A result needs an option ID and a nonnegative cost.");
    }
}

public sealed record Evaluation(Option Option, string? Blocked, int Clean, int Total)
{
    // One prior clean round and one prior loss prevent extreme scores from a single trial.
    public decimal Score => (Clean + 1m) / (Total + 2m);
}
