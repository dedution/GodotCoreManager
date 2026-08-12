using Godot;

public partial class IO : RefCounted
{
    private const string LogTag = "IO";

    public static void RunAsync(Callable task, Callable onCompleted = default)
    {
        WorkerThreadPool.AddTask(Callable.From(() =>
        {
            var result = task.Call();
            if (IsValid(onCompleted))
                onCompleted.CallDeferred(result);
        }));
    }

    private static string ResolvePath(string path, bool forWrite = false)
    {
        if (path.StartsWith("user://") || path.StartsWith("res://"))
            return path;

        var executableDir = ProjectSettings.LocalizePath(OS.GetExecutablePath().GetBaseDir());
        var executablePath = executableDir.PathJoin(path);
        if (FileAccess.FileExists(executablePath)) return executablePath;

        var userPath = $"user://{path}";
        if (FileAccess.FileExists(userPath)) return userPath;

        var resourcePath = $"res://{path}";
        if (FileAccess.FileExists(resourcePath)) return resourcePath;

        return forWrite ? userPath : executablePath;
    }

    public static Variant LoadText(string path, Callable onCompleted = default)
    {
        if (IsValid(onCompleted))
        {
            RunAsync(Callable.From(() => LoadText(path)), onCompleted);
            return default;
        }

        path = ResolvePath(path);
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            Log.Error($"Failed to open file: {path}", LogTag);
            return "";
        }
        return file.GetAsText();
    }

    public static Variant SaveText(string path, string text, Callable onCompleted = default)
    {
        if (IsValid(onCompleted))
        {
            RunAsync(Callable.From(() => SaveText(path, text)), onCompleted);
            return default;
        }

        path = ResolvePath(path, true);
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            Log.Error($"Failed to open file for writing: {path}", LogTag);
            return false;
        }
        file.StoreString(text);
        var error = file.GetError();
        if (error != Error.Ok)
            Log.Error($"Failed to write file {path}: {error}", LogTag);
        return error == Error.Ok;
    }

    public static Variant LoadBytes(string path, Callable onCompleted = default)
    {
        if (IsValid(onCompleted))
        {
            RunAsync(Callable.From(() => LoadBytes(path)), onCompleted);
            return default;
        }

        path = ResolvePath(path);
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            Log.Error($"Failed to open file: {path}", LogTag);
            return new byte[0];
        }
        return file.GetBuffer((long)file.GetLength());
    }

    public static Variant SaveBytes(string path, byte[] data, Callable onCompleted = default)
    {
        if (IsValid(onCompleted))
        {
            RunAsync(Callable.From(() => SaveBytes(path, data)), onCompleted);
            return default;
        }

        path = ResolvePath(path, true);
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            Log.Error($"Failed to open file for writing: {path}", LogTag);
            return false;
        }
        file.StoreBuffer(data);
        var error = file.GetError();
        if (error != Error.Ok)
            Log.Error($"Failed to write file {path}: {error}", LogTag);
        return error == Error.Ok;
    }

    private static bool IsValid(Callable callable) => callable.Target != null || callable.Delegate != null;
}
