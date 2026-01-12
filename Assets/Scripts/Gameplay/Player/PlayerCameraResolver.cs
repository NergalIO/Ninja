using UnityEngine;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Resolves the active gameplay camera. Supports Cinemachine by preferring the Camera with CinemachineBrain.
    /// Keeps no hard dependency on Cinemachine assembly (uses reflection).
    /// </summary>
    public static class PlayerCameraResolver
    {
        public static Camera Resolve(Camera overrideCamera)
        {
            if (overrideCamera != null) return overrideCamera;

            // Most common: tagged MainCamera
            var main = Camera.main;
            if (main != null) return main;

            // Cinemachine: find camera with CinemachineBrain
            var camWithBrain = FindCameraWithComponent("Cinemachine.CinemachineBrain");
            if (camWithBrain != null) return camWithBrain;

            // Fallback: first enabled camera
            var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].enabled && cams[i].gameObject.activeInHierarchy)
                    return cams[i];
            }

            return null;
        }

        private static Camera FindCameraWithComponent(string typeName)
        {
            var type = System.Type.GetType(typeName + ", Cinemachine");
            if (type == null)
                type = System.Type.GetType(typeName);
            if (type == null)
                return null;

            var behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                var b = behaviours[i];
                if (b == null) continue;
                if (b.GetType() != type) continue;
                var cam = b.GetComponent<Camera>();
                if (cam != null && cam.enabled && cam.gameObject.activeInHierarchy)
                    return cam;
            }

            return null;
        }
    }
}

