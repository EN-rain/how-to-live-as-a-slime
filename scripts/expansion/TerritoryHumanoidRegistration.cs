using Godot;

namespace HowToLiveAsASlime;

// Own the shared hook here; the humanoid layouts remain independent.
public partial class WorldEcosystem
{
    partial void RegisterHumanoidTerritories(Node3D root) =>
        HumanoidTerritories.Add(this, _terrain, root);
}
