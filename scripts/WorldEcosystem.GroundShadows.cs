using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

// Each footprint is a single quad. Its two basis vectors follow the receiver
// plane. The vertex shader projects it using the same changing sun as the sky.
internal readonly record struct GroundShade(Transform3D Pose, Color Ink)
{
    internal static GroundShade Stamp(Vector3 anchor, Vector2 half, float yaw,
        float opacity, float boxiness, float height, float softness, Vector3 slope = default)
    {
        float c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
        Vector3 x = new(c,0,-s), z = new(s,0,c);
        if (slope.Y > .5f)
        {
            x.Y = -slope.Dot(x)/slope.Y;
            z.Y = -slope.Dot(z)/slope.Y;
        }
        return new(new Transform3D(new Basis(x*half.X, Vector3.Up, z*half.Y),anchor),
            new Color(opacity,boxiness,height,softness));
    }
}

public partial class WorldEcosystem
{
    // The actor list comes from the existing visibility/AI loop. No separate
    // scene search, raycast, texture lookup or per-frame array allocation.
    private bool _groundShadows;
    private VillageBuilder.CoveredMarket _canopy;
    private readonly List<LivingActor> _nearCasters = new(32);
    private readonly List<GroundShade> _fixedShades = new(60);
    private readonly List<GroundShade> _treeShades = new(96);
    private readonly List<(SlimeProps.PropData food,GroundShade shadow)> _foodShades = new(16);
    private Vector3 _lastTreeSample = Vector3.Inf;
    private int _treeRevision = -1;
    private const int ShadeCapacity = 128;
    private GroundShade[] _submitted;
    private MultiMeshInstance3D _groundCloud;
    private MultiMesh _shadeInstances;
    private int _count, _lastCount;
    private Vector3 _boundsOrigin = Vector3.Inf;

    internal void SetGroundShadows(bool on)
    {
        if (on == _groundShadows) return;
        _groundShadows = on;
        _canopy?.Apply(on);
        if (_groundCloud != null) _groundCloud.Visible = on;
        if (!on) _nearCasters.Clear();
    }

    internal void TrackWindfall(SlimeProps.PropData food,Vector3 foot,float r)
    {
        // Picking it up removes the footprint on the very first eating tick.
        _foodShades.Add((food, GroundShade.Stamp(foot+Vector3.Up*.026f,
            Vector2.One*(r*1.47f),0,.64f,0,r*1.54f,.34f)));
    }

    internal void TrackHamper(Vector3 center) => _fixedShades.Add(GroundShade.Stamp(
        center+Vector3.Up*.024f,new(.63f,.62f),0,.54f,.08f,.56f,.55f));

