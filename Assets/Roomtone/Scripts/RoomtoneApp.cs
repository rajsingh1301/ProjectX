using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Roomtone
{
    /// <summary>
    /// Roomtone: see how sound bounces around your real room.
    /// Place two speakers and a listening seat inside a model of your room, seen through
    /// PICO passthrough. Roomtone draws every first reflection, marks the exact spot on
    /// each wall where an acoustic panel would help most, fires slow-motion sound rays,
    /// and plays a clap that sounds like your room, before and after treatment.
    /// </summary>
    public class RoomtoneApp : MonoBehaviour
    {
        public const float DefaultAbsorption = 0.12f;   // typical untreated living room
        const float PanelAbsorption = 0.85f;            // broadband absorber panel
        const float PanelSize = 0.6f;                   // metres
        const float RayTimeScale = 1f / 60f;            // slow motion for the ray burst
        const int RaysPerSpeaker = 48;
        const int MaxBounces = 3;

        RoomtoneXrRig _rig;
        RoomModel _room;
        readonly List<Grabbable> _grabbables = new List<Grabbable>();
        Grabbable _leftSpeaker, _rightSpeaker, _seat;
        LineRenderer _pointer;

        Grabbable _hovered;
        Grabbable _held;
        float _holdDistance;

        bool _alignMode = true;
        bool _treated;
        bool _seatFollowsHead;
        Vector3 _lastHandPos;

        readonly List<SoundPath> _paths = new List<SoundPath>();
        readonly List<LineRenderer> _pathLines = new List<LineRenderer>();
        readonly List<Transform> _markers = new List<Transform>();
        readonly List<TextMesh> _markerLabels = new List<TextMesh>();

        Transform _panel;
        TextMesh _panelText;
        TextMesh _hintText;
        readonly List<LineRenderer> _echoBars = new List<LineRenderer>();

        RayBurst _burst;
        AudioSource _audio;

        void Start()
        {
            var rigGo = new GameObject("Roomtone XR Rig");
            _rig = rigGo.AddComponent<RoomtoneXrRig>();
            _rig.Build();
            RoomtonePlatform.AttachManager(rigGo);
            RoomtonePlatform.EnablePassthrough(true);

            var roomGo = new GameObject("Room");
            _room = roomGo.AddComponent<RoomModel>();
            _room.transform.position = new Vector3(0f, 0f, 0.8f);
            _room.Build();

            _leftSpeaker = MakeSpeaker("Left speaker", new Vector3(-0.6f, 1.1f, 0.9f), new Color(1f, 0.55f, 0.2f));
            _rightSpeaker = MakeSpeaker("Right speaker", new Vector3(0.6f, 1.1f, 0.9f), new Color(1f, 0.35f, 0.45f));
            _seat = MakeSeat("Listening seat", new Vector3(0f, 1.1f, -0.15f));
            LoadLayout();

            _pointer = RoomtoneMaterials.MakeLine(transform, "Pointer", 0.004f, new Color(1f, 1f, 1f, 0.6f));
            _pointer.positionCount = 2;

            BuildPanel();

            var burstGo = new GameObject("RayBurst");
            burstGo.transform.SetParent(transform, false);
            _burst = burstGo.AddComponent<RayBurst>();
            _burst.Init(_room, RaysPerSpeaker * 2, MaxBounces, RayTimeScale);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            Recalculate();
        }

        Grabbable MakeSpeaker(string label, Vector3 roomLocal, Color color)
        {
            var go = new GameObject(label);
            go.transform.position = _room.transform.TransformPoint(roomLocal);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.18f, 0.3f, 0.2f);
            var r = body.GetComponent<Renderer>();
            r.sharedMaterial = RoomtoneMaterials.Solid(color);
            var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(cone.GetComponent<Collider>());
            cone.transform.SetParent(go.transform, false);
            cone.transform.localPosition = new Vector3(0f, -0.03f, -0.101f);
            cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            cone.transform.localScale = new Vector3(0.12f, 0.003f, 0.12f);
            cone.GetComponent<Renderer>().sharedMaterial = RoomtoneMaterials.Solid(new Color(0.15f, 0.15f, 0.18f));
            var label3d = RoomtoneMaterials.MakeLabel(go.transform, "Label", 0.006f, Color.white);
            label3d.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            label3d.text = label;
            var g = go.AddComponent<Grabbable>();
            g.Init(label, r);
            _grabbables.Add(g);
            return g;
        }

        Grabbable MakeSeat(string label, Vector3 roomLocal)
        {
            var go = new GameObject(label);
            go.transform.position = _room.transform.TransformPoint(roomLocal);
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Head";
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = Vector3.one * 0.2f;
            var r = body.GetComponent<Renderer>();
            r.sharedMaterial = RoomtoneMaterials.Solid(new Color(0.4f, 1f, 0.6f, 0.9f));
            var label3d = RoomtoneMaterials.MakeLabel(go.transform, "Label", 0.006f, Color.white);
            label3d.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            label3d.text = label;
            var g = go.AddComponent<Grabbable>();
            g.Init(label, r);
            _grabbables.Add(g);
            return g;
        }

        void BuildPanel()
        {
            _panel = new GameObject("Echogram panel").transform;
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(back.GetComponent<Collider>());
            back.transform.SetParent(_panel, false);
            back.transform.localScale = new Vector3(0.36f, 0.3f, 1f);
            back.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            back.GetComponent<Renderer>().sharedMaterial = RoomtoneMaterials.Solid(new Color(0.05f, 0.07f, 0.12f, 0.85f));

            _panelText = RoomtoneMaterials.MakeLabel(_panel, "Text", 0.0018f, Color.white);
            _panelText.anchor = TextAnchor.UpperLeft;
            _panelText.alignment = TextAlignment.Left;
            _panelText.transform.localPosition = new Vector3(-0.17f, 0.14f, 0f);

            for (int i = 0; i < 16; i++)
            {
                var bar = RoomtoneMaterials.MakeLine(_panel, "Bar" + i, 0.004f, Color.white);
                bar.useWorldSpace = false;
                bar.positionCount = 2;
                _echoBars.Add(bar);
            }

            _hintText = RoomtoneMaterials.MakeLabel(transform, "Hint", 0.004f, new Color(1f, 0.95f, 0.7f));
        }

        void Update()
        {
            var right = _rig.Right;
            var left = _rig.Left;

            if (right.SecondaryDown)
            {
                _alignMode = !_alignMode;
                if (!_alignMode) SaveLayout();
                RoomtonePlatform.Haptic(true, 0.4f, 40);
            }

            if (_alignMode) UpdateAlign(right, left);
            else UpdateGrab(right);

            if (right.PrimaryDown) FireBurst();
            if (right.GripDown)
            {
                _treated = !_treated;
                RoomtonePlatform.Haptic(true, 0.6f, 60);
            }
            if (left.PrimaryDown) _seatFollowsHead = !_seatFollowsHead;
            if (left.SecondaryDown) PlayClap();

            if (_seatFollowsHead)
                _seat.transform.position = _room.ClampInside(_rig.Head.position);

            Recalculate();
            UpdatePanelPose();
            UpdateHint();
        }

        // ---------- saved layout ----------

        void LoadLayout()
        {
            if (!RoomtoneLayout.TryLoad(out var saved)) return;
            _room.transform.position = saved.RoomPosition;
            _room.transform.rotation = Quaternion.Euler(0f, saved.RoomYaw, 0f);
            _room.Size = saved.RoomSize;
            _leftSpeaker.transform.position = saved.LeftSpeaker;
            _rightSpeaker.transform.position = saved.RightSpeaker;
            _seat.transform.position = saved.Seat;
            _treated = saved.Treated;
            _room.Refresh();
            KeepObjectsInside();
            // The room was aligned last time, so start straight in edit mode.
            _alignMode = false;
        }

        void SaveLayout()
        {
            new RoomtoneLayout
            {
                RoomPosition = _room.transform.position,
                RoomYaw = _room.transform.eulerAngles.y,
                RoomSize = _room.Size,
                LeftSpeaker = _leftSpeaker.transform.position,
                RightSpeaker = _rightSpeaker.transform.position,
                Seat = _seat.transform.position,
                Treated = _treated
            }.Save();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && _room != null) SaveLayout();
        }

        void OnApplicationQuit()
        {
            if (_room != null) SaveLayout();
        }

        void UpdateAlign(RoomtoneXrRig.ControllerState right, RoomtoneXrRig.ControllerState left)
        {
            _pointer.enabled = false;
            Transform hand = _rig.RightHand;
            if (right.TriggerDown) _lastHandPos = hand.position;
            if (right.Trigger)
            {
                Vector3 delta = hand.position - _lastHandPos;
                delta.y = 0f;
                MoveRoom(delta);
                _lastHandPos = hand.position;
            }

            float dt = Time.deltaTime;
            if (Mathf.Abs(right.Stick.x) > 0.2f)
                RotateRoom(right.Stick.x * 30f * dt);
            if (Mathf.Abs(right.Stick.y) > 0.2f)
                _room.Size.y = Mathf.Clamp(_room.Size.y + right.Stick.y * 0.5f * dt, 2f, 6f);
            if (Mathf.Abs(left.Stick.x) > 0.2f)
                _room.Size.x = Mathf.Clamp(_room.Size.x + left.Stick.x * 0.8f * dt, 1.5f, 20f);
            if (Mathf.Abs(left.Stick.y) > 0.2f)
                _room.Size.z = Mathf.Clamp(_room.Size.z + left.Stick.y * 0.8f * dt, 1.5f, 20f);

            KeepObjectsInside();
            _room.Refresh();
        }

        // Moving or turning the room carries the speakers and seat with it,
        // so a layout survives re-aligning the room.
        void MoveRoom(Vector3 delta)
        {
            _room.transform.position += delta;
            foreach (var g in _grabbables) g.transform.position += delta;
        }

        void RotateRoom(float degrees)
        {
            Vector3 pivot = _room.transform.position;
            _room.transform.RotateAround(pivot, Vector3.up, degrees);
            foreach (var g in _grabbables) g.transform.RotateAround(pivot, Vector3.up, degrees);
        }

        void KeepObjectsInside()
        {
            foreach (var g in _grabbables) g.transform.position = _room.ClampInside(g.transform.position);
        }

        void UpdateGrab(RoomtoneXrRig.ControllerState right)
        {
            Transform hand = _rig.RightHand;
            if (!hand.gameObject.activeInHierarchy)
            {
                _pointer.enabled = false;
                return;
            }
            Ray ray = new Ray(hand.position, hand.forward);
            float rayLength = 5f;

            if (_held == null)
            {
                Grabbable hit = null;
                if (Physics.Raycast(ray, out RaycastHit info, rayLength))
                {
                    hit = info.collider.GetComponentInParent<Grabbable>();
                    if (hit != null) rayLength = info.distance;
                }
                if (hit != _hovered)
                {
                    if (_hovered != null) _hovered.SetHighlighted(false);
                    _hovered = hit;
                    if (_hovered != null)
                    {
                        _hovered.SetHighlighted(true);
                        RoomtonePlatform.Haptic(true, 0.15f, 15);
                    }
                }
                if (right.TriggerDown && _hovered != null)
                {
                    _held = _hovered;
                    _holdDistance = Vector3.Distance(hand.position, _held.transform.position);
                    if (_held == _seat) _seatFollowsHead = false;
                    RoomtonePlatform.Haptic(true, 0.5f, 30);
                }
            }
            else
            {
                if (Mathf.Abs(right.Stick.y) > 0.2f)
                    _holdDistance = Mathf.Clamp(_holdDistance + right.Stick.y * 1.5f * Time.deltaTime, 0.2f, 8f);
                Vector3 target = hand.position + hand.forward * _holdDistance;
                _held.transform.position = _room.ClampInside(target);
                if (_held != _seat)
                {
                    // Speakers aim at the listening seat, as they would in a real setup.
                    Vector3 look = _seat.transform.position - _held.transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 1e-4f)
                        _held.transform.rotation = Quaternion.LookRotation(-look.normalized, Vector3.up);
                }
                rayLength = _holdDistance;
                if (right.TriggerUp)
                {
                    _held.SetHighlighted(false);
                    _held = null;
                    _hovered = null;
                    RoomtonePlatform.Haptic(true, 0.3f, 20);
                }
            }

            _pointer.enabled = true;
            _pointer.SetPosition(0, ray.origin);
            _pointer.SetPosition(1, ray.origin + ray.direction * rayLength);
        }

        void Recalculate()
        {
            _paths.Clear();
            Vector3 seat = _seat.transform.position;
            Acoustics.Solve(_room, "L", _leftSpeaker.transform.position, seat, _paths);
            Acoustics.Solve(_room, "R", _rightSpeaker.transform.position, seat, _paths);
            DrawPaths();
            UpdatePanelText();
        }

        // A reflection that arrives within 20 ms and less than 10 dB below the direct sound
        // blurs stereo imaging; studio practice is to absorb it at the reflection point.
        // The floor bounce is left out: a rug handles it, not a wall panel.
        static bool IsHarmful(SoundPath p)
        {
            return p.SurfaceIndex >= 0 && p.SurfaceIndex != 2 && p.DelayMs < 20f && p.LevelDb > -10f;
        }

        float TreatedLevel(SoundPath p)
        {
            if (!_treated || !IsHarmful(p)) return p.LevelDb;
            // Energy left after a panel absorbs most of it.
            return p.LevelDb + 10f * Mathf.Log10(1f - PanelAbsorption);
        }

        void DrawPaths()
        {
            int reflections = 0;
            foreach (var p in _paths) if (p.SurfaceIndex >= 0) reflections++;
            EnsureVisuals(reflections);

            int i = 0;
            Vector3 seat = _seat.transform.position;
            foreach (var p in _paths)
            {
                if (p.SurfaceIndex < 0) continue;
                Vector3 speaker = p.SpeakerName == "L" ? _leftSpeaker.transform.position : _rightSpeaker.transform.position;
                bool harmful = IsHarmful(p);
                bool absorbed = harmful && _treated;
                Color c = absorbed ? new Color(0.3f, 0.9f, 0.9f, 0.35f)
                    : harmful ? new Color(1f, 0.3f, 0.3f, 0.9f) : new Color(1f, 0.85f, 0.3f, 0.6f);

                LineRenderer line = _pathLines[i];
                line.enabled = true;
                line.startColor = c;
                line.endColor = c;
                line.positionCount = 3;
                line.SetPosition(0, speaker);
                line.SetPosition(1, p.ReflectionPoint);
                line.SetPosition(2, seat);

                RoomModel.Surface s = _room.GetSurface(p.SurfaceIndex);
                Transform marker = _markers[i];
                marker.gameObject.SetActive(true);
                marker.position = p.ReflectionPoint + s.Normal * 0.01f;
                marker.rotation = Quaternion.LookRotation(-s.Normal, s.AxisV);
                float size = absorbed ? PanelSize : 0.12f;
                marker.localScale = new Vector3(size, size, 0.02f);
                marker.GetComponent<Renderer>().sharedMaterial = RoomtoneMaterials.Solid(
                    absorbed ? new Color(0.2f, 0.75f, 0.75f, 0.85f) : c);

                TextMesh label = _markerLabels[i];
                label.gameObject.SetActive(true);
                label.transform.position = p.ReflectionPoint + s.Normal * 0.05f + s.AxisV * (size * 0.5f + 0.05f);
                label.transform.rotation = Quaternion.LookRotation(-s.Normal, s.AxisV);
                label.text = string.Format("{0} {1}\n+{2:0.0} ms  {3:0.0} dB", p.SpeakerName, p.SurfaceName,
                    p.DelayMs, TreatedLevel(p));
                label.color = c;
                i++;
            }
            for (; i < _pathLines.Count; i++)
            {
                _pathLines[i].enabled = false;
                _markers[i].gameObject.SetActive(false);
                _markerLabels[i].gameObject.SetActive(false);
            }
        }

        void EnsureVisuals(int count)
        {
            while (_pathLines.Count < count)
            {
                int n = _pathLines.Count;
                _pathLines.Add(RoomtoneMaterials.MakeLine(transform, "Path" + n, 0.006f, Color.yellow));
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(marker.GetComponent<Collider>());
                marker.name = "Reflection point " + n;
                marker.transform.SetParent(transform, false);
                _markers.Add(marker.transform);
                _markerLabels.Add(RoomtoneMaterials.MakeLabel(transform, "Label" + n, 0.0035f, Color.white));
            }
        }

        void UpdatePanelText()
        {
            var sorted = new List<SoundPath>(_paths);
            sorted.Sort((a, b) => a.DelayMs.CompareTo(b.DelayMs));

            int harmful = 0;
            var sb = new StringBuilder();
            sb.AppendLine("ROOMTONE  early reflections at your seat");
            sb.AppendLine(_treated ? "Panels ON (grip to remove)" : "Panels OFF (grip to add)");
            sb.AppendLine();
            foreach (var p in sorted)
            {
                if (p.SurfaceIndex < 0) continue;
                bool bad = IsHarmful(p) && !_treated;
                if (bad) harmful++;
                sb.AppendFormat("{0} {1,-11} +{2,5:0.0} ms {3,6:0.0} dB{4}\n",
                    p.SpeakerName, p.SurfaceName, p.DelayMs, TreatedLevel(p), bad ? "  !" : "");
            }
            sb.AppendLine();
            float rt = Rt60();
            sb.AppendFormat("RT60 about {0:0.00} s   {1}\n", rt, harmful == 0
                ? "Imaging looks clean"
                : harmful + " reflection(s) blur the stereo image");
            _panelText.text = sb.ToString();

            // Echogram bars: x = arrival time (0 to 30 ms), height = level.
            for (int i = 0; i < _echoBars.Count; i++)
            {
                if (i >= sorted.Count)
                {
                    _echoBars[i].enabled = false;
                    continue;
                }
                SoundPath p = sorted[i];
                float x = -0.16f + Mathf.Clamp01(p.DelayMs / 30f) * 0.32f;
                float level = p.SurfaceIndex < 0 ? 0f : TreatedLevel(p);
                float h = Mathf.Clamp01(1f + level / 30f) * 0.07f;
                Color c = p.SurfaceIndex < 0 ? Color.white
                    : IsHarmful(p) && !_treated ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 0.85f, 0.3f);
                var bar = _echoBars[i];
                bar.enabled = true;
                bar.startColor = c;
                bar.endColor = c;
                bar.SetPosition(0, new Vector3(x, -0.135f, -0.001f));
                bar.SetPosition(1, new Vector3(x, -0.135f + h, -0.001f));
            }
        }

        float Rt60()
        {
            float a = DefaultAbsorption;
            if (_treated)
            {
                float w = _room.Size.x, h = _room.Size.y, d = _room.Size.z;
                float area = 2f * (w * h + w * d + h * d);
                int panels = 0;
                foreach (var p in _paths) if (IsHarmful(p)) panels++;
                float panelArea = panels * PanelSize * PanelSize;
                a = (DefaultAbsorption * (area - panelArea) + PanelAbsorption * panelArea) / area;
            }
            return _room.EstimateRt60(a);
        }

        void UpdatePanelPose()
        {
            if (_rig.Left.Tracked && _rig.LeftHand.gameObject.activeInHierarchy)
            {
                // Wrist panel above the left controller, facing the user.
                Transform hand = _rig.LeftHand;
                _panel.position = hand.position + hand.up * 0.12f + hand.forward * 0.05f;
                Vector3 toHead = _panel.position - _rig.Head.position;
                if (toHead.sqrMagnitude > 1e-4f) _panel.rotation = Quaternion.LookRotation(toHead, Vector3.up);
            }
            else
            {
                Transform head = _rig.Head;
                Vector3 target = head.position + head.forward * 0.7f + head.right * -0.25f + Vector3.down * 0.1f;
                _panel.position = Vector3.Lerp(_panel.position, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
                Vector3 toHead = _panel.position - head.position;
                if (toHead.sqrMagnitude > 1e-4f) _panel.rotation = Quaternion.LookRotation(toHead, Vector3.up);
            }
        }

        void UpdateHint()
        {
            Transform head = _rig.Head;
            _hintText.transform.position = head.position + head.forward * 0.9f + head.up * 0.28f;
            _hintText.transform.rotation = Quaternion.LookRotation(_hintText.transform.position - head.position, Vector3.up);
            _hintText.text = _alignMode
                ? "ALIGN ROOM: hold trigger and drag to move, right stick turns / sets height,\nleft stick sets width and depth. Press B when the lines match your walls."
                : "Point and hold trigger to move speakers or seat.  A: fire sound rays   Grip: add/remove panels\nX: seat follows your head   Y: hear the clap   B: re-align room";
        }

        void FireBurst()
        {
            _burst.Fire(new[] { _leftSpeaker.transform.position, _rightSpeaker.transform.position });
            RoomtonePlatform.Haptic(true, 0.8f, 80);
        }

        void PlayClap()
        {
            _audio.Stop();
            _audio.clip = ClapSynth.Render(_paths, _treated ? (1f - PanelAbsorption) : 1f, IsHarmful, Rt60());
            _audio.Play();
            RoomtonePlatform.Haptic(false, 0.7f, 50);
        }
    }
}
