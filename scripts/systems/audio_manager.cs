using Godot;

public partial class AudioManager : Node
{
    private const string LogTag = "AudioManager";

    [Export(PropertyHint.Range, "0,128,1")] public int InitialPoolSize { get; set; } = 8;
    [Export(PropertyHint.Range, "0,256,1")] public int MaxPoolSize { get; set; } = 32;
    [Export] public StringName DefaultBus { get; set; } = "Master";

    public int ActivePlayerCount => _playerPool?.InUseCount ?? 0;
    public int AvailablePlayerCount => _playerPool?.AvailableCount ?? 0;
    private NodePool _playerPool;

    public override void _Ready()
    {
        _playerPool = new NodePool { Name = "AudioPlayerPool" };
        AddChild(_playerPool);
        _playerPool.Configure(Callable.From(CreatePlayer), InitialPoolSize, MaxPoolSize);
    }

    public AudioStreamPlayer Play(AudioStream stream, float volumeDb = 0.0f, float pitchScale = 1.0f, StringName bus = default)
    {
        if (stream == null) { Log.Warn("Cannot play a null audio stream.", LogTag); return null; }
        if (_playerPool == null) { Log.Error("Audio manager is not ready.", LogTag); return null; }
        var player = _playerPool.Acquire() as AudioStreamPlayer;
        if (player == null) { Log.Warn("No audio player is available.", LogTag); return null; }
        player.Stream = stream;
        player.VolumeDb = volumeDb;
        player.PitchScale = pitchScale;
        player.Bus = bus.IsEmpty ? DefaultBus : bus;
        player.Play();
        return player;
    }

    public void Stop(AudioStreamPlayer player)
    {
        if (_playerPool == null || !_playerPool.IsInUse(player)) { Log.Warn("Cannot stop an audio player not owned by this manager.", LogTag); return; }
        player.Stop();
        ReleasePlayer(player);
    }

    public void StopAll()
    {
        if (_playerPool == null) return;
        foreach (var child in _playerPool.GetChildren())
            if (child is AudioStreamPlayer player && _playerPool.IsInUse(player)) { player.Stop(); ReleasePlayer(player); }
    }

    private AudioStreamPlayer CreatePlayer()
    {
        var player = new AudioStreamPlayer();
        player.Finished += () => OnPlayerFinished(player);
        return player;
    }

    private void OnPlayerFinished(AudioStreamPlayer player)
    {
        if (_playerPool != null && _playerPool.IsInUse(player)) ReleasePlayer(player);
    }

    private void ReleasePlayer(AudioStreamPlayer player)
    {
        player.Stream = null;
        player.VolumeDb = 0.0f;
        player.PitchScale = 1.0f;
        player.Bus = DefaultBus;
        _playerPool.Release(player);
    }
}
