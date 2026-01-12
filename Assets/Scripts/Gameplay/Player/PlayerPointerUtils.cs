using UnityEngine;
using UnityEngine.InputSystem;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Utilities for converting pointer (mouse/touch/pen) screen position to world on XY plane.
    /// </summary>
    public static class PlayerPointerUtils
    {
        public static Vector2 GetPointerScreenPosition()
        {
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();

            if (Pointer.current != null)
                return Pointer.current.position.ReadValue();

            return new Vector2(Screen.width / 2f, Screen.height / 2f);
        }

        public static bool TryGetWorldPositionOnPlane(Camera camera, Vector2 screenPosition, float planeZ, out Vector3 world)
        {
            if (camera == null)
            {
                world = default;
                return false;
            }

            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, planeZ));
            if (plane.Raycast(ray, out float enter))
            {
                world = ray.GetPoint(enter);
                world.z = planeZ;
                return true;
            }

            world = default;
            return false;
        }
    }
}

