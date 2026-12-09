using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Godot;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

/// <summary>Opt-in QA helper. Timed work calls the real C# sampler without GDScript/Variant call overhead.</summary>
public partial class CheckTerrainSampler : RefCounted
{
    private static readonly Vector2[] Sites =
    {
        new(-34, 70), new(1094, 2368), new(310, -158), new(107, -80),
        new(657, 2446), new(-788, 366), new(-410, 480), new(-920, -110),
        new(12, -760), new(42, -1160), new(2200, 300), Vector2.Zero,
    };

    public static GDict run_checks(TerrainScene terrain)
    {
        var finalTerrain = new GDict { {"center", new Vector2(-410f, 480f)} };
        terrain._webwood_layout = finalTerrain;
        var actorSamples = MakeSamples(false);
        var continentalSamples = MakeSamples(true);
        float[] picture = new float[(actorSamples.Length + continentalSamples.Length / 2) * 4];
        var testFloats = picture.AsSpan();
        int offset = 0;
        foreach (var center in new[] { new Vector2(-410, 480), new Vector2(-49, -61), new Vector2(607, 2466) })
        {
            terrain._webwood_layout = new GDict { { "center", center } };
            foreach (var point in actorSamples)
            {
                if (offset + 4 > testFloats.Length)
                    break;
                // Sample both pure procedural height and the exact mesh normal/height.
                if (Math.Abs(point.X - center.X) > 55 && Math.Abs(point.Y - center.Y) > 55 &&
                    (((int)point.X + (int)point.Y) & 15) != 0)
                    continue;
                testFloats[offset++] = terrain.sample_height(point.X, point.Y);
                Vector4 surface = terrain.sample_surface_exact(point.X, point.Y);
                testFloats[offset++] = surface.W;
                testFloats[offset++] = surface.Y;
                testFloats[offset++] = terrain.sample_coast_distance(point.X, point.Y);
            }
        }
        terrain._webwood_layout = finalTerrain;
        for (int i = 0; i < continentalSamples.Length && offset + 4 <= testFloats.Length; i += 4)
        {
            var p = continentalSamples[i];
            testFloats[offset++] = terrain.sample_height(p.X, p.Y);
            Vector3 n = terrain.sample_normal(p.X, p.Y);
            testFloats[offset++] = n.X;
            testFloats[offset++] = n.Y;
            testFloats[offset++] = n.Z;
        }
        string digest = Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(testFloats[..offset])));
        string fallbackDigest = CenterFallbackChecks(terrain);
        terrain._webwood_layout = finalTerrain;
        var actor = Measure(terrain, actorSamples);
        var broad = Measure(terrain, continentalSamples);
        return new GDict { {"signature",digest}, {"count",offset}, {"fallbacks",fallbackDigest}, {"actor",actor}, {"continent",broad} };
    }

    private static string CenterFallbackChecks(TerrainScene terrain)
    {
        float[] data = new float[12];
        int i = 0;
        foreach (var variant in new[] {
            new GDict(),new GDict { {"other","value"} },new GDict { {"center","invalid"} },
            new GDict { {"center",new Vector2(-399f,471f)} },
        })
        {
            terrain._webwood_layout = variant;
            var c=terrain.get_webwood_center();
            data[i++]=c.X;data[i++]=c.Y;
            data[i++]=terrain.sample_height(-401f,482f);
        }
        return Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(data.AsSpan())));
    }

    private static Vector2[] MakeSamples(bool broad)
    {
        const int N = 61440;
        var a = new Vector2[N];
        uint seq = 27439;
        float Rand()
        {
            seq = unchecked(seq * 1664525u + 1013904223u);
            return (seq >> 8) * (1f / 16777216f);
        }
        for (int i=0;i<N;i++)
            a[i] = broad ? new Vector2(Rand()*5600-2800,Rand()*5600-2800)
                : Sites[i%Sites.Length] + new Vector2(Rand()*85-42.5f,Rand()*85-42.5f);
        return a;
    }

    private static GDict Measure(TerrainScene terrain, Vector2[] points)
    {
        var dates=new long[5];
        var bytes=new long[5];
        double check=0;
        for(int pass=-2;pass<5;pass++)
        {
            long alloc=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            foreach(var p in points)
                check+=terrain.sample_height(p.X,p.Y);
            long spent=Stopwatch.GetTimestamp()-start;
            long allocated=GC.GetAllocatedBytesForCurrentThread()-alloc;
            if(pass>=0){
                dates[pass]=spent*1_000_000L/Stopwatch.Frequency;
                bytes[pass]=allocated;
            }
        }
        Array.Sort(dates);Array.Sort(bytes);
        return new GDict { {"queries",points.Length}, {"median_us",dates[2]}, {"all_us",Variant.From(dates)}, {"bytes",bytes[2]}, {"checksum",check} };
    }
}
