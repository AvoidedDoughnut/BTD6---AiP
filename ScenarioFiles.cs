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
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static Scenario ReadScenario(string path) =>
        JsonSerializer.Deserialize<Scenario>(File.ReadAllText(path), Json)
            ?? throw new InvalidDataException("The scenario is empty.");

    public static string ResultsPath(string path) => Path.ChangeExtension(path, ".results.jsonl");

    public static IEnumerable<Trial> ReadTrials(string file)
    {
        if (!File.Exists(file)) yield break;
        foreach (var line in File.ReadLines(file))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            yield return JsonSerializer.Deserialize<Trial>(line, Json)
                ?? throw new InvalidDataException($"Empty trial in {file}.");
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
