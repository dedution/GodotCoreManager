using Godot;
using System.Collections.Generic;

public partial class PackageManager : Node
{
    private const string LogTag = "PackageManager";
    public string ModsFolder { get; set; } = Engine.IsEditorHint()
        ? ProjectSettings.GlobalizePath("res://mods")
        : OS.GetExecutablePath().GetBaseDir().PathJoin("mods");

    public Godot.Collections.Array<string> GetAvailableMods()
    {
        var mods = new Godot.Collections.Array<string>();
        using var directory = DirAccess.Open(ModsFolder);
        if (directory == null) return mods;
        foreach (var fileName in directory.GetFiles())
            if (fileName.GetExtension() == "mod") mods.Add(fileName.GetBaseName());
        return mods;
    }

    public Godot.Collections.Array<string> GetManifestData(ZipReader archive)
    {
        var paths = new Godot.Collections.Array<string>();
        if (!archive.FileExists("manifest.txt")) return paths;
        foreach (var line in archive.ReadFile("manifest.txt").GetStringFromUtf8().Split('\n'))
        {
            var path = line.Trim();
            if (!string.IsNullOrEmpty(path)) paths.Add(path);
        }
        return paths;
    }

    public void LoadAllMods(bool reloadNodes = false)
    {
        foreach (var modName in GetAvailableMods()) LoadMod(modName, reloadNodes);
    }

    public void LoadMod(string modName, bool reloadNodes = false)
    {
        var modPath = ModsFolder.PathJoin($"{modName}.mod");
        if (!FileAccess.FileExists(modPath)) { Log.Error($"Mod does not exist! {modName}", LogTag); return; }
        using var archive = new ZipReader();
        if (archive.Open(modPath) != Error.Ok) { Log.Error($"Failed to open mod archive! {modPath}", LogTag); return; }
        var changedResources = GetManifestData(archive);
        if (changedResources.Count == 0) { Log.Error($"Invalid mod manifest! {modPath}", LogTag); return; }
        const string packPath = "content.pck";
        if (!archive.FileExists(packPath)) { Log.Error($"Mod archive has no content.pck! {modPath}", LogTag); return; }
        var tempPckPath = ExtractPck(archive, packPath, modPath);
        if (string.IsNullOrEmpty(tempPckPath) || !LoadPck(tempPckPath)) return;
        Log.Info($"Mod loaded successfully! {modName}", LogTag);
        if (reloadNodes) ReloadResources(changedResources);
    }

    private string ExtractPck(ZipReader archive, string packPath, string modPath)
    {
        var tempDir = OS.GetTempDir().PathJoin("godot_package_manager");
        if (DirAccess.MakeDirRecursiveAbsolute(tempDir) != Error.Ok) { Log.Error($"Failed to create temporary mod directory! {tempDir}", LogTag); return ""; }
        var tempPckPath = tempDir.PathJoin(modPath.Sha256Text() + ".pck");
        using var tempPck = FileAccess.Open(tempPckPath, FileAccess.ModeFlags.Write);
        if (tempPck == null) { Log.Error($"Failed to create temporary PCK! {tempPckPath}", LogTag); return ""; }
        tempPck.StoreBuffer(archive.ReadFile(packPath));
        return tempPckPath;
    }

    private bool ReloadResources(Godot.Collections.Array<string> paths)
    {
        foreach (var path in paths)
        {
            var resource = ResourceLoader.Load(path, cacheMode: ResourceLoader.CacheMode.Replace);
            if (resource == null) Log.Error($"Failed to reload mod resource! {path}", LogTag);
        }
        return true;
    }

    private bool LoadPck(string pckFilePath)
    {
        var success = ProjectSettings.LoadResourcePack(pckFilePath);
        if (success) Log.Info($"Mod data loaded successfully! {pckFilePath}", LogTag);
        else Log.Error($"Failed to load mod file! {pckFilePath}", LogTag);
        return success;
    }
}
