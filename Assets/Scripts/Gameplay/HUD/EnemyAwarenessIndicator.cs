using Ninja.Gameplay.Enemy;
using UnityEngine;
using UnityEngine.UI;

namespace Ninja.Gameplay.HUD
{
    /// <summary>
    /// Overhead UI indicator for enemy awareness:
    /// - 0..50%: question mark filled bottom->top
    /// - 50..100%: exclamation mark with color lerp white->red
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyAwarenessIndicator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyBrain brain;
        [SerializeField] private Transform anchor;
        [SerializeField] private Camera worldCamera;

        [Header("UI (World Space)")]
        [SerializeField] private Canvas canvas;
        [Tooltip("Image configured as Filled/Vertical for '?' (fillAmount will be driven by detection 0..0.5).")]
        [SerializeField] private Image questionFillImage;
        [Tooltip("Full image for '!' (color will be driven by detection 0.5..1).")]
        [SerializeField] private Image exclamationImage;

        [Header("Layout")]
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private bool billboardToCamera = true;

        [Header("Visual")]
        [Range(0f, 1f)]
        [SerializeField] private float visibleFromDetection01 = 0.01f;
        [SerializeField] private Color questionColor = Color.white;
        [SerializeField] private Color exclamationFrom = Color.white;
        [SerializeField] private Color exclamationTo = Color.red;
        [Tooltip("Smoothing speed for fill/color transitions.")]
        [SerializeField] private float smoothSpeed = 12f;

        [Header("Outline")]
        [SerializeField] private bool useOutline = true;
        [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.85f);
        [Tooltip("Толщина контура (в UI-пикселях). Обычно 1..3.")]
        [SerializeField] private Vector2 outlineDistance = new Vector2(2f, -2f);

        private float _questionFillSmoothed;
        private Color _exclamationColorSmoothed;

        private void Awake()
        {
            if (brain == null) brain = GetComponentInParent<EnemyBrain>();
            if (anchor == null) anchor = transform;
            if (worldCamera == null) worldCamera = Camera.main;

            // Auto-wire UI if not assigned
            if (canvas == null)
                canvas = GetComponentInChildren<Canvas>(true);

            if (canvas != null)
            {
                // Ensure world space canvas (otherwise positioning in world won't work as expected)
                if (canvas.renderMode != RenderMode.WorldSpace)
                    canvas.renderMode = RenderMode.WorldSpace;

                if (worldCamera != null)
                    canvas.worldCamera = worldCamera;
            }

            if (canvas != null && (questionFillImage == null || exclamationImage == null))
            {
                var images = canvas.GetComponentsInChildren<Image>(true);
                if (questionFillImage == null)
                {
                    for (int i = 0; i < images.Length; i++)
                    {
                        if (images[i] != null && images[i].type == Image.Type.Filled)
                        {
                            questionFillImage = images[i];
                            break;
                        }
                    }
                }
                if (exclamationImage == null)
                {
                    for (int i = 0; i < images.Length; i++)
                    {
                        if (images[i] != null && images[i].type != Image.Type.Filled)
                        {
                            exclamationImage = images[i];
                            break;
                        }
                    }
                }
            }

            // Ensure initial UI state
            _questionFillSmoothed = 0f;
            _exclamationColorSmoothed = exclamationFrom;

            if (questionFillImage != null)
            {
                questionFillImage.type = Image.Type.Filled;
                questionFillImage.fillMethod = Image.FillMethod.Vertical;
                questionFillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
                questionFillImage.fillAmount = 0f;
                questionFillImage.color = questionColor;

                if (useOutline)
                    EnsureOutline(questionFillImage);
            }

            if (exclamationImage != null)
            {
                exclamationImage.color = exclamationFrom;
                if (useOutline)
                    EnsureOutline(exclamationImage);
            }
        }

        private void LateUpdate()
        {
            if (worldCamera == null)
                worldCamera = Camera.main;
            if (canvas != null && canvas.worldCamera == null && worldCamera != null)
                canvas.worldCamera = worldCamera;

            if (canvas != null && anchor != null)
            {
                canvas.transform.position = anchor.position + worldOffset;

                if (billboardToCamera && worldCamera != null)
                    canvas.transform.rotation = worldCamera.transform.rotation;
            }

            float d = brain != null ? Mathf.Clamp01(brain.Detection01) : 0f;
            bool visible = d >= visibleFromDetection01;
            SetVisible(visible);
            if (!visible) return;

            if (d < 0.5f)
            {
                SetQuestionMode(true);

                float targetFill = Mathf.Clamp01(d / 0.5f);
                _questionFillSmoothed = Mathf.MoveTowards(_questionFillSmoothed, targetFill, smoothSpeed * Time.deltaTime);

                if (questionFillImage != null)
                {
                    questionFillImage.fillAmount = _questionFillSmoothed;
                    questionFillImage.color = questionColor;
                }
            }
            else
            {
                SetQuestionMode(false);

                float t = Mathf.Clamp01((d - 0.5f) / 0.5f);
                Color targetColor = Color.Lerp(exclamationFrom, exclamationTo, t);
                _exclamationColorSmoothed = Color.Lerp(_exclamationColorSmoothed, targetColor, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));

                if (exclamationImage != null)
                    exclamationImage.color = _exclamationColorSmoothed;
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvas != null)
                canvas.enabled = visible;
        }

        private void SetQuestionMode(bool question)
        {
            if (questionFillImage != null)
                questionFillImage.enabled = question;
            if (exclamationImage != null)
                exclamationImage.enabled = !question;
        }

        private void EnsureOutline(Image image)
        {
            if (image == null) return;
            var outline = image.GetComponent<Outline>();
            if (outline == null)
                outline = image.gameObject.AddComponent<Outline>();

            outline.effectColor = outlineColor;
            outline.effectDistance = outlineDistance;
            outline.useGraphicAlpha = true;
        }
    }
}

