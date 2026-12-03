using Godot;

namespace HowToLiveAsASlime;

public partial class SlimeHud
{
    private CenterContainer _worldActionRow;
    private Label _worldActionText;

    // A single action sits in the lower safe area. A billboard over a tall
    // villager used to clip against the edge or disappear behind the dial.
    internal void SetWorldAction(string verb, Color ink)
    {
        if (_worldActionRow == null)
        {
            if (string.IsNullOrEmpty(verb)) return;
            const MouseFilterEnum ignore = MouseFilterEnum.Ignore;
            _worldActionRow = new CenterContainer { Name="WorldAction", MouseFilter=ignore };
            AddChild(_worldActionRow);
            _worldActionRow.SetAnchorsPreset(LayoutPreset.BottomWide);
            _worldActionRow.OffsetLeft = 0;
            _worldActionRow.OffsetRight = 0;
            _worldActionRow.OffsetTop = -84;
            _worldActionRow.OffsetBottom = -18;
            var brush = new PanelContainer { Name="Ink", MouseFilter=ignore };
            brush.AddThemeStyleboxOverride("panel", SkyDialSkin.Paint("action-brush", Colors.White, 27, 11));
            _worldActionRow.AddChild(brush);
            var line = new HBoxContainer { Name="Line", MouseFilter=ignore };
            line.AddThemeConstantOverride("separation",10);
            brush.AddChild(line);
            var paper = new PanelContainer { Name="Keycap", MouseFilter=ignore };
            paper.AddThemeStyleboxOverride("panel", SkyDialSkin.Paint("paper-button", Colors.White,8,3));
            line.AddChild(paper);
            var key = new Label { Name="Key", Text="F", HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center, MouseFilter=ignore };
            SkyDialSkin.Title(key, SkyDialSkin.Ink);
            key.AddThemeFontSizeOverride("font_size",17);
            paper.AddChild(key);
            _worldActionText = new Label { Name="Action", VerticalAlignment=VerticalAlignment.Center, MouseFilter=ignore };
            SkyDialSkin.Title(_worldActionText, SkyDialSkin.Cream,true);
            _worldActionText.AddThemeFontSizeOverride("font_size",18);
            line.AddChild(_worldActionText);
            _fieldHud.VisibilityChanged += RefreshWorldAction;
        }
        _worldActionText.Text = verb ?? "";
        _worldActionText.AddThemeColorOverride("font_color", ink);
        RefreshWorldAction();
    }

    // Teleporting and respawning both abandon the current conversation.
    internal void ClearPriorLocationHint()
    {
        _toast_timer = 0f;
        if (IsInstanceValid(_toast_pill)) _toast_pill.Visible = false;
    }

    private void RefreshWorldAction()
    {
        if (IsInstanceValid(_worldActionRow) && IsInstanceValid(_fieldHud))
            _worldActionRow.Visible = _fieldHud.Visible && !string.IsNullOrEmpty(_worldActionText.Text);
    }
}