using System.Collections.Generic;
using UnityEngine;

namespace Roomtone
{
    /// <summary>One sound path from a speaker to the listener.</summary>
    public struct SoundPath
    {
        public string SpeakerName;
        public string SurfaceName;     // empty for the direct sound
        public int SurfaceIndex;       // -1 for the direct sound
        public Vector3 ReflectionPoint;
        public float Length;           // metres
        public float DelayMs;          // arrival time after the direct sound
        public float LevelDb;          // relative to the direct sound (spreading loss only)
    }

    /// <summary>
    /// First-order image-source method. For a flat surface, the reflected path from a
    /// source S to a listener L is a straight line from the mirror image S' to L;
    /// where that line crosses the surface is the "first reflection point",
    /// the spot acousticians treat with an absorber.
    /// </summary>
    public static class Acoustics
    {
        public const float SpeedOfSound = 343f; // m/s at about 20 C

        public static Vector3 Mirror(Vector3 point, Vector3 planePoint, Vector3 planeNormal)
        {
            float distance = Vector3.Dot(point - planePoint, planeNormal);
            return point - 2f * distance * planeNormal;
        }

        public static bool FirstReflection(Vector3 source, Vector3 listener, RoomModel.Surface s, out Vector3 hit)
        {
            hit = Vector3.zero;
            Vector3 image = Mirror(source, s.Point, s.Normal);
            Vector3 dir = listener - image;
            float denom = Vector3.Dot(dir, s.Normal);
            if (Mathf.Abs(denom) < 1e-6f) return false;
            float t = Vector3.Dot(s.Point - image, s.Normal) / denom;
            if (t <= 0f || t >= 1f) return false;
            hit = image + dir * t;
            Vector3 local = hit - s.Point;
            return Mathf.Abs(Vector3.Dot(local, s.AxisU)) <= s.HalfU + 1e-3f &&
                   Mathf.Abs(Vector3.Dot(local, s.AxisV)) <= s.HalfV + 1e-3f;
        }

        public static void Solve(RoomModel room, string speakerName, Vector3 speaker, Vector3 listener,
            List<SoundPath> results)
        {
            float direct = Mathf.Max(0.05f, Vector3.Distance(speaker, listener));
            results.Add(new SoundPath
            {
                SpeakerName = speakerName,
                SurfaceName = string.Empty,
                SurfaceIndex = -1,
                ReflectionPoint = speaker,
                Length = direct,
                DelayMs = 0f,
                LevelDb = 0f
            });

            for (int i = 0; i < 6; i++)
            {
                RoomModel.Surface s = room.GetSurface(i);
                if (!FirstReflection(speaker, listener, s, out Vector3 hit)) continue;
                float length = Vector3.Distance(speaker, hit) + Vector3.Distance(hit, listener);
                results.Add(new SoundPath
                {
                    SpeakerName = speakerName,
                    SurfaceName = s.Name,
                    SurfaceIndex = i,
                    ReflectionPoint = hit,
                    Length = length,
                    DelayMs = (length - direct) / SpeedOfSound * 1000f,
                    LevelDb = 20f * Mathf.Log10(direct / length)
                });
            }
        }

        /// <summary>Evenly spread unit directions on a sphere (Fibonacci lattice).</summary>
        public static Vector3[] SphereDirections(int count)
        {
            var dirs = new Vector3[count];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - (i + 0.5f) * 2f / count;
                float r = Mathf.Sqrt(1f - y * y);
                float theta = golden * i;
                dirs[i] = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
            }
            return dirs;
        }
    }
}
