using UnityEngine;

namespace Roomtone
{
    /// <summary>
    /// A shoebox model of the user's real room: floor centred on this transform,
    /// width along local X, depth along local Z, height along local Y.
    /// The user lines it up with their real walls (move, turn and resize it),
    /// which works on any PICO headset and in the PICO emulator.
    /// </summary>
    public class RoomModel : MonoBehaviour
    {
        public Vector3 Size = new Vector3(4f, 2.6f, 3.5f); // width, height, depth in metres

        public static readonly string[] SurfaceNames =
            { "Left wall", "Right wall", "Floor", "Ceiling", "Back wall", "Front wall" };

        LineRenderer[] _edges;
        TextMesh _sizeLabel;

        public struct Surface
        {
            public string Name;
            public Vector3 Point;   // world-space point on the plane
            public Vector3 Normal;  // world-space normal pointing into the room
            public Vector3 AxisU;   // world-space in-plane axis
            public Vector3 AxisV;   // world-space in-plane axis
            public float HalfU;
            public float HalfV;
            public Vector3 Center;
        }

        public void Build()
        {
            _edges = new LineRenderer[12];
            for (int i = 0; i < _edges.Length; i++)
            {
                _edges[i] = RoomtoneMaterials.MakeLine(transform, "Edge" + i, 0.008f,
                    new Color(0.55f, 0.9f, 1f, 0.8f));
                _edges[i].positionCount = 2;
            }
            _sizeLabel = RoomtoneMaterials.MakeLabel(transform, "SizeLabel", 0.01f, new Color(0.7f, 0.95f, 1f));
            Refresh();
        }

        public void Refresh()
        {
            if (_edges == null) return;
            float hx = Size.x * 0.5f, hz = Size.z * 0.5f, h = Size.y;
            Vector3[] c =
            {
                new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz),
                new Vector3(-hx, h, -hz), new Vector3(hx, h, -hz), new Vector3(hx, h, hz), new Vector3(-hx, h, hz)
            };
            int[,] e =
            {
                { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 }, { 4, 5 }, { 5, 6 },
                { 6, 7 }, { 7, 4 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 }
            };
            for (int i = 0; i < 12; i++)
            {
                _edges[i].SetPosition(0, transform.TransformPoint(c[e[i, 0]]));
                _edges[i].SetPosition(1, transform.TransformPoint(c[e[i, 1]]));
            }

            _sizeLabel.transform.position = transform.TransformPoint(new Vector3(0f, h + 0.08f, hz));
            _sizeLabel.transform.rotation = transform.rotation;
            _sizeLabel.text = string.Format("{0:0.0} x {1:0.0} x {2:0.0} m   RT60 ~ {3:0.00} s",
                Size.x, Size.z, Size.y, EstimateRt60(RoomtoneApp.DefaultAbsorption));
        }

        public Surface GetSurface(int index)
        {
            float hx = Size.x * 0.5f, hz = Size.z * 0.5f, h = Size.y;
            Vector3 p, n, u, v;
            float hu, hv;
            switch (index)
            {
                case 0: p = new Vector3(-hx, h * 0.5f, 0); n = Vector3.right; u = Vector3.forward; v = Vector3.up; hu = hz; hv = h * 0.5f; break;
                case 1: p = new Vector3(hx, h * 0.5f, 0); n = Vector3.left; u = Vector3.forward; v = Vector3.up; hu = hz; hv = h * 0.5f; break;
                case 2: p = new Vector3(0, 0, 0); n = Vector3.up; u = Vector3.right; v = Vector3.forward; hu = hx; hv = hz; break;
                case 3: p = new Vector3(0, h, 0); n = Vector3.down; u = Vector3.right; v = Vector3.forward; hu = hx; hv = hz; break;
                case 4: p = new Vector3(0, h * 0.5f, -hz); n = Vector3.forward; u = Vector3.right; v = Vector3.up; hu = hx; hv = h * 0.5f; break;
                default: p = new Vector3(0, h * 0.5f, hz); n = Vector3.back; u = Vector3.right; v = Vector3.up; hu = hx; hv = h * 0.5f; break;
            }
            return new Surface
            {
                Name = SurfaceNames[index],
                Point = transform.TransformPoint(p),
                Center = transform.TransformPoint(p),
                Normal = transform.TransformDirection(n),
                AxisU = transform.TransformDirection(u),
                AxisV = transform.TransformDirection(v),
                HalfU = hu,
                HalfV = hv
            };
        }

        /// <summary>True if a world point is inside the room box (with a small margin).</summary>
        public bool Contains(Vector3 world, float margin = 0.01f)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            return Mathf.Abs(l.x) <= Size.x * 0.5f - margin && Mathf.Abs(l.z) <= Size.z * 0.5f - margin &&
                   l.y >= margin && l.y <= Size.y - margin;
        }

        public Vector3 ClampInside(Vector3 world, float margin = 0.1f)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            l.x = Mathf.Clamp(l.x, -Size.x * 0.5f + margin, Size.x * 0.5f - margin);
            l.z = Mathf.Clamp(l.z, -Size.z * 0.5f + margin, Size.z * 0.5f - margin);
            l.y = Mathf.Clamp(l.y, margin, Size.y - margin);
            return transform.TransformPoint(l);
        }

        /// <summary>
        /// Distance from a point inside the room to the wall a ray hits, and which surface.
        /// Analytic ray/box exit, so it needs no physics colliders.
        /// </summary>
        public bool RayExit(Vector3 origin, Vector3 direction, out float distance, out int surface)
        {
            Vector3 o = transform.InverseTransformPoint(origin);
            Vector3 d = transform.InverseTransformDirection(direction);
            float hx = Size.x * 0.5f, hz = Size.z * 0.5f;
            distance = float.MaxValue;
            surface = -1;
            Test(o.x, d.x, -hx, 0, ref distance, ref surface);
            Test(o.x, d.x, hx, 1, ref distance, ref surface);
            Test(o.y, d.y, 0f, 2, ref distance, ref surface);
            Test(o.y, d.y, Size.y, 3, ref distance, ref surface);
            Test(o.z, d.z, -hz, 4, ref distance, ref surface);
            Test(o.z, d.z, hz, 5, ref distance, ref surface);
            return surface >= 0;
        }

        static void Test(float o, float d, float plane, int index, ref float best, ref int surface)
        {
            if (Mathf.Abs(d) < 1e-6f) return;
            float t = (plane - o) / d;
            if (t > 1e-4f && t < best)
            {
                best = t;
                surface = index;
            }
        }

        /// <summary>Sabine estimate: RT60 = 0.161 V / (S a).</summary>
        public float EstimateRt60(float absorption)
        {
            float w = Size.x, h = Size.y, d = Size.z;
            float volume = w * h * d;
            float area = 2f * (w * h + w * d + h * d);
            return 0.161f * volume / Mathf.Max(0.01f, area * absorption);
        }
    }
}