    private void BuildContactCloud()
    {
        _submitted = new GroundShade[ShadeCapacity];
        _shadeInstances = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new PlaneMesh { Size = Vector2.One*2f },
            InstanceCount = ShadeCapacity,
            VisibleInstanceCount = 0
        };
        _groundCloud = new MultiMeshInstance3D
        {
            Name = "LowGroundShadows",
            Multimesh = _shadeInstances,
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/low_ground_shade.gdshader") },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            TopLevel = true
        };
        AddChild(_groundCloud);
        _groundCloud.GlobalTransform = Transform3D.Identity;
        _canopy = new VillageBuilder.CoveredMarket(_village_root,_terrain);
        _canopy.Apply(true);
        BuildPlazaShades();
        BuildGateShades();
    }

    private void PlaceShade(Vector2 p,Vector2 half,float yaw,float opacity,
        float boxiness,float height,float softness,float lift=.081f)
    {
        var surface = _terrain.sample_surface_exact(p.X,p.Y);
        if (!surface.IsFinite() || surface.Y < .7f || surface.W <= _terrain.sea_level) return;
        _fixedShades.Add(GroundShade.Stamp(new(p.X,surface.W+lift,p.Y),half,yaw,opacity,
            boxiness,height,softness,new(surface.X,surface.Y,surface.Z)));
    }

    private void BuildPlazaShades()
    {
        // Project real counter canopies, cart beds and the two narrow shafts,
        // not a single large blanket of shade over the merchant square.
        Vector2 plaza = new(VillageBuilder.VILLAGE_CENTER.X,VillageBuilder.VILLAGE_CENTER.Z);
        const float s = VillageBuilder.V_SCALE;
        foreach (var stall in VillageBuilder.STALL_SPECS)
        {
            var p=plaza+stall["offset"].AsVector2()*s;
            float yaw=stall["yaw"].AsSingle();
            PlaceShade(p,new(1.86f*s,1.24f*s),yaw,.45f,.94f,2.38f*s,.81f,.10f);
        }
        foreach (var cart in VillageBuilder.WAGON_SPECS)
        {
            var p=plaza+cart["offset"].AsVector2()*s;
            float yaw=cart["yaw"].AsSingle();
            Vector2 right = new(Mathf.Cos(yaw),-Mathf.Sin(yaw));
            Vector2 front = right.Orthogonal();
            PlaceShade(p+front*.45f*s,new(1.05f*s,1.24f*s),yaw,.48f,.85f,1.36f,.68f);
            for (int i=-1;i<=1;i+=2)
            {
                PlaceShade(p+(front*2.11f+right*.58f*i)*s,new(.14f,1.02f*s),yaw,.46f,.96f,.39f,.44f);
                PlaceShade(p+right*.89f*i*s,new(.29f,.51f),yaw,.46f,.1f,.43f,.41f);
            }
        }
        for (int i=-1;i<=1;i+=2)
        {
            for (int j=-1;j<=1;j+=2)
                PlaceShade(plaza+new Vector2(i*4.8f,j*4.8f)*s,new(1.37f,.51f),
                    i*j*Mathf.Pi*.25f,.47f,.98f,.86f,.67f);
            PlaceShade(plaza+new Vector2(i*5.2f,-14.8f)*s,new(1.37f,.51f),0,.47f,.98f,.86f,.67f);
        }
        foreach (var lamp in VillageBuilder.LANTERN_OFFSETS)
            PlaceShade(plaza+lamp*s,new(.23f,.23f),0,.47f,.43f,3.42f,.24f);
    }

    private void BuildGateShades()
    {
        // Keep the bridge gap and water clear. The shaded apron starts at
        // the two carved jambs and runs just onto the old paving stones.
        var mouth = WorldLandmarks.RAT_WARREN_MOUTH;
        for (int side=-1;side<=1;side+=2)
        {
            PlaceShade(mouth+new Vector2(side*4.31f,1.59f),new(1.36f,1.28f),0,.44f,.56f,2.23f,.32f,.063f);
            PlaceShade(mouth+new Vector2(side*4.34f,4.5f),new(1.72f,1.92f),0,.28f,.17f,1.1f,.17f,.063f);
        }
        PlaceShade(mouth+new Vector2(0,1.59f),new(4.22f,1.41f),0,.37f,.68f,1.87f,.48f,.061f);
        // The burrow cut-through shares the same authored axis as its path.
        var burrow = new Vector2(-34.8f,72.3f);
        var axis = (burrow-new Vector2(-52,57)).Normalized();
        float yaw=Mathf.Atan2(axis.X,axis.Y);
        for (int j=-1;j<=1;j++)
            PlaceShade(burrow+axis*(j*1.64f),new(2.65f,1.48f),yaw,.38f,.56f,.65f,.32f,.059f);
    }

    private void PutShade(GroundShade stamp)
    {
        if (_count >= ShadeCapacity) return;
        ref var old = ref _submitted[_count];
        if (old.Pose != stamp.Pose) _shadeInstances.SetInstanceTransform(_count,stamp.Pose);
        if (old.Ink != stamp.Ink) _shadeInstances.SetInstanceCustomData(_count,stamp.Ink);
        old = stamp;
        ++_count;
    }

    private void DrawGroundShadows(Vector3 camera)
    {
        if (_terrain == null || !GodotObject.IsInstanceValid(_terrain)) return;
        if (_groundCloud == null) BuildContactCloud();
        _count=0;
        // A stable camera-local culling volume avoids GPU instance readback.
        if (camera.DistanceSquaredTo(_boundsOrigin)>64f)
        {
            _boundsOrigin=camera;
            _shadeInstances.CustomAabb=new Aabb(camera-Vector3.One*40f,Vector3.One*80f);
        }
        foreach (var actor in _nearCasters)
        {
            if (actor._model_root == null || !actor._model_root.Visible) continue;
            Vector3 p=actor.GlobalPosition;
            float y=actor._cached_ground_y;
            if (!float.IsFinite(y) || Mathf.Abs(y-p.Y)>2.8f) continue;
            bool quadruped=actor.role is LivingActor.RoleKind.ANIMAL or LivingActor.RoleKind.DOG or LivingActor.RoleKind.BEAST;
            float r=Mathf.Clamp(actor.body_radius*1.23f,.22f,1.57f);
            var half=quadruped ? new Vector2(r*.94f,r*1.54f) : new Vector2(r,r*.81f);
            PutShade(GroundShade.Stamp(new(p.X,y+.078f,p.Z),half,actor.Rotation.Y,.53f,.08f,
                Mathf.Clamp(actor.body_height*(quadruped ? .46f : .74f),.08f,1.86f),.43f));
        }
        foreach (var pair in _foodShades)
            if (pair.food.state==SlimeProps.STATE_IDLE && camera.DistanceSquaredTo(pair.shadow.Pose.Origin)<625f &&
                GodotObject.IsInstanceValid(pair.food.mesh) && pair.food.mesh.Visible) PutShade(pair.shadow);
        foreach (var stamp in _fixedShades)
            if (camera.DistanceSquaredTo(stamp.Pose.Origin)<625f) PutShade(stamp);
        if (camera.DistanceSquaredTo(_lastTreeSample)>36f || _treeRevision!=_terrain.TreeShadeRevision)
        {
            _lastTreeSample=camera;
            _treeRevision=_terrain.TreeShadeRevision;
            _terrain.CollectTreeShades(camera,_treeShades);
        }
        foreach (var stamp in _treeShades)
            if (camera.DistanceSquaredTo(stamp.Pose.Origin)<625f) PutShade(stamp);
        if (_lastCount!=_count)
        {
            _lastCount=_count;
            _shadeInstances.VisibleInstanceCount=_count;
        }
    }
}
