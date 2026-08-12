using Godot;
using Godot.Collections;

public partial class EventDispatcher : RefCounted
{
    private const string LogTag = "EventDispatcher";
    private static readonly Dictionary<string, Array<Dictionary>> EventDictionary = new();

    public static void Subscribe(StringName eventName, Callable listener, bool once = false)
    {
        if (!IsValid(listener)) return;
        var key = eventName.ToString();
        if (!EventDictionary.TryGetValue(key, out var listeners))
        {
            listeners = new Array<Dictionary>();
            EventDictionary[key] = listeners;
        }
        foreach (var entry in listeners)
            if (entry["callable"].AsCallable().Equals(listener)) return;
        listeners.Add(new Dictionary { ["callable"] = listener, ["once"] = once });
    }

    public static void Unsubscribe(StringName eventName, Callable listener)
    {
        var key = eventName.ToString();
        if (!EventDictionary.TryGetValue(key, out var listeners)) return;
        for (var i = listeners.Count - 1; i >= 0; i--)
            if (listeners[i]["callable"].AsCallable().Equals(listener)) listeners.RemoveAt(i);
        if (listeners.Count == 0) EventDictionary.Remove(key);
    }

    public static void Trigger(StringName eventName, Dictionary message = null)
    {
        var key = eventName.ToString();
        if (!EventDictionary.TryGetValue(key, out var listeners)) return;
        var snapshot = new Array<Dictionary>(listeners);
        foreach (var entry in snapshot)
        {
            var listener = entry["callable"].AsCallable();
            if (IsValid(listener)) listener.Call(message ?? new Dictionary());
            if (entry["once"].AsBool()) Unsubscribe(eventName, listener);
        }
    }

    private static bool IsValid(Callable callable) => callable.Target != null || callable.Delegate != null;
}
