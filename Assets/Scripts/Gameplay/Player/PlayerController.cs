using UnityEngine;
using UnityEngine.InputSystem;
using Ninja.Utils;
using Ninja.Lighting;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Основной контроллер игрока для топдаун 2D игры, управляющий движением и поведением.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private float crouchSpeed = 2f;
        [SerializeField] private float acceleration = 50f; // Увеличено для более резкого ускорения
        [SerializeField] private float deceleration = 50f; // Увеличено для более резкого остановки

        [Header("Rotation Settings")]
        [SerializeField] private bool rotateTowardsMouse = true;
        [SerializeField] private float rotationSpeed = 10f;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private Rigidbody2D _rigidbody;
        private PlayerInputBridge _inputBridge;
        private Vector2 _currentVelocity;
        private bool _isCrouching;
        private bool _isRunning;

        public bool IsCrouching => _isCrouching;
        public bool IsRunning => _isRunning;
        public Vector2 Velocity => _rigidbody != null ? _rigidbody.linearVelocity : Vector2.zero;

        public bool IsInShadow => ShadowRuntimeAPI.IsInShadow(transform.position);
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _inputBridge = GetComponent<PlayerInputBridge>();

            if (_rigidbody == null)
            {
                GameLogger.Error(this.name, "Rigidbody2D component not found!", enableLogging);
                return;
            }

            // Настройка Rigidbody2D для топдаун движения
            _rigidbody.gravityScale = 0f;
            _rigidbody.linearDamping = 0f;
            _rigidbody.freezeRotation = true;

            if (_inputBridge == null)
            {
                GameLogger.Warning(this.name, "PlayerInputBridge not found. Adding component.", enableLogging);
                _inputBridge = gameObject.AddComponent<PlayerInputBridge>();
            }
        }
        
        private void FixedUpdate()
        {
            HandleMovement();
            HandleRotation();
        }

        private void HandleMovement()
        {
            if (_inputBridge == null || _rigidbody == null) return;

            Vector2 moveInput = _inputBridge.MoveInput;
            bool isRunningInput = _inputBridge.IsRunning;
            bool isCrouchingInput = _inputBridge.IsCrouching;

            _isRunning = isRunningInput && !_isCrouching;
            _isCrouching = isCrouchingInput;

            float currentSpeed = _isCrouching ? crouchSpeed : (_isRunning ? runSpeed : moveSpeed);

            // Вычисляем целевую скорость
            Vector2 targetVelocity = moveInput.normalized * currentSpeed;

            // Плавное ускорение и замедление
            if (moveInput.magnitude > 0.1f)
            {
                _currentVelocity = Vector2.MoveTowards(
                    _currentVelocity,
                    targetVelocity,
                    acceleration * Time.fixedDeltaTime
                );
            }
            else
            {
                _currentVelocity = Vector2.MoveTowards(
                    _currentVelocity,
                    Vector2.zero,
                    deceleration * Time.fixedDeltaTime
                );
            }

            // Применяем скорость к Rigidbody2D
            _rigidbody.linearVelocity = _currentVelocity;
        }

        private void HandleRotation()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null) return;

            // Получаем позицию курсора через новый Input System
            Vector2 screenPosition = GetMouseScreenPosition();

            if (!TryGetMouseWorldPositionOnPlane(mainCamera, screenPosition, transform.position.z, out Vector3 mousePosition))
            {
                return;
            }

            transform.LookAt(mousePosition);

            return;
            if (!rotateTowardsMouse) return;

            
            if (screenPosition.x < 0 || screenPosition.y < 0)
            {
                return;
            }

            // Получаем позицию курсора в мировых координатах на плоскости игрока (z игрока).
            // Важно: nearClipPlane + принудительный z=0 может давать неверные x/y и "перевороты" при движении/перспективной камере.
            

            // Вычисляем направление от игрока к курсору
            Vector2 from = _rigidbody != null ? _rigidbody.position : (Vector2)transform.position;
            Vector2 direction = ((Vector2)mousePosition - from).normalized;

            if (direction.magnitude > 0.1f)
            {
                // Вычисляем угол поворота
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

                // Если камера смотрит на плоскость XY "с обратной стороны" (cam.forward направлен против +Z),
                // то визуально поворот получается зеркальным. Компенсируем инверсией угла.
                if (Vector3.Dot(mainCamera.transform.forward, Vector3.forward) < 0f)
                {
                    angle = -angle;
                }

                // Плавный поворот
                Quaternion targetRotation = Quaternion.AngleAxis(angle, Vector3.forward);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }
        }

        private static bool TryGetMouseWorldPositionOnPlane(Camera camera, Vector2 screenPosition, float planeZ, out Vector3 world)
        {
            // Для perspective камеры ScreenToWorldPoint требует корректную depth, которая зависит от ориентации камеры.
            // Самый надёжный вариант: пустить луч через screenPosition и пересечь его с плоскостью z = planeZ.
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
    }
}
