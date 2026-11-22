using Godot;
using System.Collections.Generic;

namespace HowToLiveAsASlime;

public partial class SlimeHud
{
    // Each window owns its frame, content, keyboard focus and (if needed)
    // scroll position. Only the input blocker is shared. Don't briefly resume
    // gameplay when returning from a child window to the one that opened it.
    private enum FieldWindow { Closed, Notebook, Atlas, Settings, Developer }
    private readonly Dictionary<FieldWindow,PanelContainer> _windows = new();
    private readonly Dictionary<FieldWindow,Button> _windowExit = new();
    private readonly Stack<(FieldWindow window, Control focus)> _windowHistory = new();
    private FieldWindow _currentWindow;
    private Button _continueGame;

    public bool is_menu_open() => _menu_open && _menu_backdrop?.Visible == true;

    public void open_menu(string tab = "settings") => _set_menu_open(true, tab);
    public void close_menu() => _set_menu_open(false);

    public void _set_menu_open(bool open, string tab = "")
    {
        if (!open)
        {
            _windowHistory.Clear();
            ShowWindow(FieldWindow.Closed);
            return;
        }
        if (_menu_backdrop == null || (IsInstanceValid(slime) && slime.is_dead)) return;
        var next = tab switch
        {
            "map" => FieldWindow.Atlas,
            "dev" or "teleport" => FieldWindow.Developer,
            "settings" => FieldWindow.Settings,
            _ => FieldWindow.Notebook
        };
        if (next == _currentWindow) return;
        if (_currentWindow != FieldWindow.Closed)
            _windowHistory.Push((_currentWindow, GetViewport().GuiGetFocusOwner()));
        ShowWindow(next);
    }

    private void GoBack()
    {
        if (_windowHistory.TryPop(out var prior))
            ShowWindow(prior.window, prior.focus);
        else close_menu();
    }

    private void ShowWindow(FieldWindow next, Control restore = null)
    {
        if (_menu_backdrop == null) return;
        bool active = next != FieldWindow.Closed;
        _menu_open = active;
        if (_windows.TryGetValue(_currentWindow, out var old)) old.Hide();
        _currentWindow = next;
        _menu_backdrop.Visible = active;
        if (_fieldHud != null) _fieldHud.Visible = !active;
        if (_skyDialHud != null) _skyDialHud.Visible = !active;
        if (_settings_btn != null) _settings_btn.Visible = !active;
        if (!active) return;

        var card = _windows[next];
        var exit = next == FieldWindow.Notebook ? _continueGame : _windowExit[next];
        if (next != FieldWindow.Notebook)
            exit.Text = _windowHistory.Count > 0 ? "Back" : "Close";
        card.Show();
        if (next == FieldWindow.Atlas) OpenSurvey();
        if (next is FieldWindow.Settings or FieldWindow.Developer) _sync_menu_controls();
        if (IsInstanceValid(restore) && restore.IsVisibleInTree() && card.IsAncestorOf(restore))
            restore.GrabFocus();
        else exit.GrabFocus();
    }

    public void _build_pause_menu_ui()
    {
        if (_menu_backdrop != null) return;
        _menu_backdrop = new ColorRect
        {
            Name = "PauseMenuBackdrop", Color = new Color(0,0,0,.45f),
            MouseFilter = MouseFilterEnum.Stop, ZIndex = 40, Visible = false
        };
        AddChild(_menu_backdrop);
        _menu_backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer { Name = "FieldWindows", MouseFilter = MouseFilterEnum.Stop };
        _menu_backdrop.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        BuildNotebook(FramedWindow(center, FieldWindow.Notebook, "PauseCard", "Field notebook", 452, 270));
        BuildMapWindow(FieldFrame(center, FieldWindow.Atlas, "MapCard", 1080, 646));
        var settings = FramedWindow(center, FieldWindow.Settings, "SettingsCard", "Settings", 782, 334);
        BuildSettingsContent(ScrollableBody(settings, "Preferences", 12));
        var developer = FramedWindow(center, FieldWindow.Developer, "DevCard", "Dev tools", 962, 622);
        BuildDeveloperContent(ScrollableBody(developer, "DeveloperControls", 10));

        void FitDestinations()
        {
            foreach (var grid in _destinationGrids) grid.Columns = Size.X < 760 ? 1 : 2;
        }
        Resized += FitDestinations;
        FitDestinations();
        BuildPocketAtlas();
        TreeExiting += () => _journal?.Save();
    }

