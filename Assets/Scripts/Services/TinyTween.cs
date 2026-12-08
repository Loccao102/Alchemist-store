using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TinyAlchemist.Services
{
    /// <summary>
    /// Lightweight, zero-GC-allocation UI tweening & spring animation manager.
    /// Provides juicy tactile feedback without heavy external plugin bloat.
    /// </summary>
    public class TinyTween : MonoBehaviour
    {
        private class ActiveTween
        {
            public Transform target;
            public CanvasGroup canvasGroup;
            public RectTransform rectTransform;
            public Vector3 startScale;
            public Vector3 endScale;
            public Vector2 startAnchoredPos;
            public Vector2 endAnchoredPos;
            public Vector2 startAnchor;
            public Vector2 endAnchor;
            public float arcHeight;
            public float shakeAmplitude;
            public float startAlpha;
            public float endAlpha;
            public float elapsed;
            public float duration;
            public bool animateScale;
            public bool animatePos;
            public bool animateArc;
            public bool animateShake;
            public bool animateAlpha;
            public bool useOvershootBack;
            public bool usePunch;
            public Action onComplete;
        }

        public static TinyTween Instance { get; private set; }
        private readonly List<ActiveTween> _tweens = new List<ActiveTween>(32);

        /// <summary>
        /// Nothing in the scene adds this component, so Instance used to stay null forever and every
        /// tween silently did nothing (flying coin/ingredient icons and floating texts were left stuck
        /// on screen). Create the host on demand so tweens always run and always fire onComplete.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        private static TinyTween EnsureInstance()
        {
            if (Instance != null) return Instance;
            if (!Application.isPlaying) return null;

            TinyTween existing = FindAnyObjectByType<TinyTween>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject host = new GameObject("TinyTween");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<TinyTween>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _tweens.Count - 1; i >= 0; i--)
            {
                var tw = _tweens[i];
                if (tw.target == null)
                {
                    _tweens.RemoveAt(i);
                    continue;
                }

                tw.elapsed += dt;
                float t = Mathf.Clamp01(tw.elapsed / Mathf.Max(0.001f, tw.duration));

                if (tw.animateScale)
                {
                    if (tw.usePunch)
                    {
                        float damp = 1f - t;
                        float wave = Mathf.Sin(t * Mathf.PI * 2.5f) * damp;
                        tw.target.localScale = tw.startScale + tw.endScale * wave;
                    }
                    else
                    {
                        float eased = tw.useOvershootBack ? EaseOutBack(t) : EaseOutCubic(t);
                        tw.target.localScale = Vector3.LerpUnclamped(tw.startScale, tw.endScale, eased);
                    }
                }

                if (tw.animatePos && tw.rectTransform != null)
                {
                    float eased = EaseOutCubic(t);
                    tw.rectTransform.anchoredPosition = Vector2.LerpUnclamped(tw.startAnchoredPos, tw.endAnchoredPos, eased);
                }

                if (tw.animateArc && tw.rectTransform != null)
                {
                    float eased = EaseOutCubic(t);
                    Vector2 anchor = Vector2.Lerp(tw.startAnchor, tw.endAnchor, eased);
                    tw.rectTransform.anchorMin = anchor;
                    tw.rectTransform.anchorMax = anchor;
                    float arcY = Mathf.Sin(t * Mathf.PI) * tw.arcHeight;
                    tw.rectTransform.anchoredPosition = new Vector2(0f, arcY);
                }

                if (tw.animateShake && tw.rectTransform != null)
                {
                    float damp = 1f - t;
                    float sx = Mathf.Sin(t * 48f) * tw.shakeAmplitude * damp;
                    float sy = Mathf.Cos(t * 37f) * tw.shakeAmplitude * 0.65f * damp;
                    tw.rectTransform.anchoredPosition = tw.startAnchoredPos + new Vector2(sx, sy);
                }

                if (tw.animateAlpha && tw.canvasGroup != null)
                {
                    tw.canvasGroup.alpha = Mathf.Lerp(tw.startAlpha, tw.endAlpha, t);
                }

                if (t >= 1f)
                {
                    if (tw.animateScale && tw.usePunch)
                    {
                        tw.target.localScale = tw.startScale;
                    }
                    if (tw.animateShake && tw.rectTransform != null)
                    {
                        tw.rectTransform.anchoredPosition = tw.startAnchoredPos;
                    }
                    var cb = tw.onComplete;
                    _tweens.RemoveAt(i);
                    cb?.Invoke();
                }
            }
        }

        public static void PunchScale(Transform target, float punchMagnitude = 0.14f, float duration = 0.22f)
        {
            if (target == null || EnsureInstance() == null) return;
            Instance.CancelTweensFor(target, cancelScaleOnly: true);
            target.localScale = Vector3.one;
            Instance._tweens.Add(new ActiveTween
            {
                target = target,
                startScale = Vector3.one,
                endScale = new Vector3(punchMagnitude, punchMagnitude, 0f),
                duration = duration,
                animateScale = true,
                usePunch = true
            });
        }

        public static void PopInModal(Transform modalBox, float duration = 0.24f)
        {
            if (modalBox == null || EnsureInstance() == null) return;
            Instance.CancelTweensFor(modalBox, cancelScaleOnly: true);
            modalBox.localScale = new Vector3(0.82f, 0.82f, 1f);
            Instance._tweens.Add(new ActiveTween
            {
                target = modalBox,
                startScale = new Vector3(0.82f, 0.82f, 1f),
                endScale = Vector3.one,
                duration = duration,
                animateScale = true,
                useOvershootBack = true
            });
        }

        public static void FloatAndFade(RectTransform rt, CanvasGroup cg, Vector2 startPos, Vector2 endPos, float duration, Action onComplete)
        {
            if (rt == null) return;
            if (EnsureInstance() == null)
            {
                // Cannot animate (edit mode): still let the caller release the pooled object.
                onComplete?.Invoke();
                return;
            }
            rt.anchoredPosition = startPos;
            if (cg != null) cg.alpha = 1f;
            Instance._tweens.Add(new ActiveTween
            {
                target = rt.transform,
                rectTransform = rt,
                canvasGroup = cg,
                startAnchoredPos = startPos,
                endAnchoredPos = endPos,
                startAlpha = 1f,
                endAlpha = 0f,
                duration = duration,
                animatePos = true,
                animateAlpha = cg != null,
                onComplete = onComplete
            });
        }

        public static void ShakeRect(RectTransform rt, float amplitude = 6f, float duration = 0.16f)
        {
            if (rt == null || EnsureInstance() == null) return;
            // Preserve baseline anchoredPosition if already shaking
            Vector2 baseline = rt.anchoredPosition;
            for (int i = Instance._tweens.Count - 1; i >= 0; i--)
            {
                if (Instance._tweens[i].rectTransform == rt && Instance._tweens[i].animateShake)
                {
                    baseline = Instance._tweens[i].startAnchoredPos;
                    Instance._tweens.RemoveAt(i);
                }
            }
            Instance._tweens.Add(new ActiveTween
            {
                target = rt.transform,
                rectTransform = rt,
                startAnchoredPos = baseline,
                shakeAmplitude = amplitude,
                duration = duration,
                animateShake = true
            });
        }

        public static void FlyArc(RectTransform rt, CanvasGroup cg, Vector2 startAnchor, Vector2 endAnchor, float arcHeightPx, float duration, Action onComplete)
        {
            if (rt == null) return;
            if (EnsureInstance() == null)
            {
                // Cannot animate (edit mode): still let the caller hide the icon and run onArrive.
                onComplete?.Invoke();
                return;
            }
            rt.anchorMin = startAnchor;
            rt.anchorMax = startAnchor;
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            if (cg != null) cg.alpha = 1f;

            Instance._tweens.Add(new ActiveTween
            {
                target = rt.transform,
                rectTransform = rt,
                canvasGroup = cg,
                startAnchor = startAnchor,
                endAnchor = endAnchor,
                arcHeight = arcHeightPx,
                startScale = new Vector3(1.12f, 1.12f, 1f),
                endScale = new Vector3(0.55f, 0.55f, 1f),
                startAlpha = 1f,
                endAlpha = 0.92f,
                duration = duration,
                animateArc = true,
                animateScale = true,
                animateAlpha = cg != null,
                onComplete = onComplete
            });
        }

        private void CancelTweensFor(Transform target, bool cancelScaleOnly)
        {
            for (int i = _tweens.Count - 1; i >= 0; i--)
            {
                if (_tweens[i].target == target && (!cancelScaleOnly || _tweens[i].animateScale))
                {
                    _tweens.RemoveAt(i);
                }
            }
        }

        private static float EaseOutCubic(float x)
        {
            float inv = 1f - x;
            return 1f - inv * inv * inv;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float xm1 = x - 1f;
            return 1f + c3 * xm1 * xm1 * xm1 + c1 * xm1 * xm1;
        }
    }

    /// <summary>
    /// Attaches to any UI Button to give crisp, responsive hover & click spring feedback.
    /// </summary>
    public class TinyButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public float pressScale = 0.92f;
        public float hoverScale = 1.04f;

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.localScale = new Vector3(pressScale, pressScale, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.localScale = Vector3.one;
            TinyTween.PunchScale(transform, 0.10f, 0.18f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            transform.localScale = new Vector3(hoverScale, hoverScale, 1f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.localScale = Vector3.one;
        }
    }
}
