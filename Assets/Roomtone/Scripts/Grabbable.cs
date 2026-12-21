using UnityEngine;

namespace Roomtone
{
    /// <summary>Something the user can point at with the controller ray and move.</summary>
    public class Grabbable : MonoBehaviour
    {
        public string Label;
        public Renderer Body;
        Color _baseColor;
        bool _highlighted;

        public void Init(string label, Renderer body)
        {
            Label = label;
            Body = body;
            _baseColor = body.sharedMaterial.color;
        }

        public void SetHighlighted(bool on)
        {
            if (Body == null || on == _highlighted) return;
            _highlighted = on;
            Body.sharedMaterial = RoomtoneMaterials.Solid(on ? Color.Lerp(_baseColor, Color.white, 0.5f) : _baseColor);
        }
    }
}
