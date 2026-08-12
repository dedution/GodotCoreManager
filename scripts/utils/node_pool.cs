using Godot;
using System.Collections.Generic;

public partial class NodePool : Node
{
    private const string LogTag = "NodePool";

    [Signal] public delegate void NodeAcquiredEventHandler(Node node);
    [Signal] public delegate void NodeReleasedEventHandler(Node node);

    public int AvailableCount => _available.Count;
    public int InUseCount => _inUse.Count;
    public int TotalCount => AvailableCount + InUseCount;

    private Callable _factory;
    private int _maxSize;
    private readonly List<Node> _available = new();
    private readonly Dictionary<ulong, Node> _inUse = new();
    private readonly Dictionary<ulong, Node> _managed = new();

    public void Configure(Callable factory, int initialSize = 0, int maxSize = 0)
    {
        if (_managed.Count != 0)
        {
            Log.Error("Cannot reconfigure a populated pool.", LogTag);
            return;
        }
        if (!IsValid(factory))
        {
            Log.Error("Cannot configure a pool with an invalid factory.", LogTag);
            return;
        }

        _factory = factory;
        _maxSize = Mathf.Max(maxSize, 0);
        var requestedSize = Mathf.Max(initialSize, 0);
        if (_maxSize > 0) requestedSize = Mathf.Min(requestedSize, _maxSize);

        for (var i = 0; i < requestedSize; i++)
        {
            var node = CreateNode();
            if (node == null) break;
            InvokePoolMethod(node, "_on_pool_released");
            _available.Add(node);
        }
    }

    public Node Acquire()
    {
        Node node;
        if (_available.Count > 0)
            node = _available[^1];
        else if (_maxSize == 0 || TotalCount < _maxSize)
            node = CreateNode();
        else
        {
            Log.Warn("Pool capacity reached.", LogTag);
            return null;
        }

        if (node == null) return null;
        _available.Remove(node);
        var instanceId = node.GetInstanceId();
        _inUse[instanceId] = node;
        InvokePoolMethod(node, "_on_pool_acquired");
        EmitSignal(SignalName.NodeAcquired, node);
        return node;
    }

    public bool Release(Node node)
    {
        if (!GodotObject.IsInstanceValid(node))
        {
            Log.Warn("Cannot release an invalid node.", LogTag);
            return false;
        }

        var instanceId = node.GetInstanceId();
        if (!_managed.ContainsKey(instanceId))
        {
            Log.Warn("Cannot release a node owned by another pool.", LogTag);
            return false;
        }
        if (!_inUse.Remove(instanceId))
        {
            Log.Warn("Cannot release a node that is not in use.", LogTag);
            return false;
        }

        InvokePoolMethod(node, "_on_pool_released");
        _available.Add(node);
        EmitSignal(SignalName.NodeReleased, node);
        return true;
    }

    public void Clear()
    {
        foreach (var node in _managed.Values)
            if (GodotObject.IsInstanceValid(node)) node.QueueFree();
        _available.Clear();
        _inUse.Clear();
        _managed.Clear();
    }

    public bool Owns(Node node) => GodotObject.IsInstanceValid(node) && _managed.ContainsKey(node.GetInstanceId());
    public bool IsInUse(Node node) => GodotObject.IsInstanceValid(node) && _inUse.ContainsKey(node.GetInstanceId());

    private Node CreateNode()
    {
        if (!IsValid(_factory))
        {
            Log.Error("Pool has not been configured.", LogTag);
            return null;
        }

        var value = _factory.Call();
        var node = value.AsGodotObject() as Node;
        if (node == null)
        {
            Log.Error("Pool factory must return a Node.", LogTag);
            return null;
        }
        if (node.GetParent() != null)
        {
            Log.Error("Pool factory returned a node that already has a parent.", LogTag);
            return null;
        }

        AddChild(node);
        _managed[node.GetInstanceId()] = node;
        node.TreeExiting += () => OnManagedNodeExiting(node);
        return node;
    }

    private static void InvokePoolMethod(Node node, string method)
    {
        if (node.HasMethod(method)) node.Call(method);
    }

    private static bool IsValid(Callable callable) => callable.Target != null || callable.Delegate != null;

    private void OnManagedNodeExiting(Node node)
    {
        var instanceId = node.GetInstanceId();
        _available.Remove(node);
        _inUse.Remove(instanceId);
        _managed.Remove(instanceId);
    }
}
