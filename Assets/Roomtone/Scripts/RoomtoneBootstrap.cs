using UnityEngine;

namespace Roomtone
{
    /// <summary>
    /// Starts Roomtone in whatever scene loads first, so the project runs without
    /// hand-built scene files. Add a RoomtoneApp yourself to opt out of this.
    /// </summary>
    public static class RoomtoneBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindObjectOfType<RoomtoneApp>() != null) return;
            foreach (var cam in Object.FindObjectsOfType<Camera>())
            {
                // Our rig brings its own head camera.
                cam.gameObject.SetActive(false);
            }
            new GameObject("Roomtone").AddComponent<RoomtoneApp>();
        }
    }
}
