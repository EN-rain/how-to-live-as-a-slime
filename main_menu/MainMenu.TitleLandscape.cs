using Godot;

namespace HowToLiveAsASlime;

public partial class MainMenu
{
    private Control _titleLandscape;
    private VideoStreamPlayer _titleMotion;
    private ShaderMaterial _titleScrim;
    private HFlowContainer _fieldMarginActions;
    private Control _fieldMarginLead;
    private Control _fieldMarginPause;
    private Control _fieldMarginIntroGap;

    private void BindTitleLandscape()
    {
        var composition = GetNodeOrNull<Control>("TitleLandscape");
        if (composition == null) return;
        composition.Visible = true;
        _titleLandscape = composition;
        _titleMotion = composition.GetNode<VideoStreamPlayer>("TrailMotion");
        _titleScrim = (ShaderMaterial)composition.GetNode<ColorRect>("ReadabilityShade").Material.Duplicate();
        composition.GetNode<ColorRect>("ReadabilityShade").Material = _titleScrim;

        var nav = GetNode<VBoxContainer>("MainMargin/MainLayout/LeftMenu");
        SkyDialSkin.Title(nav.GetNode<Label>("Lockup/GameTitle"), new Color("f7edd2"));
        SkyDialSkin.Title(nav.GetNode<Label>("Lockup/SlimeTitle"), new Color("dcebb8"));
        var note = nav.GetNode<Label>("Subtitle");
        note.AddThemeFontOverride("font", new SystemFont
        {
            FontNames = new[] { "Georgia", "Liberation Serif", "Noto Serif" },
            FontItalic = true,
        });
        note.AddThemeColorOverride("font_color", new Color("e7edda"));
        foreach (Label label in new[] { nav.GetNode<Label>("Lockup/GameTitle"), nav.GetNode<Label>("Lockup/SlimeTitle") })
        {
            label.AddThemeColorOverride("font_shadow_color", new Color("10271dc0"));
            label.AddThemeConstantOverride("shadow_offset_y", 2);
        }
        nav.GetNode<VBoxContainer>("Lockup").AddThemeConstantOverride("separation", -12);
        BindFieldMarginActions(nav);
        note.AddThemeColorOverride("font_shadow_color", new Color("102c2170"));
        note.AddThemeConstantOverride("shadow_offset_y", 2);

        _settings.settings_changed += OnTitleAccessibilityChanged;
        UpdateTitleMotion();
    }

    private void BindFieldMarginActions(VBoxContainer nav)
    {
        var buttons = nav.GetNode<VBoxContainer>("NavButtons");
        var firstPair = buttons.GetNode<HBoxContainer>("Utilities");
        var lastPair = buttons.GetNode<HBoxContainer>("Footer");
        _fieldMarginActions = new HFlowContainer { Name = "FieldMarginActions" };
        buttons.AddChild(_fieldMarginActions);
        foreach (var pair in new[] { firstPair, lastPair }) pair.Reparent(_fieldMarginActions);
        firstPair.AddThemeConstantOverride("separation", 36);
        lastPair.AddThemeConstantOverride("separation", 36);
        _fieldMarginActions.AddThemeConstantOverride("h_separation", 36);
        _fieldMarginActions.AddThemeConstantOverride("v_separation", 8);
        _fieldMarginLead = new Control { Name = "FieldMarginLead", MouseFilter = MouseFilterEnum.Ignore };
        nav.AddChild(_fieldMarginLead);
        nav.MoveChild(_fieldMarginLead, 0);
        _fieldMarginIntroGap = new Control { Name = "FieldMarginIntroGap", MouseFilter = MouseFilterEnum.Ignore };
        nav.AddChild(_fieldMarginIntroGap);
        nav.MoveChild(_fieldMarginIntroGap, buttons.GetIndex());
        _fieldMarginPause = new Control { Name = "FieldMarginPause", MouseFilter = MouseFilterEnum.Ignore };
        buttons.AddChild(_fieldMarginPause);
        buttons.MoveChild(_fieldMarginPause, 1);
        TitleTrailControls.WireFocus(play_btn, guide_btn, settings_btn, credits_btn, quit_btn);
    }

