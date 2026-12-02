using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class BakeCaveProps : SceneTree
{

    public BakeCaveProps()
    {
        print("=== Baking Cave Props Cache ===");
        CallDeferred("_run");
    }

    public void _run()
    {
        ulong t0 = Time.GetTicksMsec();
        DirAccess.MakeDirRecursiveAbsolute("res://terrain/cave");
        print("1. Instantiating TerrainScene to sample surface heights...");
        PackedScene terrain_sc = (GD.Load("res://terrain/terrain.tscn") as PackedScene);
        TerrainScene terrain = (terrain_sc.Instantiate() as TerrainScene);
        terrain.Set("enable_cave", true);
        Root.AddChild(terrain);
        print("2. Computing deterministic cave props transforms...");
        GDict data = CaveSystem.compute_cave_props(terrain, 1337);
        print(Format("   Boulders: %d grouped", VDict(VDict(data["boulders"])["grouped"]).Count));
        print(Format("   Crystals: %d shards", VArr(VDict(data["crystals"])["xforms"]).Count));
        print(Format("   Pebbles: %d instances", VArr(VDict(data["pebbles"])["xforms"]).Count));
        print(Format("   Speleothems: %d instances", VArr(VDict(data["speleothems"])["xforms"]).Count));
        print(FormatArgs("   Flora: %d grass blades, %d ferns, %d plants, %d bushes, %d shelf fungi, %d grotto mushrooms", VArr(VDict(data["flora"])["grass_xf"]).Count, VArr(VDict(data["flora"])["fern_xf"]).Count, VArr(VDict(data["flora"])["plant_xf"]).Count, VArr(VDict(data["flora"])["bush_xf"]).Count, VArr(VDict(data["flora"])["shelf_xf"]).Count, VArr(VDict(data["flora"])["grotto_mush_xf"]).Count));
        print("3. Saving to res://terrain/cave/cave_props_cache.dat...");
        FileAccess f = FileAccess.Open("res://terrain/cave/cave_props_cache.dat", FileAccess.ModeFlags.Write);
        if ((f != null))
        {
            f.StoreVar(data, true);
            f.Close();
            print(Format("   Saved successfully! File size: %d bytes", FileAccess.GetFileAsBytes("res://terrain/cave/cave_props_cache.dat").Length));
        }
        else
        {
            push_error("Failed to write cave_props_cache.dat!");
        }
        terrain.Free();
        ulong elapsed = (Time.GetTicksMsec() - t0);
        print(Format("=== Cave Props Bake Complete in %d ms ===", elapsed));
        Quit(0);
    }
}
