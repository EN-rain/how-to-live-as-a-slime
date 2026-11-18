using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace HowToLiveAsASlime;

// Keep the original sparse survey format. A recorded pair gives two seed
// locations for floor discovery; never draw or interpolate a route between them.
internal sealed class ExplorationJournal
{
    internal enum Layer : byte { Surface, Crystal, Warren, Catacombs }
    internal const int SurfaceStep = 6;
    internal const float Sight = 40f;
    internal readonly HashSet<Vector2I> Surface = new();
    internal readonly record struct Passage(Vector3I From, Vector3I To);
    private readonly HashSet<Passage>[] _pages = { new(), new(), new(), new() };
    internal HashSet<Passage> Walked => _pages[(int)Current];
    private readonly CaveFloorPlan[] _charts = new CaveFloorPlan[4];

    internal CaveFloorPlan Chart()
    {
        if (Current == Layer.Surface) return null;
        int index=(int)Current;
        if (_charts[index] != null) return _charts[index];
        var plan=CaveFloorPlan.Create(Current);
        if (plan == null) return null;
        foreach (var visit in Walked)
        {
            plan.Discover(visit.From);
            plan.Discover(visit.To);
        }
        _charts[index]=plan;
        return plan;
    }
    internal Layer Current { get; private set; }
    internal Vector3 Player { get; private set; }
    internal Vector2 Pin => new(Player.X, Player.Z);
    internal int Revision { get; private set; }
    internal bool HasPosition { get; private set; }
    private readonly string _path;
    private readonly int _seed;
    private int _cryptSeed;
    private bool _dirty;
    private bool _continuous;
    private bool _readOnly;
    private const int Magic = 0x31564C53; // SLV1
    private const int MaxRecords = 2_000_000;
    private ulong _nextSave;

    internal ExplorationJournal(TerrainScene terrain)
    {
        _seed = terrain.terrain_seed;
        _cryptSeed = WorldLandmarks.skel_dungeon_seed;
        _path = ProjectSettings.GlobalizePath($"user://field-notes-{_seed}-{Mathf.RoundToInt(terrain.terrain_size)}.bin");
        Read();
        _nextSave = Time.GetTicksMsec() + 30000;
    }

    internal static Layer Locate(Vector3 foot, float surface, bool crystalEnabled)
    {
        // Both physics helpers intentionally return true in an entrance cutout,
        // even for a player on the grass above it. Don't ink a cave at the rim.
        if (foot.Y >= surface - 1.5f) return Layer.Surface;
        if (WorldLandmarks.is_in_extra_cave(foot.X, foot.Z, foot.Y, surface))
            return foot.X > 0 ? Layer.Warren : Layer.Catacombs;
        if (crystalEnabled && CaveSystem.is_subterranean_or_cutout(foot.X, foot.Z, foot.Y, surface))
        {
            var local = CaveLayout.to_local(foot);
            if (local.Z > 0f && CaveSystem.get_sdf().eval_cave_void_smooth(local.X, local.Y + 1.1f, local.Z) < 3.2f)
                return Layer.Crystal;
        }
        return Layer.Surface;
    }

    internal void LiftPen() => _continuous = false;

    internal void Observe(Vector3 foot, Layer page, bool exploring)
    {
        if (!foot.IsFinite()) { LiftPen(); return; }
        int seed = WorldLandmarks.skel_dungeon_seed;
        if (seed != _cryptSeed && seed != 0)
        {
            // Only the crypt layout rerolls; the other two caves are fixed.
            _pages[(int)Layer.Catacombs].Clear();
            _charts[(int)Layer.Catacombs]=null;
            _cryptSeed = seed;
            LiftPen();
            Revision++;
        }

        Vector3 difference = foot - Player;
        bool link = _continuous && page == Current && difference.LengthSquared() < 16 &&
                    Math.Abs(difference.Y) < 2.5f;
        Vector3I previous = (Vector3I)Player.Round();
        if (!HasPosition || Current != page || previous != (Vector3I)foot.Round()) Revision++;
        Player = foot;
        HasPosition = true;
        Current = page;
        _continuous = exploring;
        if (!exploring) return;

        bool changed;
        if (page == Layer.Surface)
        {
            var cell = (Vector2I)(Pin / SurfaceStep).Round();
            changed = Surface.Add(cell * SurfaceStep);
        }
        else
        {
            Vector3I now = (Vector3I)foot.Round();
            if (!link) previous = now;
            else if (previous == now) return;
            var line = previous < now ? new Passage(previous, now) : new Passage(now, previous);
            changed = Walked.Add(line);
            if (changed) _charts[(int)Current]?.Discover(now);
        }
        if (changed) { _dirty = true; Revision++; }
    }

    internal void MaybeSave()
    {
        if (_dirty && Time.GetTicksMsec() >= _nextSave) Save();
    }

    private static void Put(BinaryWriter writer, Vector3I v)
    {
        writer.Write((short)v.X);
        writer.Write((short)v.Y);
        writer.Write((short)v.Z);
    }

    private static Vector3I Get(BinaryReader reader) =>
        new(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16());

    private static int Count(BinaryReader reader, int stride)
    {
        int n = reader.ReadInt32();
        if (n < 0 || n > MaxRecords || (long)n * stride > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Invalid survey count.");
        return n;
    }

    private void Read()
    {
        if (!File.Exists(_path)) return;
        try
        {
            using var r = new BinaryReader(File.OpenRead(_path));
            if (r.ReadInt32() != Magic || r.ReadInt32() != _seed)
                throw new InvalidDataException("Unknown field notes version or seed.");
            int savedCrypt = r.ReadInt32();
            if (_cryptSeed == 0) _cryptSeed = savedCrypt;
            for (int i = Count(r, 4); i > 0; --i)
                Surface.Add(new(r.ReadInt16(), r.ReadInt16()));
            for (int page = 1; page < _pages.Length; page++)
                for (int i = Count(r, 12); i > 0; --i)
                {
                    var mark = new Passage(Get(r), Get(r));
                    if (page != (int)Layer.Catacombs || _cryptSeed == savedCrypt)
                        _pages[page].Add(mark);
                }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Surface.Clear();
            foreach (var p in _pages) p.Clear();
            _readOnly = true;
            GD.PushWarning($"Leaving unreadable field notes intact: {e.Message}");
        }
    }

    internal void Save()
    {
        _nextSave = Time.GetTicksMsec() + 30000;
        if (!_dirty || _readOnly) return;
        try
        {
            string tmp = _path + ".writing";
            using (var w = new BinaryWriter(File.Create(tmp)))
            {
                w.Write(Magic);
                w.Write(_seed);
                w.Write(_cryptSeed);
                w.Write(Surface.Count);
                foreach (var v in Surface) { w.Write((short)v.X); w.Write((short)v.Y); }
                for (int page = 1; page < _pages.Length; page++)
                {
                    w.Write(_pages[page].Count);
                    foreach (var line in _pages[page]) { Put(w, line.From); Put(w, line.To); }
                }
            }
            File.Move(tmp, _path, true);
            _dirty = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save field notes; will retry: {e.Message}");
        }
    }
}
