using System.IO.Compression;
using System.Text.RegularExpressions;

namespace AiP;

// Read only the supplied source files or check a game's file layout. Never load game code.
internal static class Probe
{
    public static bool Check(string folder)
    {
        if (!Directory.Exists(folder)) throw new DirectoryNotFoundException($"Folder not found: {folder}");
        var zip = Path.Combine(folder, "BTD-Mod-Helper-master.zip");
        if (File.Exists(zip) && !File.Exists(Path.Combine(folder, "BloonsTD6.exe")))
            return CheckSource(zip);

        Console.WriteLine("Game folder | minimum file check only");
        string[] files = [
            "BloonsTD6.exe", "MelonLoader/net6/MelonLoader.dll", "MelonLoader/net6/0Harmony.dll",
            "MelonLoader/Il2CppAssemblies/Assembly-CSharp.dll"
        ];
        var ok = true;
        foreach (var relative in files)
            ok &= Report(relative, File.Exists(Path.Combine(folder, relative)));
        var mods = Path.Combine(folder, "Mods");
        var search = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        ok &= Report("Mods/**/Btd6ModHelper.dll", Directory.Exists(mods) &&
            Directory.EnumerateFiles(mods, "Btd6ModHelper.dll", search).Any());
        Console.WriteLine("Version compatibility and live behavior still need testing.");
        return ok;
    }

    private static bool CheckSource(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        string Read(string name)
        {
            var file = archive.GetEntry("BTD-Mod-Helper-master/BloonsTD6 Mod Helper/" + name)
                ?? throw new InvalidDataException($"Missing helper source file: {name}");
            if (file.Length > 1_000_000) throw new InvalidDataException($"Unexpected source size: {name}");
            using var reader = new StreamReader(file.Open());
            return reader.ReadToEnd();
        }

        var info = Read("ModHelper.cs");
        string Version(string field) => Regex.Match(info, $@"const string {field}\s*=\s*""([^""]+)""").Groups[1].Value;
        Console.WriteLine($"Helper source {Version("Version")} | declared game version {Version("WorksOnVersion")}");
        var hooks = Read("BloonsTD6Mod.cs");
        var access = Read("Extensions/InGameExt.cs");
        var ok = true;
        foreach (var hook in new[] { "OnMatchStart", "OnRoundStart", "OnRoundEnd", "OnDefeat", "OnRestart" })
            ok &= Report(hook, hooks.Contains($"public virtual void {hook}()"));
        foreach (var method in new[] { "GetCash", "GetHealth", "GetTowers", "GetGameModel", "GetUnityToSimulation" })
            ok &= Report(method, access.Contains($" {method}(this InGame "));
        Console.WriteLine("Source text only. To check installed files, probe the folder containing BloonsTD6.exe.");
        return ok;
    }

    private static bool Report(string label, bool found)
    {
        Console.WriteLine($"  {(found ? "found  " : "missing")}  {label}");
        return found;
    }
}