    private PanelContainer FieldFrame(CenterContainer center, FieldWindow id, string name,
        int width, int height)
    {
        var card = new PanelContainer
        {
            Name = name, Theme = NotebookControls.ThemeForField(), Visible = false,
            MouseFilter = MouseFilterEnum.Stop
        };
        _windows.Add(id, card);
        if (id == FieldWindow.Atlas)
            card.AddThemeStyleboxOverride("panel",new StyleBoxEmpty());
        else SkyDialSkin.Panel(card, 17, 12);
        void Fit()
        {
            card.CustomMinimumSize = new Vector2(Mathf.Clamp(Size.X-26,250,width),
                Mathf.Clamp(Size.Y-30,220,height));
        }
        Resized += Fit;
        Fit();
        center.AddChild(card);
        return card;
    }

    private VBoxContainer FramedWindow(CenterContainer center, FieldWindow id, string name,
        string title, int width, int height)
    {
        var card = FieldFrame(center, id, name, width, height);
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left",18);
        pad.AddThemeConstantOverride("margin_right",18);
        pad.AddThemeConstantOverride("margin_top",14);
        pad.AddThemeConstantOverride("margin_bottom",14);
        card.AddChild(pad);
        var body = new VBoxContainer { Name = "Body" };
        body.AddThemeConstantOverride("separation", 10);
        pad.AddChild(body);
        var header = new HBoxContainer { Name = "Header" };
        body.AddChild(header);
        var heading = new Label { Text = title, Name = "Title", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        SkyDialSkin.Title(heading, SkyDialSkin.Cream);
        heading.AddThemeFontSizeOverride("font_size",23);
        header.AddChild(heading);
        if (id != FieldWindow.Notebook)
        {
            var back = _make_panel_btn("Close");
            back.Name = "Dismiss";
            back.CustomMinimumSize = new Vector2(90,36);
            back.Pressed += GoBack;
            header.AddChild(back);
            _windowExit.Add(id, back);
        }
        else
        {
            var sprig = new TextureRect
            {
                Texture = SkyDialSkin.Art("meadow"), CustomMinimumSize = new Vector2(94,37),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore
            };
            header.AddChild(sprig);
        }
        body.AddChild(new HSeparator());
        return body;
    }

    private static VBoxContainer ScrollableBody(VBoxContainer window, string name, int spacing)
    {
        var scroll = new ScrollContainer
        {
            Name = name + "Scroll", SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        window.AddChild(scroll);
        var body = new VBoxContainer { Name = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", spacing);
        scroll.AddChild(body);
        return body;
    }

    private void BuildNotebook(VBoxContainer window)
    {
        _continueGame = _make_panel_btn("Resume Game", false, true);
        _continueGame.Pressed += close_menu;
        window.AddChild(_continueGame);
        var actions = new HBoxContainer { Name = "OpenWindow" };
        actions.AddThemeConstantOverride("separation",10);
        window.AddChild(actions);
        foreach (var (caption, route) in new[] { ("Map","map"), ("Settings","settings"), ("Dev","dev") })
        {
            var restore = _make_panel_btn(caption);
            restore.Name = caption;
            restore.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            restore.Pressed += () => open_menu(route);
            actions.AddChild(restore);
        }
        var main = _make_panel_btn("Return to Main Menu");
        main.Pressed += () =>
        {
            if (GetTree() != null && FileAccess.FileExists("res://main_menu/main_menu.tscn"))
                GetTree().ChangeSceneToFile("res://main_menu/main_menu.tscn");
        };
        window.AddChild(main);
    }
}
