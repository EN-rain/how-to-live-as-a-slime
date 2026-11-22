using Godot;

namespace HowToLiveAsASlime;

public partial class SlimeHud
{
    private ExplorationJournal _journal;
    private FieldAtlas _atlas;
    private FieldAtlas _pocket;
    private Label _pocketLabel;
    private void RecordSurvey(TerrainScene terrain, float ground, string location, bool resetView = false)
    {
        if (slime?.model == null || slime.is_dead || !GodotObject.IsInstanceValid(terrain))
        {
            _journal?.LiftPen();
            return;
        }
        _journal ??= new ExplorationJournal(terrain);
        var foot = slime.model.foot;
        var mode = ExplorationJournal.Locate(foot, ground, terrain.enable_cave);
        bool walking = !(slime.dev_mode && (slime.dev_noclip || slime.dev_fly));
        _journal.Observe(foot, mode, walking);
        _journal.MaybeSave();
        if (!_menu_open && _pocket != null) _pocket.ShowSurvey(_journal, terrain, location, false);
        if (_currentWindow == FieldWindow.Atlas && _atlas?.IsVisibleInTree() == true)
            _atlas.ShowSurvey(_journal, terrain, location, resetView);
    }

    private void OpenSurvey()
    {
        if (slime?.model == null) return;
        var terrain = _terrain_node as TerrainScene ?? GetTree().GetFirstNodeInGroup("terrain") as TerrainScene;
        if (!GodotObject.IsInstanceValid(terrain)) return;
        var pos = slime.GlobalPosition;
        float ground = terrain.sample_height(pos.X,pos.Z);
        RecordSurvey(terrain, ground, WorldLandmarks.describe_zone(pos,ground,terrain.get_webwood_center()), true);
        _journal?.Save();
    }

    private void BuildPocketAtlas()
    {
        var button = new Button
        {
            Name = "PocketMap", TooltipText = "Open the field atlas", MouseDefaultCursorShape = CursorShape.PointingHand,
            FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop
        };
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" })
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        button.Pressed += () => open_menu("map");
        _skyDialHud.AddChild(button);
        _pocket = new FieldAtlas { Name = "PocketSurvey", Inset = true, MouseFilter = MouseFilterEnum.Ignore };
        button.AddChild(_pocket);
        _pocketLabel = new Label
        {
            Name = "MapBinding", HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore
        };
        _pocketLabel.AddThemeFontOverride("font", SkyDialSkin.Serif);
        _pocketLabel.AddThemeColorOverride("font_color", SkyDialSkin.Cream);
        _pocketLabel.AddThemeColorOverride("font_outline_color", SkyDialSkin.Ink);
        _pocketLabel.AddThemeConstantOverride("outline_size",4);
        button.AddChild(_pocketLabel);
        void ResizeInset()
        {
            float scale = Mathf.Clamp(Mathf.Min(Size.X / 1230f, Size.Y / 690f), .73f, 1.18f);
            button.Position = new Vector2(21,18)*scale;
            button.Size = new Vector2(166,136)*scale;
            _pocket.Position = Vector2.Zero;
            _pocket.Size = button.Size;
            _pocketLabel.Position = new Vector2(0,109)*scale;
            _pocketLabel.Size = new Vector2(166,23)*scale;
            _pocketLabel.AddThemeFontSizeOverride("font_size", Mathf.Max(12,Mathf.RoundToInt(15*scale)));
        }
        var settings = SlimeSettings.get_or_create();
        void Hint()
        {
            string key = settings.get_action_primary_label("open_map");
            _pocketLabel.Text = key == "Unbound" ? "Map" : "Map  ·  " + key;
        }
        settings.keybindings_changed += Hint;
        TreeExiting += () => { if (GodotObject.IsInstanceValid(settings)) settings.keybindings_changed -= Hint; };
        Resized += ResizeInset;
        ResizeInset();
        Hint();
    }

    private Button AtlasButton(string caption)
    {
        var button = _make_panel_btn(caption);
        // Keep keyboard focus on the native control. Change only the ink,
        // not the parchment plate or the notebook's shared focus style.
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        button.AddThemeColorOverride("font_focus_color", new Color("813c19"));
        return button;
    }

    private void BuildMapWindow(PanelContainer frame)
    {
        // The chart fills its frame. The controls float over the paper, so
        // there is no fixed notebook column or title bar taking map space.
        CaveFloorPlan.Prewarm();
        var pane = new Control { Name = "Chart" };
        frame.AddChild(pane);
        _atlas = new FieldAtlas { Name = "FieldAtlas", MouseFilter = MouseFilterEnum.Stop };
        pane.AddChild(_atlas);
        _atlas.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var dismiss = AtlasButton("Close");
        dismiss.Name = "Dismiss";
        dismiss.CustomMinimumSize = new Vector2(88,36);
        dismiss.Pressed += GoBack;
        pane.AddChild(dismiss);
        dismiss.SetAnchorsPreset(LayoutPreset.TopRight);
        dismiss.GrowHorizontal = GrowDirection.Begin;
        dismiss.OffsetLeft = -107;
        dismiss.OffsetRight = -19;
        dismiss.OffsetTop = 19;
        dismiss.OffsetBottom = 55;
        _windowExit.Add(FieldWindow.Atlas,dismiss);

        var switchFloor = AtlasButton("Surface");
        switchFloor.Name = "LayerSwitch";
        switchFloor.Visible = false;
        switchFloor.Pressed += _atlas.ToggleFloor;
        switchFloor.TooltipText = "Switch between surveyed ground and the current cave";
        pane.AddChild(switchFloor);
        switchFloor.SetAnchorsPreset(LayoutPreset.TopRight);
        switchFloor.GrowHorizontal = GrowDirection.Begin;
        switchFloor.OffsetLeft = -222;
        switchFloor.OffsetRight = -118;
        switchFloor.OffsetTop = 19;
        switchFloor.OffsetBottom = 55;
        _atlas.LayerSwitch = switchFloor;

        var tools = new HBoxContainer { Name = "MapTools" };
        tools.AddThemeConstantOverride("separation", 6);
        pane.AddChild(tools);
        var outBtn = AtlasButton("−");
        outBtn.Name = "ZoomOut";
        outBtn.TooltipText = "Zoom out";
        outBtn.Pressed += () => _atlas.ZoomBy(1/1.32f);
        tools.AddChild(outBtn);
        var inBtn = AtlasButton("+");
        inBtn.Name = "ZoomIn";
        inBtn.TooltipText = "Zoom in";
        inBtn.Pressed += () => _atlas.ZoomBy(1.32f);
        tools.AddChild(inBtn);
        var home = AtlasButton("Recenter");
        home.TooltipText = "Return to your slime";
        home.Pressed += _atlas.Recenter;
        tools.AddChild(home);
        tools.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.Minsize, 19);
        tools.GrowHorizontal = GrowDirection.Begin;
        tools.GrowVertical = GrowDirection.Begin;
    }
}
