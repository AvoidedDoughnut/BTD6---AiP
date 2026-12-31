using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiP;

// The application and its checks read and write files through the same strict rules.
public static class ScenarioFiles
{
    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowOutOfOrderMetadataProperties = true
    };

    public static Scenario ReadScenario(string path)
    {
        var scenario = JsonSerializer.Deserialize<Scenario>(File.ReadAllText(path), Json)
            ?? throw new InvalidDataException("The scenario is empty.");
        if (scenario.Rules is not string name) return scenario;
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.IndexOfAny(['/', '\\', ':']) >= 0)
            throw new InvalidDataException("Name a rules file in the same folder as the scenario.");
        var file = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, name);
        var rules = JsonSerializer.Deserialize<Rules>(File.ReadAllText(file), Json)
            ?? throw new InvalidDataException("The rules file is empty.");
        return scenario with { LoadedRules = rules };
    }

    public static string ResultsPath(string path) => Path.ChangeExtension(path, ".results.jsonl");

    public static IEnumerable<Trial> ReadTrials(string file)
    {
        if (!File.Exists(file)) yield break;
        var number = 0;
        foreach (var line in File.ReadLines(file))
        {
            number++;
            if (!string.IsNullOrWhiteSpace(line)) yield return ReadTrial(line, $"{file}, line {number}");
        }
    }

    private static Trial ReadTrial(string line, string source)
    {
        try
        {
            var trial = JsonSerializer.Deserialize<Trial>(line, Json) ?? throw new InvalidDataException("Empty result.");
            trial.Validate();
            return trial;
        }
        catch (Exception e) when (e is JsonException or InvalidDataException or NotSupportedException)
        {
            throw new InvalidDataException($"Invalid result in {source}: {e.Message}", e);
        }
    }

    public static void AppendTrial(string file, Trial trial)
    {
        using var stream = File.Open(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        using var writer = new StreamWriter(stream);
        if (stream.Length > 0)
        {
            stream.Seek(-1, SeekOrigin.End);
            if (stream.ReadByte() != '\n') writer.WriteLine();
        }
        writer.WriteLine(JsonSerializer.Serialize(trial, Json));
    }
}
