using UnityEngine;
using UnityEngine.InputSystem;
using Ninja.Gameplay.InteractionObject;
using Ninja.Gameplay.Utils;
using Ninja.Utils;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Контроллер взаимодействия игрока с объектами в мире.
    /// Определяет направление взгляда игрока и проверяет наличие объектов взаимодействия.
    /// </summary>
    public class PlayerInteractionController : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private float interactionRange = 2f;
        [SerializeField] private float interactionAngle = 45f;
        [SerializeField] private LayerMask interactionLayerMask = -1;

        [Header("Detection Settings")]
        [SerializeField] private bool useRaycast = true;
        [SerializeField] private float raycastDistance = 2f;
        [SerializeField] private bool useOverlapCircle = true;
        [SerializeField] private float overlapRadius = 1.5f;

        [Header("References")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform interactionPoint;

        [Header("Debug")]
        [SerializeField] private bool showDebugGizmos = false;
        [SerializeField] private Color gizmoColor = Color.green;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private PlayerInputBridge _inputBridge;
        private IInteractionObject _currentInteractionObject;
        private IInteractionObject _previousInteractionObject;
        private bool _wasInteracting;

        public IInteractionObject CurrentInteractionObject => _currentInteractionObject;
        public bool HasInteractionTarget => _currentInteractionObject != null;
        public float InteractionRange => interactionRange;

        private void Awake()
        {
            _inputBridge = GetComponent<PlayerInputBridge>();

            if (_inputBridge == null)
            {
                GameLogger.Warning(this.name, "PlayerInputBridge not found. Adding component.", enableLogging);
                _inputBridge = gameObject.AddComponent<PlayerInputBridge>();
            }

            if (playerCamera == null)
            {
                playerCamera = Camera.main;
                GameLogger.Warning(this.name, "Player camera not assigned. Using Camera.main.", enableLogging);
            }

            if (interactionPoint == null)
            {
                interactionPoint = transform;
            }
        }

        private void Update()
        {
            DetectInteractionObject();
            HandleInteraction();
        }

        private void DetectInteractionObject()
        {
            _previousInteractionObject = _currentInteractionObject;
            _currentInteractionObject = null;

            Vector2 lookDirection = GetLookDirection();
            if (lookDirection.magnitude < 0.1f)
            {
                UpdateFocus();
                return;
            }

            // Используем Raycast для точного определения объекта
            if (useRaycast)
            {
                RaycastHit2D hit = Physics2D.Raycast(
                    interactionPoint.position,
                    lookDirection,
                    raycastDistance,
                    interactionLayerMask
                );

                if (hit.collider != null)
                {
                    IInteractionObject interactionObject = hit.collider.GetComponent<IInteractionObject>();
                    if (interactionObject != null)
                    {
                        float distance = Vector2.Distance(interactionPoint.position, hit.point);
                        if (distance <= interactionRange)
                        {
                            if (interactionObject.CanInteract(this))
                            {
                                _currentInteractionObject = interactionObject;
                            }
                        }
                    }
                }
            }

            // Используем OverlapCircle для поиска объектов в радиусе
            if (_currentInteractionObject == null && useOverlapCircle)
            {
                Collider2D[] colliders = Physics2D.OverlapCircleAll(
                    interactionPoint.position,
                    overlapRadius,
                    interactionLayerMask
                );

                IInteractionObject closestObject = null;
                float closestDistance = float.MaxValue;

                foreach (Collider2D collider in colliders)
                {
                    IInteractionObject interactionObject = collider.GetComponent<IInteractionObject>();
                    if (interactionObject == null) continue;

                    float distance = Vector2.Distance(interactionPoint.position, collider.transform.position);
                    
                    // Проверяем, находится ли объект в направлении взгляда
                    Vector2 toObject = (collider.transform.position - interactionPoint.position).normalized;
                    float angle = Vector2.Angle(lookDirection, toObject);
                    
                    if (distance <= interactionRange && angle <= interactionAngle)
                    {
                        if (interactionObject.CanInteract(this))
                        {
                            if (distance < closestDistance)
                            {
                                closestDistance = distance;
                                closestObject = interactionObject;
                            }
                        }
                    }
                }

                _currentInteractionObject = closestObject;
            }

            UpdateFocus();
        }

        private void UpdateFocus()
        {
            // Убираем фокус с предыдущего объекта, если он изменился
            if (_previousInteractionObject != null && _previousInteractionObject != _currentInteractionObject)
            {
                _previousInteractionObject.OnInteractionFocusExit();
            }

            // Устанавливаем фокус на текущий объект
            if (_currentInteractionObject != null && _currentInteractionObject != _previousInteractionObject)
            {
                _currentInteractionObject.OnInteractionFocusEnter();
            }
        }

        private void HandleInteraction()
        {
            if (_inputBridge == null) return;

            bool isInteracting = _inputBridge.IsInteracting;

            // Проверяем момент нажатия (переход с false на true)
            if (isInteracting && !_wasInteracting)
            {
                if (_currentInteractionObject != null)
                {
                    InteractWithObject(_currentInteractionObject);
                }
            }

            _wasInteracting = isInteracting;
        }

        private void InteractWithObject(IInteractionObject interactionObject)
        {
            if (interactionObject == null) return;

            if (interactionObject.CanInteract(this))
            {
                interactionObject.OnInteract(this);
                GameLogger.Log(this.name, $"Interacted with {interactionObject.GetType().Name}", enableLogging);
            }
        }

        private Vector2 GetLookDirection()
        {
            if (playerCamera == null) return Vector2.right;

            // Получаем позицию курсора через новый Input System
            Vector2 screenPosition = GetMouseScreenPosition();
            if (screenPosition.x < 0 || screenPosition.y < 0)
            {
                return Vector2.right;
            }

            // Получаем позицию курсора в мировых координатах на плоскости interactionPoint (для perspective нужен ray-plane, а не nearClipPlane).
            float planeZ = interactionPoint != null ? interactionPoint.position.z : 0f;
            if (!TryGetMouseWorldPositionOnPlane(playerCamera, screenPosition, planeZ, out Vector3 mousePosition))
            {
                return Vector2.right;
            }

            // Вычисляем направление от игрока к курсору
            Vector2 direction = (mousePosition - interactionPoint.position).normalized;

            // См. аналогичную логику в PlayerController: если камера смотрит на плоскость XY с "обратной" стороны,
            // то направление визуально будет зеркальным.
            if (Vector3.Dot(playerCamera.transform.forward, Vector3.forward) < 0f)
            {
                direction.y = -direction.y;
            }
            return direction;
        }

        private static bool TryGetMouseWorldPositionOnPlane(Camera camera, Vector2 screenPosition, float planeZ, out Vector3 world)
        {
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

        private Vector2 GetMouseScreenPosition()
        {
            // Используем новый Input System
            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }

            // Fallback на Pointer для touch/pen устройств
            if (Pointer.current != null)
            {
                return Pointer.current.position.ReadValue();
            }

            // Если ничего не доступно, возвращаем центр экрана
            return new Vector2(Screen.width / 2f, Screen.height / 2f);
        }

        /// <summary>
        /// Принудительно взаимодействует с указанным объектом.
        /// </summary>
        /// <param name="interactionObject">Объект для взаимодействия</param>
        public void ForceInteract(IInteractionObject interactionObject)
        {
            if (interactionObject != null && interactionObject.CanInteract(this))
            {
                InteractWithObject(interactionObject);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!showDebugGizmos) return;

            Transform point = interactionPoint != null ? interactionPoint : transform;
            Vector2 lookDirection = GetLookDirection();

            // Визуализация FOV вынесена в утилиту
            Fov2D.DrawInteractionFovGizmos(
                origin: point,
                lookDirection: lookDirection,
                raycastDistance: raycastDistance,
                interactionRange: interactionRange,
                interactionHalfAngleDeg: interactionAngle,
                overlapRadius: overlapRadius,
                drawOverlapCircle: useOverlapCircle,
                directionColor: gizmoColor,
                interactionRangeColor: gizmoColor,
                overlapCircleColor: Color.yellow,
                fovColor: Color.cyan
            );
        }
    }
}
