using System;
using Godot;

public static class Log
{
    private const string LogTag = "Log";

    public static void Info(Variant message, string tag)
    {
        GD.Print(FormatMessage(message, tag));
    }

    public static void Warn(Variant message, string tag)
    {
        GD.PushWarning(FormatMessage(message, tag));
    }

    public static void Error(Variant message, string tag)
    {
        GD.PushError(FormatMessage(message, tag));
    }

    private static string FormatMessage(Variant message, string source)
    {
        return $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}][{source}] {message}";
    }
}
