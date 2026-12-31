using System.Text.Json;
using System.Text.Json.Serialization;
using AiP;

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    RespectRequiredConstructorParameters = true,
    RespectNullableAnnotations = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
};

try
{
    switch (args)
    {
        case []:
            Console.WriteLine("AiP   |   Offline demonstration   |   Synthetic data");
            var demo = ReadScenario(Path.Combine(AppContext.BaseDirectory, "example.json"));
            Console.WriteLine("\n1. No past results");
            var first = demo.Evaluate([]);
            Print(demo, first);
            if (first.Where(row => row.Blocked is null).Take(2).ToArray() is [var a, var b])
            {
                Console.WriteLine($"\n2. Suppose {a.Option.Id} leaked and {b.Option.Id} finished clean");
                Print(demo, demo.Evaluate([demo.Observe(a.Option.Id, false), demo.Observe(b.Option.Id, true)]));
            }
            Console.WriteLine("\nNo results saved. See README.md to plan or record a round.");
            break;
        case ["plan", var path]:
            var input = ReadScenario(path);
            Print(input, input.Evaluate(ReadTrials(ResultsPath(path))));
            break;
        case ["record", var file, var id, "clean" or "leak"]:
            var scenario = ReadScenario(file);
            var trial = scenario.Observe(id, args[3] == "clean");
            var results = ResultsPath(file);
            // Read and validate the existing log before appending.
            var updated = scenario.Evaluate(ReadTrials(results).Append(trial));
            AppendTrial(results, trial);
            Console.WriteLine($"Recorded {trial.Id} ({args[3]}) in {results}");
            Print(scenario, updated);
            break;
        case ["probe", var folder]:
            return Probe.Check(folder) ? 0 : 1;
        default:
            Console.Error.WriteLine("Usage: dotnet run -- [plan FILE | record FILE ID clean|leak | probe FOLDER]");
            return 2;
    }
    return 0;
}
catch (Exception e) when (e is IOException or JsonException or InvalidDataException
                            or UnauthorizedAccessException or ArgumentException or NotSupportedException)
{
    Console.Error.WriteLine($"AiP: {e.Message}");
    return 2;
}

Scenario ReadScenario(string path) =>
    JsonSerializer.Deserialize<Scenario>(File.ReadAllText(path), json)
        ?? throw new InvalidDataException("The scenario is empty.");

static string ResultsPath(string path) => Path.ChangeExtension(path, ".results.jsonl");

IEnumerable<Trial> ReadTrials(string file)
{
    if (!File.Exists(file)) yield break;
    foreach (var line in File.ReadLines(file))
    {
        if (string.IsNullOrWhiteSpace(line)) continue;
        yield return JsonSerializer.Deserialize<Trial>(line, json)
            ?? throw new InvalidDataException($"Empty trial in {file}.");
    }
}

void AppendTrial(string file, Trial trial)
{
    using var stream = File.Open(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    using var writer = new StreamWriter(stream);
    if (stream.Length > 0)
    {
        stream.Seek(-1, SeekOrigin.End);
        if (stream.ReadByte() != '\n') writer.WriteLine();
    }
    writer.WriteLine(JsonSerializer.Serialize(trial, json));
}

static void Print(Scenario scenario, Evaluation[] rows)
{
    var s = scenario.State;
    Console.WriteLine($"{s.Map} / {s.Mode}    Round {s.Round}    Lives {s.Lives}    Cash {s.Cash}    Reserve {scenario.Reserve}");
    foreach (var row in rows)
    {
        var trials = row.Total == 0 ? "no trials" : $"{row.Clean}/{row.Total} clean";
        var detail = row.Blocked ?? $"{row.Score:P0} score   {trials}";
        Console.WriteLine($"  {row.Option.Id,-20} {row.Option.Cost,7}   {detail}");
    }
    var best = rows.FirstOrDefault(e => e.Blocked is null);
    Console.WriteLine(best is null ? "Hold. No eligible action." :
        $"Suggestion: {best.Option.Id}   |   Cash left: {s.Cash - best.Option.Cost}");
}
