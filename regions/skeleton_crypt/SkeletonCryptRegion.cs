using Godot;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class SkeletonCryptRegion : Node3D
{
    [Export] public SkeletonCryptProfile profile;

    private bool _preview_in_editor = true;
    [Export]
    public bool preview_in_editor
    {
        get => _preview_in_editor;
        set
        {
            _preview_in_editor = value;
            var cave = GetNodeOrNull<DungeonCaveBuilder>("SkeletonDungeonCave");
            if (cave != null)
                cave.preview_in_editor = value;
        }
    }

    public override void _Ready()
    {
        var cave = GetNodeOrNull<DungeonCaveBuilder>("SkeletonDungeonCave");
        if (cave != null)
        {
            cave.crypt_region = this;
            cave.preview_in_editor = _preview_in_editor;
        }
    }

    public SkeletonCryptProfile get_profile()
    {
        if (profile == null)
        {
            profile = GD.Load<SkeletonCryptProfile>("res://regions/skeleton_crypt/skeleton_crypt_default_profile.tres");
            if (profile == null)
                profile = new SkeletonCryptProfile();
        }
        return profile;
    }
}
