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

    internal static void PutSign(Node3D pocket, TerrainScene terrain, Vector2 at, Vector2 facing,
        string label, Color accent)
    {
        var dir = (facing - at).Normalized();
        var sign = new Node3D { Name = "TrailSign", Position = Ground(terrain, at) };
        sign.Rotation = new(0, Mathf.Atan2(dir.X, dir.Y), 0);
        pocket.AddChild(sign);
        var paint = new FieldCraft();
        Color bark=new("573528"), edge=new("ac6f43"), face=new("5a321f"), trim=new("eaac5b");
        var font = GD.Load<Font>("res://assets/fonts/FredokaOne-Regular.ttf");
        const int em=64;
        const float pixel=.0044f;
        float w = .26f + font.GetStringSize(label,HorizontalAlignment.Left,-1,em).X * pixel * .5f;
        paint.Branch(new(-.09f,-.18f,-.12f),new(.04f,1.58f,-.13f),.134f,.081f,bark,edge,7);
        paint.Branch(new(0,.72f,-.12f),new(-w*.71f,1.23f,-.09f),.067f,.038f,bark,edge);
        paint.Fans(new(-.125f,-.04f,0),.46f,1.45f,new("387239"),new("b3c83f"));
        paint.Fans(new(.14f,0,.05f),.33f,.13f,new("235135"),new("789337"));

        // Split oak, with the pale sapwood showing through at the bevel.
        // Measure the text rather than stretching a frame to its character count.
        Vector2[] outline = {
            new(-w,-.22f),new(-w+.07f,-.327f),new(-.52f*w,-.30f),new(.64f*w,-.327f),
            new(w-.03f,-.26f),new(w+.055f,-.055f),new(w-.14f,-.014f),new(w,.014f),
            new(w+.068f,.249f),new(w-.13f,.32f),new(-w*.49f,.292f),new(-w+.03f,.327f),
            new(-w-.068f,.087f),new(-w+.125f,.05f),new(-w-.034f,.032f)
        };
        var center = new Vector3(0,1.235f,0);
        Vector3 Relief(Vector2 a, float z, float trimWidth = 0) =>
            center + new Vector3(a.X*(1-trimWidth/w),a.Y*(1-trimWidth/.31f),z);
        for (int i=0;i<outline.Length;i++)
        {
            Vector2 a = outline[i], b = outline[(i+1)%outline.Length];
            var p = Relief(a,.061f);
            var q = Relief(b,.061f);
            var x = Relief(a,.087f,.039f);
            var y = Relief(b,.087f,.039f);
            paint.Triangle(center + Vector3.Back*.087f,y,x,face,face.Lightened(.024f),face);
            paint.Quad(p,x,y,q,edge,trim);
            paint.Quad(p,Relief(a,-.065f),Relief(b,-.065f),q,edge,bark);
            paint.Triangle(center + Vector3.Forward*.065f,Relief(a,-.065f),Relief(b,-.065f),bark,bark,bark);
        }
        foreach(float s in new[]{-1f,1f})
        {
            var pin = center + new Vector3(s*(w-.163f),-.108f,.086f);
            paint.Branch(pin,pin+Vector3.Back*.025f,.033f,.03f,bark,new("c9ac6a"),6);
        }
        sign.AddChild(new MeshInstance3D
        {
            Name="SplitOak", Mesh=paint.Bake(), VisibilityRangeEnd=78f, VisibilityRangeEndMargin=7f,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        sign.AddChild(new Label3D
        {
            Name = "Engraving", Text = label, Font = font, FontSize = em, PixelSize = pixel, Modulate = accent,
            OutlineSize = 0, Position = new(0, 1.236f, .102f), AlphaCut = Label3D.AlphaCutMode.Discard,
            VisibilityRangeEnd = 43, VisibilityRangeEndMargin = 4,
        });
    }

    // A deer leaves a staggered two-toed impression, not a row of stones.
    // Keep the waymarks on one broken shoulder of the other walking routes.
    internal static void PebbleRoute(Node3D node, TerrainScene terrain, Vector2[] points, Color ink,
                                    bool hoofprints)
    {
        FieldCraft brush = null;
        int step=0;
        for (int i=1;i<points.Length;i++)
        {
            var d=points[i]-points[i-1];
            var f=d.Normalized();
            var r=new Vector2(-f.Y,f.X);
            float end=d.Length()-.28f;
            for (float along=hoofprints?.56f:1.65f;along<end;
                 along+=hoofprints ? 1.28f + .13f*Mathf.Cos(2.1f*step) : 5.05f + .8f*Mathf.Cos(step))
            {
                int n=step++;
                float drift=Mathf.Sin(.91f*n);
                float stagger=hoofprints ? ((n%2==0?-.19f:.19f)+drift*.1f) : .83f+.11f*drift;
                var p=points[i-1]+f*along+r*stagger;
                var sample=terrain.sample_surface_exact(p.X,p.Y);
                if(sample.Y<.82f || sample.W<=.12f || terrain.is_point_in_cave_cutout(p.X,p.Y)) continue;
                var up=new Vector3(sample.X,sample.Y,sample.Z).Normalized();
                Vector3 origin=new(p.X,sample.W+.046f,p.Y);
                var forward=FieldCraft.Flat(f.Rotated(.14f*drift)).Slide(up).Normalized();
                var right=up.Cross(forward).Normalized();
                brush??=new FieldCraft(origin);
                if(hoofprints)
                {
                    Color mud=ink.Lerp(new Color("563725"),.79f), edge=ink.Darkened(.25f);
                    for(int toe=-1;toe<=1;toe+=2)
                    {
                        var side=right*toe;
                        Vector3 center=origin+side*.067f;
                        var tip=origin+forward*.151f+side*.026f;
                        var outer=origin+forward*.044f+side*.118f;
                        var heel=origin-forward*.098f+side*.103f;
                        var inner=origin-forward*.111f+side*.024f;
                        brush.Triangle(tip,outer,center,mud,edge,mud);
                        brush.Triangle(outer,heel,center,edge,edge,mud);
                        brush.Triangle(heel,inner,center,edge,mud,mud);
                        brush.Triangle(inner,tip,center,mud,mud,mud);
                    }
                }
                else
                {
                    int count=n%3==1 ? 3 : 2;
                    for(int j=0;j<count;j++)
                    {
                        Vector3 v=origin+forward*(j*.23f)+right*((j%2)*.175f);
                        float radius=(j==0?.197f:.092f)*(1+.16f*drift);
                        var slate=ink.Lerp(new Color("6e6857"),.57f+.14f*j);
                        var top=v+up*.048f;
                        Vector3 Point(float angle) => v+radius*(right*Mathf.Cos(angle)+forward*Mathf.Sin(angle)*.68f)-up*.046f;
                        for(int k=0;k<5;k++)
                            brush.Triangle(Point(k*Mathf.Tau/5+n),Point((k+1)*Mathf.Tau/5+n),top,slate,slate,slate.Lightened(.09f));
                    }
                }
            }
        }
        brush?.Place(node,hoofprints?"HoofprintTrail":"StoneWaymarks",56);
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
        earth=earth.SrgbToLinear().Lerp(earth,.32f);
        float[] offsets={-1f,-.57f,.57f,1f};
        Vector3 Point(int row,int side)
        {
            Vector2 f=rows[Math.Min(row+1,rows.Count-1)]-rows[Math.Max(row-1,0)];
            Vector2 right=new(-f.Y,f.X);
            float drift=.08f*Mathf.Sin(.68f*row)+.035f*Mathf.Sin(.29f*row);
            float flare=1f+.085f*Mathf.Cos(.77f*row+side)+.057f*Mathf.Sin(1.43f*row);
            Vector2 p=rows[row]+right.Normalized()*(drift+offsets[side]*width*flare);
            return Ground(t,p,.025f+side*.0009f);
        }
        void V(int row,int side)
        {
            float alpha=(side==0||side==3)?.035f:.89f;
            float tip=Math.Min(row,rows.Count-1-row);
            alpha*=.04f+.96f*Mathf.SmoothStep(0f,3f,tip);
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
