using TMPro;
using UnityEngine;

namespace Ninja.Gameplay.InteractionObjects
{
    /// <summary>
    /// Single responsibility: visual highlight (outline) for an interaction object.
    /// Uses a child SpriteRenderer scaled up to simulate outline.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class InteractionOutline2D : MonoBehaviour
    {
        [SerializeField] private bool enabledByDefault = true;
        [SerializeField] private Color outlineColor = Color.yellow;
        [Tooltip("Scale factor added on top of sprite scale. 0.1 means +10%")]
        [Min(0f)]
        [SerializeField] private float outlineWidth = 0.1f;
        [Tooltip("Sorting order offset relative to main SpriteRenderer (negative -> behind).")]
        [SerializeField] private int sortingOrderOffset = -1;

        private SpriteRenderer _main;
        private SpriteRenderer _outline;

        private void Awake()
        {
            _main = GetComponent<SpriteRenderer>();
            EnsureOutlineRenderer();
            SetHighlighted(false);
        }

        private void OnValidate()
        {
            if (_main == null) _main = GetComponent<SpriteRenderer>();
            EnsureOutlineRenderer();
            ApplyVisuals();
        }

        private void OnDestroy()
        {
            if (_outline != null && _outline.gameObject != null)
                Destroy(_outline.gameObject);
        }

        public bool IsEnabled => enabledByDefault;

        public void SetEnabled(bool enabled)
        {
            enabledByDefault = enabled;
            if (!enabledByDefault)
                SetHighlighted(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_outline == null) return;
            if (!enabledByDefault)
            {
                _outline.enabled = false;
                return;
            }
            _outline.enabled = highlighted;
        }

        public void Rebuild()
        {
            EnsureOutlineRenderer();
            ApplyVisuals();
        }

        private void EnsureOutlineRenderer()
        {
            if (_main == null) return;
            if (_outline != null) return;
            if (_main.sprite == null) return;

            var outlineObject = transform.Find("Outline")?.gameObject;
            if (outlineObject == null)
            {
                outlineObject = new GameObject("Outline");
                outlineObject.transform.SetParent(transform);
                outlineObject.transform.localPosition = Vector3.zero;
                outlineObject.transform.localRotation = Quaternion.identity;
                outlineObject.transform.localScale = Vector3.one;
                _outline = outlineObject.AddComponent<SpriteRenderer>();
            }
            else
            {
                _outline = outlineObject.GetComponent<SpriteRenderer>();
                if (_outline == null)
                    _outline = outlineObject.AddComponent<SpriteRenderer>();
            }
            _outline.enabled = false;

            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (_main == null || _outline == null) return;
            if (_main.sprite == null) return;

            _outline.sprite = _main.sprite;
            _outline.color = outlineColor;
            _outline.sortingLayerName = _main.sortingLayerName;
            _outline.sortingOrder = _main.sortingOrder + sortingOrderOffset;
            _outline.transform.localScale = Vector3.one * (1f + outlineWidth);
        }
    }
}

