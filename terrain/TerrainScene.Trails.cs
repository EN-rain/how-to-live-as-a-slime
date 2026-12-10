using Godot;
using System.Collections.Generic;

namespace HowToLiveAsASlime;

public partial class TerrainScene
{
    // These masks are immutable after the world is populated. The scatter
    // worker can inspect them without touching Nodes or reading back an
    // uploaded MultiMesh buffer when a moving cell is reused.
    private sealed class Footpath
    {
        private readonly Vector2[] _line;
        private readonly float _width, _radius;
        private readonly Vector2 _center;
        private readonly Vector2 _lo, _hi;

        internal Footpath(Vector2[] points, float width, Vector2 clearing, float radius)
        {
            _line = (Vector2[])points.Clone();
            _width = width;
            _center = clearing;
            _radius = radius;
            var lo = points[0]; var hi = points[0];
            foreach (var p in points) { lo = lo.Min(p); hi = hi.Max(p); }
            var pad = Vector2.One * (width+2f);
            _lo=lo-pad; _hi=hi+pad;
            if (radius > 0f)
            {
                pad = Vector2.One * (radius+2.5f);
                _lo=_lo.Min(clearing-pad); _hi=_hi.Max(clearing+pad);
            }
        }

        internal bool Overlaps(Aabb bounds) => !(bounds.Position.X>_hi.X || bounds.End.X<_lo.X ||
                                                  bounds.Position.Z>_hi.Y || bounds.End.Z<_lo.Y);
        internal bool Apply(Vector3 center,float[] data,int stride)
        {
            bool changed=false;
            for(int k=0;k<data.Length;k+=stride)
            {
                var p=new Vector2(center.X+data[k+3],center.Z+data[k+11]);
                if(p.X<_lo.X || p.X>_hi.X || p.Y<_lo.Y || p.Y>_hi.Y) continue;
                float d = _radius>0f ? p.DistanceTo(_center)-_radius+.33f*Mathf.Sin(p.X*.93f+p.Y*.21f) : float.PositiveInfinity;
                for(int i=1;i<_line.Length;i++)
                {
                    var a=_line[i-1]; var span=_line[i]-a;
                    float u=Mathf.Clamp((p-a).Dot(span)/Mathf.Max(.001f,span.LengthSquared()),0,1);
                    d=Mathf.Min(d,p.DistanceTo(a+span*u)-_width);
                }
                if(d>=2f) continue;
                float blend=Mathf.SmoothStep(0f,2f,d);
                float height=Mathf.Lerp(.064f,1f,blend);
                data[k+1]*=height;data[k+5]*=height;data[k+9]*=height;
                // Merely shortening upright blades left green spokes on the dirt.
                data[k+7]-=.085f*(1f-blend);
                changed=true;
            }
            return changed;
        }
    }

    private readonly List<Footpath> _registeredTrails = new();
    private volatile Footpath[] _grassPaths = System.Array.Empty<Footpath>();

    internal void AddFootpath(Vector2[] path,float width,Vector2 clearing=default,float radius=0f)
    {
        if(path.Length>=2) _registeredTrails.Add(new Footpath(path,width,clearing,radius));
    }

    internal void FinishFootpaths()
    {
        _grassPaths = _registeredTrails.ToArray();
        foreach(string name in new[]{"Grass","GrassWispy"})
        {
            if(GetNodeOrNull<Node3D>(name) is not { } holder) continue;
            foreach(Node child in holder.GetChildren())
                if(child is MultiMeshInstance3D chunk)
                    GroomExistingGrass(chunk);
        }
    }

    private void GroomExistingGrass(MultiMeshInstance3D chunk)
    {
        Vector3 center=chunk.Position;
        var bounds=chunk.CustomAabb;
        bounds.Position+=center;
        float[] buffer=null; int stride=0;
        MultiMesh mm=null;
        bool changed=false;
        foreach(var path in _grassPaths)
        {
            if(!path.Overlaps(bounds)) continue;
            if(buffer==null)
            {
                mm=chunk.Multimesh;
                if(mm==null || mm.InstanceCount==0) return;
                buffer=mm.Buffer;
                stride=12+(mm.UseColors?4:0)+(mm.UseCustomData?4:0);
                if(buffer==null || buffer.Length!=mm.InstanceCount*stride) return;
            }
            changed|=path.Apply(center,buffer,stride);
        }
        if(changed) mm.Buffer=buffer;
    }

    private void GroomPackedGrass(InstanceChunk chunk,Vector3 center)
    {
        var paths=_grassPaths;
        if(chunk.PathsApplied==paths.Length) return;
        var bounds=new Aabb(chunk.Min,chunk.Max-chunk.Min);
        for(int i=chunk.PathsApplied;i<paths.Length;i++)
            if(paths[i].Overlaps(bounds)) paths[i].Apply(center,chunk.PackedGrass,12);
        chunk.PathsApplied=paths.Length;
    }
}
