using Godot;

namespace HowToLiveAsASlime;

/// <summary>The same two photo layers survive the paused world handoff, independent of the title scene.</summary>
public partial class LoadingScenery : Control
{
    // Native in-game vistas, not the title movie. Lead with four distinct locations even on short loads.
    private static readonly int[] Route =
    {
        12, 18, 16, 3, 8, 7, 5, 9, 2, 4, 1, 10, 11, 13, 14, 15, 17, 19, 20,
    };
    private const ulong HoldMs = 3400;
    private const ulong FadeMs = 750;
    private TextureRect _current;
    private TextureRect _incoming;
    private Texture2D _fallback;
    private int _index;
    private int _run;
    private bool _fetching;
    private ulong _shownAt;
    private ulong _fadeStart;

    public override void _Ready()
    {
        _current = GetNode<TextureRect>("Current");
        _incoming = GetNode<TextureRect>("Incoming");
        _fallback = _current.Texture;
        SetProcess(false);
    }

    private static string Photo(int index) => $"res://main_menu/art/loading_scenery/{Route[index]:00}.webp";

    internal void Start(bool reducedMotion)
    {
        Stop(releasePhoto: true);
        if (DisplayServer.GetName() == "headless") return;
        // Never replace the still fallback with a missing capture or a blank frame.
        for (_index = 0; _index < Route.Length; _index++)
        {
            string path = Photo(_index);
            if (!ResourceLoader.Exists(path)) continue;
            var first = ResourceLoader.Load<Texture2D>(path, "Texture2D", ResourceLoader.CacheMode.Ignore);
            if (first == null) continue;
            _current.Texture = first;
            _shownAt = Time.GetTicksMsec();
            SetProcess(!reducedMotion);
            return;
        }
    }

    internal void Stop(bool releasePhoto = false)
    {
        SetProcess(false);
        _run++;
        _fetching = false;
        _fadeStart = 0;
        _incoming.Texture = null;
        _incoming.SelfModulate = new Color(1, 1, 1, 0);
        if (releasePhoto) _current.Texture = _fallback;
    }

    public override void _Process(double delta)
    {
        // Real elapsed time, not accumulated game delta: startup can pause simulation for a long frame.
        ulong now = Time.GetTicksMsec();
        ulong elapsed = now - _shownAt;
        if (_incoming.Texture == null)
        {
            if (!_fetching && elapsed >= 350) PrepareNext(_run);
            return;
        }
        if (elapsed < HoldMs) return;
        if (_fadeStart == 0) _fadeStart = now;
        float opacity = Mathf.SmoothStep(0f, FadeMs, now - _fadeStart);
        _incoming.SelfModulate = new Color(1, 1, 1, opacity);
        if (opacity < 1f) return;

        // Keep the outgoing image opaque until the next image fully covers it.
        _current.Texture = _incoming.Texture;
        _incoming.Texture = null;
        _incoming.SelfModulate = new Color(1, 1, 1, 0);
        _shownAt = now;
        _fadeStart = 0;
    }

    private async void PrepareNext(int run)
    {
        _fetching = true;
        var tree = GetTree();
        for (int step = 1; step < Route.Length; step++)
        {
            int next = (_index + step) % Route.Length;
            string path = Photo(next);
            if (!ResourceLoader.Exists(path) ||
                ResourceLoader.LoadThreadedRequest(path, "Texture2D", false, ResourceLoader.CacheMode.Ignore) != Error.Ok)
                continue;
            // Drain an outstanding request even after Back/Retry, but never repaint a different run.
            while (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var photo = ResourceLoader.LoadThreadedGet(path) as Texture2D;
            if (!IsInstanceValid(this) || _run != run) return;
            if (photo == null) continue;
            _index = next;
            _incoming.Texture = photo;
            _fetching = false;
            return;
        }
        SetProcess(false); // Just one usable photograph. Keep it rather than fading it into itself.
    }
}
