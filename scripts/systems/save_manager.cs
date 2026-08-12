using Godot;

public partial class SaveManager : RefCounted
{
    private const string LogTag = "SaveManager";
    private const string SaveDirectory = "user://storage";
    private const string SaveFilePath = SaveDirectory + "/data.dat";
    private const string ConfigFilePath = SaveDirectory + "/settings.dat";
    private const string GameData = "game_data";
    private const string ConfigData = "config_data";

    public enum State { Idle, Loading, Saving, LoadingConfig, SavingConfig }

    public static State CurrentState { get; private set; } = State.Idle;
    private static Godot.Collections.Dictionary<string, Variant> _saveData = CreateSaveData();

    private static Godot.Collections.Dictionary<string, Variant> CreateSaveData() => new()
    {
        [GameData] = new Godot.Collections.Dictionary(),
        [ConfigData] = new Godot.Collections.Dictionary()
    };

    public static void ResetLocalData() => _saveData = CreateSaveData();

    public static void LoadConfigData()
    {
        if (!BeginOperation(State.LoadingConfig)) return;
        if (!EnsureSaveDirectory()) { SetState(State.Idle); return; }
        if (!FileAccess.FileExists(ConfigFilePath)) { SetState(State.Idle); Log.Info("Configuration file not found. Using defaults.", LogTag); return; }
        IO.LoadBytes(ConfigFilePath, Callable.From<Variant>(value =>
        {
            SetState(State.Idle);
            var bytes = value.AsByteArray();
            if (bytes.Length == 0) { Log.Error("Configuration file is empty or unreadable.", LogTag); return; }
            var data = DataSerializer.Deserialize(bytes);
            if (data.VariantType == Variant.Type.Dictionary) { _saveData[ConfigData] = data; Log.Info("Configuration loaded.", LogTag); }
            else Log.Error("Failed to deserialize configuration.", LogTag);
        }));
    }

    public static void SaveConfigData()
    {
        if (!BeginOperation(State.SavingConfig)) return;
        if (!EnsureSaveDirectory()) { SetState(State.Idle); return; }
        IO.SaveBytes(ConfigFilePath, DataSerializer.Serialize(_saveData[ConfigData]), Callable.From<Variant>(value =>
        {
            SetState(State.Idle);
            if (value.AsBool()) Log.Info("Configuration saved.", LogTag);
            else Log.Error($"Saving configuration failed. Could not open {ConfigFilePath}", LogTag);
        }));
    }

    public static void GameDataSet(string actorGuid, string key, Variant data)
    {
        var gameData = _saveData[GameData].AsGodotDictionary();
        if (!gameData.ContainsKey(actorGuid)) gameData[actorGuid] = new Godot.Collections.Dictionary();
        gameData[actorGuid].AsGodotDictionary()[key] = data;
    }

    public static Variant GameDataGet(string actorGuid, string key, Variant defaultData)
    {
        var gameData = _saveData[GameData].AsGodotDictionary();
        if (!gameData.ContainsKey(actorGuid)) return defaultData;
        var actorData = gameData[actorGuid].AsGodotDictionary();
        return actorData.TryGetValue(key, out var value) ? value : defaultData;
    }

    public static void ConfigSet(string key, Variant data) => _saveData[ConfigData].AsGodotDictionary()[key] = data;

    public static Variant ConfigGet(string key, Variant defaultData)
    {
        var configData = _saveData[ConfigData].AsGodotDictionary();
        return configData.TryGetValue(key, out var value) ? value : defaultData;
    }

    public static void GameSave()
    {
        if (!BeginOperation(State.Saving)) return;
        if (!EnsureSaveDirectory()) { SetState(State.Idle); return; }
        IO.SaveBytes(SaveFilePath, DataSerializer.Serialize(_saveData[GameData]), Callable.From<Variant>(value =>
        {
            SetState(State.Idle);
            if (value.AsBool()) Log.Info("Save successful.", LogTag);
            else Log.Error($"Saving data failed. Could not open {SaveFilePath}", LogTag);
        }));
    }

    public static void GameLoad()
    {
        if (!BeginOperation(State.Loading)) return;
        if (!FileAccess.FileExists(SaveFilePath)) { SetState(State.Idle); Log.Error($"Save file not found: {SaveFilePath}", LogTag); return; }
        IO.LoadBytes(SaveFilePath, Callable.From<Variant>(value =>
        {
            SetState(State.Idle);
            var bytes = value.AsByteArray();
            if (bytes.Length == 0) { Log.Error($"Loading data failed. Could not load {SaveFilePath}", LogTag); return; }
            var data = DataSerializer.Deserialize(bytes);
            if (data.VariantType == Variant.Type.Dictionary) { _saveData[GameData] = data; Log.Info("Load successful.", LogTag); }
            else Log.Error("Failed to deserialize save data.", LogTag);
        }));
    }

    private static bool BeginOperation(State state)
    {
        if (CurrentState != State.Idle)
        {
            Log.Warn($"Cannot start {state} while save system is in state {CurrentState}.", LogTag);
            return false;
        }
        SetState(state);
        return true;
    }

    private static bool EnsureSaveDirectory()
    {
        if (DirAccess.DirExistsAbsolute(SaveDirectory)) return true;
        var error = DirAccess.MakeDirRecursiveAbsolute(SaveDirectory);
        if (error != Error.Ok) { Log.Error($"Failed to create save directory {SaveDirectory}: {error}", LogTag); return false; }
        return true;
    }

    private static void SetState(State state)
    {
        var previousState = CurrentState;
        CurrentState = state;
        EventDispatcher.Trigger("SaveSystem", new Godot.Collections.Dictionary
        {
            ["previous_state"] = (int)previousState,
            ["state"] = (int)CurrentState
        });
    }
}
