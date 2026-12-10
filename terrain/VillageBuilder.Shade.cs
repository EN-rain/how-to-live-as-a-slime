using System.Collections.Generic;
using Godot;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class VillageBuilder
{
    // Low has no depth map. The eaves still block skylight on the goods
    // and counter beneath them. Paint that gradient onto the two existing
    // batches once, never the cached scene or any shared source material.
    // Swapping back to Off or a shadow-map tier restores the exact meshes.
    internal sealed class CoveredMarket
    {
        private readonly List<(MeshInstance3D Node,Mesh Base,Mesh Shaded)> _parts = new(2);
        private readonly List<(Vector2 P,Vector2 Front,float Floor)> _stalls = new(STALL_SPECS.Count);

        internal CoveredMarket(Node village, TerrainScene terrain)
        {
            var group = village?.GetNodeOrNull("MarketStalls_Batched");
            if (group == null) return;
            var plaza = new Vector2(VILLAGE_CENTER.X,VILLAGE_CENTER.Z);
            foreach (var stall in STALL_SPECS)
            {
                Vector2 pos = plaza + VVec2(stall["offset"]) * V_SCALE;
                float yaw = VFloat(stall["yaw"]);
                _stalls.Add((pos,new(Mathf.Sin(yaw),Mathf.Cos(yaw)),
                    terrain.sample_surface_exact(pos.X,pos.Y).W + .07f));
            }
            foreach (var part in group.GetChildren())
                if (part is MeshInstance3D node && node.Mesh is ArrayMesh shared)
                    _parts.Add((node,shared,Paint(shared,node.GlobalTransform)));
        }

        internal void Apply(bool on)
        {
            foreach (var part in _parts)
                if (GodotObject.IsInstanceValid(part.Node)) part.Node.Mesh = on ? part.Shaded : part.Base;
        }

        private float Coverage(Vector3 vertex)
        {
            var xz = new Vector2(vertex.X,vertex.Z);
            foreach (var stall in _stalls)
            {
                var d = xz - stall.P;
                if (d.LengthSquared() > 8.8f) continue;
                float h = (vertex.Y-stall.Floor) / V_SCALE;
                if (h < -.15f || h > 2.54f) continue;
                float front = d.Dot(stall.Front) / V_SCALE;
                float side = Mathf.Abs(d.Cross(stall.Front)) / V_SCALE;
                float shade = (1-Mathf.SmoothStep(.23f,1.33f,front)) *
                    (1-Mathf.SmoothStep(.89f,1.92f,side));
                float occlusion = .38f + .14f*Mathf.SmoothStep(1.43f,2.38f,h)
                    + .21f*(1-Mathf.SmoothStep(.06f,.85f,h));
                return shade*occlusion;
            }
            return 0;
        }

        private ArrayMesh Paint(ArrayMesh source,Transform3D world)
        {
            var result = new ArrayMesh();
            for (int i=0;i<source.GetSurfaceCount();i++)
            {
                using var data = source.SurfaceGetArrays(i);
                var material = source.SurfaceGetMaterial(i);
                if (material is StandardMaterial3D mat && !mat.EmissionEnabled &&
                    !mat.ResourceName.Contains("RoundTiles") && mat.ShadingMode != BaseMaterial3D.ShadingModeEnum.Unshaded)
                {
                    var vertices = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var existing = data[(int)Mesh.ArrayType.Color];
                    bool tinted = mat.VertexColorUseAsAlbedo && existing.VariantType == Variant.Type.PackedColorArray;
                    var colors = tinted ? existing.AsColorArray() : new Color[vertices.Length];
                    bool srgb = tinted && mat.VertexColorIsSrgb;
                    for (int j=0;j<vertices.Length;j++)
                    {
                        float depth = Coverage(world * vertices[j]);
                        var tint = new Color(1-depth,1-depth*.91f,1-depth*.74f);
                        colors[j] = (tinted ? colors[j] : Colors.White) * (srgb ? tint.LinearToSrgb() : tint);
                    }
                    data[(int)Mesh.ArrayType.Color] = colors;
                    var canopy = (StandardMaterial3D)mat.Duplicate();
                    canopy.VertexColorUseAsAlbedo = true;
                    canopy.VertexColorIsSrgb = srgb;
                    material = canopy;
                }
                result.AddSurfaceFromArrays(source.SurfaceGetPrimitiveType(i),data);
                result.SurfaceSetMaterial(i,material);
            }
            return result;
        }
    }

    // A soft, fixed skylight occlusion term under permanent objects. Paint
    // the existing plaza grid, not an overlay plane or extra shadow caster.
    // Run once on both fresh builds and older matching baked villages.
    private static void ShadePlaza(Node3D root)
    {
        var roads = root.GetNodeOrNull<Node3D>("CobblestoneNetwork");
        if (roads == null) return;
        var marks = new List<(Vector2 center,Vector2 across,Vector2 half,float shade,float radius)>();
        void Mark(Vector2 p,float yaw,Vector2 half,float shade,float radius)
        {
            var across = new Vector2(Mathf.Cos(yaw),-Mathf.Sin(yaw));
            marks.Add((p*V_SCALE,across,half*V_SCALE,shade,radius));
        }
        foreach (var stall in STALL_SPECS)
        {
            var p = VVec2(stall["offset"]);
            float yaw = VFloat(stall["yaw"]);
            Mark(p, yaw, new(1.53f,.84f),.49f,1.12f);
        }
        foreach (var cart in WAGON_SPECS)
        {
            var p = VVec2(cart["offset"]);
            float yaw = VFloat(cart["yaw"]);
            var axle = new Vector2(Mathf.Cos(yaw),-Mathf.Sin(yaw));
            Mark(p, yaw, new(.76f,.79f),.44f,.94f);
            Mark(p + axle.Orthogonal()*1.27f, yaw, new(.47f,.9f),.18f,.82f);
        }
        foreach (var lamp in LANTERN_OFFSETS)
            Mark(lamp,0f,new(.23f,.23f),.38f,.86f);
        for (int x=-1;x<=1;x+=2)
        for (int z=-1;z<=1;z+=2)
            Mark(new(x*4.8f,z*4.8f), x*z*Mathf.Pi*.25f,new(.68f,.17f),.35f,.88f);

        var center = new Vector2(VILLAGE_CENTER.X,VILLAGE_CENTER.Z);
        foreach (string name in new[] {"PlazaInnerCobble","PlazaOuterRing","PlazaCenterApron"})
        {
            var ground = roads.GetNodeOrNull<MeshInstance3D>(name);
            if (ground?.Mesh is not ArrayMesh source || source.GetSurfaceCount()!=1 ||
                ground.MaterialOverride is not StandardMaterial3D material) continue;
            using var data = source.SurfaceGetArrays(0);
            var vertices = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var tint = new Color[vertices.Length];
            for (int i=0;i<vertices.Length;++i)
            {
                var v=vertices[i];
                var p=new Vector2(v.X,v.Z)-center;
                float depth = 0f;
                foreach (var mark in marks)
                {
                    var d=p-mark.center;
                    if (d.LengthSquared()>32f) continue;
                    var q=new Vector2(Mathf.Abs(d.Dot(mark.across)), Mathf.Abs(d.Cross(mark.across))) - mark.half;
                    float dist=new Vector2(Mathf.Max(0f,q.X), Mathf.Max(0f,q.Y)).Length();
                    depth=Mathf.Max(depth,mark.shade*(1f-Mathf.SmoothStep(0f,mark.radius,dist)));
                }
                tint[i]=new Color(1f-depth,1f-depth*.90f,1f-depth*.76f);
            }
            data[(int)Mesh.ArrayType.Color] = tint;
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            material.VertexColorUseAsAlbedo=true;
            material.VertexColorIsSrgb=false;
            ground.Mesh=mesh;
        }
    }
}
