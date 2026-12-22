using System;
using UnityEngine;

namespace Roomtone
{
    /// <summary>
    /// Remembers the room alignment, the speaker and seat positions and the panel setting
    /// between sessions, so you don't have to line the room up with your walls every time.
    /// Positions are stored in the headset's floor-level tracking space; if you redraw the
    /// play area, press B to re-align once and the new layout is saved.
    /// </summary>
    [Serializable]
    public class RoomtoneLayout
    {
        const string Key = "Roomtone.Layout.v1";

        public Vector3 RoomPosition;
        public float RoomYaw;
        public Vector3 RoomSize;
        public Vector3 LeftSpeaker;
        public Vector3 RightSpeaker;
        public Vector3 Seat;
        public bool Treated;

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static bool TryLoad(out RoomtoneLayout layout)
        {
            layout = null;
            if (!PlayerPrefs.HasKey(Key)) return false;
            try
            {
                layout = JsonUtility.FromJson<RoomtoneLayout>(PlayerPrefs.GetString(Key));
            }
            catch (ArgumentException)
            {
                layout = null;
            }
            return layout != null && layout.RoomSize.x > 0f;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
        }
    }
}
