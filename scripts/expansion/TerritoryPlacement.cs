using System;
using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

/// <summary>Start-up-only helpers for small, authored pockets. Does not add a world update loop.</summary>
internal static class TerritoryPlacement
{
    internal static Vector3 Ground(TerrainScene terrain, Vector2 xz, float lift = 0f) =>
        new(xz.X, terrain.sample_surface_exact(xz.X, xz.Y).W + lift, xz.Y);

    internal static Vector2 Xz(Vector3 p) => new(p.X, p.Z);

    internal static bool Walkable(TerrainScene terrain, Vector2 p, float minHeight, float maxHeight,
        float minNormal = 0.88f, float maxHeightError = .40f)
    {
        var surface = terrain.sample_surface_exact(p.X, p.Y);
        return float.IsFinite(surface.W) && surface.W >= minHeight && surface.W <= maxHeight &&
               surface.Y >= minNormal &&
               Mathf.Abs(terrain.sample_height(p.X, p.Y) - surface.W) <= maxHeightError &&
               !terrain.is_point_in_cave_cutout(p.X, p.Y);
    }

    internal static bool TryNear(TerrainScene terrain, Vector2 desired, float reach, Func<Vector2, bool> allow,
        out Vector2 result)
    {
        if (allow(desired))
        {
            result = desired;
            return true;
        }
        for (float radius = 1.25f; radius <= reach; radius += 1.25f)
            for (int i = 0; i < 16; i++)
            {
                Vector2 p = desired + Vector2.FromAngle(i * Mathf.Tau / 16f) * radius;
                if (allow(p))
                {
                    result = p;
                    return true;
                }
            }
        result = desired;
        return false;
    }

    internal static Node3D Pocket(Node3D root, TerrainScene terrain, string name, Vector2 anchor,
        Vector2 approach, float cameraRadius = 16f)
    {
        var node = new Node3D { Name = name };
        node.SetMeta("territory_view_anchor", Ground(terrain, anchor));
        node.SetMeta("territory_approach", Ground(terrain, approach));
        node.SetMeta("territory_view_radius", cameraRadius);
        root.AddChild(node);
        return node;
    }

    private static StandardMaterial3D Mat(Color color) => new() { AlbedoColor = color, Roughness = 1f };
    private static readonly StandardMaterial3D Wood = Mat(new Color("503a29"));
    private static readonly StandardMaterial3D Board = Mat(new Color("4f3a2a"));
    private static readonly StandardMaterial3D Rim = Mat(new Color("b58149"));

    internal static void PutSign(Node3D pocket, TerrainScene terrain, Vector2 at, Vector2 facing,
        string label, Color accent)
    {
        Vector2 outward = (facing - at).Normalized();
        var sign = new Node3D { Name = "TrailSign", Position = Ground(terrain, at) };
        sign.Rotation = new(0, Mathf.Atan2(outward.X, outward.Y), 0);
        pocket.AddChild(sign);
        Box(sign, "Posts", Wood, new(.17f, 1.48f, .19f), new(0, .48f, 0));
        float width = Mathf.Max(1.8f, .165f * label.Length + .18f);
        Box(sign, "OuterBoard", Rim, new(width, .54f, .13f), new(0, 1.24f, 0));
        Box(sign, "InkBoard", Board, new(width - .14f, .43f, .035f), new(0, 1.24f, .075f));
        var tag = new Label3D
        {
            Name = "Engraving", Text = label, FontSize = 53, PixelSize = .0049f, Modulate = accent,
            OutlineSize = 0, Position = new(0, 1.24f, .108f), AlphaCut = Label3D.AlphaCutMode.Discard,
            VisibilityRangeEnd = 45, VisibilityRangeEndMargin = 5,
        };
        sign.AddChild(tag);
    }

