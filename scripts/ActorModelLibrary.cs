using System;
using System.Collections.Generic;
using Godot;
using GDict = Godot.Collections.Dictionary;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

/// <summary>
/// Auto-detected registry of shipped actor models under assets/{npcs,animals,mobs}.
/// </summary>
[GlobalClass]
public partial class ActorModelLibrary : RefCounted
{
    public static readonly Dictionary<string, string> CATEGORY_DIRS = new()
    {
        ["npc"] = "res://assets/npcs/",
        ["animal"] = "res://assets/animals/",
        ["mob"] = "res://assets/mobs/",
    };

    public static readonly Dictionary<string, string[]> SKIP_PREFIXES = new()
    {
        ["npc"] = new[] { "arrow", "axe_", "crossbow", "dagger", "mug_", "shield", "spellbook", "staff", "sword_" },
    };

    private readonly Dictionary<string, string[]> _pools = new();
    private readonly Dictionary<string, bool> _known = new();
    private readonly Dictionary<string, PackedScene> _scenes = new();
    private readonly List<string> _notes = new();

    public void build()
    {
        _pools.Clear();
        _known.Clear();
        _notes.Clear();
        foreach (var kv in CATEGORY_DIRS)
        {
            string cat = kv.Key;
            string dir_path = kv.Value;
            var list = new List<string>();
            using var da = DirAccess.Open(dir_path);
            if (da == null)
            {
                _notes.Add("missing dir " + dir_path);
                _pools[cat] = Array.Empty<string>();
                continue;
            }
            SKIP_PREFIXES.TryGetValue(cat, out var skips);
            skips ??= Array.Empty<string>();
            da.ListDirBegin();
            string fname = da.GetNext();
            while (!string.IsNullOrEmpty(fname))
            {
                if (!da.CurrentIsDir() && (fname.EndsWith(".glb") || fname.EndsWith(".gltf")))
                {
                    bool skip = false;
                    foreach (var pref in skips)
                    {
                        if (fname.StartsWith(pref))
                        {
                            skip = true;
                            break;
                        }
                    }
                    if (!skip)
                    {
                        string full = dir_path + fname;
                        list.Add(full);
                        _known[full] = true;
                    }
                }
                fname = da.GetNext();
            }
            da.ListDirEnd();
            list.Sort(StringComparer.Ordinal);
            _pools[cat] = list.ToArray();
        }
    }

    public GDict category_counts()
    {
        var counts = new GDict();
        foreach (var kv in _pools)
            counts[kv.Key] = kv.Value.Length;
        return counts;
    }

    public string[] scan_notes() => _notes.ToArray();

    public string[] pool(string category) =>
        _pools.TryGetValue(category, out var p) ? p : Array.Empty<string>();

    public bool is_known(string path) => _known.ContainsKey(path);

    public PackedScene scene(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;
        if (_scenes.TryGetValue(path, out var cached))
            return cached;
        var ps = ResourceLoader.Load<PackedScene>(path);
        if (ps != null)
            _scenes[path] = ps;
        return ps;
    }

    public string[] family_members(string path)
    {
        string stem = path.GetFile().GetBaseName().Split('_')[0];
        var outList = new List<string>();
        foreach (var kv in _pools)
        {
            var p_list = kv.Value;
            if (Array.IndexOf(p_list, path) < 0)
                continue;
            foreach (var item in p_list)
            {
                if (item.GetFile().GetBaseName().Split('_')[0] == stem)
                    outList.Add(item);
            }
            return outList.ToArray();
        }
        return outList.ToArray();
    }

    public string pick(string category, string exclude_path = "", string[] allowed = null, RandomNumberGenerator rng = null)
    {
        var src = (allowed != null && allowed.Length > 0) ? allowed : pool(category);
        var candidates = new List<string>();
        foreach (var item in src)
        {
            if (item != exclude_path)
                candidates.Add(item);
        }
        if (candidates.Count == 0)
            return "";
        int idx = rng != null
            ? rng.RandiRange(0, candidates.Count - 1)
            : (hash(exclude_path + category) & 0x7fffffff) % candidates.Count;
        return candidates[idx];
    }
}
