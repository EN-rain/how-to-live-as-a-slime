using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace HowToLiveAsASlime;

public static class StaticBatchUtility
{
    private sealed class SurfaceBucket
    {
        public Material Mat;
        public GeometryInstance3D.ShadowCastingSetting Shadow;
        public uint Layers;
        public float VisBegin;
        public float VisEnd;
        public GeometryInstance3D.VisibilityRangeFadeModeEnum FadeMode;
        public SurfaceTool St;
        public Vector2I Cell;
    }

    private sealed class ParticleCell
    {
        public Aabb Bounds;
        public bool HasBounds;
        public readonly List<GpuParticles3D> Emitters = new();
    }

    public static void MergeStaticMeshes(Node3D root, Func<Node, bool> shouldSkip = null) =>
        MergeStaticMeshesPhased(root, shouldSkip, null).GetAwaiter().GetResult();

    internal static async Task MergeStaticMeshesPhased(Node3D root, Func<Node, bool> shouldSkip, DesktopWorldBoot boot,
        float casterCellSize = 0f)
    {
        if (root == null || !GodotObject.IsInstanceValid(root))
        {
            return;
        }

        var entries = new List<(MeshInstance3D mi, Transform3D relXform)>();
        var stack = new Stack<(Node node, Transform3D xform, bool isRoot)>();
        stack.Push((root, Transform3D.Identity, true));

        while (stack.Count > 0)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            var (cur, curXf, isRoot) = stack.Pop();
            if (cur == null || !GodotObject.IsInstanceValid(cur))
            {
                continue;
            }
            if (!isRoot)
            {
                if (cur is Skeleton3D || cur is AnimationPlayer)
                {
                    continue;
                }
                if (cur.HasMeta("no_batch") || cur.HasMeta("edible"))
                {
                    continue;
                }
                if (shouldSkip != null && shouldSkip(cur))
                {
                    continue;
                }
                if (cur.Name == "MergedStaticMeshes" || cur.Name.ToString().EndsWith("_Batched"))
                {
                    continue;
                }
            }

            if (!isRoot && cur is MeshInstance3D mi)
            {
                if (mi.Visible && mi.Mesh != null && mi.Mesh.GetSurfaceCount() > 0 && mi.Skeleton.IsEmpty && mi.Skin == null)
                {
                    if (curXf.Basis.Determinant() > 1e-6f)
                    {
                        entries.Add((mi, curXf));
                    }
                }
            }

            foreach (Node ch in cur.GetChildren())
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                Transform3D nextXf = (ch is Node3D c3d) ? (curXf * c3d.Transform) : curXf;
                stack.Push((ch, nextXf, false));
            }
        }

        if (entries.Count < 2)
        {
            return;
        }

        var buckets = new Dictionary<string, SurfaceBucket>();
        var mergedInstances = new List<MeshInstance3D>(entries.Count);

        foreach (var (mi, relXf) in entries)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Mesh mesh = mi.Mesh;
            bool isArr = mesh is ArrayMesh;
            ArrayMesh arr = mesh as ArrayMesh;
            // Keep large territories from submitting every distant ruin, tree and
            // prop to a close directional map. Only change the merge key, never
            // split a triangle or remove an object from any light or camera.
            Vector2I cell = default;
            if (casterCellSize > 0f && mi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
            {
                var center = relXf * mesh.GetAabb().GetCenter();
                cell = new Vector2I(Mathf.FloorToInt(center.X / casterCellSize), Mathf.FloorToInt(center.Z / casterCellSize));
            }
            bool allTriangles = true;
            int surfCount = mesh.GetSurfaceCount();

            for (int si = 0; si < surfCount; si++)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                if (isArr && arr.SurfaceGetPrimitiveType(si) != Mesh.PrimitiveType.Triangles)
                {
                    allTriangles = false;
                    continue;
                }

                Material mat = mi.MaterialOverride ?? mi.GetActiveMaterial(si);
                ulong matId = mat != null ? mat.GetInstanceId() : 0UL;
                int fmt = isArr ? (int)arr.SurfaceGetFormat(si) : -1;
                int visB = Mathf.RoundToInt(mi.VisibilityRangeBegin * 10.0f);
                int visE = Mathf.RoundToInt(mi.VisibilityRangeEnd * 10.0f);
                string key = $"{cell.X}|{cell.Y}|{matId}|{(int)mi.CastShadow}|{mi.Layers}|{visB}|{visE}|{(int)mi.VisibilityRangeFadeMode}|{(isArr ? 1 : 0)}|{fmt}";

                if (!buckets.TryGetValue(key, out SurfaceBucket bucket))
                {
                    var st = new SurfaceTool();
                    st.Begin(Mesh.PrimitiveType.Triangles);
                    bucket = new SurfaceBucket
                    {
                        Mat = mat,
                        Cell = cell,
                        Shadow = mi.CastShadow,
                        Layers = mi.Layers,
                        VisBegin = mi.VisibilityRangeBegin,
                        VisEnd = mi.VisibilityRangeEnd,
                        FadeMode = mi.VisibilityRangeFadeMode,
                        St = st,
                    };
                    buckets[key] = bucket;
                }

                bucket.St.AppendFrom(mesh, si, relXf);
            }

            if (allTriangles)
            {
                mergedInstances.Add(mi);
            }
        }

        if (buckets.Count == 0)
        {
            return;
        }

        var groupMap = new Dictionary<string, List<SurfaceBucket>>();
        foreach (SurfaceBucket b in buckets.Values)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            int visB = Mathf.RoundToInt(b.VisBegin * 10.0f);
            int visE = Mathf.RoundToInt(b.VisEnd * 10.0f);
            string gk = $"{b.Cell.X}|{b.Cell.Y}|{(int)b.Shadow}|{b.Layers}|{visB}|{visE}|{(int)b.FadeMode}";
            if (!groupMap.TryGetValue(gk, out List<SurfaceBucket> list))
            {
                list = new List<SurfaceBucket>();
                groupMap[gk] = list;
            }
            list.Add(b);
        }

        var holder = new Node3D { Name = "MergedStaticMeshes" };
        root.AddChild(holder);

        int idx = 0;
        foreach (List<SurfaceBucket> parts in groupMap.Values)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            var outMesh = new ArrayMesh();
            var mats = new List<Material>(parts.Count);
            foreach (SurfaceBucket p in parts)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                outMesh = p.St.Commit(outMesh);
                mats.Add(p.Mat);
            }
            for (int si = 0; si < mats.Count && si < outMesh.GetSurfaceCount(); si++)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                if (mats[si] != null)
                {
                    outMesh.SurfaceSetMaterial(si, mats[si]);
                }
            }
            SurfaceBucket first = parts[0];
            var outMi = new MeshInstance3D
            {
                Name = $"Merged_{idx++}",
                Mesh = outMesh,
                CastShadow = first.Shadow,
                Layers = first.Layers,
                VisibilityRangeBegin = first.VisBegin,
                VisibilityRangeEnd = first.VisEnd,
                VisibilityRangeFadeMode = first.FadeMode,
            };
            holder.AddChild(outMi);
        }

        for (int i = mergedInstances.Count - 1; i >= 0; i--)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            MeshInstance3D mi = mergedInstances[i];
            if (!GodotObject.IsInstanceValid(mi))
            {
                continue;
            }
            mi.Mesh = null;
            if (mi.GetChildCount() == 0 && mi.GetScript().VariantType == Variant.Type.Nil && mi.GetMetaList().Count == 0)
            {
                Node parent = mi.GetParent();
                parent?.RemoveChild(mi);
                mi.QueueFree();
            }
        }
    }

    public static void MergeStaticColliders(Node3D root, uint targetLayer, Func<Node, bool> shouldSkip = null) =>
        MergeStaticCollidersPhased(root, targetLayer, shouldSkip, null).GetAwaiter().GetResult();

    internal static async Task MergeStaticCollidersPhased(Node3D root, uint targetLayer, Func<Node, bool> shouldSkip, DesktopWorldBoot boot)
    {
        if (root == null || !GodotObject.IsInstanceValid(root))
        {
            return;
        }

        var bodies = new List<(StaticBody3D sb, Transform3D relXf)>();
        var stack = new Stack<(Node node, Transform3D xform, bool isRoot)>();
        stack.Push((root, Transform3D.Identity, true));

        while (stack.Count > 0)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            var (cur, curXf, isRoot) = stack.Pop();
            if (cur == null || !GodotObject.IsInstanceValid(cur))
            {
                continue;
            }
            if (!isRoot && shouldSkip != null && shouldSkip(cur))
            {
                continue;
            }
            if (!isRoot && cur is StaticBody3D sb)
            {
                if (sb.CollisionLayer == targetLayer
                    && sb.CollisionMask == 0
                    && sb.GetScript().VariantType == Variant.Type.Nil
                    && sb.GetMetaList().Count == 0
                    && !sb.Name.ToString().StartsWith("MergedColliders_"))
                {
                    bodies.Add((sb, curXf));
                }
                continue;
            }

            foreach (Node ch in cur.GetChildren())
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                Transform3D nextXf = (ch is Node3D c3d) ? (curXf * c3d.Transform) : curXf;
                stack.Push((ch, nextXf, false));
            }
        }

        if (bodies.Count < 2)
        {
            return;
        }

        var mergedBody = new StaticBody3D
        {
            Name = $"MergedColliders_L{targetLayer}",
            CollisionLayer = targetLayer,
            CollisionMask = 0,
        };
        root.AddChild(mergedBody);

        foreach (var (sb, bodyRelXf) in bodies)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            var shapes = new List<CollisionShape3D>();
            foreach (Node ch in sb.GetChildren())
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                if (ch is CollisionShape3D cs && !cs.Disabled && cs.Shape != null)
                {
                    shapes.Add(cs);
                }
            }
            foreach (CollisionShape3D cs in shapes)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                Transform3D finalXf = bodyRelXf * cs.Transform;
                sb.RemoveChild(cs);
                cs.Transform = finalXf;
                mergedBody.AddChild(cs);
            }
            if (sb.GetChildCount() == 0)
            {
                Node parent = sb.GetParent();
                parent?.RemoveChild(sb);
                sb.QueueFree();
            }
        }

        PruneEmptyShells(root, shouldSkip);
    }

    public static void PruneEmptyShells(Node root, Func<Node, bool> shouldSkip = null)
    {
        if (root == null || !GodotObject.IsInstanceValid(root))
        {
            return;
        }
        foreach (Node ch in root.GetChildren())
        {
            if (ch == null || !GodotObject.IsInstanceValid(ch))
            {
                continue;
            }
            PruneEmptyShells(ch, shouldSkip);
            if (ch.GetChildCount() == 0
                && (ch is MeshInstance3D || ch.GetType() == typeof(Node3D))
                && ch.GetScript().VariantType == Variant.Type.Nil
                && ch.GetMetaList().Count == 0
                && (shouldSkip == null || !shouldSkip(ch))
                && !ch.Name.ToString().EndsWith("_Batched")
                && ch.Name != "MergedStaticMeshes")
            {
                if (ch is MeshInstance3D mi && mi.Mesh != null)
                {
                    continue;
                }
                root.RemoveChild(ch);
                ch.QueueFree();
            }
        }
    }

    public static void AttachParticleVisibilityGating(Node3D root, float margin = 8.0f)
    {
        if (root == null || !GodotObject.IsInstanceValid(root))
        {
            return;
        }

        var cells = new Dictionary<Vector2I, ParticleCell>();
        var stack = new Stack<(Node node, Transform3D xform)>();
        stack.Push((root, Transform3D.Identity));

        while (stack.Count > 0)
        {
            var (cur, curXf) = stack.Pop();
            if (cur == null || !GodotObject.IsInstanceValid(cur))
            {
                continue;
            }
            if (cur is GpuParticles3D gp && !gp.OneShot)
            {
                Vector3 pos = curXf.Origin;
                var cellKey = new Vector2I(Mathf.FloorToInt(pos.X / 24.0f), Mathf.FloorToInt(pos.Z / 24.0f));
                if (!cells.TryGetValue(cellKey, out ParticleCell cell))
                {
                    cell = new ParticleCell();
                    cells[cellKey] = cell;
                }
                var ptBox = new Aabb(pos - new Vector3(margin, margin, margin), new Vector3(margin * 2.0f, margin * 2.0f, margin * 2.0f));
                cell.Bounds = cell.HasBounds ? cell.Bounds.Merge(ptBox) : ptBox;
                cell.HasBounds = true;
                cell.Emitters.Add(gp);
            }
            foreach (Node ch in cur.GetChildren())
            {
                Transform3D nextXf = (ch is Node3D c3d) ? (curXf * c3d.Transform) : curXf;
                stack.Push((ch, nextXf));
            }
        }

        if (cells.Count == 0)
        {
            return;
        }

        var gateRoot = root.GetNodeOrNull<Node3D>("ParticleGates");
        if (gateRoot == null)
        {
            gateRoot = new Node3D { Name = "ParticleGates" };
            root.AddChild(gateRoot);
        }

        foreach (ParticleCell cell in cells.Values)
        {
            if (cell.Emitters.Count == 0 || !cell.HasBounds)
            {
                continue;
            }
            List<GpuParticles3D> list = cell.Emitters;
            var notifier = new VisibleOnScreenNotifier3D { Aabb = cell.Bounds };
            notifier.ScreenEntered += () =>
            {
                for (int i = 0; i < list.Count; i++)
                {
                    GpuParticles3D gp = list[i];
                    if (GodotObject.IsInstanceValid(gp))
                    {
                        gp.Emitting = true;
                    }
                }
            };
            notifier.ScreenExited += () =>
            {
                for (int i = 0; i < list.Count; i++)
                {
                    GpuParticles3D gp = list[i];
                    if (GodotObject.IsInstanceValid(gp))
                    {
                        gp.Emitting = false;
                    }
                }
            };
            gateRoot.AddChild(notifier);
        }
    }
}
