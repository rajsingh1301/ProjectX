using UnityEngine;

namespace Roomtone
{
    /// <summary>
    /// Slow-motion sound rays: each speaker sends rays in every direction, and each ray
    /// bounces off the room surfaces (mirror reflection) for a few bounces. A short glowing
    /// tail travels along each path at the speed of sound, slowed down so the eye can follow.
    /// Colour shows how many bounces the sound has taken.
    /// </summary>
    public class RayBurst : MonoBehaviour
    {
        RoomModel _room;
        int _maxBounces;
        float _timeScale;
        LineRenderer[] _lines;
        Vector3[][] _paths;
        float[][] _cumulative;
        Vector3[] _directions;
        float _startTime = -100f;
        float _duration;
        const float Tail = 0.5f; // metres of visible wavefront tail

        static readonly Color[] OrderColors =
        {
            new Color(1f, 0.6f, 0.2f), new Color(1f, 0.9f, 0.3f),
            new Color(0.4f, 1f, 0.5f), new Color(0.4f, 0.7f, 1f)
        };

        public void Init(RoomModel room, int rayCount, int maxBounces, float timeScale)
        {
            _room = room;
            _maxBounces = maxBounces;
            _timeScale = timeScale;
            _lines = new LineRenderer[rayCount];
            _paths = new Vector3[rayCount][];
            _cumulative = new float[rayCount][];
            _directions = Acoustics.SphereDirections(rayCount / 2);
            for (int i = 0; i < rayCount; i++)
            {
                _lines[i] = RoomtoneMaterials.MakeLine(transform, "Ray" + i, 0.01f, Color.white);
                _lines[i].enabled = false;
            }
        }

        public void Fire(Vector3[] sources)
        {
            int perSource = _lines.Length / sources.Length;
            float longest = 0f;
            for (int s = 0; s < sources.Length; s++)
            {
                for (int k = 0; k < perSource; k++)
                {
                    int i = s * perSource + k;
                    Trace(sources[s], _directions[k % _directions.Length], i);
                    float len = _cumulative[i][_cumulative[i].Length - 1];
                    if (len > longest) longest = len;
                }
            }
            _duration = (longest + Tail) / Acoustics.SpeedOfSound / _timeScale;
            _startTime = Time.time;
        }

        void Trace(Vector3 origin, Vector3 direction, int index)
        {
            var points = new Vector3[_maxBounces + 2];
            var cumulative = new float[_maxBounces + 2];
            points[0] = origin;
            cumulative[0] = 0f;
            int count = 1;
            Vector3 p = origin;
            Vector3 d = direction.normalized;
            for (int b = 0; b <= _maxBounces; b++)
            {
                if (!_room.RayExit(p, d, out float dist, out int surface)) break;
                Vector3 hit = p + d * dist;
                points[count] = hit;
                cumulative[count] = cumulative[count - 1] + dist;
                count++;
                Vector3 n = _room.GetSurface(surface).Normal;
                d = Vector3.Reflect(d, n);
                p = hit + n * 1e-3f;
            }
            System.Array.Resize(ref points, count);
            System.Array.Resize(ref cumulative, count);
            _paths[index] = points;
            _cumulative[index] = cumulative;
        }

        void Update()
        {
            float realSeconds = Time.time - _startTime;
            float elapsed = realSeconds * _timeScale; // acoustic seconds since the burst
            bool active = realSeconds < _duration;
            for (int i = 0; i < _lines.Length; i++)
            {
                var line = _lines[i];
                if (!active || _paths[i] == null)
                {
                    line.enabled = false;
                    continue;
                }
                float head = elapsed * Acoustics.SpeedOfSound;  // distance travelled
                float tail = Mathf.Max(0f, head - Tail);
                float total = _cumulative[i][_cumulative[i].Length - 1];
                if (tail >= total)
                {
                    line.enabled = false;
                    continue;
                }
                head = Mathf.Min(head, total);
                line.enabled = true;
                SetSegment(line, i, tail, head);
            }
        }

        void SetSegment(LineRenderer line, int index, float from, float to)
        {
            Vector3[] pts = _paths[index];
            float[] cum = _cumulative[index];
            int startSeg = Segment(cum, from);
            int endSeg = Segment(cum, to);
            int count = endSeg - startSeg + 2;
            line.positionCount = count;
            line.SetPosition(0, Lerp(pts, cum, startSeg, from));
            for (int k = 1; k < count - 1; k++) line.SetPosition(k, pts[startSeg + k]);
            line.SetPosition(count - 1, Lerp(pts, cum, endSeg, to));

            Color c = OrderColors[Mathf.Min(endSeg, OrderColors.Length - 1)];
            float fade = 1f - 0.2f * endSeg;
            Color head = new Color(c.r, c.g, c.b, Mathf.Clamp01(fade));
            line.startColor = new Color(c.r, c.g, c.b, 0f);
            line.endColor = head;
        }

        static int Segment(float[] cum, float distance)
        {
            for (int s = 0; s < cum.Length - 1; s++)
                if (distance <= cum[s + 1]) return s;
            return cum.Length - 2;
        }

        static Vector3 Lerp(Vector3[] pts, float[] cum, int seg, float distance)
        {
            float len = cum[seg + 1] - cum[seg];
            float t = len > 1e-5f ? (distance - cum[seg]) / len : 0f;
            return Vector3.Lerp(pts[seg], pts[seg + 1], Mathf.Clamp01(t));
        }
    }
}