    private static void Box(Node3D parent, string name, Material mat, Vector3 size, Vector3 at)
    {
        parent.AddChild(new MeshInstance3D
        {
            Name = name, Mesh = new BoxMesh { Size = size }, MaterialOverride = mat, Position = at,
            VisibilityRangeEnd = 85f, VisibilityRangeEndMargin = 10f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    internal static void PebbleRoute(Node3D node, TerrainScene terrain, Vector2[] points, Color ink,
        bool hoofprints)
    {
        List<Transform3D> instances = new(points.Length * 3);
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 fwd = (points[i + 1] - points[i]).Normalized();
            Vector2 right = new(-fwd.Y, fwd.X);
            float len = points[i].DistanceTo(points[i + 1]);
            for (float along = 2.2f; along < len - .6f; along += hoofprints ? 3.1f : 5.9f)
            {
                var spot = points[i] + fwd * along;
                int pair = hoofprints ? 2 : 1;
                for (int j = 0; j < pair; j++)
                {
                    Vector2 p = spot + right * (j == 0 ? -.15f : .15f);
                    var surface = terrain.sample_surface_exact(p.X, p.Y);
                    if (surface.Y < .82f || surface.W <= .12f || terrain.is_point_in_cave_cutout(p.X, p.Y))
                        continue;
                    var up = new Vector3(surface.X, surface.Y, surface.Z);
                    var front = new Vector3(fwd.X, 0, fwd.Y).Slide(up).Normalized();
                    var basis = new Basis(up.Cross(front).Normalized(), up, front);
                    Vector3 size = hoofprints ? new Vector3(.17f, .055f, .27f) : new Vector3(.24f, .06f, .32f);
                    instances.Add(new Transform3D(basis.ScaledLocal(size),
                        new Vector3(p.X, surface.W + .025f, p.Y)));
                }
            }
        }
        if (instances.Count == 0)
            return;
        var mesh = new CylinderMesh
        {
            Height = 1, TopRadius = .43f, BottomRadius = .5f, RadialSegments = hoofprints ? 7 : 5,
            Rings = 1, Material = Mat(ink),
        };
        var batch = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh,
            InstanceCount = instances.Count,
        };
        for (int i = 0; i < instances.Count; i++)
            batch.SetInstanceTransform(i, instances[i]);
        node.AddChild(new MultiMeshInstance3D
        {
            Name = hoofprints ? "HoofprintTrail" : "StoneWaymarks", Multimesh = batch,
            VisibilityRangeEnd = 72, VisibilityRangeEndMargin = 10,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    internal static void Discover(WorldEcosystem world, Node3D pocket, TerrainScene terrain, Vector2 p,
        string message, Color color)
    {
        // The player proxy is a StaticBody3D; overlap signals do not fire reliably
        // on both physics backends. Three throttled, one-shot tests only, never
        // per-frame world scanning. Clones do not take the player's discovery.
        var marker = new Node3D { Name = "Discovery", Position = Ground(terrain, p, .3f) };
        marker.SetMeta("discovered", false);
        var timer = new Timer { Name = "Proximity", WaitTime = .19, Autostart = true };
        marker.AddChild(timer);
        timer.Timeout += () =>
        {
            if (!GodotObject.IsInstanceValid(world.player_slime) || world.player_slime.is_dead)
                return;
            Vector3 offset = world.player_slime.GlobalPosition - marker.GlobalPosition;
            if (Mathf.Abs(offset.Y) > 1.65f || offset.X*offset.X + offset.Z*offset.Z > 4.84f)
                return;
            marker.SetMeta("discovered", true);
            timer.Stop();
            world.GetTree().CallGroup("hud", "show_toast", message, color, 3.5f);
        };
        pocket.AddChild(marker);
    }
    internal static void WalkRoute(Node3D pocket,string key,params Vector2[] waypoints) =>
        pocket.SetMeta("territory_walk_"+key,Variant.From(waypoints));

    internal static void GroomTrail(TerrainScene terrain, Vector2[] path,float width,Vector2 openCenter=default,float openRadius=0)
    {
        if (path.Length<2)
            return;
        float fringe=2.0f;
        Vector2 lo=path[0],hi=path[0];
        foreach (var p in path) { lo=lo.Min(p); hi=hi.Max(p); }
        lo-=Vector2.One*(width+fringe);
        hi+=Vector2.One*(width+fringe);
        if (openRadius>0) { lo=lo.Min(openCenter-Vector2.One*(openRadius+fringe)); hi=hi.Max(openCenter+Vector2.One*(openRadius+fringe)); }
        void Trim(Node node)
        {
            if (node is not MultiMeshInstance3D chunk || chunk.Multimesh is not MultiMesh mm || mm.InstanceCount==0)
                return;
            Aabb aabb=chunk.CustomAabb;
            var p0=chunk.Position+aabb.Position;
            var p1=p0+aabb.Size;
            if(p0.X>hi.X || p1.X<lo.X || p0.Z>hi.Y || p1.Z<lo.Y)
                return;
            float[] buf=mm.Buffer;
            int stride=12+(mm.UseColors?4:0)+(mm.UseCustomData?4:0);
            if(buf.Length!=mm.InstanceCount*stride) return;
            bool changed=false;
            for(int i=0;i<buf.Length;i+=stride)
            {
                Vector2 p=new(chunk.Position.X+buf[i+3],chunk.Position.Z+buf[i+11]);
                float d=openRadius>0 ? p.DistanceTo(openCenter)-openRadius : 1e6f;
                for(int j=1;j<path.Length;j++)
                {
                    Vector2 a=path[j-1], ab=path[j]-a;
                    float u=Mathf.Clamp((p-a).Dot(ab)/Mathf.Max(.001f,ab.LengthSquared()),0f,1f);
                    d=Mathf.Min(d,p.DistanceTo(a+ab*u)-width);
                }
                if(d>=fringe) continue;
                float h=Mathf.Lerp(.09f,1f,Mathf.SmoothStep(0,fringe,d));
                buf[i+1]*=h;buf[i+5]*=h;buf[i+9]*=h;changed=true;
            }
            if(changed)mm.Buffer=buf;
        }
        foreach(string name in new[]{"Grass","GrassWispy"})
        {
            if(terrain.GetNodeOrNull<Node3D>(name) is not Node3D holder)
                continue;
            foreach(Node ch in holder.GetChildren())Trim(ch);
            holder.ChildEnteredTree+=Trim;
        }
    }

    internal static void DirtRibbon(Node3D parent,TerrainScene t,Vector2[] points,float width,Color earth)
    {
        if (points.Length<2) return;
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        var rows=new List<Vector2>();
        for(int k=0;k<points.Length-1;k++)
        {
            int n=Mathf.Max(1,Mathf.CeilToInt(points[k].DistanceTo(points[k+1])/.66f));
            for(int j=0;j<n;j++)rows.Add(points[k].Lerp(points[k+1],(float)j/n));
        }
        rows.Add(points[^1]);
        float[] offsets={-1f,-.63f,.63f,1f};
        Vector3 Point(int row,int side)
        {
            Vector2 f=rows[Math.Min(row+1,rows.Count-1)]-rows[Math.Max(row-1,0)];
            Vector2 right=new(-f.Y,f.X);
            Vector2 p=rows[row]+right.Normalized()*offsets[side]*width;
            return Ground(t,p,.025f+side*.0009f);
        }
        void V(int row,int side)
        {
            float alpha=(side==0||side==3)?.035f:.89f;
            if(row==0||row==rows.Count-1)alpha*=.16f;
            float light=.96f+.04f*Mathf.Sin(row*.6f+side*2.2f);
            st.SetColor(new Color(earth.R*light,earth.G*light,earth.B*light,alpha));
            st.SetNormal(Vector3.Up);
            var v=Point(row,side);
            st.SetUV(new Vector2(v.X,v.Z)*.12f);
            st.AddVertex(v);
        }
        for(int i=0;i<rows.Count-1;i++)for(int j=0;j<3;j++)
        {
            V(i,j);V(i+1,j);V(i+1,j+1);
            V(i,j);V(i+1,j+1);V(i,j+1);
        }
        var material=new StandardMaterial3D
        {
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha, CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo=true, AlbedoTexture=GD.Load<Texture2D>("res://terrain/textures/dirt_albedo.jpg"),
            Roughness=1f,
        };
        parent.AddChild(new MeshInstance3D {Name="NaturalTrail",Mesh=st.Commit(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=95,VisibilityRangeEndMargin=12});
    }

}
