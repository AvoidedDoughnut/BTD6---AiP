using AiP;
using System.Text.Json;

int passed = 0;
void Check(bool condition, string label)
{
    if (!condition) throw new Exception($"Failed: {label}");
    passed++;
}

void Reject(Action action, string label)
{
    try { action(); }
    catch (Exception ex) when (ex is InvalidDataException or JsonException) { passed++; return; }
    throw new Exception($"Accepted invalid input: {label}");
}

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
T Read<T>(string text) => JsonSerializer.Deserialize<T>(text, json)!;
T RoundTrip<T>(T value) => Read<T>(JsonSerializer.Serialize(value, json));

var tower = new Tower("west", "basic", [0, 1]);
var support = new Tower("east", "support", []);
var state = new State("Practice", "Synthetic", 5, 500, 75, new Board([tower, support]));
var scenario = new Scenario(state, 100, [new("buy", 300, true), new("wait", 0, true)]);
var trial = RoundTrip(scenario.Observe("buy", true));
var reversed = state with { Board = new Board([support, tower]) };
Check(reversed == trial.State, "board equality after reordering and deserialization");
Check(reversed.GetHashCode() == trial.State.GetHashCode(), "equal state hashes");
Check(trial.State.Board.Towers[0].Slot == "east", "canonical slot order");
Check((scenario with { State = reversed }).Evaluate([trial])[0].Option.Id == "buy", "history reused");
Check(new Board([]).Equals(RoundTrip(new Board([]))), "empty board round trip");

foreach (var changed in new[] { tower with { Slot = "south" }, tower with { Kind = "other" },
                                tower with { Upgrades = [1, 0] } })
{
    var other = state with { Board = new Board([changed, support]) };
    Check((scenario with { State = other }).Evaluate([trial]).All(e => e.Total == 0), "distinct layouts");
}
var legacy = Read<Board>("\"empty\"");
Check(RoundTrip(legacy).LegacyDescription == "empty", "preserve opaque legacy labels");
Check(!legacy.Equals(new Board([])), "legacy and structured histories stay separate");
Reject(() => new Board([tower, tower with { Slot = "WEST" }]), "duplicate slot");
Reject(() => new Board([tower with { Kind = " " }]), "blank kind");
Reject(() => new Board([tower with { Slot = " west" }]), "ambiguous slot");
Reject(() => new Board([tower with { Upgrades = [-1] }]), "negative level");
Reject(() => Read<Board>("""{"version":2,"towers":[]}"""), "unsupported version");
Reject(() => Read<Board>("""{"version":1}"""), "missing towers");
Reject(() => Read<Board>("""{"version":1,"towers":[null]}"""), "missing tower");
Reject(() => Read<Board>("""{"version":1,"towers":[{"slot":"a","kind":"b"}]}"""), "unknown upgrades");
Reject(() => (state with { Lives = 0 }).Validate(), "no lives");
Reject(() => (state with { Round = 0 }).Validate(), "invalid round");
Reject(() => (state with { Cash = -1 }).Validate(), "negative cash");

Console.WriteLine($"{passed} checks passed.");
