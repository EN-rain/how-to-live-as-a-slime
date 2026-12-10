using Godot;
using System.Collections.Generic;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class TerrainScene
{
    // Reuse the live trunk index. A tree bite invalidates this small local
    // list immediately instead of leaving a permanent ghost on the ground.
    internal int TreeShadeRevision { get; private set; }

    internal void CollectTreeShades(Vector3 camera,List<GroundShade> output)
    {
        output.Clear();
        const float extent=32f;
        for (int x=Mathf.FloorToInt((camera.X-extent)/TreeBiteCell);
            x<=Mathf.FloorToInt((camera.X+extent)/TreeBiteCell);++x)
        for (int z=Mathf.FloorToInt((camera.Z-extent)/TreeBiteCell);
            z<=Mathf.FloorToInt((camera.Z+extent)/TreeBiteCell);++z)
        {
            if (!_biteTrees.TryGetValue(new Vector2I(x,z),out var bucket)) continue;
            foreach (int i in bucket)
            {
                if (i<0 || i>=_cached_tree_data.Count) continue;
                var tree=_cached_tree_data[i];
                var root=VVec3(tree["position"]);
                if (root.DistanceSquaredTo(camera)>extent*extent || DBool(tree,"eaten",false)) continue;
                var surface=sample_surface_exact(root.X,root.Z);
                if (!surface.IsFinite() || surface.Y<.76f || surface.W<=sea_level+.22f) continue;
                Vector3 anchor=new(root.X,surface.W+.061f,root.Z);
                Vector3 normal=new(surface.X,surface.Y,surface.Z);
                float r=Mathf.Clamp(VFloat(tree["scale_xz"]),.32f,1.55f);
                float height=Mathf.Clamp(VFloat(tree["scale_y"])*2.88f,1.62f,4.2f);
                output.Add(GroundShade.Stamp(anchor,new(r*.87f,r*.96f),0,.37f,.12f,height*.36f,.23f,normal));
                output.Add(GroundShade.Stamp(anchor,new(2.45f*r,1.96f*r),i*.67f,.24f,.08f,height,.33f,normal));
            }
        }
    }
}
