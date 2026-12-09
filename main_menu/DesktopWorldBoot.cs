using System;
using System.Threading.Tasks;
using Godot;

namespace HowToLiveAsASlime;

/// <summary>Single desktop Play handoff, not a world setting or an editor/rebuild mode.</summary>
internal sealed class DesktopWorldBoot
{
    private static DesktopWorldBoot _active;
    private readonly SceneTree _tree;
    private readonly CanvasLayer _carrier;
    private readonly Label _caption;
    private readonly bool _wasPaused;
    private readonly bool _trace;
    private readonly ulong _start;
    private readonly TaskCompletionSource<bool> _terrain = new();
    private readonly TaskCompletionSource<bool> _populated = new();
    private string _previous;
    private ulong _phaseStart;
    private ulong _lastOpportunity;

    internal DesktopWorldBoot(SceneTree tree, CanvasLayer carrier, Label caption, bool trace, ulong start)
    {
        _tree = tree;
        _carrier = carrier;
        _caption = caption;
        _wasPaused = tree.Paused;
        _trace = trace;
        _start = start;
    }

    internal Task<bool> TerrainReady => _terrain.Task;
    internal Task<bool> PopulationsReady => _populated.Task;
    internal bool TerrainStarted { get; private set; }

    internal static DesktopWorldBoot For(Node child) =>
        _active != null && child != null && child.IsInsideTree() && child.GetTree() == _active._tree &&
        child.GetParent()?.Name == "Main" ? _active : null;

    internal void Enter()
    {
        _active = this;
        _tree.Paused = true;
    }

    internal bool ClaimTerrain()
    {
        if (TerrainStarted) return false;
        TerrainStarted = true;
        return true;
    }

    internal async Task PaintPhase(string name)
    {
        if (_previous != null && _trace)
            GD.Print($"SKY BOOT phase {_previous}: {Time.GetTicksMsec() - _phaseStart} ms");
        _previous = name;
        if (GodotObject.IsInstanceValid(_caption)) _caption.Text = name;
        if (_trace) GD.Print($"SKY BOOT showing {name} +{Time.GetTicksMsec() - _start} ms");
        await DrawAndYield();
        _phaseStart = Time.GetTicksMsec();
    }

    internal bool ShouldYield => Time.GetTicksMsec() - _lastOpportunity >= 95;

    // Only used between existing whole work items, preserving their exact order and data.
    internal async Task DrawAndYield()
    {
        // No timed waits: request a real draw before continuing the current piece of world work.
        if (DisplayServer.GetName() != "headless")
            await _carrier.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await _carrier.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        _lastOpportunity = Time.GetTicksMsec();
        if (!GodotObject.IsInstanceValid(_carrier) || !_carrier.IsInsideTree())
            throw new InvalidOperationException("The startup controller was removed.");
    }

    internal void MarkTerrainReady() => _terrain.TrySetResult(true);
    internal void MarkPopulated() => _populated.TrySetResult(true);

    internal void Fail(Exception error)
    {
        GD.PushError("Desktop world preparation: " + error);
        _terrain.TrySetResult(false);
        _populated.TrySetResult(false);
    }

    internal void Leave()
    {
        if (_active == this) _active = null;
        _tree.Paused = _wasPaused;
    }
}
