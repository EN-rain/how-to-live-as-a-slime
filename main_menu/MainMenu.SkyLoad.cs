using System;
using Godot;
using GArray = Godot.Collections.Array;

namespace HowToLiveAsASlime;

public partial class MainMenu
{
    private enum LoadPhase { Idle, Resources, World, Error }
    private LoadPhase _desktopLoadPhase;
    private readonly GArray _engineProgress = new();
    private Label _desktopLoadError;
    private HBoxContainer _desktopLoadActions;
    private Button _desktopLoadRetry;
    private ulong _desktopLoadStart;
    private LoadingScenery Scenery => loading_overlay?.GetNodeOrNull<LoadingScenery>("Scenery");

    private static bool TraceLoad => Array.Exists(OS.GetCmdlineUserArgs(), static x => x == "--trace-desktop-load");

    private void CreateDesktopLoadControls()
    {
        var column = loading_overlay?.GetNodeOrNull<VBoxContainer>("Center/VBox");
        if (column == null) return;
        _desktopLoadError = new Label
        {
            Name = "LoadErrorDetail", Visible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _desktopLoadError.AddThemeColorOverride("font_color", SkyDialSkin.Sage);
        column.AddChild(_desktopLoadError);
        _desktopLoadActions = new HBoxContainer
        {
            Name = "LoadRecovery", Visible = false,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        column.AddChild(_desktopLoadActions);
        _desktopLoadRetry = new Button { Name = "RetryLoad", Text = "Retry", ThemeTypeVariation = "NotebookPrimary" };
        _desktopLoadRetry.Pressed += StartDesktopLoad;
        _desktopLoadActions.AddChild(_desktopLoadRetry);
        var back = new Button { Name = "BackFromLoad", Text = "Back to menu" };
        back.Pressed += () =>
        {
            _desktopLoadPhase = LoadPhase.Idle;
            _is_loading = false;
            Scenery?.Stop(releasePhoto: true);
            UpdateTitleMotion();
            loading_overlay?.Hide();
            play_btn?.GrabFocus();
        };
        _desktopLoadActions.AddChild(back);
        if (loading_bar != null)
        {
            loading_bar.ShowPercentage = false;
            loading_bar.MaxValue = 100;
        }
    }

    private void StartDesktopLoad()
    {
        if (_is_loading) return;
        if (_active_sheet != ActiveSheet.NONE) _show_sheet(ActiveSheet.NONE);
        _is_loading = true;
        UpdateTitleMotion();
        _desktopLoadStart = Time.GetTicksMsec();
        _desktopLoadPhase = LoadPhase.Resources;
        _engineProgress.Clear();
        _desktopLoadError?.Hide();
        _desktopLoadActions?.Hide();
        if (loading_bar != null) loading_bar.Value = 0;
        ShowDesktopProgress(null);
        if (loading_status_lbl != null) loading_status_lbl.Text = "Loading scene resources…";
        loading_overlay?.Show();
        Scenery?.Start(DesktopLoadReducesMotion());
        Error request = ResourceLoader.LoadThreadedRequest(game_scene_path, "PackedScene");
        if (request != Error.Ok)
        {
            FailDesktopLoad("Scene request failed", request);
            return;
        }
        if (TraceLoad) GD.Print("SKY BOOT begin scene resource request");
        SetProcess(true);
    }

    private bool DesktopLoadReducesMotion() =>
        _settings != null && _settings.get_value("accessibility", "reduce_motion", false).AsBool();

    private void ShowDesktopProgress(double? fraction)
    {
        if (loading_bar == null) return;
        bool reducedMotion = DesktopLoadReducesMotion();
        loading_bar.Visible = fraction.HasValue || !reducedMotion;
        loading_bar.Indeterminate = !fraction.HasValue;
        if (fraction.HasValue) loading_bar.Value = fraction.Value * 100;
    }

    private void UpdateDesktopLoad()
    {
        if (_desktopLoadPhase != LoadPhase.Resources) return;
        _engineProgress.Clear();
        ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(game_scene_path, _engineProgress);
        if (status == ResourceLoader.ThreadLoadStatus.InProgress)
        {
            if (loading_bar != null && _engineProgress.Count > 0)
            {
                double fraction = _engineProgress[0].AsDouble();
                if (fraction > 0 && fraction < 1 && double.IsFinite(fraction))
                    ShowDesktopProgress(fraction);
                else
                    ShowDesktopProgress(null);
            }
            return;
        }

        if (status != ResourceLoader.ThreadLoadStatus.Loaded)
        {
            // Release a completed failed request rather than retrying a synchronous load on the UI thread.
            if (status == ResourceLoader.ThreadLoadStatus.Failed)
                ResourceLoader.LoadThreadedGet(game_scene_path);
            FailDesktopLoad("Scene resources could not be loaded", Error.CantOpen);
            return;
        }

        if (ResourceLoader.LoadThreadedGet(game_scene_path) is not PackedScene scene || !scene.CanInstantiate())
        {
            FailDesktopLoad("Scene is not a playable world", Error.CantCreate);
            return;
        }
        _desktopLoadPhase = LoadPhase.World;
        SetProcess(false);
        if (loading_status_lbl != null) loading_status_lbl.Text = "Preparing the world…";
        ShowDesktopProgress(null);
        if (TraceLoad) GD.Print($"SKY BOOT resources ready +{Time.GetTicksMsec() - _desktopLoadStart} ms");
        ShowWorldWhenReady(scene);
    }

    private async void ShowWorldWhenReady(PackedScene scene)
    {
        var tree = GetTree();
        // Paint the real next phase before Godot instantiates authored scene nodes on the main thread.
        if (DisplayServer.GetName() == "headless") await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        else await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!IsInsideTree()) return;

        var carrier = new CanvasLayer { Name = "WorldReadinessOverlay", Layer = 200, ProcessMode = ProcessModeEnum.Always };
        tree.Root.AddChild(carrier);
        if (loading_overlay != null)
        {
            // Keep the real loader visually in place after the title scene is freed.
            loading_overlay.Theme = SkyDialSkin.DesktopTheme();
            loading_overlay.Reparent(carrier, false);
            loading_overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        ulong start = _desktopLoadStart;
        bool trace = TraceLoad;
        bool compareSync = OS.GetUserDataDir().Contains("slime-sky-qa-", StringComparison.OrdinalIgnoreCase) &&
            Array.Exists(OS.GetCmdlineUserArgs(), static x => x == "--qa-sync-desktop-world");
        DesktopWorldBoot boot = !compareSync && game_scene_path == "res://scenes/main.tscn"
            ? new DesktopWorldBoot(tree, carrier, loading_status_lbl, trace, start)
            : null;
        boot?.Enter();
        var changed = carrier.ToSignal(tree, SceneTree.SignalName.SceneChanged);
        Error transition = tree.ChangeSceneToPacked(scene);
        if (transition != Error.Ok)
        {
            boot?.Leave();
            loading_overlay?.Reparent(this, false);
            carrier.QueueFree();
            FailDesktopLoad("World could not be opened", transition);
            return;
        }
        await changed;
        if (boot != null)
        {
            try
            {
                var world = tree.CurrentScene;
                if (!boot.TerrainStarted || world?.GetNodeOrNull<WorldEcosystem>("WorldEcosystem") == null
                    || !await boot.TerrainReady || !await boot.PopulationsReady)
                    throw new InvalidOperationException("Required world setup did not complete.");
                await boot.PaintPhase("Finalizing controls and lighting…");
                var hud = world.GetNodeOrNull<SlimeHud>("HudLayer/Hud");
                var player = world.GetNodeOrNull<Slime>("Slime");
                if (hud == null || player?.motor == null)
                    throw new InvalidOperationException("The player controls could not be initialized.");
                hud.FinishDesktopNotebook();
                var weather = world.GetNodeOrNull<WorldTimeWeather>("WorldTimeWeather");
                if (weather != null)
                {
                    weather._resolve_scene_refs();
                    weather._apply_lighting_and_globals(true);
                }
                boot.Leave();
            }
            catch (Exception error)
            {
                boot.Fail(error);
                ShowWorldStartupFailure(tree, carrier, boot);
                return;
            }
        }
        // The tree's committed scene and its deferred initialization must exist before revealing it.
        await carrier.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        carrier.GetNodeOrNull<LoadingScenery>("LoadingOverlay/Scenery")?.Stop(releasePhoto: true);
        carrier.Hide();
        if (DisplayServer.GetName() != "headless")
            await carrier.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (trace) GD.Print($"SKY BOOT playable world presented +{Time.GetTicksMsec() - start} ms");
        carrier.QueueFree();
    }

    private static void ShowWorldStartupFailure(SceneTree tree, CanvasLayer carrier, DesktopWorldBoot boot)
    {
        var surface = carrier.GetNodeOrNull<Control>("LoadingOverlay");
        surface?.GetNodeOrNull<LoadingScenery>("Scenery")?.Stop();
        var caption = surface?.GetNodeOrNull<Label>("Center/VBox/StatusLabel");
        var bar = surface?.GetNodeOrNull<ProgressBar>("Center/VBox/ProgressBar");
        var column = surface?.GetNodeOrNull<VBoxContainer>("Center/VBox");
        bar?.Hide();
        if (caption != null) caption.Text = "Couldn’t prepare the world";
        if (column == null)
        {
            boot.Leave();
            tree.ChangeSceneToFile("res://main_menu/main_menu.tscn");
            carrier.QueueFree();
            return;
        }
        var back = new Button { Text = "Back to menu", ThemeTypeVariation = "NotebookPrimary" };
        back.Pressed += () =>
        {
            boot.Leave();
            tree.ChangeSceneToFile("res://main_menu/main_menu.tscn");
            carrier.QueueFree();
        };
        column.AddChild(back);
        back.GrabFocus();
    }

    private void FailDesktopLoad(string reason, Error error)
    {
        _desktopLoadPhase = LoadPhase.Error;
        _is_loading = false;
        SetProcess(false);
        Scenery?.Stop();
        loading_bar?.Hide();
        if (loading_status_lbl != null) loading_status_lbl.Text = "Couldn’t start the world";
        if (_desktopLoadError != null)
        {
            _desktopLoadError.Text = reason + ".";
            _desktopLoadError.Show();
        }
        _desktopLoadActions?.Show();
        _desktopLoadRetry?.GrabFocus();
        GD.PushWarning($"Desktop load: {reason} ({error}).");
    }
}
