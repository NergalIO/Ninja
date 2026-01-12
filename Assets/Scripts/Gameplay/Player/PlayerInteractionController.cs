using UnityEngine;
using Ninja.Gameplay.InteractionObjects;
using Ninja.Gameplay.Player.Models;
using Ninja.Gameplay.Utils;
using Ninja.Utils;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Player interactor (kept as-is because IInteractionObject API depends on this type).
    /// SOLID: delegates detection/look/focus to separate components.
    /// </summary>
    public class PlayerInteractionController : MonoBehaviour
    {
        [Header("Settings (Model)")]
        [SerializeField] private PlayerInteractionSettings settings = PlayerInteractionSettings.Default;

        [Header("References")]
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private PlayerInteractionDetector2D detector;
        [SerializeField] private PlayerLookDirectionProvider2D lookProvider; // for gizmos

        [Header("Debug")]
        [SerializeField] private bool showDebugGizmos = false;
        [SerializeField] private Color gizmoColor = Color.green;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private PlayerInputBridge _inputBridge;
        private PlayerInteractionFocusTracker _focusTracker;

        private IInteractionObject _currentInteractionObject;

        public IInteractionObject CurrentInteractionObject => _currentInteractionObject;
        public bool HasInteractionTarget => _currentInteractionObject != null;
        public float InteractionRange => settings.InteractionRange;

        private void Awake()
        {
            _inputBridge = GetComponent<PlayerInputBridge>();
            if (_inputBridge == null)
            {
                GameLogger.Warning(this.name, "PlayerInputBridge not found. Adding component.", enableLogging);
                _inputBridge = gameObject.AddComponent<PlayerInputBridge>();
            }

            if (interactionPoint == null)
                interactionPoint = transform;

            if (detector == null) detector = GetComponent<PlayerInteractionDetector2D>();
            if (detector == null) detector = gameObject.AddComponent<PlayerInteractionDetector2D>();
            detector.EnsureReferences(interactionPoint);

            if (lookProvider == null) lookProvider = GetComponent<PlayerLookDirectionProvider2D>();
            if (lookProvider == null) lookProvider = gameObject.AddComponent<PlayerLookDirectionProvider2D>();
            lookProvider.EnsureReferences(interactionPoint);

            _focusTracker = new PlayerInteractionFocusTracker();
        }

        private void OnDisable()
        {
            _focusTracker?.Clear();
            _currentInteractionObject = null;
        }

        private void Update()
        {
            _currentInteractionObject = detector != null ? detector.Detect(this, settings) : null;
            _focusTracker?.Apply(_currentInteractionObject);

            HandleInteraction();
        }

        private void HandleInteraction()
        {
            if (_inputBridge == null) return;

            // PlayerInputBridge already provides a "pressed this frame" pulse for IsInteracting.
            if (!_inputBridge.IsInteracting) return;

            if (_currentInteractionObject != null)
                InteractWithObject(_currentInteractionObject);
        }

        private void InteractWithObject(IInteractionObject interactionObject)
        {
            if (interactionObject == null) return;
            if (!interactionObject.CanInteract(this)) return;

            interactionObject.OnInteract(this);
            GameLogger.Log(this.name, $"Interacted with {interactionObject.GetType().Name}", enableLogging);
        }

        /// <summary>
        /// Принудительно взаимодействует с указанным объектом.
        /// </summary>
        public void ForceInteract(IInteractionObject interactionObject)
        {
            if (interactionObject != null && interactionObject.CanInteract(this))
                InteractWithObject(interactionObject);
        }

        private void OnDrawGizmosSelected()
        {
            if (!showDebugGizmos) return;

            Transform point = interactionPoint != null ? interactionPoint : transform;
            Vector2 lookDirection = Vector2.right;
            Vector2 dir;
            if (lookProvider != null && lookProvider.TryGetLookDirection(settings, out dir))
                lookDirection = dir;

            Fov2D.DrawInteractionFovGizmos(
                origin: point,
                lookDirection: lookDirection,
                raycastDistance: settings.RaycastDistance,
                interactionRange: settings.InteractionRange,
                interactionHalfAngleDeg: settings.InteractionAngleDeg,
                overlapRadius: settings.OverlapRadius,
                drawOverlapCircle: settings.UseOverlapCircle,
                directionColor: gizmoColor,
                interactionRangeColor: gizmoColor,
                overlapCircleColor: Color.yellow,
                fovColor: Color.cyan
            );
        }
    }

    /// <summary>
    /// Single responsibility: compute look direction from pointer position on XY plane.
    /// (Kept in this file to avoid Unity/IDE project regeneration issues.)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerLookDirectionProvider2D : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform origin;

        public void EnsureReferences(Transform fallbackOrigin)
        {
            if (origin == null) origin = fallbackOrigin;
            if (playerCamera == null) playerCamera = PlayerCameraResolver.Resolve(null);
        }

        public bool TryGetLookDirection(in PlayerInteractionSettings settings, out Vector2 direction)
        {
            direction = Vector2.right;
            if (origin == null) return false;
            if (playerCamera == null) playerCamera = PlayerCameraResolver.Resolve(null);
            if (playerCamera == null) return false;

            Vector2 screen = PlayerPointerUtils.GetPointerScreenPosition();
            float planeZ = origin.position.z;
            if (!PlayerPointerUtils.TryGetWorldPositionOnPlane(playerCamera, screen, planeZ, out Vector3 world))
                return false;

            Vector2 dir = ((Vector2)world - (Vector2)origin.position);
            if (dir.sqrMagnitude < settings.MinLookMagnitude * settings.MinLookMagnitude)
                return false;

            dir.Normalize();

            if (settings.MirrorYWhenCameraBackSide && Vector3.Dot(playerCamera.transform.forward, Vector3.forward) < 0f)
                dir.y = -dir.y;

            direction = dir;
            return true;
        }
    }

    /// <summary>
    /// Single responsibility: detect best interaction target in front of the player.
    /// (Kept in this file to avoid Unity/IDE project regeneration issues.)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInteractionDetector2D : MonoBehaviour
    {
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private PlayerLookDirectionProvider2D lookProvider;

        public void EnsureReferences(Transform fallbackInteractionPoint)
        {
            if (interactionPoint == null) interactionPoint = fallbackInteractionPoint;
            if (lookProvider == null) lookProvider = GetComponent<PlayerLookDirectionProvider2D>();
            if (lookProvider == null) lookProvider = gameObject.AddComponent<PlayerLookDirectionProvider2D>();
            lookProvider.EnsureReferences(interactionPoint);
        }

        public IInteractionObject Detect(PlayerInteractionController interactor, in PlayerInteractionSettings settings)
        {
            if (interactionPoint == null || lookProvider == null) return null;

            if (!lookProvider.TryGetLookDirection(settings, out Vector2 lookDir))
                return null;

            if (settings.UseRaycast)
            {
                RaycastHit2D hit = Physics2D.Raycast(
                    interactionPoint.position,
                    lookDir,
                    settings.RaycastDistance,
                    settings.InteractionLayerMask
                );

                if (hit.collider != null)
                {
                    var obj = hit.collider.GetComponent<IInteractionObject>();
                    if (obj != null)
                    {
                        float distance = Vector2.Distance(interactionPoint.position, hit.point);
                        if (distance <= settings.InteractionRange && obj.CanInteract(interactor))
                            return obj;
                    }
                }
            }

            if (settings.UseOverlapCircle)
            {
                Collider2D[] colliders = Physics2D.OverlapCircleAll(
                    interactionPoint.position,
                    settings.OverlapRadius,
                    settings.InteractionLayerMask
                );

                IInteractionObject closest = null;
                float closestDistance = float.MaxValue;

                foreach (var c in colliders)
                {
                    if (c == null) continue;
                    var obj = c.GetComponent<IInteractionObject>();
                    if (obj == null) continue;

                    float distance = Vector2.Distance(interactionPoint.position, c.transform.position);
                    if (distance > settings.InteractionRange) continue;

                    Vector2 toObj = ((Vector2)c.transform.position - (Vector2)interactionPoint.position).normalized;
                    float angle = Vector2.Angle(lookDir, toObj);
                    if (angle > settings.InteractionAngleDeg) continue;

                    if (!obj.CanInteract(interactor)) continue;

                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closest = obj;
                    }
                }

                return closest;
            }

            return null;
        }
    }

    /// <summary>
    /// Single responsibility: track focus enter/exit for interaction objects.
    /// (Kept in this file to avoid Unity/IDE project regeneration issues.)
    /// </summary>
    public sealed class PlayerInteractionFocusTracker
    {
        private IInteractionObject _previous;

        public void Apply(IInteractionObject current)
        {
            if (_previous != null && _previous != current)
                _previous.OnInteractionFocusExit();

            if (current != null && current != _previous)
                current.OnInteractionFocusEnter();

            _previous = current;
        }

        public void Clear()
        {
            if (_previous != null)
                _previous.OnInteractionFocusExit();
            _previous = null;
        }
    }
}