    private void FitFieldMarginLayout(bool compact, bool shortPage, bool sheetOpen)
    {
        var nav = GetNode<VBoxContainer>("MainMargin/MainLayout/LeftMenu");
        bool landscape = !compact && !shortPage && !sheetOpen;
        nav.Alignment = landscape ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.Center;
        _fieldMarginLead.Visible = landscape;
        _fieldMarginIntroGap.Visible = landscape;
        _fieldMarginIntroGap.CustomMinimumSize = new Vector2(0, Size.Y * 0.018f);
        _fieldMarginLead.CustomMinimumSize = new Vector2(0, Mathf.Max(0, Size.Y * 0.248f - 42f));
        _fieldMarginPause.CustomMinimumSize = new Vector2(0, landscape ? Mathf.Clamp(Size.Y * 0.089f, 32f, 79f) : 5f);
        int actionGap = Mathf.Clamp((int)(Size.X * 0.028f), 12, 54);
        _fieldMarginActions.AddThemeConstantOverride("h_separation", actionGap);
        foreach (BoxContainer pair in _fieldMarginActions.GetChildren()) pair.AddThemeConstantOverride("separation", actionGap);
        _fieldMarginActions.Alignment = compact ? FlowContainer.AlignmentMode.Center : FlowContainer.AlignmentMode.Begin;
    }

    private void SizeFieldMarginControls(bool compact, bool shortPage, Label title, Label slime, Label subtitle, VBoxContainer buttons)
    {
        int bodySize = compact ? 17 : Mathf.Clamp((int)(Size.X * 0.018f), 16, 25);
        int titleSize = compact || shortPage
            ? Mathf.Clamp((int)(Mathf.Min(Size.X, Size.Y * 1.2f) * 0.104f), 29, 57)
            : Mathf.Clamp((int)(Size.X * 0.053f), 38, 97);
        title.AddThemeFontSizeOverride("font_size", (int)(titleSize * 0.95f));
        slime.AddThemeFontSizeOverride("font_size", (int)(titleSize * 1.105f));
        subtitle.AddThemeFontSizeOverride("font_size", compact ? 18 : Mathf.Clamp((int)(Size.X * 0.022f), 18, 39));
        play_btn.SizeFlagsHorizontal = compact ? SizeFlags.ShrinkCenter : SizeFlags.ShrinkBegin;
        play_btn.Alignment = compact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        play_btn.CustomMinimumSize = new Vector2(compact ? 174f : Mathf.Clamp(Size.X * 0.192f, 165f, 318f), compact || shortPage ? 44f : Mathf.Clamp(Size.Y * 0.117f, 50f, 100f));
        play_btn.AddThemeFontSizeOverride("font_size", compact || shortPage ? 26 : Mathf.Clamp((int)(Size.X * 0.034f), 28, 53));
        foreach (Button action in new[] { guide_btn, settings_btn, credits_btn, quit_btn })
        {
            action.CustomMinimumSize = new Vector2(0, shortPage ? 27f : 34f);
            action.AddThemeFontSizeOverride("font_size", bodySize);
        }
        buttons.CustomMinimumSize = new Vector2(compact ? Mathf.Min(Size.X - 36f, 350f) : (!shortPage && _active_sheet == ActiveSheet.NONE ? Size.X * 0.415f : 0), 0);
        buttons.AddThemeConstantOverride("separation", shortPage ? 4 : 8);
    }
    public override void _ExitTree()
    {
        if (_titleLandscape != null && IsInstanceValid(_settings))
            _settings.settings_changed -= OnTitleAccessibilityChanged;
    }

    private void OnTitleAccessibilityChanged(string category, string key, Variant value)
    {
        if (category == "accessibility" && (key == "reduce_motion" || key == "high_contrast"))
            UpdateTitleMotion();
    }

    private void FitTitleLandscape()
    {
        if (_titleLandscape == null) return;
        Vector2 frame = new(1280, 720);
        float cover = Mathf.Max(Size.X / frame.X, Size.Y / frame.Y);
        Vector2 display = frame * cover;
        _titleMotion.Position = (Size - display) * 0.5f;
        _titleMotion.Size = display;
        // On upright windows shade behind the centered controls; on landscape
        // windows leave the trail and its wind animation unboxed and unobscured.
        _titleScrim.SetShaderParameter("compact", Size.X < 700f);
        UpdateTitleMotion();
    }

    private void UpdateTitleMotion()
    {
        if (_titleLandscape == null) return;
        bool reduce = _settings.get_value("accessibility", "reduce_motion", false).AsBool();
        _titleScrim.SetShaderParameter("strong_contrast",
            _settings.get_value("accessibility", "high_contrast", false).AsBool());
        if (reduce)
        {
            if (_titleMotion.IsPlaying()) _titleMotion.Stop();
            _titleMotion.Hide();
            return;
        }
        bool foreground = !_is_loading && _active_sheet == ActiveSheet.NONE;
        if (foreground && !_titleMotion.IsPlaying()) _titleMotion.Play();
        // Expose the poster while the video supplies its first decoded frame.
        _titleMotion.Visible = _titleMotion.IsPlaying() && foreground;
        _titleMotion.Paused = !foreground;
    }
}

