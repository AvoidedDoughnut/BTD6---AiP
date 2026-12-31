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

var json = ScenarioFiles.Json;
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

Reject(() => Read<Board>("""{"version":1,"towers":[{"slot":"a","kind":"b","upgrades":[],"extra":1}]}"""), "unknown tower field");
Reject(() => Read<State>("""{"map":"a","mode":"b","round":1,"cash":1,"lives":1,"board":null}"""), "missing board");

// Spelling differences that carry no meaning must not split a history.
var respelled = state with { Board = new Board([
    new("EAST", "Support", [0, 0, 0]), new("West", "BASIC", [0, 1, 0])]) };
Check(respelled == state && respelled.GetHashCode() == state.GetHashCode(), "equivalent spelling matches");
Check((scenario with { State = respelled }).Evaluate([trial])[0].Total == 1, "equivalent spelling reuses history");
Check(new Board([new("B", "x", []), new("a", "x", [])]).Equals(new Board([new("A", "x", []), new("b", "x", [])])),
    "slot order ignores case");
Check(new Tower("a", "b", [0, 1]) != new Tower("a", "b", [1]), "leading zero levels keep their path");
Reject(() => (state with { Map = "Practice " }).Validate(), "map with surrounding spaces");
Reject(() => (state with { Mode = " Synthetic" }).Validate(), "mode with surrounding spaces");

// Optional rules catch names and levels that the board format alone accepts.
var rules = new Rules(1, "Practice", ["west", "east"], [new("basic", [0, 2]), new("support", [])]);
var ruled = scenario with { LoadedRules = rules };
ruled.Validate();
(ruled with { State = respelled }).Validate();
passed += 2;
void RejectBoard(Tower changed, string label) =>
    Reject(() => (ruled with { State = state with { Board = new Board([changed]) } }).Validate(), label);
RejectBoard(tower with { Slot = "south" }, "slot outside the rules");
RejectBoard(tower with { Kind = "other" }, "kind outside the rules");
RejectBoard(tower with { Upgrades = [0, 3] }, "level above the limit");
RejectBoard(tower with { Upgrades = [0, 0, 1] }, "path outside the rules");
Reject(() => (ruled with { State = state with { Map = "Other" } }).Validate(), "rules for another map");
Reject(() => (ruled with { State = state with { Board = legacy } }).Validate(), "rules with a text board");
Reject(() => (scenario with { Rules = "missing.json" }).Validate(), "rules not loaded");
foreach (var broken in new[] { rules with { Version = 2 }, rules with { Map = " " }, rules with { Slots = ["a", "A"] },
                               rules with { Towers = [new("b", []), new("B", [])] },
                               rules with { Towers = [new("b", [-1])] } })
    Reject(broken.Validate, "invalid rules");

// Exercise the real commands on copies of the shipped scenarios.
var folder = Directory.CreateTempSubdirectory("aip-checks-").FullName;
(int Code, string Output) Run(params string[] command)
{
    var (stdout, stderr) = (Console.Out, Console.Error);
    using var output = new StringWriter();
    try
    {
        Console.SetOut(output);
        Console.SetError(output);
        return ((int)typeof(Scenario).Assembly.EntryPoint!.Invoke(null, [command])!, output.ToString());
    }
    finally
    {
        Console.SetOut(stdout);
        Console.SetError(stderr);
    }
}

try
{
    foreach (var source in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "shipped")))
        File.Copy(source, Path.Combine(folder, Path.GetFileName(source)));
    foreach (var name in new[] { "example.json", "structured.json" })
    {
        var file = Path.Combine(folder, name);
        var results = ScenarioFiles.ResultsPath(file);
        var plan = Run("plan", file);
        Check(plan.Code == 0 && plan.Output.Contains("Suggestion: upgrade-center"), $"plan {name}");
        Check(!File.Exists(results), $"planning {name} saves nothing");
        Check(Run("record", file, "place-west", "clean").Code == 0, $"record {name}");
        Check(ScenarioFiles.ReadTrials(results).Single().State == ScenarioFiles.ReadScenario(file).State,
            $"saved state matches {name}");
        Check(Run("plan", file).Output.Contains("Suggestion: place-west"), $"reuse saved result for {name}");
        Check(Run("record", file, "place-east", "clean").Code == 2, $"refuse unverified action in {name}");
        Check(ScenarioFiles.ReadTrials(results).Count() == 1, $"refusal saves nothing for {name}");
    }

    // A damaged log stops planning and is left unchanged.
    var damaged = Path.Combine(folder, "example.json");
    var log = ScenarioFiles.ResultsPath(damaged);
    var valid = File.ReadAllText(log);
    foreach (var bad in new[] { "not json", "null", valid.Trim().Replace("\"round\":8", "\"round\":-3"),
                                valid.Trim().Replace("\"cost\":350", "\"cost\":-1") })
    {
        var content = valid + "\n" + bad + "\n";
        File.WriteAllText(log, content);
        var plan = Run("plan", damaged);
        Check(plan.Code == 2 && plan.Output.Contains("line 3"), $"locate damaged result: {bad}");
        Check(Run("record", damaged, "place-west", "clean").Code == 2 && File.ReadAllText(log) == content,
            "damaged log left unchanged");
    }

    // Rules are read from beside the scenario and enforced by the commands.
    var structured = Path.Combine(folder, "structured.json");
    var original = File.ReadAllText(structured);
    foreach (var (find, replace, expected) in new[] {
        ("\"slot\": \"north\"", "\"slot\": \"nroth\"", "Unknown slot 'nroth'"),
        ("practice.rules.json", "../practice.rules.json", "same folder"),
        ("practice.rules.json", "absent.rules.json", "absent.rules.json") })
    {
        File.WriteAllText(structured, original.Replace(find, replace));
        var plan = Run("plan", structured);
        Check(plan.Code == 2 && plan.Output.Contains(expected), $"rules problem reported: {expected}");
    }
    File.WriteAllText(structured, original);
}
finally { Directory.Delete(folder, true); }

Console.WriteLine($"{passed} checks passed.");
