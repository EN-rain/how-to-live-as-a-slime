using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class GenerateCaveEditorAssets : SceneTree
{

    public GenerateCaveEditorAssets()
    {
        DirAccess.MakeDirRecursiveAbsolute("res://terrain/cave");
        CaveBakeConfig bake_cfg = new CaveBakeConfig();
        ResourceSaver.Save(bake_cfg, "res://terrain/cave/default_bake_config.tres");
        CaveScatterConfig scatter_cfg = new CaveScatterConfig();
        ResourceSaver.Save(scatter_cfg, "res://terrain/cave/default_scatter_config.tres");
        CaveWaterConfig water_cfg = new CaveWaterConfig();
        ResourceSaver.Save(water_cfg, "res://terrain/cave/default_water_config.tres");
        CaveLayoutData layout_data = CaveLayout.build_default_layout_data();
        ResourceSaver.Save(layout_data, CaveLayout.ACTIVE_LAYOUT_PATH);
        CaveSystem root = new CaveSystem();
        root.Name = "Cave";
        root.bake_config = (ResourceLoader.Load("res://terrain/cave/default_bake_config.tres") as CaveBakeConfig);
        root.scatter_config = (ResourceLoader.Load("res://terrain/cave/default_scatter_config.tres") as CaveScatterConfig);
        root.water_config = (ResourceLoader.Load("res://terrain/cave/default_water_config.tres") as CaveWaterConfig);
        root.layout_data = (ResourceLoader.Load(CaveLayout.ACTIVE_LAYOUT_PATH) as CaveLayoutData);
        CaveOriginNode origin = new CaveOriginNode();
        origin.Name = "CaveOrigin";
        origin.Position = new Vector3(CaveLayout.ORIGIN.X, 0.0f, CaveLayout.ORIGIN.Z);
        origin.Basis = new Basis(new Vector3(CaveLayout.RIGHT_XZ.X, 0.0f, CaveLayout.RIGHT_XZ.Y), Vector3.Up, new Vector3(CaveLayout.FWD_XZ.X, 0.0f, CaveLayout.FWD_XZ.Y));
        root.AddChild(origin);
        origin.Owner = root;
        origin.populate_from_constants();
        foreach (Node child in origin.GetChildren())
        {
            child.Owner = root;
        }
        Node3D rig = new Node3D();
        rig.Name = "CaveLighting";
        root.AddChild(rig);
        rig.Owner = root;
        ReflectionProbe probe = new ReflectionProbe();
        probe.Name = "CaveInteriorProbe";
        probe.Interior = true;
        probe.BoxProjection = false;
        probe.UpdateMode = ReflectionProbe.UpdateModeEnum.Once;
        probe.AmbientMode = ReflectionProbe.AmbientModeEnum.Color;
        probe.AmbientColor = new Color(0.38f, 0.43f, 0.52f, 1.0f);
        probe.AmbientColorEnergy = 0.65f;
        probe.Basis = new Basis(new Vector3(CaveLayout.RIGHT_XZ.X, 0.0f, CaveLayout.RIGHT_XZ.Y), Vector3.Up, new Vector3(-CaveLayout.FWD_XZ.X, 0.0f, -CaveLayout.FWD_XZ.Y));
        probe.Position = CaveLayout.to_world(new Vector3(-68.0f, 24.0f, 116.0f));
        probe.Size = new Vector3(286.0f, 56.0f, 244.0f);
        rig.AddChild(probe);
        probe.Owner = root;
        SpotLight3D key_spot = new SpotLight3D();
        key_spot.Name = "SkylightKeySpot";
        Vector3 sky_c_spot = VVec3(CaveLayout.SKYLIGHT["c"]);
        Vector3 mound_c_spot = VVec3(CaveLayout.MOUND["c"]);
        Vector3 sky_from = CaveLayout.to_world(new Vector3((sky_c_spot.X + 2.0f), 64.0f, (sky_c_spot.Z - 2.0f)));
        Vector3 sky_aim = CaveLayout.to_world(new Vector3(mound_c_spot.X, 20.0f, mound_c_spot.Z));
        key_spot.LightColor = new Color(1.0f, 0.95f, 0.84f, 1.0f);
        key_spot.LightEnergy = 3.4f;
        key_spot.SpotRange = 74.0f;
        key_spot.SpotAttenuation = 0.85f;
        key_spot.SpotAngle = 40.0f;
        key_spot.SpotAngleAttenuation = 2.05f;
        key_spot.ShadowEnabled = true;
        key_spot.ShadowBias = 0.08f;
        key_spot.ShadowNormalBias = 0.2f;
        key_spot.ShadowBlur = 0.0f;
        rig.AddChild(key_spot);
        key_spot.Owner = root;
        key_spot.LookAtFromPosition(sky_from, sky_aim, Vector3.Up);
        GArray accents = new GArray { new GArray { "CollapseBounceOmni", new Vector3(-56.0f, 26.5f, 67.0f), new Color(0.98f, 0.88f, 0.72f), 1.15f, 29.0f, 1.45f }, new GArray { "TwilightArchOmni", new Vector3(-34.0f, 22.5f, 42.0f), new Color(0.95f, 0.78f, 0.52f), 1.35f, 22.0f, 1.50f }, new GArray { "GrottoArchOmni", new Vector3(-42.0f, 20.8f, 86.0f), new Color(0.32f, 0.86f, 0.98f), 1.65f, 24.0f, 1.45f }, new GArray { "SpiralLedgeStartOmni", new Vector3(-73.0f, 23.5f, 81.0f), new Color(0.65f, 0.55f, 1.0f), 1.45f, 22.0f, 1.45f }, new GArray { "GeodeCrystalOmni", new Vector3(5.5f, 20.8f, 55.0f), new Color(0.56f, 0.72f, 1.0f), 4.20f, 44.0f, 0.85f }, new GArray { "UndergroundLakeOmni", new Vector3(-6.0f, 15.2f, 178.0f), new Color(0.58f, 0.92f, 1.00f), 5.10f, 116.0f, 0.60f }, new GArray { "VaultDoorOmni", new Vector3(-183.6f, 7.2f, 66.4f), new Color(0.96f, 0.80f, 0.56f), 3.65f, 42.0f, 0.96f } };
        foreach (Variant _it1 in accents)
        {
            GArray a = VArr(_it1);
            OmniLight3D omni = new OmniLight3D();
            omni.Name = str(a[0]);
            omni.Position = CaveLayout.to_world(VVec3(a[1]));
            omni.LightColor = VColor(a[2]);
            omni.LightEnergy = VFloat(a[3]);
            omni.OmniRange = VFloat(a[4]);
            omni.OmniAttenuation = VFloat(a[5]);
            omni.ShadowEnabled = false;
            rig.AddChild(omni);
            omni.Owner = root;
        }
        PackedScene ps = new PackedScene();
        Error pack_err = ps.Pack(root);
        if ((pack_err != Error.Ok))
        {
            push_error(Format("Failed to pack cave.tscn: %s", pack_err));
            Quit(1);
            return;
        }
        Error save_err = ResourceSaver.Save(ps, "res://terrain/cave/cave.tscn");
        if ((save_err != Error.Ok))
        {
            push_error(Format("Failed to save cave.tscn: %s", save_err));
            Quit(1);
            return;
        }
        print("Generated cave.tscn + 4 Inspector .tres configs successfully!");
        root.Free();
        Quit(0);
    }
}
